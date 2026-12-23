using Godot;
using System.IO;
using System.Text.Json;

namespace Adventure;

public partial class DeferredContractRouteCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/deferred-contract-route-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated deferred contract profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckDeferredContractRoute();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckDeferredContractRoute()
    {
        const int tier=60;
        bool detour=OS.GetCmdlineUserArgs().Contains("--detour");
        bool ordinary=OS.GetCmdlineUserArgs().Contains("--ordinary-control");
        bool leavePending=OS.GetCmdlineUserArgs().Contains("--leave-pending");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames(2);
        }
        Button[] Buttons(string prefix)=>panel==null?[]:panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>!b.IsQueuedForDeletion()&&b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
        async Task Click(string prefix)
        {
            var button=Buttons(prefix);Need(button.Length==1,"single actual button "+prefix);
            button[0].EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        bool LabelHas(string text)=>panel!=null&&panel.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l=>!l.IsQueuedForDeletion()&&l.IsVisibleInTree()&&l.Text.Contains(text,StringComparison.Ordinal));
        Foe[] Pack()=>foes.Where(f=>f.ContractKind>=0&&f.Hp>0).OrderBy(f=>f.WorldId).ToArray();
        int Earned()=>(j.Level-1)*(10*j.Level+40)+j.Xp;
        void Advance(float seconds)
        {
            // Fixed-clock native action fixture: only the normal resource
            // recovery and real attack cooldown elapse between admitted
            // inputs. Neither victim HP nor damage is injected.
            time+=seconds;
            recovery=Mathf.Max(0,recovery-seconds);dodge=Mathf.Max(0,dodge-seconds);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-seconds);
            energy=Mathf.Min(100,energy+11*seconds);
        }
        async Task GroundAt(Vector3 point)
        {
            world.Stream(point,Vector3.Zero);await Frames(4);
            body.Position=point+Vector3.Up*.2f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!Flying&&!AirWalking,"actual native approach ground "+point);
        }
        async Task ClearWave(int expected,bool route)
        {
            var hunt=Contracts.Get(tier);var pack=Pack();
            var site=ContractSite(tier,expected,route);
            Need(pack.Select(f=>f.ContractKind).SequenceEqual(hunt.Pack(expected,1,route))&&
                pack.All(f=>f.Hp==f.Max&&f.Max==ContractHealth(Contracts.Enemy(tier,f.ContractKind),1))&&
                pack.All(f=>f.Home.DistanceTo(site)<8),"actual full-health authored wave "+expected+" and site "+site);
            int casts=0;
            foreach(var f in pack)
            {
                if(f.Hp<=0)continue;
                world.Stream(f.A.Pos,Vector3.Zero);await Frames(4);
                var direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*7,f.A.Pos));
                Need(direction!=Vector3.Zero,"actual clear core art lane");
                await GroundAt(f.A.Pos+direction*7);
                focus=f;yaw=Facing(-direction);guard=false;
                Need(ClearTownPath(body.Position,f.A.Pos)&&body.Position.DistanceTo(f.A.Pos)<20,
                    "actual target in legitimate core art distance");
                Need(int.TryParse(j.KeyForArt(1),out int key),"actual mapped core art");
                int starting=f.Hp;
                for(int n=0;n<160&&f.Hp>0;n++)
                {
                    Advance(Mathf.Max(recovery,cooldown[0])+.03f);
                    int hp=f.Hp;float spirit=energy;
                    await Press((Key)((int)Key.Key0+key));
                    Need(f.Hp<hp&&cooldown[0]>0&&energy<spirit,
                        "genuine accepted native bound art spends SP / cooldown and lowers full-health foe");
                    casts++;
                }
                Need(f.Hp<=0,"native accepted damage defeats full-health contract foe");
                GD.Print($"CONTRACT ROUTE REAL DAMAGE wave={expected+1} kind={f.ContractKind} HP={starting}->0");
                focus=null;
            }
            Need(casts>0&&Pack().Length==0,"actual complete wave damage, not synthetic death");
            TickContracts();await Frames();
        }
        async Task SafeAtStart()
        {
            focus=null;ResetFlow();guard=false;recovery=dodge=dash=0;
            await GroundAt(mentorPos+Vector3.Back*1.8f);Advance(5);UpdateHud();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            int[] receipts=new int[Contracts.Count];
            for(int i=0;i<Contracts.Index(tier);i++)receipts[i]=3;
            string file=ProjectSettings.GlobalizePath("user://deferred-contract-route-source.json");
            File.WriteAllText(file,JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=90,Training=3,OriginStep=3,Pages=5,
                Realm=2,Cleared=3,Examined=new[]{true,true,true},ContractReceipts=receipts
            }));
            var state=Journey.Load(file);
            Need(state.ContractTier==tier&&state.ContractStep(tier)==0&&state.ContractUnlocked(tier)&&!state.BountyPaid(tier),
                "legal isolated high-ladder profile with no bounty");
            var look=Wardrobe.Starter(1);look.Name="Deferred route QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("isolated slot");
            EnterJourney(slot,state,look);await Frames();await SafeAtStart();
            int xp=Earned(),total=j.ContractXp(tier),advance=(total+2)/5,tokens=j.ContractTokens(2),coins=j.Coins,kills=j.Kills;
            Need(total>0,"non-cap actual reward sample");
            stage="real F2 deployment";
            await Press(Key.F2);
            Need(Buttons("Deploy   /   ").Length==1&&Buttons("Take the detour").Length==1&&
                Buttons("Deploy · Choose route after wave 1").Length==1,"actual three compatible ordinary route selections");
            await Click(ordinary?"Deploy   /   ":"Deploy · Choose route after wave 1");
            Need(ContractActive&&contractTier==tier&&contractStep==0&&!contractChoicePending&&
                contractChooseAtCheckpoint==!ordinary,"actual selected optional path and original wave1");
            stage="real full-health first wave";
            await ClearWave(0,false);
            Need(ContractActive&&contractStep==1&&j.ContractStep(tier)==1&&Earned()==xp+advance&&
                !j.BountyPaid(tier)&&j.ContractTokens(2)==tokens,"only actual first-wave receipt and XP");
            if(ordinary)
            {
                Need(!contractChoicePending&&Pack().Select(f=>f.ContractKind).SequenceEqual(Contracts.Get(tier).Wave(1)),
                    "original direct route still immediately spawns wave2");
                await Press(Key.F2);await Click("Leave hunt");
                Need(!ContractActive&&j.ContractStep(tier)==1&&Earned()==xp+advance,"ordinary leave keeps paid receipt");
            }
            else
            {
                stage="real pending paid checkpoint";
                Need(contractChoicePending&&contractChooseAtCheckpoint&&Pack().Length==0&&
                    !foes.Any(f=>f.ContractKind>=0),"no invented wave2 while decision pending");
                int serial=contractSerial;
                float hp=life,sp=energy;var position=body.Position;
                for(int i=0;i<100;i++)TickContracts();
                Need(contractSerial==serial&&j.ContractStep(tier)==1&&Earned()==xp+advance&&
                    j.ContractTokens(2)==tokens&&Pack().Length==0&&life==hp&&energy==sp&&body.Position==position,
                    "actual repeated waiting ticks cannot advance, refill, or teleport");
                UpdateHud();Need(hud.Objective.Contains("F2")&&hud.Objective.Contains("Choose"),"actual field choice prompt");
                await Press(Key.F2);
                Need(panel?.Name=="DeferredContractRoute"&&LabelHas("Glass Burrower")&&LabelHas("The Pale Regent")&&
                    LabelHas("Salt Crown")&&LabelHas("+1 existing bounty token"),"actual two authored choices and bounty shown");
                if(leavePending)
                {
                    await Click("Leave hunt");
                    Need(!ContractActive&&!contractChoicePending&&!contractChooseAtCheckpoint&&
                        j.ContractStep(tier)==1&&Earned()==xp+advance,"actual pending leave clears only transient selection");
                }
                else
                {
                    // Preview can be closed and revisited without selecting a
                    // path or changing the previously earned checkpoint.
                    await Click("Return to field");await Press(Key.F2);
                    Need(panel?.Name=="DeferredContractRoute"&&j.ContractStep(tier)==1,"actual repeat F2 route decision");
                    hp=life;sp=energy;position=body.Position;var cds=cooldown.ToArray();int charge=release.Charge;
                    await Click(detour?"Take the detour":"Take the direct route");
                    Need(!contractChoicePending&&!contractChooseAtCheckpoint&&contractDetour==detour&&contractStep==1&&
                        j.ContractStep(tier)==1&&body.Position==position&&life==hp&&energy==sp&&
                        cooldown.SequenceEqual(cds)&&release.Charge==charge&&Earned()==xp+advance,
                        "actual choice spawns without teleport/refill/new receipt");
                }
            }
            if(ordinary||leavePending)
            {
                stage="actual saved checkpoint reload/resume";
                var stored=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
                Need(stored.Journey.ContractStep(tier)==1&&stored.Journey.ContractTier==tier,
                    "original paid wave in actual archive");
                EnterJourney(slot,stored.Journey,stored.Wardrobe);await Frames();await SafeAtStart();
                await Press(Key.F2);
                Need(Buttons("Resume at wave 2").Length==1&&Buttons("Deploy · Choose route after wave 1").Length==0,
                    "actual ordinary resume only after paid checkpoint");
                if(detour)await Click("Take the detour");
                await Click("Resume at wave 2");
                Need(ContractActive&&!contractChoicePending&&contractStep==1&&contractDetour==detour,
                    "actual old resume route unchanged");
            }
            stage="authored wave2 choice and finish";
            Need(Pack().Select(f=>f.ContractKind).SequenceEqual(Contracts.Get(tier).Pack(1,1,detour)),
                "actual correct choice pack");
            await Press(Key.F2);
            Need(panel?.Name!="DeferredContractRoute"&&Buttons("Take the detour").Length==0&&
                Buttons("Take the direct route").Length==0,"cannot reroute once wave2 admitted");
            await Click("Return to the hunt");
            await ClearWave(1,detour);
            Need(contractStep==2&&j.ContractStep(tier)==2&&Earned()==xp+2*advance&&
                j.BountyPaid(tier)==detour&&j.ContractTokens(2)==tokens+(detour?1:0),
                "actual second paid checkpoint awards only existing detour bounty, if selected");
            await ClearWave(2,false);
            Need(!ContractActive&&!contractChoicePending&&!contractChooseAtCheckpoint&&j.ContractCleared(tier)&&
                j.ContractStep(tier)==0&&j.ContractTier==tier+2&&Earned()==xp+total&&
                j.ContractTokens(2)==tokens+1+(detour?1:0)&&j.Coins==coins&&j.Kills==kills,
                "actual exact original completion XP, token, bounty and unchanged hunt count");
            int finalTokens=j.ContractTokens(2);
            for(int i=0;i<20;i++)TickContracts();
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            Need(j.ContractTokens(2)==finalTokens&&reload.Journey.ContractTokens(2)==finalTokens&&
                reload.Journey.BountyPaid(tier)==detour&&reload.Journey.ContractCleared(tier),
                "actual no duplicate checkpoint token and original archive proof");
            GD.Print($"DEFERRED CONTRACT ROUTE PASS ordinary={ordinary} leavePending={leavePending} detour={detour} XP={total} token gain={finalTokens-tokens} real full-health casts, actual paid receipts");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("DEFERRED CONTRACT FAILED "+stage+": "+e);GetTree().Quit(1);}
    }
}

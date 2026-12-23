using Godot;
using System.IO;

namespace Adventure;

public partial class WritDutyCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/writ-duty-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Writ Duty test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckWritDuty();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWritDuty()
    {
        const int tier=26;const float dt=1f/60;
        static void Need(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        async Task Click(string text)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&
                    b.Text.Contains(text,StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);
            await Frames(3);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://writ-duty.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=26,Training=3,OriginStep=3,Realm=1,Cleared=3
            }));
            j=Journey.Load(path);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            // Real sequential checkpoint progression unlocks the selected
            // contract, instead of forging the receipt array.
            for(int t=8;t<tier;t+=2)
            {
                j.Travel(Contracts.Get(t).Realm);
                for(int wave=0;wave<3;wave++)Need(j.CreditContract(t,wave)!="","unlock prerequisite "+t);
            }
            j.Travel(1);
            Need(j.ContractUnlocked(tier)&&j.ContractStep(tier)==0&&!j.ContractCleared(tier),"actual eligible first clear");
            Build();SetupNetwork();await Frames(4);
            int tokens=j.ContractTokens(1);
            void Place(Vector3 p)
            {
                body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();world.Stream(p,Vector3.Zero);
            }
            Foe[] Pack()=>foes.Where(f=>f.ContractKind>=0&&f.Hp>0).ToArray();
            void Kill(Foe f)
            {
                var direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2.2f,f.A.Pos));
                Need(direction!=Vector3.Zero,"actual accepted contract path");
                Place(f.A.Pos+direction*2.2f);focus=f;yaw=Facing(-direction);
                // Preserve actual cast cost, targeting and accepted damage;
                // shorten only terminal health instead of injecting power.
                f.Hp=1;guard=false;recovery=dodge=0;energy=100;cooldown[0]=0;
                Attack(1);
                Need(f.Hp<=0&&cooldown[0]>0,"actual core art defeats contract actor");
                focus=null;
            }
            await Press(Key.F2);Need(panel!=null,"actual normal contract board");
            await Click("Deploy   /");
            Need(ContractActive&&writDuty==null&&Pack().Length==2,"standard route keeps original spawn");
            await Press(Key.F2);await Click("Leave hunt");
            Need(j.ContractStep(tier)==0&&j.ContractTokens(1)==tokens,"leaving standard route does not award");
            Place(new Vector3(0,0,8));ResetFlow();await Frames(3);

            await Press(Key.F2);await Click("Enter courtyard duty");
            Need(writDuty is {Room:0,Entered:true}&&Pack().Select(f=>f.ContractKind).SequenceEqual(new[]{5,5}),
                "actual duty entry retains authored first pack");
            await Frames(4);
            foreach(var f in Pack())Kill(f);
            TickContracts();
            Need(contractStep==1&&j.ContractStep(tier)==1&&Pack().Length==0&&
                writDuty is {Room:1,Entered:false}&&writDoorMark is {Visible:true},"first receipt, next threshold closed");
            TickContracts();TickContracts();
            await Press(Key.E);
            Need(j.ContractStep(tier)==1&&Pack().Length==0&&writDuty is {Entered:false},
                "actual remote E cannot enter or grant phantom second reward");
            Need(panel==null,"remote room E did not open unrelated menu");

            async Task EnterGate(int step,int kind)
            {
                Need(contractStep==step&&writDuty is {Entered:false},"actual room waiting "+step);
                Place(WritGateSite);await Frames(3);
                Need(StoryPrompt().StartsWith("E Enter"),"actual story interaction prompt at threshold");
                await Press(Key.E);
                Need(writDuty!.Entered&&Pack().Length==1&&Pack()[0].ContractKind==kind&&
                    writDoorMark is {Visible:false},"actual E at near threshold spawns authored foe once");
                await Press(Key.E);
                Need(Pack().Length==1,"second actual E does not duplicate spawn");
                await Frames(2);
            }
            await EnterGate(1,6);
            var mag=Pack()[0];
            float hp=life=MaxLife;
            void Seal(Foe f,bool nearWrit)
            {
                var site=ContractSite(tier,1);
                f.A.Pos=site;f.Delay=0;f.LastCastAt=0;ClearWarning(f);f.Recover();
                var aim=nearWrit?WritWardSite:site+Vector3.Right*5;
                Place(aim);focus=f;guard=false;dodge=ward=recovery=0;evadeUntil=0;time+=dt;
                Need(Engaged(f)&&ClearTownPath(f.A.Pos,aim),"actual Magistrate aim corridor");
                TickContractFoe(f,dt);
                Need(f.Windup>0&&WritWardInWarning(f)==nearWrit,
                    "actual warning predicts whether warrant is threatened");
                Need(ContractThreatHint()!.Contains("Warrant threatened")==nearWrit,
                    "truthful objective cue");
                var exit=site+Vector3.Back*7;
                Place(exit);
                Need(!InsideAttack(f),"player exited the actual mark");
                int n=0;while(f.Windup>0&&n++<100){time+=dt;TickContractFoe(f,dt);}
                Need(f.Windup==0&&n<100&&Mathf.IsEqualApprox(life,hp),"original player hit avoided");
            }
            Seal(mag,true);
            Need(writDuty is {Integrity:2,Failed:false}&&writSeals.Count(x=>x is {Visible:true})==2,
                "actual seal strike removes one visible warrant seal");
            Seal(mag,true);Seal(mag,true);
            Need(writDuty is {Failed:true,Integrity:0}&&j.ContractStep(tier)==1,"three real strikes fail only room");
            var oldRoom=writRoom;
            TickContracts();await Frames(3);
            Need(contractStep==1&&j.ContractStep(tier)==1&&writDuty is {Entered:false,Integrity:3}&&Pack().Length==0&&
                !GodotObject.IsInstanceValid(oldRoom),"failure resets only current checkpoint and retires old art");
            GD.Print("WRIT DUTY FAILURE PASS · previous receipt kept, three real strikes");

            await EnterGate(1,6);
            mag=Pack()[0];hp=life=MaxLife;
            Seal(mag,false);
            Need(writDuty is {Integrity:3}&&writSeals.Count(x=>x is {Visible:true})==3,
                "real safe lure preserves all seals");
            // Legitimate heavy interrupt path is the existing Magistrate
            // reaction; it clears the actual cast and never damages the writ.
            var site2=ContractSite(tier,1);
            mag.A.Pos=site2;mag.Delay=0;mag.LastCastAt=0;
            Place(WritWardSite);focus=mag;time+=dt;TickContractFoe(mag,dt);
            Need(WritWardInWarning(mag),"second actual seal aimed at the warrant");
            ContractHit(mag,0,true,body.Position);
            Need(mag.Warning==null&&mag.Exposed&&writDuty!.Integrity==3,
                "original heavy finisher resolution protects warrant");
            Kill(mag);TickContracts();
            Need(contractStep==2&&j.ContractStep(tier)==2&&writDuty is {Entered:false}&&Pack().Length==0,
                "actual preserved writ allows ordinary second receipt");
            await EnterGate(2,7);
            var final=Pack()[0];Kill(final);var exitRoom=writRoom;TickContracts();await Frames(3);
            Need(!ContractActive&&writDuty==null&&writRoom==null&&!GodotObject.IsInstanceValid(exitRoom)&&
                j.ContractCleared(tier)&&j.ContractStep(tier)==0&&j.ContractUnlocked(28)&&j.ContractTokens(1)==tokens+1,
                "same three checkpoints, one regional token, next unlock and exit cleanup");
            TickContracts();
            Need(j.ContractTokens(1)==tokens+1,"no duplicate reward");
            GD.Print("WRIT DUTY COMPLETE · standard control, gated rooms, real destructible objective, original reward");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

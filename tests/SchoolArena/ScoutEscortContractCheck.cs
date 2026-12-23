using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace Adventure;

public partial class ScoutEscortContractCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/scout-escort-contract-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated scout-escort-contract-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckScoutEscortContract();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckScoutEscortContract()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&pred(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        Foe[] Pack()=>foes.Where(x=>x.ContractKind>=0&&x.Hp>0).ToArray();
        Foe Regent()=>Pack().Single(x=>x.ContractKind==11);
        void Tick(float dt=.1f){time+=dt;TickContracts(dt);}
        async Task GroundAt(Vector3 point)
        {
            ResetFlow();ResetReiatsu();time+=4;guard=false;recovery=dodge=dash=0;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual native ground at "+point);
        }
        async Task Leave()
        {
            await Press(Key.F2);await Click(b=>b.Text.StartsWith("Leave hunt"));
            Need(!ContractActive&&scoutEscort==null&&j.ContractStep(84)==1,"Leaving preserves existing receipt, clears temporary escort");
        }
        async Task BeginEscort(int side)
        {
            await GroundAt(escortActor!.Pos+Vector3.Back*1.5f);
            Need(ScoutEscortPrompt()=="E Choose a shelter route","Actual scout E at entry");
            await Press(Key.E);await Click(b=>b.Text==(side<0?"West shelter route":"East shelter route"));
            Need(scoutEscort!.Side==side&&escortMarks.Count(x=>x.Mark.Visible)==3,"Actual selected shelter lane, other hidden");
        }
        async Task BreakSpire(Foe f,Vector3 direction)
        {
            await GroundAt(f.ContractCenter+direction*3.5f);focus=f;yaw=Facing(direction*-1);
            energy=100;Array.Clear(cooldown);ward=0;
            int hp=f.Hp;
            Need(int.TryParse(j.KeyForArt(2),out int key),"Actual core art mapped");
            await Press((Key)((int)Key.Key0+key));
            Need(f.Hp<hp&&f.Windup>0&&f.Broken,"Actual heavy core art breaks the committed Crown spire");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            int tier=ScoutEscortProgress.Tier;
            // Legal high-ladder returning character: all previous contracts
            // paid, the first wave of Lv84 paid, no existing detour bounty.
            int[] receipts=new int[Contracts.Count];
            for(int i=0;i<Contracts.Index(tier);i++)receipts[i]=3;
            receipts[Contracts.Index(tier)]=1;
            string file=ProjectSettings.GlobalizePath("user://scout-escort-contract-source.json");
            File.WriteAllText(file,JsonSerializer.Serialize(new{Route=4,Awakened=true,Level=84,
                Training=3,OriginStep=3,Pages=5,Realm=2,Cleared=3,ContractReceipts=receipts,MemoriesOfHome=new[]{5,0,0}}));
            var state=Journey.Load(file);
            Need(state.ContractTier==tier&&state.ContractStep(tier)==1&&state.ContractUnlocked(tier)&&!state.BountyPaid(tier),
                "Legal returning wave-two receipt");
            var look=Wardrobe.Starter(4);look.Name="Scout escort QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,state,look);await Frames();
            await GroundAt(mentorPos+Vector3.Back);
            int xp=j.Xp,coins=j.Coins,tokens=j.ContractTokens(2),award=(j.ContractXp(tier)+2)/5;
            // Both old route choices still use the exact real authored packs.
            await Press(Key.F2);await Click(b=>b.Text.StartsWith("Resume at wave 2"));
            Need(Pack().Select(f=>f.ContractKind).SequenceEqual(new[]{6,9})&&!contractEscort&&scoutEscort==null,
                "Actual ordinary direct route unchanged");
            await Leave();await Press(Key.F2);await Click(b=>b.Text.StartsWith("Take the detour"));
            await Click(b=>b.Text.StartsWith("Resume at wave 2"));
            Need(Pack().Length==1&&Regent().ContractName.Contains("Pale Regent")&&scoutEscort==null&&!contractEscort,
                "Actual ordinary detour remains available without escort");
            await Leave();await Press(Key.F2);await Click(b=>b.Text=="Resume scout escort   /   Pale Regent");
            Need(contractEscort&&contractDetour&&contractStep==1&&scoutEscort!=null&&escortActor!=null&&Pack().Length==1,
                "Real F2 optional escort deployment");
            var site=ContractSite(tier,1);Need(site==new Vector3(-128,0,384),"Actual authored Lv84 detour intersection");
            foreach(int side in new[]{-1,1})
            {
                Vector3 prev=ScoutPoint(scoutEscort!.Start);
                for(int leg=0;leg<ScoutEscortProgress.Legs;leg++)
                {
                    var point=ScoutPoint(scoutEscort.Point(side,leg));
                    Need(ClearTownPath(prev,point),"Actual route unblocked "+side+"/"+leg);
                    using var ray=PhysicsRayQueryParameters3D.Create(point+Vector3.Up*2,point-Vector3.Up*2,1,[body.GetRid()]);
                    using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                    Need(hit.Count>0&&Mathf.Abs(hit["position"].AsVector3().Y)<.2f,"Actual flat ground at shelter");
                    prev=point;
                }
            }
            Need(!escortRoot!.FindChildren("*","CollisionObject3D",true,false).Any(),"Scout and lane art add no world collision");
            await BeginEscort(1);
            var f=Regent();f.A.Pos=site;f.Delay=100;
            Vector3 frozen=escortActor!.Pos;
            // Player orders a real wait and resumes using E. No scout jump
            // or teleport even though the physics fixture advances time.
            await Press(Key.E);Need(scoutEscort!.Holding,"Real explicit wait");
            for(int i=0;i<4;i++)Tick();Need(escortActor.Pos==frozen,"Waiting scout does not move");
            await Press(Key.E);Need(!scoutEscort.Holding,"Real explicit follow");
            await GroundAt(site+Vector3.Back*21);for(int i=0;i<4;i++)Tick();
            Need(escortActor.Pos==frozen,"Distant player cannot move escort");
            // Keep the player on the east lane shoulder: the first
            // warning edge is ~(+4.18,+6.82), >6.5m from the old (0,+12.5)
            // witness but only ~4.35m from (+3,+11). The scout must stop
            // for the real warning, not merely for its valid follow leash.
            await GroundAt(frozen+Vector3.Right*3);
            StartContractAttack(f,escortActor.Pos,false);
            Need(f.Windup>0&&!f.Broken&&f.ContractCenter==site,"Actual committed Crown attack");
            bool paused=false;
            for(int i=0;i<30;i++)
            {
                var old=escortActor.Pos;Tick();
                if(escortActor.Pos==old&&escortPause.Contains("Wave ahead")){paused=true;break;}
            }
            var blocked=ScoutPoint(scoutEscort.Candidate(.1f));
            GD.Print($"SCOUT WARN player={body.Position} scout={escortActor.Pos} candidate={blocked} center={f.ContractCenter} "+
                $"distance={body.Position.DistanceTo(escortActor.Pos):0.00} ground={body.IsOnFloor()} "+
                $"clear={ClearTownPath(body.Position,escortActor.Pos)} currentThreat={ScoutThreat(escortActor.Pos)} "+
                $"candidateThreat={ScoutThreat(blocked)} paused={paused} reason={escortPause} arrived={scoutEscort.Arrived}");
            Need(paused&&escortActor.Pos!=frozen&&body.Position.DistanceTo(escortActor.Pos)<=ScoutEscortProgress.Nearby&&
                scoutEscort.Arrived==0&&!ScoutThreat(escortActor.Pos)&&ScoutThreat(blocked),
                "Real scout physically approaches and halts at actual intact warning");
            var direction=Flat(escortActor.Pos-f.ContractCenter).Normalized();
            await BreakSpire(f,direction);
            for(int i=0;i<30&&scoutEscort.Arrived==0;i++)Tick();
            Need(scoutEscort.Arrived==1&&f.Broken&&!ContractThreat(f,escortActor.Pos),"Actual real safe gap permits moving scout shelter leg");
            int before=scoutEscort.Integrity;StrikeContract(f,body.Position);
            Need(scoutEscort.Integrity==before,"Actual captured broken-spire impact excludes scout in gap");
            // Intact next waves strike the physically located scout. Retry
            // affects exactly this wave, with all prior receipts unchanged.
            await GroundAt(site+Vector3.Back*11);
            for(int i=1;i<=ScoutEscortProgress.MaxIntegrity;i++)
            {
                f.A.Pos=site;StartContractAttack(f,body.Position,false);
                Need(ContractThreat(f,escortActor.Pos),"Actual intact wave includes current scout");
                StrikeContract(f,body.Position);
                Need(scoutEscort.Integrity==ScoutEscortProgress.MaxIntegrity-i,"Real captured attack consumes exactly one protection");
            }
            Need(scoutEscort.Failed&&j.ContractStep(tier)==1&&!j.BountyPaid(tier)&&j.Xp==xp&&j.Coins==coins,
                "Failed optional escort grants no checkpoint or bounty");
            Tick();await Frames();
            Need(scoutEscort!=null&&scoutEscort.Side==0&&scoutEscort.Integrity==ScoutEscortProgress.MaxIntegrity&&
                j.ContractStep(tier)==1&&j.ContractTokens(2)==tokens,"Actual same-wave retry with prior receipt kept");
            // Choose the opposite route. The scout physically walks through
            // the first leg; killing the guardian then still cannot award
            // until the scout has actually reached shelter.
            await BeginEscort(-1);f=Regent();f.A.Pos=site;f.Delay=100;
            for(int i=0;i<60&&scoutEscort!.Arrived==0;i++)
            {
                if(body.Position.DistanceTo(escortActor!.Pos)>4)await GroundAt(escortActor.Pos+Vector3.Back);
                Tick();
            }
            Need(scoutEscort!.Arrived==1,"Actual alternative lane reached first shelter");
            await GroundAt(site+Vector3.Back*3.5f);focus=f;yaw=Facing(Vector3.Forward);
            f.Hp=1;energy=100;Array.Clear(cooldown);
            Need(int.TryParse(j.KeyForArt(2),out int killKey),"Actual damaging core key");
            await Press((Key)((int)Key.Key0+killKey));Need(f.Hp<=0,"Actual accepted lethal combat hit");
            Tick();Need(j.ContractStep(tier)==1&&!j.BountyPaid(tier)&&scoutEscort!=null&&!scoutEscort.Complete,
                "Guardian defeat alone cannot award an unfinished selected escort");
            for(int i=0;i<100&&scoutEscort!=null;i++)
            {
                if(body.Position.DistanceTo(escortActor!.Pos)>4)await GroundAt(escortActor.Pos+Vector3.Back);
                Tick();
            }
            Need(scoutEscort==null&&contractStep==2&&j.ContractStep(tier)==2&&j.BountyPaid(tier)&&
                j.ContractTokens(2)==tokens+1&&j.Xp==xp+award&&j.Coins==coins,
                "Actual scout shelter plus guardian clear earns exactly one existing checkpoint/bounty");
            Tick();Need(j.ContractTokens(2)==tokens+1&&j.Xp==xp+award,"No duplicate bounty");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.ContractStep(tier)==2&&saved.BountyPaid(tier)&&saved.ContractTokens(2)==tokens+1&&saved.Xp==xp+award,
                "Actual existing paid receipt and bounty archive, no transient escort save required");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio retired");
            GD.Print("SCOUT ESCORT CONTRACT PASS actual old direct/detour, native two shelter lanes, ground/near/wait, live spire break/gap and intact hit retry, real guardian defeat and arrival paid once, archive");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

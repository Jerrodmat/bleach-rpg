using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RoostLeadCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/roost-lead-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated roost-lead-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRoostLead();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckRoostLead()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        async Task Click(string name)
        {
            var b=panel!.FindChild(name,true,false) as Button ?? throw new InvalidOperationException("Missing actual button "+name);
            Need(b.IsVisibleInTree()&&!b.Disabled,"Actual available button "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Tick(float dt)
        {
            time+=dt;TickRoosts(dt);CheckTownPin();UpdateHud();
        }
        async Task GroundAt(Vector3 point)
        {
            ResetFlow();ResetReiatsu();time+=4;guard=false;recovery=dodge=dash=ward=0;focus=null;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual native ground at "+point);
        }
        void HideAll()
        {
            // Only isolate road collision from unrelated ordinary hunt AI in
            // this fixture. One true living hostile is restored below.
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
        }
        void SettleBird()
        {
            for(int i=0;i<30&&returningRoostSpirit;i++)
            {
                var old=follower!.Root.Position;Tick(.1f);
                Need(old.DistanceTo(follower.Root.Position)<=1.401f,"Actual returning bird never snaps");
            }
            Need(!returningRoostSpirit&&follower!.Root.Position.DistanceTo(body.Position)<2.6f,"Actual bird returned smoothly to shoulder");
        }
        async Task Start()
        {
            UpdateHud();Need(Prompt()=="E Follow your Paper Swallow","Actual found-roost E action: "+Prompt());
            await Press(Key.E);Need(roostLead!=null&&panel==null,"Actual optional companion lead started by E");
            Tick(.1f);
            Need(follower?.Id==1&&roostLeadTag is {Visible:true}&&hud.FieldNotice.Contains("Backspace"),"Actual bird guide/tag and stop cue");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://roost-lead-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var next=Journey.Load(file);Need(next.Awakened&&!next.FoundRoost(0)&&!next.FoundRoost(1),"Legal awakened new-roost character");
            var look=Wardrobe.Starter(1);look.Name="Swallow QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated real character slot");
            EnterJourney(slot,next,look);await Frames();HideAll();await GroundAt(RoostSites[0]+Vector3.Back*1.2f);
            Need(Prompt()=="E Learn "+j.TechniqueName(5),"Actual undiscovered home roost still learns first");
            int xp=j.Xp,coins=j.Coins;
            await Press(Key.E);Tick(.1f);
            Need(j.FoundRoost(0)&&j.LearnedSkill(5)&&j.Companion==1&&!j.FoundRoost(1)&&!j.LearnedSkill(6),"Actual first roost joins Paper Swallow and learns only its normal art");
            var archive=File.ReadAllBytes(slot);var original=follower;
            await Start();var stationary=body.Position;var start=follower!.Root.Position;
            for(int i=0;i<32;i++)
            {
                var previous=follower.Root.Position;Tick(.1f);
                Need(previous.DistanceTo(follower.Root.Position)<=.801f,"Actual guide continuous speed");
            }
            Need(roostLead is {Waiting:true,Arrived:false} run&&run.Cursor.DistanceTo(Flat(stationary))<=RoostLeadLeash+.02f&&
                body.Position==stationary&&follower.Root.Position.DistanceTo(start)>3&&roostLeadTag!.Text.Contains("WAITING")&&
                ReferenceEquals(original,follower)&&!j.FoundRoost(1)&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual spirit waits for motion; no player movement/teleport, grant, pin or save");
            GD.Print($"ROOST LEAD WAIT player={stationary} bird={follower.Root.Position} cursor={roostLead!.Cursor}");
            await Press(Key.Backspace);Need(roostLead==null&&returningRoostSpirit,"Actual Backspace stops lead");SettleBird();
            Need(j.Companion==1&&townPin==null&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual stopped lead leaves all prior earned state/pin/archive alone");
            await Start();for(int i=0;i<5;i++)Tick(.1f);
            var f=foes.First(x=>x.WorldId==1);f.Recover();f.Hp=f.Max;f.A.Root.Show();
            f.A.Pos=body.Position+Vector3.Back*1.8f;f.Delay=100;
            Need(!Friendly(f)&&Engaged(f),"Actual hostile ordinary patrol in detection range");
            Warn(f);Need(f.Windup>0&&InsideAttack(f),"Actual hostile attack committed");
            Tick(.1f);
            Need(roostLead==null&&returningRoostSpirit&&hud.Message.Contains("danger")&&f.Hp>0&&!j.FoundRoost(1),"Actual hostile attack interrupts without fighting or granting anything");
            HideAll();SettleBird();
            Need(archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual hostile interruption changes no archive");
            // Real F1 explicit green pin is independent from the physical companion lead.
            await Press(Key.F1);await Click("SkillChoice6");await Click("SkillContextAction");
            Need(townPin?.Point==RoostSites[1]&&!j.FoundRoost(1),"Actual selected destination remains independently usable");
            await Start();Need(townPin?.Point==RoostSites[1],"Actual start preserves independently selected pin");
            float walked=0;int segments=0,frames=0,lastStep=1;
            // The player follows the actual live bird, not its hidden future
            // waypoints. Every body step uses Godot's real capsule MoveAndSlide.
            // No fixture teleport between source and destination.
            while(roostLead is {} path&&!(path.Arrived&&Near(RoostSites[1]))&&frames++<5000)
            {
                await Frames(1);
                var before=body.Position;var old=follower!.Root.Position;
                world.Stream(before,body.Velocity);
                var delta=Flat(old-before);
                const float dt=1f/60;
                var speed=Mathf.Min(j.Mobility.SprintSpeed,Mathf.Max(0,(delta.Length()-1.2f)*6));
                body.Velocity=delta.Normalized()*speed+Vector3.Down*4;body.MoveAndSlide();
                walked+=Flat(body.Position-before).Length();
                Need(body.Position.DistanceTo(before)<.5f&&body.IsOnFloor(),"Actual physical road walk step at "+body.Position);
                Tick(dt);
                Need(roostLead!=null,"Guide unexpectedly stopped at actual road position "+body.Position+" cursor="+path.Cursor+" message="+hud.Message);
                Need(old.DistanceTo(follower.Root.Position)<=8*dt+.002f,"Actual guide flight bounded per frame");
                Need(!j.FoundRoost(1)&&!j.LearnedSkill(6)&&j.Xp==xp&&j.Coins==coins,"No auto discovery/reward on real traversal");
                if(path.Next!=lastStep){segments++;lastStep=path.Next;GD.Print($"ROOST LEAD ROAD segment {segments} cursor={path.Cursor} player={body.Position} walked={walked:F1}");}
            }
            body.Velocity=Vector3.Zero;
            Need(roostLead is {Arrived:true}&&Near(RoostSites[1])&&segments==3&&walked>250&&
                !j.FoundRoost(1)&&!j.LearnedSkill(6)&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual all 3 road segments crossed by capsule; arrival alone doesn't learn/save");
            Need(Prompt()=="E Learn "+j.TechniqueName(6),"Actual destination keeps original E learn prompt");
            await Press(Key.E);Tick(.1f);
            Need(j.FoundRoost(1)&&j.LearnedSkill(6)&&j.Companion==1&&roostLead==null&&townPin==null&&j.Xp==xp&&j.Coins==coins,
                "Actual E grants original partner art exactly, same companion and no reward inflation");
            SettleBird();
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.FoundRoost(0)&&saved.FoundRoost(1)&&saved.Companion==1&&saved.LearnedSkill(6)&&saved.Xp==xp&&saved.Coins==coins,
                "Actual E progress persisted normal original archive");
            Need(RoostLeadHome()<0&&KarakuraRoostRoad(1).SequenceEqual(KarakuraRoostRoad(0).Reverse()),"Reverse uses exactly same verified physical route and completed pair cannot repeat");
            GD.Print($"ROOST LEAD PASS actual first and second E, smooth companion wait/stop/danger return, physical swept road {walked:F1}m across 3 segments in {frames} frames, same real pin/archive and no extra reward");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int framesDrained=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);framesDrained++;}
            while(framesDrained<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RailCircuitCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rail-circuit-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated rail-circuit-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRailCircuit();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
    // Real production physics/controller on each native test frame, not a
    // second traversal implementation; only deterministic test key input.
    internal void LiveFrame(double dt)=>base._PhysicsProcess(dt);
}

public partial class Expedition
{
    protected async Task CheckRailCircuit()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        }
        void StopKeys(){foreach(Key key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=1,bool live=true)
        {
            for(int i=0;i<n;i++)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                if(live)((RailCircuitCheck)this).LiveFrame(1f/60);
            }
        }
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames(2);}
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(x=>
                x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(4);
        }
        void Aim(Vector3 point)
        {
            // Fixture camera orientation only. The actual W input, flight,
            // acceleration, collisions and MoveAndSlide move the player.
            var d=Flat(point-body.Position);
            if(d.LengthSquared()>.04f)yaw=Facing(d);
            pitch=.14f;
        }
        void HideFoes()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}
        }
        async Task PlaceBeforeStart()
        {
            StopKeys();Close();ResetFlow();ResetReiatsu();time=0;worldOffset=0;guard=false;
            life=MaxLife;energy=100;recovery=dodge=dash=0;focus=null;HideFoes();
            Vector3 p=RailCourse[0]-Vector3.Up*2+Vector3.Forward*7;
            world.Stream(p,Vector3.Zero);world.TickTown(WorldTime,p,j.CanTravel(1));
            body.Position=p+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1,false);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual grounded prestart only fixture placement");
        }
        async Task Begin()
        {
            await Tap(Key.N);Need(panel is MovementMenu,"Actual N course menu");
            await Click("Rail circuit");Need(railCircuit&&courseGate!=null&&checkpoint==0&&courseGate.Position==RailCourse[0],"Actual rail option starts alternate route");
            Aim(RailCourse[0]);KeyState(Key.W,true);
            for(int i=0;i<140&&checkpoint==0;i++)await Frames();
            KeyState(Key.W,false);
            Need(checkpoint==1&&RailGate&&startedRun>0&&courseGate!.Position==RailCourse[1],"Actual native W sweep starts clock and reaches train checkpoint");
        }
        async Task Launch()
        {
            if(Flying)return;
            await Tap(Key.F);Need(Flying,"Actual F flight takeoff");
        }
        async Task Altitude(float target)
        {
            await Launch();
            for(int i=0;i<750&&Mathf.Abs(body.Position.Y-target)>1.1f;i++)
            {
                bool up=body.Position.Y<target;
                KeyState(Key.Space,up);KeyState(Key.Ctrl,!up);await Frames();
                if(!Flying&&body.Position.Y<target-1.1f){StopKeys();await Frames(20);await Launch();}
            }
            KeyState(Key.Space,false);KeyState(Key.Ctrl,false);await Frames(8);
            Need(Mathf.Abs(body.Position.Y-target)<2.5f,"Actual flight altitude "+body.Position+" target "+target);
        }
        async Task Horizontal(Vector3 target,float tolerance=.9f)
        {
            for(int i=0;i<1800;i++)
            {
                var delta=Flat(target-body.Position);float gap=delta.Length();
                var velocity=Flat(body.Velocity);float speed=velocity.Length();
                if(gap<=tolerance&&speed<.30f)break;
                Aim(target);
                float forward=gap>.005f?Mathf.Max(0,velocity.Dot(delta/gap)):0;
                float stopping=forward*forward/(2*Mathf.Max(1,TraversalState.Brake(j.Mobility,Form)));
                // Actual measured braking estimate, not a transform write.
                // Pulse normal W as the player approaches a narrow roof.
                bool go=gap>Mathf.Max(tolerance+.05f,stopping+.10f)&&(gap>2||speed<2.3f);
                KeyState(Key.W,go);await Frames();
            }
            KeyState(Key.W,false);await Frames(3);
            Need(Flat(body.Position-target).Length()<Mathf.Max(.85f,tolerance+.3f),"Actual airborne horizontal route "+body.Position+" target "+target);
        }
        float completedElapsed=0;
        async Task CrossNext()
        {
            int gate=checkpoint;var target=courseGate!.Position;
            // Reach a safe height using actual flight, then fly over the
            // authored road intersection and physically descend through ring.
            await Altitude(42);await Horizontal(target,1.1f);
            KeyState(Key.Ctrl,true);
            for(int n=0;n<850&&courseGate!=null&&checkpoint==gate;n++)await Frames();
            KeyState(Key.Ctrl,false);if(courseGate==null)completedElapsed=time-startedRun;await Frames(8);
            Need(courseGate==null||checkpoint==gate+1,"Actual full route gate "+gate+" crossed; player="+body.Position+" target="+target);
            GD.Print($"RAIL COURSE native remaining gate {gate} crossed at {body.Position}, elapsed {time-startedRun:F2}s");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://rail-circuit-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0,"MovementXp":260,"Movement":{"Velocity":3,"Control":2,"Footwork":0,"Style":0},"CircuitTimes":[24000,0,0]}""");
            var state=Journey.Load(file);Need(state.Awakened&&state.BestCircuitMs==24000,"Actual character with existing regular-route record");
            var look=Wardrobe.Starter(1);look.Name="Rail circuit QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated rail character");
            EnterJourney(slot,state,look);await Frames(4,false);await PlaceBeforeStart();
            static float Length(Vector3[] pts)=>Enumerable.Range(1,pts.Length-1).Sum(i=>pts[i].DistanceTo(pts[i-1]));
            Need(Length(RailCourse)>Length(Course)&&RailCourse.Skip(2).SequenceEqual(Course.Skip(2)),"Alternative is longer, original remaining rings unchanged");
            int initial=j.MovementXp,priorBest=j.BestCircuitMs;var build=j.Movement;
            await Begin();
            // Actual flight through the train ring while not grounded on the
            // train cannot count. No fixture teleport or synthetic witness.
            await Altitude(40);await Horizontal(RailCourse[1]);
            // Let the actual train pass this location before descending for
            // the negative flight-only test. Never fake a roof absence.
            for(int n=0;n<2400 && world.RailTrainPosition.Z is not (>185 and <430);n++)await Frames();
            Need(world.RailTrainPosition.Z is >185 and <430,"Actual train departed for flight-only negative");
            KeyState(Key.Ctrl,true);
            for(int n=0;n<500&&body.Position.Y>RailCourse[1].Y-1.3f;n++)await Frames();
            KeyState(Key.Ctrl,false);
            Need(checkpoint==1&&Flying&&!world.RailFloor(body)&&railRide.Distance<RailRideProgress.Needed&&
                Flat(body.Position-RailCourse[1]).Length()<3.5f&&Mathf.Abs(body.Position.Y+1-RailCourse[1].Y)<3.5f,
                "Actual airborne approach to rail ring cannot satisfy grounded carry");
            await Tap(Key.Backspace);Need(courseGate==null&&!railCircuit&&railRide.Distance==0&&j.MovementXp==initial&&j.BestCircuitMs==priorBest,
                "Actual cancel no route reward or legacy record change");
            await PlaceBeforeStart();await Begin();
            // Intercept the authentic moving roof at z≈0, south of the z128
            // rail gate. No course-started fixture teleport; actual F/Space,
            // W and Ctrl move the player onto the real platform.
            await Altitude(16);await Horizontal(new(48,0,0),.35f);
            if(Mathf.Abs(body.Position.X-48)>.65f)
                await Horizontal(new(48,0,body.Position.Z),.2f);
            Need(Mathf.Abs(body.Position.X-48)<.9f,"Actual narrow train alignment before waiting");
            for(int n=0;n<2200;n++)
            {
                var train=world.RailTrainPosition;
                if(train.Z>=-23&&train.Z<=-5)break;
                await Frames();
            }
            Need(world.RailTrainPosition.Z is >=-23 and <=-5,"Actual approaching local train at boarding point "+world.RailTrainPosition);
            // Keep x inside the original 3.21m roof collider as we descend.
            KeyState(Key.Ctrl,true);
            for(int n=0;n<180&&!world.RailFloor(body);n++)await Frames();
            KeyState(Key.Ctrl,false);StopKeys();
            Need(world.RailFloor(body)&&body.IsOnFloor()&&!Flying&&FloorMotion.Z>15,
                "Actual moving train RID supports grounded player; floor="+body.IsOnFloor()+" pos="+body.Position+" train="+world.RailTrainPosition+" platform="+FloorMotion);
            float boardingZ=body.Position.Z,maxProof=0;int supportFrames=0;
            for(int n=0;n<600&&checkpoint==1;n++)
            {
                await Frames();maxProof=Mathf.Max(maxProof,railRide.Distance);
                Need(world.RailFloor(body)&&!Flying,"Actual continuous grounded train carry, body="+body.Position+" train="+world.RailTrainPosition);
                supportFrames++;
            }
            Need(checkpoint==2&&maxProof>=RailRideProgress.Needed&&body.Position.Z-boardingZ>70&&supportFrames>40,
                "Actual roof carry crosses real gate1, not scripted flight/position proof");
            GD.Print($"RAIL COURSE actual grounded native train {boardingZ:F2}->{body.Position.Z:F2}, platform={FloorMotion.Z:F2} proof={maxProof:F2}m frames={supportFrames}");
            // Actual dismount and fly every remaining original ring, no
            // navigation positioning after starting this completed run.
            for(int k=2;k<RailCourse.Length;k++)
            {
                Need(checkpoint==k,"Actual sequential ring "+k);await CrossNext();
            }
            Need(courseGate==null&&!railCircuit&&j.BestCircuitMs==priorBest&&j.Movement==build,
                "Actual rail finish preserves original regular-route record and movement build");
            int reward=completedElapsed<=CourseTime?30:15;
            Need(completedElapsed>0&&j.MovementXp==initial+reward&&j.BestCircuitMs==priorBest&&hud.Message.StartsWith("Rail circuit complete"),
                "Actual rail completion same uncapped original movement XP: elapsed="+completedElapsed+" XP="+j.MovementXp+" expected="+(initial+reward));
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.BestCircuitMs==priorBest&&saved.Movement==build&&saved.MovementXp==initial+reward,"Actual same movement reward archived, original best preserved");
            GD.Print($"RAIL CIRCUIT PASS native input flight rejection/cancel, moving physical train and all 6 timed gates, authored distance {Length(Course):F1}->{Length(RailCourse):F1}, old best {priorBest}ms");
            StopKeys();
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6,false);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{StopKeys();}
    }
}

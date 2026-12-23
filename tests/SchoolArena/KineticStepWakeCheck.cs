using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;
namespace Adventure;

public partial class KineticStepWakeCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/kinetic-step-wake-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated kinetic-step-wake-test profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckKineticStepWake();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    enum KineticTrial { Straight, Orbit, Steer, Blocked, Elevated, Reduced, Human, Duel, Reject, Platform }
    readonly record struct KineticSample(Vector3 Pos,Vector3 Velocity,float SP,float Exertion,float Dodge,float Dash,
        float Feint,int Count,System.Numerics.Vector2 Heading,bool Floor,bool Wall,bool Echo);
    readonly record struct KineticResult(List<KineticSample> Path,string Audio,int Segments,int Vertices,
        int GeomRace,int Surfaces,Vector3 End,float Curvature,bool Platform,float RawCooldown,float AcceptedDash);
    protected async Task CheckKineticStepWake()
    {
        int priorHz=Engine.PhysicsTicksPerSecond;
        static void Need(bool good,string why){if(!good)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool down)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        void ClearKeys(){foreach(var k in new[]{Key.W,Key.A,Key.S,Key.D,Key.Space,Key.Ctrl})KeyState(k,false);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            bool flag=OS.GetCmdlineUserArgs().Contains("kinetic-step-wake");
            Need(kineticStepWakeEnabled==flag,"Actual literal default/explicit flag");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;worldActors=new Node3D();AddChild(worldActors);
            var floor=new StaticBody3D{CollisionLayer=1,Position=new(0,-.25f,0)};
            floor.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(80,.5f,80)}});
            AddChild(floor);
            await Frames();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Actual original movement audio pool");
            void ClearPool(){foreach(var a in pool){a.Stop();a.Stream=null;}}
            string AudioSha()
            {
                var active=pool.Where(a=>a.Stream!=null).ToArray();
                Need(active.Length==1&&active[0].Stream is AudioStreamWav,"Actual exactly one original movement audio");
                var wave=(AudioStreamWav)active[0].Stream!;
                return FormattableString.Invariant($"{Convert.ToHexString(SHA256.HashData(wave.Data))}|pitch={active[0].PitchScale:R}|gain={active[0].VolumeDb:R}");
            }
            async Task Setup(int race,bool freshFootwork)
            {
                // Real ResetFlow refreshes Footwork before ResetMovement.
                // Independent paired trials require the same state. The
                // explicit stale-state reproduction below deliberately
                // retains it once to prove the original fixture failure.
                if(freshFootwork)footwork=new();
                ResetMovement();
                if(player!=null){player.Root.QueueFree();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
                j=race==0?Journey.Begin(2):new Journey();
                if(race!=0){j.Choose(race);for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}}
                Need(Form==race,"Actual requested origin");
                j.StartTestRun();wardrobe=Wardrobe.Starter(j.Route);
                player=new Actor(body,race,"Kinetic QA",look:Look.Default(race));spirit=player.AttachPressure();
                ConfigureFootwork();
            }
            async Task<KineticResult> Run(int race,int fps,KineticTrial test,bool enabled,bool freshFootwork=true)
            {
                Engine.PhysicsTicksPerSecond=fps;float dt=1f/fps;
                await Setup(race,freshFootwork);ClearKeys();
                kineticStepWakeEnabled=enabled;cinematic=test!=KineticTrial.Reduced;duel=test==KineticTrial.Duel;
                flow=new();focus=null;guard=false;recovery=0;pursuitTarget=null;pursuitOffset=Vector3.Zero;
                time=20;combatUntil=time+6;life=MaxLife;energy=test==KineticTrial.Reject?0:100;dash=dodge=0;ward=0;
                yaw=0;pitch=.14f;
                var start=test==KineticTrial.Elevated?new Vector3(0,12,0):Vector3.Zero;
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                player.Dashing=false;
                Foe? opponent=null;StaticBody3D? wall=null;
                if(test==KineticTrial.Orbit)
                {
                    var a=new Actor(worldActors,3,"Orbit QA",true,false);a.Pos=start+Vector3.Forward*5;
                    opponent=new Foe(a,a.Pos,100000,false){WorldId=3};foes.Add(opponent);
                }
                if(test==KineticTrial.Blocked)
                {
                    wall=new StaticBody3D{CollisionLayer=1,Position=start+Vector3.Forward*.45f+Vector3.Up};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(5,4,.2f)}});AddChild(wall);
                }
                // Real moving support, not injected platform value.
                floor.ConstantLinearVelocity=test==KineticTrial.Platform?Vector3.Right*2:Vector3.Zero;
                await Frames();
                if(test!=KineticTrial.Elevated)
                {
                    body.Velocity=Vector3.Down*.5f;body.MoveAndSlide();
                    Need(body.IsOnFloor(),"Actual floor before ordinary step");
                }
                else {ToggleFlight();Need(Flying,"Actual elevated step start");}
                if(opponent!=null){ToggleFocus();Need(focus==opponent,"Actual explicit orbit lock");}
                bool platform=test==KineticTrial.Platform&&FloorMotion.LengthSquared()>.01f;
                if(test==KineticTrial.Platform)Need(platform,"Actual moving platform needed for no-wake control");
                KeyState(test==KineticTrial.Orbit?Key.D:test==KineticTrial.Elevated?Key.Space:Key.W,true);
                await Frames(1);ClearPool();
                float cost=StepCost,beforeResource=TravelStep?Exertion:energy;
                Dodge();
                if(test==KineticTrial.Reject)
                {
                    Need(dodge<=0&&kineticStepWake==null&&pool.All(p=>p.Stream==null),"Actual blocked spend created effect");
                    ClearKeys();duel=false;floor.ConstantLinearVelocity=Vector3.Zero;
                    return new(new(),"",0,0,0,0,body.Position,0,false,0,0);
                }
                Need(dodge>0&&Mathf.Abs((TravelStep?Exertion:energy)-(beforeResource-cost))<.001f,
                    "Real step spend unchanged");
                string audioSha=AudioSha();
                float rawCooldown=footwork.Cooldown,acceptedDash=dash;
                bool wanted=enabled&&cinematic&&!duel&&race>0&&test!=KineticTrial.Elevated&&test!=KineticTrial.Blocked&&test!=KineticTrial.Platform;
                Need(kineticStepWake==null,"No wake before actual displacement");
                float accepted=energy;Dodge();Need(energy==accepted&&kineticStepWake==null,"Blocked duplicate step");
                int peakSegments=0,peakVertices=0,geomRace=0,surfaces=0;float curvature=0;
                var path=new List<KineticSample>();
                var allowed=new List<(Vector3 From,Vector3 To)>();
                Vector3? lastAxis=null;
                int elevated=0;
                try
                {
                    for(int i=0;i<20&&dodge>dt;i++)
                    {
                        await Frames(1);dodge-=dt;dash-=dt;time+=dt;footwork.Tick(dt);
                        if(test==KineticTrial.Steer&&i==3){KeyState(Key.W,false);KeyState(Key.D,true);}
                        var prior=body.Position;var input=MovementInput();
                        Vector3 motion=StepVelocity(dt,input);
                        motion.Y=FlightSpeed(dt);
                        if(!duel)motion=MoveAdventure(motion,WorldMotion(input,yaw).Normalized(),dt);
                        body.Velocity=motion;body.MoveAndSlide();
                        Vector3 to=body.Position,delta=to-prior;
                        bool qualifies=delta.Length()>=.07f&&delta.Length()<=4.5f&&
                            Flat(delta).Length()>=.45f*delta.Length()&&!body.IsOnWall()&&!body.IsOnCeiling()&&FloorMotion.LengthSquared()<.01f;
                        if(qualifies){
                            allowed.Add((prior,to));
                            var axis=delta.Normalized();if(lastAxis is {} last)curvature=Mathf.Max(curvature,last.AngleTo(axis));lastAxis=axis;
                        }
                        int prevElevated=worldActors.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("ElevatedStepInkFx"));
                        if(!duel)AfterMovement(prior,dt);
                        int postElevated=worldActors.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("ElevatedStepInkFx"));
                        if(postElevated>prevElevated)elevated+=postElevated-prevElevated;
                        player.Dashing=dodge>0;ShowFooting();
                        path.Add(new(body.Position,body.Velocity,energy,Exertion,dodge,dash,footwork.FeintRemaining,
                            steps.Count(time),footwork.Heading,body.IsOnFloor(),body.IsOnWall(),echo?.Visible==true));
                        if(kineticStepWake is {} w)
                        {
                            Need(wanted&&w.Valid(worldActors)&&w.Node.Mesh==w.Mesh&&w.Node.Visible&&w.Mesh.GetSurfaceCount()==1,
                                "Actual native one-surface wake or unwanted activation");
                            Need(w.SegmentCount>0&&w.SegmentCount<=KineticStepWake.MaxSegments&&
                                w.VertexCount>0&&w.VertexCount<=w.SegmentCount*KineticStepWake.MaxTrianglesPerSegment*3&&w.VertexCount%3==0,
                                "Native actual bounded vertex buffer");
                            peakSegments=Mathf.Max(peakSegments,w.SegmentCount);peakVertices=Mathf.Max(peakVertices,w.VertexCount);
                            surfaces=Mathf.Max(surfaces,w.Mesh.GetSurfaceCount());
                            for(int n=0;n<w.SegmentCount;n++){
                                var seg=w.SegmentAt(n);
                                Need(seg.Race==race&&allowed.Any(p=>p.From.IsEqualApprox(seg.From)&&p.To.IsEqualApprox(seg.To)),
                                    "Generated segment is not an actual unobstructed sweep");
                            }
                            for(int n=0;n<w.VertexCount;n++){
                                var vertex=w.VertexAt(n);var seg=w.SegmentAt(vertex.SegmentIndex);
                                var axis=(seg.To-seg.From).Normalized();var p=vertex.Pos-seg.From;float along=p.Dot(axis);
                                Need(along>=-.006f&&along<=seg.From.DistanceTo(seg.To)+.006f&&
                                    (p-axis*along).Length()<1.20f&&vertex.Tone.A>=0&&vertex.Tone.A<=1,
                                    "Actual submitted vertex exceeds physical segment/width/alpha");
                            }
                            int per=race switch{1 or 3 or 5=>24,2=>18,_=>15};
                            Need(w.VertexCount==w.SegmentCount*per,"Actual faction-specific per-segment geometry");
                            geomRace=race;
                        }
                        else if(!enabled||!cinematic||duel||race==0||test==KineticTrial.Elevated)
                            Need(!kineticStepCollect,"Unwanted collection armed");
                    }
                    Need(wanted?peakSegments>0&&peakVertices>0&&surfaces==1:kineticStepWake==null,
                        "Missing real motion effect or unexpected extra node");
                    if(test==KineticTrial.Elevated)Need(elevated==1,"Original actual elevated wake changed");
                    if(test==KineticTrial.Blocked)Need(body.Position.DistanceTo(start)<.10f,"Real blocked wall insufficiently blocked");
                    if(test is KineticTrial.Orbit or KineticTrial.Steer)Need(curvature>.04f,"Actual curved movement not exercised");
                    Vector3 final=body.Position;
                    // Expire through existing game time and presentation
                    // updates, no simulated new displacement.
                    dodge=0;
                    for(int i=0;i<Mathf.CeilToInt(.27f/dt);i++){time+=dt;AdvanceKineticStepWake(body.Position,dt);await Frames(1);}
                    if(kineticStepWake is {} done)
                        Need(!done.Node.Visible&&done.Mesh.GetSurfaceCount()==0&&done.SegmentCount==0&&done.VertexCount==0,
                            "Actual wake did not age out");
                    ResetMovement();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    Need(!worldActors.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Name.ToString().StartsWith("KineticStepWake")),
                        "Actual reset leaked native wake node");
                    GD.Print($"KINETIC STEP {race} {fps}Hz {test} opt={enabled} physical end={final} samples={path.Count} segments={peakSegments} vertices={peakVertices} draw={surfaces} curve={curvature:F3} platform={platform}");
                    return new(path,audioSha,peakSegments,peakVertices,geomRace,surfaces,final,curvature,platform,rawCooldown,acceptedDash);
                }
                finally
                {
                    ClearKeys();duel=false;floor.ConstantLinearVelocity=Vector3.Zero;
                    if(wall!=null)wall.QueueFree();
                    if(opponent!=null){foes.Remove(opponent);opponent.A.Root.QueueFree();focus=null;}
                    await Frames();
                }
            }
            int trials=0;
            async Task Pair(int race,int fps,KineticTrial mode)
            {
                var a=await Run(race,fps,mode,false);var b=await Run(race,fps,mode,true);
                bool equal=a.Path.SequenceEqual(b.Path)&&a.Audio==b.Audio&&a.End.IsEqualApprox(b.End)&&
                    a.Segments==0&&a.Vertices==0&&a.RawCooldown==b.RawCooldown&&a.AcceptedDash==b.AcceptedDash;
                if(!equal)
                {
                    int first=Enumerable.Range(0,Math.Min(a.Path.Count,b.Path.Count))
                        .FirstOrDefault(k=>a.Path[k]!=b.Path[k],-1);
                    GD.PrintErr($"KINETIC PAIR DIFF {race} {fps}Hz {mode} counts={a.Path.Count}/{b.Path.Count} " +
                        $"raw={a.RawCooldown:R}/{b.RawCooldown:R} dash={a.AcceptedDash:R}/{b.AcceptedDash:R} " +
                        $"audio={a.Audio}/{b.Audio} firstDifferentFrame={first}");
                    if(first>=0)GD.PrintErr($"OLD {a.Path[first]} NEW {b.Path[first]}");
                }
                Need(equal,"Actual paired body/SP/cooldown/step/echo/PCM/pitch/gain trace differs: "+mode);
                trials++;
            }
            // Reproduce the former test contamination using the actual same
            // original controller twice, with the option false both times.
            // Fullbring's private second-kick state was not reset by the
            // old fixture Setup; this is not a gameplay mutation.
            var fresh=await Run(4,30,KineticTrial.Straight,false,true);
            var stale=await Run(4,30,KineticTrial.Straight,false,false);
            Need(fresh.RawCooldown==.24f&&stale.RawCooldown==.68f&&
                fresh.AcceptedDash==.24f&&stale.AcceptedDash==.32f&&fresh.Audio!=stale.Audio&&
                fresh.Audio.Split('|')[0]==stale.Audio.Split('|')[0]&&fresh.End.IsEqualApprox(stale.End)&&
                fresh.Path.Count==stale.Path.Count&&fresh.Path.Zip(stale.Path,(a,b)=>(a with{Dash=b.Dash})==b).All(x=>x),
                "Former fixture contamination not reproduced exactly");
            GD.Print($"KINETIC STALE FIXTURE REPRO both flags false: raw {fresh.RawCooldown:R}/{stale.RawCooldown:R} " +
                $"dash {fresh.AcceptedDash:R}/{stale.AcceptedDash:R}; audio {fresh.Audio}/{stale.Audio}; same actual body and other path state");
            for(int race=1;race<=5;race++)
            foreach(int fps in new[]{30,60})await Pair(race,fps,KineticTrial.Straight);
            await Pair(1,60,KineticTrial.Orbit);await Pair(2,60,KineticTrial.Steer);
            await Pair(1,60,KineticTrial.Blocked);await Pair(1,60,KineticTrial.Elevated);
            await Pair(1,60,KineticTrial.Reduced);await Pair(0,60,KineticTrial.Human);
            await Pair(1,60,KineticTrial.Duel);await Pair(1,60,KineticTrial.Reject);
            await Pair(2,60,KineticTrial.Platform);
            GD.Print($"KINETIC STEP WAKE COMPLETE {trials} real paired controller sweeps, actual native submission and original audio/echo authority");
            ClearPool();await ToSignal(GetTree().CreateTimer(.35f),SceneTreeTimer.SignalName.Timeout);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr(ex.ToString());GetTree().Quit(1);}
        finally{ClearKeys();Engine.PhysicsTicksPerSecond=priorHz;}
    }
}

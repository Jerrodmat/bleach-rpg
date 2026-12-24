using Godot;
using System;
using System.IO;
using System.Threading.Tasks;
namespace Adventure;

public partial class TravelLookAheadCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        Callable.From(CheckTravelLookAhead).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async void CheckTravelLookAhead()
    {
        const float dt=1f/60f;
        static void Check(bool result,string message)
        {
            if(!result)throw new InvalidOperationException(message);
        }
        try
        {
            string sandbox=ProjectSettings.GlobalizePath("res://.godot/travel-look-ahead-test");
            Check(DisplayServer.GetName()=="headless"&&Engine.PhysicsTicksPerSecond==60&&
                Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                    Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),
                "Use headless 60 Hz isolated profile.");
            Check(travelLookAheadEnabled,"Pass -- travel-look-ahead");
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            j=new Journey();j.Choose(2);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            j.StartTestRun();j.RecordMovement(60);
            Check(j.Awakened&&j.EquipMovement(new MovementBuild(3,0,0,0))&&j.Mobility.TravelSpeed==40,"Adept 40m/s");
            wardrobe=Wardrobe.Starter(2);player=new Actor(this,Form,"",look:CurrentLook);
            worldActors=new Node3D();AddChild(worldActors);
            var target=new Foe(new Actor(worldActors,0,""),Vector3.Zero,100,false);
            time=12;life=100;
            Vector3 aim=default;
            Transform3D baseline=default;

            // Apply the exact post-ray camera hook twice to the same pose for
            // controls. LookAt clears the previous frame's orientation first.
            void Point(float step)
            {
                camera.LookAt(aim);
                baseline=camera.Transform;
                var pos=body.Position;var v=body.Velocity;var f=Forward;
                float oldTime=time,oldEnergy=energy,oldExertion=Exertion,oldFov=camera.Fov;
                FrameTravelLookAhead(aim,step);
                Check(body.Position==pos&&body.Velocity==v&&Forward==f&&yaw==0&&pitch==.14f&&
                    zoom==6.8f&&time==oldTime&&energy==oldEnergy&&Exertion==oldExertion&&
                    camera.Position==baseline.Origin&&camera.Fov==oldFov,"authority changed");
                Check(Mathf.Abs(camera.Basis.X.Y)<.0001f,"added roll");
            }
            void Baseline(string label)
            {
                travelLook=new(.14f,0);
                Point(dt);
                Check(camera.Transform==baseline&&travelLook==Vector2.Zero,label);
            }
            async Task Flight(bool climb)
            {
                ClearCamera();ResetTraversal();
                body.Position=new(0,20,0);body.Velocity=Vector3.Zero;
                body.ResetPhysicsInterpolation();cameraLift=20;camera.Fov=62;
                Check(traversal.Launch(Form,false,false,energy,false),"airborne launch");
                for(int i=0;i<90;i++)
                {
                    await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                    time+=dt;
                    traversal.Tick(dt,j.Mobility,Form,false,false,false,true,false,TravelSpeed);
                    body.Velocity=Fly(Vector3.Zero,climb?Vector3.Zero:Vector3.Right,dt,j.Mobility,false,climb,false);
                    body.MoveAndSlide();
                    cameraLift=Mathf.Lerp(cameraLift,body.Position.Y,1-Mathf.Exp(-dt*32));
                    aim=Flat(body.Position)+Vector3.Up*(cameraLift+1.48f);
                    float tilt=pitch;
                    var lens=FrameCombat(dt,ref aim,ref tilt);
                    var end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*zoom*lens.X;
                    PlaceCombatCamera(aim,end,dt);
                    var old=travelLook;
                    Point(dt);
                    Check(lens.Z==0&&travelLook.DistanceTo(old)<=1.35f*dt+.0001f&&travelLook.Length()<=.1701f,"turn budget");
                }
                var expected=climb?new Vector2(0,.10f):new Vector2(.165f,0);
                Check(travelLook.DistanceTo(expected)<.001f,"settled turn "+travelLook);
                var beacon=body.Position+(climb?new Vector3(0,5.10f,0):new Vector3(8.15f,1.48f,0));
                float Project(Transform3D view)
                {
                    var p=view.AffineInverse()*beacon;
                    float t=Mathf.Tan(Mathf.DegToRad(camera.Fov*.5f));
                    return (climb?p.Y:p.X/1.6f)/(-p.Z*t);
                }
                float before=Project(baseline),after=Project(camera.Transform);
                Check(before>1&&after>0&&after<.97f,"16:10 route beacon did not enter frame");
                GD.Print($"TRAVEL VIEW climb={climb} eye={camera.Position-body.Position} fov={camera.Fov:F4} lead={travelLook} ndc={before:F4}->{after:F4}");
            }
            await Flight(false);
            var held=travelLook;
            Point(0);Check(travelLook==held,"paused tick");
            travelLookAheadEnabled=false;Baseline("disabled");travelLookAheadEnabled=true;
            cinematic=false;Baseline("reduced motion");cinematic=true;
            // Real release clock and reveal cue. Arm the camera only, without
            // casting a player attack, loading a save or emitting a sound.
            release.Land(true,false,false,false);
            Check(release.Start(),"release start");
            CueReleaseCamera();
            for(int i=0;i<52;i++)
            {
                release.Tick(dt);
                Baseline("release reveal");
            }
            release.Tick(dt);
            Point(dt);
            Check(travelLook.X>0&&travelLook.Length()<=1.35f*dt+.0001f,"reveal recovery");
            target.A.Pos=body.Position+Vector3.Forward*6;
            foes.Add(target);ToggleFocus();Track(dt);
            Check(focus==target&&MovementCombat,"actual post-release lock");
            Baseline("lock");
            ToggleFocus();
            Check(focus==null,"actual unlock");
            foes.Remove(target);Point(dt);
            Check(travelLook.X>0&&travelLook.Length()<=1.35f*dt+.0001f,"no stale lead after unlock");
            release.Tick(ReleaseState.Duration);
            warningCameraWeight=.3f;Baseline("live warning");warningCameraWeight=0;
            dodge=.09f;Baseline("step");dodge=0;
            Online=true;Baseline("network");Online=false;
            var wall=new StaticBody3D{CollisionLayer=1,Position=aim+Vector3.Back*3};
            wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2,4,.5f)}});
            AddChild(wall);
            for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            PlaceCombatCamera(aim,aim+Vector3.Back*zoom,dt);
            Check(Mathf.Abs(camera.Position.DistanceTo(aim)-2.75f*.91f)<.025f,"authoritative wall arm");
            Baseline("wall");wall.QueueFree();
            await Flight(true);
            traversal.Interrupt();
            for(int i=0;i<24;i++)Point(dt);
            Check(travelLook.Length()<.0002f,"travel settling");
            foreach(int hz in new[]{24,30,60,90,120,240})
            {
                Vector2 current=default;
                foreach(var goal in new[]{new Vector2(.165f,0),new Vector2(-.13f,.10f),Vector2.Zero})
                {
                    for(int i=0;i<hz/2;i++)
                    {
                        var next=TravelTurn(current,goal,1f/hz);
                        Check(next.DistanceTo(current)<=1.35f/hz+.0001f&&
                            next.DistanceTo(goal)<=current.DistanceTo(goal)+.00001f,"reversal bound");
                        current=next;
                    }
                    Check(current.DistanceTo(goal)<.002f,"settle "+hz);
                }
            }
            travelLook=new(.10f,.05f);ClearCamera();Check(travelLook==Vector2.Zero,"reset");
            GD.Print("TRAVEL LOOK AHEAD COMPLETE");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

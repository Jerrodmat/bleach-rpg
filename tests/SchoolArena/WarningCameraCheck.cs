using Godot;
using System.IO;
namespace Adventure;

public partial class WarningCameraCheck : Expedition
{
    public override void _Ready()=>WarningCameraFixture();
    public override void _PhysicsProcess(double delta){}
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    readonly record struct WarningCameraSample(float Shake,float Roll,float Fov,float Lines,float Distance,float Threat);
    static void WarningNeed(bool ok,string message){if(!ok)throw new Exception(message);}
    async Task WarningFrames()
    {
        for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    protected async void WarningCameraFixture()
    {
        try
        {
            AddChild(body);AddChild(camera);
            hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            worldActors=new Node3D();AddChild(worldActors);
            string folder=ProjectSettings.GlobalizePath("res://.godot/warning-camera-check");
            Directory.CreateDirectory(folder);
            string save=Path.Combine(folder,"synthetic.json");
            File.WriteAllText(save,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7}""");
            j=Journey.Load(save);j.StartTestRun();
            player=new Actor(body,1,"Camera QA",look:Look.Default(1));
            spirit=player.AttachPressure();
            var guardianActor=new Actor(worldActors,3,"Warning QA",true,true);
            guardianActor.Pos=new(0,0,-5);
            var boss=new Foe(guardianActor,guardianActor.Pos,1000,true){
                WorldId=7,Mark=Vector3.Zero,StrikeAxis=Vector3.Forward,
                AttackPlan=GuardianAttack.For(GuardianMove.Cero)
            };
            boss.Duration=boss.AttackPlan.Tell;boss.Windup=.24f;
            foes.Add(boss);PaintGuardianStrike(boss);
            var warning=boss.Warning!;
            var paint=(ShaderMaterial)warning.MaterialOverride;
            body.Position=Vector3.Zero;await WarningFrames();
            WarningNeed(InsideAttack(boss)&&ImminentWarningCamera()>.70f,"Real Cero lane not detected at actual player position");

            // Both actual safe tests must agree with the existing hit predicate.
            body.Position=new(3,0,0);await WarningFrames();
            WarningNeed(!InsideAttack(boss)&&ImminentWarningCamera()==0,"Safe lane wrongly suppressed camera");
            body.Position=new(0,3,0);await WarningFrames();
            WarningNeed(!InsideAttack(boss)&&ImminentWarningCamera()==0,"Safe altitude wrongly suppressed camera");
            body.Position=Vector3.Zero;await WarningFrames();
            warning.Hide();
            WarningNeed(InsideAttack(boss)&&ImminentWarningCamera()==0,"Hidden warning affected camera");
            warning.Show();
            boss.Windup=.8f;
            WarningNeed(ImminentWarningCamera()==0,"Early warning already dampens cinematic");
            boss.Windup=.24f;
            // The actual LOS check, not an arbitrary radial proximity gate.
            var blocker=new StaticBody3D{Position=new(0,1,-2.5f),CollisionLayer=1};
            blocker.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2,3,.3f)}});
            AddChild(blocker);await WarningFrames();
            WarningNeed(!InsideAttack(boss)&&ImminentWarningCamera()==0,"Wall-blocked warning affected camera");
            blocker.QueueFree();await FramesAfterWall();
            async Task FramesAfterWall()
            {
                for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await WarningFrames();
            }
            WarningNeed(InsideAttack(boss),"Wall removal did not restore live lane");

            async Task<WarningCameraSample> Impact(bool threatened)
            {
                body.Position=threatened?Vector3.Zero:new Vector3(3,0,0);
                await WarningFrames();
                cinematic=true;ClearCamera();camera.Fov=62;time=10;
                yaw=0;pitch=.28f;zoom=6.8f;
                boss.Windup=.24f;
                // Existing confirmed-heavy camera cue, not direct mutation
                // of impactWeight or effects. Same attack slot/beat for both.
                ImpactCue(body.Position+Vector3.Forward*1.5f+Vector3.Up,4);
                float shake=0,roll=0,fov=0,lines=0,distance=1;
                for(int i=0;i<8;i++)
                {
                    const float dt=1f/60f;
                    time+=dt;boss.Windup-=dt;
                    paint.SetShaderParameter("progress",1-boss.Windup/boss.Duration);
                    Vector3 aim=body.Position+Vector3.Up*1.48f;float tilt=pitch;
                    Vector3 lens=FrameCombat(dt,ref aim,ref tilt);
                    // Same real wall-resolved orbit placement as field.
                    Vector3 end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*zoom*lens.X;
                    PlaceCombatCamera(aim,end,dt);
                    camera.LookAt(aim);camera.RotateObjectLocal(Vector3.Back,lens.Z);
                    shake=Mathf.Max(shake,Mathf.Abs(camera.HOffset)+Mathf.Abs(camera.VOffset));
                    roll=Mathf.Max(roll,Mathf.Abs(lens.Z));
                    fov=Mathf.Max(fov,Mathf.Abs(camera.Fov-62));
                    if(speedLines is {Visible:true} overlay && overlay.Material is ShaderMaterial m)
                        lines=Mathf.Max(lines,m.GetShaderParameter("power").AsSingle());
                    distance=lens.X;
                }
                return new(shake,roll,fov,lines,distance,warningCameraWeight);
            }
            var safe=await Impact(false);var danger=await Impact(true);
            WarningNeed(safe.Threat<.002f&&danger.Threat>.80f,"Native camera threat weight not selective");
            WarningNeed(safe.Shake>.035f&&safe.Roll>.012f&&safe.Fov>1.4f&&safe.Lines>.35f,
                "Safe actual heavy hit lost normal dramatic camera cue");
            WarningNeed(danger.Shake<safe.Shake*.82f&&danger.Roll<safe.Roll*.70f&&
                danger.Fov<safe.Fov*.78f&&danger.Lines<safe.Lines*.82f&&danger.Distance>safe.Distance+.025f&&
                danger.Distance<1.16f,"Imminent actual Cero did not protect frame/scale");
            GD.Print($"WARNING CAMERA IMPACT PASS safe shake={safe.Shake:F3} roll={safe.Roll:F3} fov={safe.Fov:F3} lines={safe.Lines:F3} distance={safe.Distance:F3}; threat shake={danger.Shake:F3} roll={danger.Roll:F3} fov={danger.Fov:F3} lines={danger.Lines:F3} distance={danger.Distance:F3}");

            // Real warning cleared by the existing lifecycle. A confirmed
            // counter cut-in should earn drama back promptly, not wait for
            // the usual soft no-threat blend to dissipate.
            ClearWarning(boss);CutIn(boss.A.Pos);
            float lastYaw=0;
            for(int i=0;i<6;i++)
            {
                const float dt=1f/60;time+=dt;
                Vector3 aim=body.Position+Vector3.Up*1.48f;float tilt=pitch;
                lastYaw=FrameCombat(dt,ref aim,ref tilt).Y;
            }
            WarningNeed(warningCameraWeight<.08f&&Mathf.Abs(lastYaw)>.17f,
                "Resolved warning still smothered actual counter cut-in");
            GD.Print($"WARNING CAMERA COUNTER PASS restored yaw={lastYaw:F3} residual={warningCameraWeight:F3}");

            // Reduced and separately directed duel modes never acquire a
            // new threat-camera state, and reset any previous one.
            boss.Windup=.12f;PaintGuardianStrike(boss);
            cinematic=false;ClearCamera();camera.Fov=62;
            Vector3 a=body.Position+Vector3.Up*1.48f;float p=pitch;
            var lensReduced=FrameCombat(1f/60,ref a,ref p);
            WarningNeed(warningCameraWeight==0&&Mathf.Abs(lensReduced.X-1)<.001f&&
                Mathf.Abs(camera.HOffset)+Mathf.Abs(camera.VOffset)<.001f&&
                Mathf.Abs(camera.Fov-62)<.001f&&!(speedLines?.Visible??false),
                "Reduced camera changed or acquired warning dip");
            cinematic=true;duel=true;
            WarningNeed(AdvanceWarningCamera(1f/60,0)==0,"Duel acquired independent warning camera");
            duel=false;ClearWarning(boss);
            await ToSignal(GetTree().CreateTimer(.85f),SceneTreeTimer.SignalName.Timeout);
            GD.Print("WARNING CAMERA COMPLETE lane/height/hidden/early/wall + safe vs threatened impact + counter/reduced/duel");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

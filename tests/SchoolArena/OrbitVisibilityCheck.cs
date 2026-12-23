using Godot;
using System;
using System.IO;
namespace Adventure;

public partial class OrbitVisibilityCheck : Expedition
{
    public override void _Ready(){
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/orbit-visibility-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated orbit visibility test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckOrbitVisibility).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async void CheckOrbitVisibility()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        try
        {
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            worldActors=new Node3D();AddChild(worldActors);
            j=new Journey();j.Choose(1);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            player=new Actor(body,1,"Orbit QA",look:Look.Default(1));
            spirit=player.AttachPressure();
            Foe Make(string name,bool boss)
            {
                var a=new Actor(worldActors,3,name,true,boss);
                var f=new Foe(a,Vector3.Zero,1000,boss);
                foes.Add(f);return f;
            }
            var target=Make("Focused boss",true);
            var side=Make("Boss beside orbit",true);
            var blocker=Make("Boss near lens",true);
            var ordinary=Make("Ordinary near lens",false);
            var warning=new MeshInstance3D{Mesh=new QuadMesh()};blocker.A.Root.AddChild(warning);blocker.Warning=warning;
            body.Position=new(0,12,0);
            target.A.Pos=body.Position+Vector3.Forward*3;
            var oldFade=0;var newFade=0;
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            ToggleFocus();
            Need(focus==target&&reticle is {Visible:true},"Actual Tab targeting did not lock front boss");
            Track(1f/60f);
            // Original visibility expression for a controlled A/B against the
            // same actual native camera transform, not a substitute post path.
            bool Old(Foe foe,Vector3 aim,float tilt)
            {
                var offset=foe.A.Pos-body.Position;
                float behind=-offset.Dot(Forward);
                float gap=foe.Heavyweight?1.45f:.72f;
                return behind>.4f&&behind<camera.Position.DistanceTo(aim)+gap&&
                    Mathf.Abs(offset.Dot(Forward.Cross(Vector3.Up)))<gap&&
                    Mathf.Abs(aim.Y+behind*Mathf.Tan(tilt)-foe.A.Pos.Y-
                        (foe.Heavyweight?2.8f:1.45f))<(foe.Heavyweight?2.85f:1.5f);
            }
            void Confirm(Foe f,Vector3 aim,bool visible)
            {
                Vector3 before=camera.Position;float fov=camera.Fov;int hp=f.Hp;
                UpdateOrbitVisibility(f,aim);
                Need(f.A.Rig.VisualRoot.Visible==visible,"Wrong native rig visibility: "+f.A.Tag.Text);
                Need(f.A.Tag.Visible==(visible&&f.Hp>0),"Wrong nameplate visibility: "+f.A.Tag.Text);
                Need(f.Hp==hp&&camera.Position==before&&camera.Fov==fov&&focus==target,
                    "Occlusion altered combat, focus or existing framing");
                Need(reticle is {Visible:true},"Existing target ring was hidden");
            }
            foreach(int rate in new[]{30,60,120})
            foreach(int direction in new[]{-1,1})
            {
                ClearCamera();cinematic=true;time=20;panSide=direction;
                yaw=0;pitch=.14f;zoom=6.8f;bossView=1;camera.Fov=62;
                CutIn(target.A.Pos);
                Vector3 aim=Vector3.Zero;float tilt=0,dt=1f/rate;Vector3 lens=Vector3.Zero;
                for(int i=0;i<rate/6;i++)
                {
                    time+=dt;aim=body.Position+Vector3.Up*1.96f;
                    tilt=Mathf.Max(pitch,.44f);
                    lens=FrameCombat(dt,ref aim,ref tilt);
                    var end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*
                        (zoom+bossView*3.1f)*lens.X;
                    PlaceCombatCamera(aim,end,dt);
                    camera.LookAt(aim);camera.RotateObjectLocal(Vector3.Back,lens.Z);
                }
                Need(Mathf.Abs(lens.Y)>.32f&&Mathf.Sign(lens.Y)==direction&&Mathf.Abs(aim.Z-body.Position.Z)>.5f,
                    "Actual counter did not produce translated three-quarter orbit");
                var axis=Flat(camera.Position-aim).Normalized();
                float horizontal=Flat(camera.Position-aim).Length();
                side.A.Pos=body.Position+Vector3.Back*5;
                blocker.A.Pos=aim+axis*5;blocker.A.Pos=new(blocker.A.Pos.X,body.Position.Y,blocker.A.Pos.Z);
                Need(Old(side,aim,tilt)&&!Old(blocker,aim,tilt),
                    "Original cull mismatch no longer reproduced");
                oldFade++;
                Confirm(side,aim,true);Confirm(blocker,aim,false);Confirm(target,aim,true);
                Need(warning.Visible,"Existing attack warning hidden by silhouette cull");
                newFade++;
                // A foe past the actual clipped orbit should not fade.
                blocker.A.Pos=aim+axis*(horizontal+2.5f);
                blocker.A.Pos=new(blocker.A.Pos.X,body.Position.Y,blocker.A.Pos.Z);
                Confirm(blocker,aim,true);
                GD.Print($"ORBIT CULL {rate}Hz side={direction}: yaw={lens.Y:F3}, aim-shift={aim.Z:F3}, actual-lens={horizontal:F2}m");
            }
            // Ordinary orbit and elevated/ordinary bodies retain meaningful
            // clearances; reduced camera is still subject to the same ray.
            ClearCamera();cinematic=false;yaw=0;
            var normal=body.Position+Vector3.Up*1.48f;
            var normalEnd=normal+Vector3.Back*7+Vector3.Up*.8f;
            PlaceCombatCamera(normal,normalEnd,1f/60f);camera.LookAt(normal);
            ordinary.A.Pos=body.Position+Vector3.Back*3;
            Need(Old(ordinary,normal,Mathf.Atan2(.8f,7)),"Baseline normal foreground not reproduced");
            Confirm(ordinary,normal,false);
            ordinary.A.Pos+=Vector3.Right*1.2f;Confirm(ordinary,normal,true);
            ordinary.A.Pos=body.Position+Vector3.Back*3+Vector3.Up*5;Confirm(ordinary,normal,true);
            ordinary.Hp=0;Confirm(ordinary,normal,true);
            // Degenerate overhead ray: no undefined horizontal projection.
            camera.Position=normal+Vector3.Up*7;
            Confirm(target,normal,true);
            Need(oldFade==6&&newFade==6,"Different native comparison count");
            GD.Print("ORBIT VISIBILITY CHECK COMPLETE 6 counter A/B, straight/height/dead/overhead controls");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

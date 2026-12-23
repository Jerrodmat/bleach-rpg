using Godot;
namespace Adventure;

public partial class CombatCameraCheck : Expedition
{
    public override void _Ready()=>CameraCheck();
    public override void _PhysicsProcess(double dt){}
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async void CameraCheck()
    {
        try
        {
            AddChild(body);
            AddChild(camera);
            // Parent fixture-owned HUD fields; audio remains uninitialized.
            hud.Hide();
            AddChild(hud);
            AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            var wall=new StaticBody3D{Name="CameraWall",CollisionLayer=1,Position=new(0,1.48f,3)};
            wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2,4,.5f)}});
            AddChild(wall);
            async Task WaitPhysics()
            {
                for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            }
            await WaitPhysics();
            Vector3 aim=new(0,1.48f,0),end=new(0,1.48f,8);
            const float dt=1f/60;
            ClearCamera();
            PlaceCombatCamera(aim,end,dt);
            float blocked=camera.Position.DistanceTo(aim);
            if(Mathf.Abs(blocked-2.75f*.91f)>.025f)throw new Exception("Initial wall ray or margin mismatch: "+blocked);
            wall.Position+=Vector3.Right*6;
            await WaitPhysics();
            float prev=blocked,first=0;
            for(int i=0;i<30;i++)
            {
                PlaceCombatCamera(aim,end,dt);
                float next=camera.Position.DistanceTo(aim);
                if(i==0)first=next;
                if(next+1e-5f<prev||next>8.001f||next-prev>.3005f)throw new Exception("Unstable outward camera step");
                prev=next;
            }
            if(prev<7.965f)throw new Exception("Recovery too slow: "+prev);
            wall.Position-=Vector3.Right*6;
            await WaitPhysics();
            PlaceCombatCamera(aim,end,dt);
            if(Mathf.Abs(camera.Position.DistanceTo(aim)-blocked)>.025f)throw new Exception("Wall inward clipping");
            GD.Print($"CAMERA CHECK COMPLETE wall={blocked:F3} first-return={first:F3} .5s-return={prev:F3}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

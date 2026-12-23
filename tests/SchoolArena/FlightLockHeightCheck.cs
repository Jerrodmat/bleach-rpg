using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class FlightLockHeightCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/flight-lock-height-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated flight lock height test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckFlightLockHeight).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckFlightLockHeight()
    {
        const float dt=1f/60f;
        static void Check(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-lock-approach");
            GD.Print(post?"FLIGHT LOCK HEIGHT POST MODE":"FLIGHT LOCK HEIGHT BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=new Journey();j.Choose(2);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            Check(j.Awakened,"actual awakened Quincy");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();await Frames(4);
            var f=foes.First(x=>x.WorldId==3);
            foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
            var start=new Vector3(0,20,-15);
            async Task Stage(Vector3 offset)
            {
                ResetFlow();
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                f.A.Pos=start+offset;
                time+=12;guard=false;recovery=dodge=dash=ward=0;energy=100;
                yaw=0;pitch=.14f;
                player.Dashing=false;
                await Frames(2);
                Check(ClearTownPath(body.Position,f.A.Pos),"clear actual air lock");
                ToggleFocus();
                Check(focus==f&&MovementCombat,"real Tab equivalent lock");
                ToggleFlight();
                Check(Flying&&!traversal.TakingOff,"real flight toggle while airborne");
                UpdateHud();
                Check(FlightHint().Contains("Match height")&&hud.FlightFuel.CombatDrain,"actual existing match height UI");
            }
            async Task Step(Vector3 local,bool up=false,bool down=false)
            {
                await Frames(1);
                time+=dt;
                Track(dt);
                Check(focus==f,"native lock retained throughout");
                var dir=local.Rotated(Vector3.Up,yaw);
                body.Velocity=Fly(Vector3.Zero,dir,dt,j.Mobility,true,up,down);
                body.MoveAndSlide();
            }
            foreach(int sign in new[]{1,-1})
            {
                await Stage(Vector3.Up*(sign*8));
                float drift=0;
                for(int i=0;i<42;i++)
                {
                    await Step(Vector3.Forward);
                    drift=Mathf.Max(drift,Flat(body.Position-f.A.Pos).Length());
                }
                float moved=(body.Position.Y-start.Y)*sign;
                Check(moved>2.5f&&moved<4f,"existing vertical matching velocity");
                if(post)Check(drift<.06f,"aligned W stays under/over real target");
                else Check(drift>.55f,"baseline W wanders outside yaw deadband");
                GD.Print($"FLIGHT LOCK HEIGHT {(sign>0?"above":"below")} altitude={moved:F2}m drift={drift:F2}m");
            }

            await Stage(new Vector3(0,8,-8));
            for(int i=0;i<24;i++)await Step(Vector3.Forward);
            Check(Flat(body.Position-f.A.Pos).Length()<6.8f&&body.Position.Y>start.Y+1,
                "normal approach remains free at distance");

            await Stage(Vector3.Up*8);
            for(int i=0;i<18;i++)await Step(Vector3.Forward,down:true);
            Check(body.Position.Y<start.Y-.8f&&Flat(body.Position-start).Length()>.5f,
                "manual Ctrl+W overrides lock and still moves horizontally");

            await Stage(Vector3.Up*8);
            for(int i=0;i<18;i++)await Step(Vector3.Right);
            Check(Flat(body.Position-start).Length()>.5f&&Mathf.Abs(body.Position.Y-start.Y)<.06f,
                "sideways motion still free with no automatic climb");
            GD.Print($"FLIGHT LOCK HEIGHT {(post?"POST":"BASELINE")} COMPLETE");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

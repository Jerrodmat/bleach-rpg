using Godot;
using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Security.Cryptography;
using System.Threading.Tasks;
namespace Adventure;

public partial class GroundedTouchdownLiveCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/grounded-touchdown-live-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated grounded-touchdown-live-test profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGroundedTouchdownLive();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckGroundedTouchdownLive()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        const float dt=1f/60;
        var trace=new StringBuilder();
        bool ctrl=false;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=new Journey();j.Choose(2);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            Need(j.Awakened,"actual awakened flight authority");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();
            foreach(var f in foes){f.Hp=0;f.Respawn=1000;f.Delay=1000;f.A.Root.Hide();}
            // Initial isolated physical staging only. F, descent, ground
            // contact, touchdown audio and Actor.Pose all run actual game code.
            body.Position=new(0,3,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            for(int k=0;k<3;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            time=20;guard=false;recovery=dodge=dash=0;energy=100;
            _UnhandledInput(new InputEventKey{Keycode=Key.F,Pressed=true});
            Need(Flying,"Actual F action accepted");
            async Task Tick()
            {
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                _PhysicsProcess(dt);
                var p=body.Position;var v=body.Velocity;
                trace.Append(FormattableString.Invariant($"{p.X:F4},{p.Y:F4},{p.Z:F4},{v.X:F4},{v.Y:F4},{v.Z:F4},{energy:F4},{Exertion:F4},{time:F4},{recovery:F4},{Flying},{body.IsOnFloor()};"));
            }
            for(int k=0;k<45;k++)await Tick();
            Need(Flying&&!body.IsOnFloor()&&!player.TouchdownQa().Active,"Actual air hover must not trigger touchdown");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,Pressed=true});ctrl=true;
            int landing=-1;
            for(int k=0;k<400;k++)
            {
                bool before=!body.IsOnFloor();await Tick();
                if(before&&body.IsOnFloor()){landing=k;break;}
                Need(!player.TouchdownQa().Active,"No true floor edge before contact");
            }
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,Pressed=false});ctrl=false;
            Need(landing>=0&&body.IsOnFloor()&&!Flying,"Actual Ctrl + physical floor + real stop flight");
            var at=player.TouchdownQa();
            Need(at.Enabled==OS.GetCmdlineUserArgs().Contains("grounded-touchdown")&&at.Active==at.Enabled,
                "Actual Expedition true floor observer must trigger only when explicitly opted in");
            if(at.Enabled)
            {
                float sole=at.Support==0?at.Left:at.Right;
                Need(sole<=.03f&&sole>=-.006f,"Actual live physical landing first sole not planted");
            }
            GD.Print($"GROUNDED TOUCHDOWN LIVE contact frame={landing} pos={body.Position} SP={energy:F4} exertion={Exertion:F4} actualFlag={at.Enabled} active={at.Active} support={at.Support} soles={at.Left:F4}/{at.Right:F4}");
            for(int k=0;k<20;k++)await Tick();
            var end=player.TouchdownQa();
            Need(!end.Active&&body.IsOnFloor()&&!Flying,"Original real landing state; optional retires");
            string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(trace.ToString())));
            GD.Print($"GROUNDED TOUCHDOWN LIVE COMPLETE actual physics trace SHA256={hash} finalSP={energy:F4} finalExertion={Exertion:F4}");
            await ToSignal(GetTree().CreateTimer(.75f),SceneTreeTimer.SignalName.Timeout);
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{if(ctrl)Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,Pressed=false});}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class FlightHudFuelCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/flight-hud-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated flight HUD test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckFlightHudFuel).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckFlightHudFuel()
    {
        const float dt=1f/60f;
        static void Check(bool pass,string why)
        {
            if(!pass)throw new InvalidOperationException(why);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=new Journey();j.Choose(2);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            Check(j.Awakened,"flight awakening");
            j.RecordMovement(60);
            Check(j.EquipMovement(new(0,2,0,0)),"actual control two");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);
            Build();SetupNetwork();
            await Frames(4);
            var target=foes.First(f=>f.WorldId==3);
            foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
            // Open sky, then focus a real target in clear line of sight.
            body.Position=new(0,12,-8);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            target.A.Pos=new(0,0,-17);
            focus=null;time=10;guard=false;recovery=dodge=dash=0;
            await Frames(2);
            Check(!MovementCombat,"free flight setup");
            _UnhandledInput(new InputEventKey{Keycode=Key.F,Pressed=true});
            Check(Flying && Exertion<100,"real F flight launch and exertion spend");
            UpdateHud();
            Check(hud.FlightFuel.Flying && !hud.FlightFuel.CombatDrain &&
                  Mathf.Abs(hud.FlightFuel.Amount-Exertion)<.0001f &&
                  hud.MovementCue.FlightStatus=="Active","travel HUD correct fuel");
            GD.Print($"FLIGHT HUD TRAVEL {hud.FlightFuel.Label}");

            Check(ClearTownPath(body.Position,target.A.Pos),"clear target lock");
            ToggleFocus(); // exact existing Tab action (no fake HUD fields)
            Check(focus==target && MovementCombat,"actual focus starts combat resource");
            energy=14; // controlled fixture low-resource state, not a game change
            UpdateHud();
            Check(hud.FlightFuel.CombatDrain && hud.FlightFuel.Low &&
                  hud.FlightFuel.Amount==energy && hud.FlightFuel.Label=="14 SP" &&
                  hud.MovementCue.FlightStatus=="−6 SP/s","focused flight shows actual low SP and drain");
            float before=energy;
            // Native physics tick owns actual SP decrement. Normal frame
            // loop is disabled only to sample deterministic engine states.
            await Frames(1);
            _PhysicsProcess(dt);
            Check(Flying && energy<before && hud.FlightFuel.CombatDrain &&
                  Mathf.Abs(hud.FlightFuel.Amount-energy)<.0001f &&
                  Mathf.Abs(before-energy-dt*FlightProgress.SpiritDrain(j.Movement.Control))<.025f,
                  "real drain reflected in HUD");
            GD.Print($"FLIGHT HUD COMBAT {hud.FlightFuel.Label} · {hud.MovementCue.FlightStatus}");

            // No forced stop via direct HUD state. F still drops flight,
            // and locked-on combat foothold stays truthful.
            _UnhandledInput(new InputEventKey{Keycode=Key.F,Pressed=true});
            UpdateHud();
            Check(!Flying && !hud.FlightFuel.Flying &&
                hud.MovementCue.FlightStatus=="Land","real drop and spent combat foothold");
            GD.Print("FLIGHT HUD FUEL COMPLETE travel / locked combat / drop");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

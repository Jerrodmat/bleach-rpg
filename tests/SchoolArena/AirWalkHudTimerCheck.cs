using Godot;
using System.IO;

namespace Adventure;

public partial class AirWalkHudTimerCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/air-walk-hud-timer-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless air-walk-hud-timer-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckAirWalkHudTimer(); }).CallDeferred();
    }
}

public partial class AdventureHud
{
    // Test calls the actual glyph selector, not a duplicated UI policy.
    internal string TestAirWalkGlyph()=>MovementStatusGlyph();
}

public partial class Expedition
{
    protected async Task CheckAirWalkHudTimer()
    {
        static void Need(bool good,string message)
        {
            if(!good)throw new InvalidOperationException(message);
        }
        const float dt=1f/60f;
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Tick(int n)
        {
            for(int i=0;i<n;i++)
            {
                await Frames(1);
                _PhysicsProcess(dt);
            }
        }
        void KeyPress(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            // Same actual movement unlock path as FlightHudFuelCheck,
            // not a fake timer, injected air flag or authored HUD test data.
            j=new Journey();j.Choose(2);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            Need(j.Awakened,"Awakening prerequisite");
            j.RecordMovement(60);
            Need(j.EquipMovement(new(0,2,0,0)),"Actual control two");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);
            Build();SetupNetwork();await Frames(4);
            var target=foes.First(f=>f.WorldId==3);
            foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
            target.Delay=100;ClearWarning(target);
            body.Position=new(0,12,-8);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            target.A.Pos=new(0,0,-17);
            focus=null;time=10;guard=false;recovery=dodge=dash=0;
            await Frames(2);
            Need(!MovementCombat&&!Flying&&!AirWalking,"Actual travel sky setup");

            // Space while airborne invokes real existing CatchAir and
            // TraversalState.Catch, spending travel exertion exactly once.
            float exertion=Exertion;
            KeyPress(Key.Space);UpdateHud();
            Need(AirWalking&&!Flying&&AirSpent&&Mathf.Abs(Exertion-(exertion-TraversalState.CatchCost))<.002f,
                "Actual travel catch was not exercised");
            Need(!hud.AirWalkTime.Active&&!hud.FlightFuel.Flying&&hud.MovementCue.Walking,
                "Travel air walk should keep the original exertion display, not a running combat timer");

            Need(ClearTownPath(body.Position,target.A.Pos),"Actual target lock visible");
            ToggleFocus();UpdateHud();
            Need(focus==target&&MovementCombat,"Actual focus starts combat");
            const float duration=.95f; // original .65 + .15 * 2
            Need(hud.AirWalkTime.Active&&!hud.FlightFuel.Flying&&
                Mathf.Abs(hud.AirWalkTime.Duration-duration)<.00001f&&
                Mathf.Abs(hud.AirWalkTime.Remaining-duration)<.00001f&&
                hud.TestAirWalkGlyph()=="foothold-timer"&&
                hud.MovementLine.StartsWith("Air walk",StringComparison.Ordinal),
                "Real timed foothold does not own correct movement ribbon/icon");
            Need(MovementHudAssets.Icon(hud.TestAirWalkGlyph())!=null,"Actual imported timer glyph unavailable");
            Need(ThemeDB.FallbackFont.GetStringSize(hud.AirWalkTime.Label,fontSize:14).X<=78&&
                ThemeDB.FallbackFont.GetStringSize(hud.MovementLine,fontSize:14).X<=135,
                "Movement timer label does not fit existing narrow ribbon columns");
            GD.Print($"AIR WALK HUD START {hud.AirWalkTime.Label} / {hud.AirWalkTime.Duration:F3}s");

            int activeTicks=18;
            await Tick(activeTicks);
            Need(AirWalking&&MovementCombat&&hud.AirWalkTime.Active&&
                Mathf.Abs(hud.AirWalkTime.Remaining-(duration-dt*activeTicks))<.002f,
                "Actual physics support timer not reflected after combat frames");
            float remaining=hud.AirWalkTime.Remaining;
            ToggleFocus();UpdateHud();
            Need(focus==null&&!MovementCombat&&AirWalking&&!hud.AirWalkTime.Active,
                "Leaving combat must show travel fuel instead of a misleading ticking countdown");
            await Tick(20);
            Need(AirWalking&&!MovementCombat&&!hud.AirWalkTime.Active,"Traveling paused support clock");
            ToggleFocus();UpdateHud();
            Need(focus==target&&MovementCombat&&hud.AirWalkTime.Active&&
                Mathf.Abs(hud.AirWalkTime.Remaining-remaining)<.0001f,
                "Combat re-entry renewed or drained the paused actual support timer");
            GD.Print($"AIR WALK HUD PAUSE remaining={remaining:F3} resumed={hud.AirWalkTime.Remaining:F3}");

            bool low=false;
            while(AirWalking&&activeTicks<90)
            {
                await Tick(1);activeTicks++;
                if(hud.AirWalkTime.Active)
                {
                    Need(Mathf.Abs(hud.AirWalkTime.Remaining-Mathf.Max(0,duration-activeTicks*dt))<.002f,
                        "Live actual support remaining differs from original controller clock");
                    if(hud.AirWalkTime.Remaining<=.25f)
                    {
                        Need(hud.AirWalkTime.Low&&hud.TestAirWalkGlyph()=="foothold-timer","Expiring support warning missing");
                        low=true;
                    }
                }
            }
            Need(low&&!AirWalking&&AirSpent&&!hud.AirWalkTime.Active&&
                Mathf.Abs(activeTicks*dt-duration)<=dt+.001f&&
                !hud.MovementCue.CanCatch&&hud.MovementCue.FlightStatus=="Land",
                "Actual support expiration did not clear timer and show land-to-renew state");

            // Neither input is changed by showing the meter: spent combat
            // footing blocks both a new catch and an F takeoff until landing.
            float spirit=energy;exertion=Exertion;
            KeyPress(Key.Space);KeyPress(Key.F);UpdateHud();
            Need(!AirWalking&&!Flying&&energy==spirit&&Exertion==exertion&&
                !hud.AirWalkTime.Active&&hud.MovementCue.FlightStatus=="Land",
                "Spent support re-used by display change");

            // Controlled new-round traversal reset, then actual normal F
            // flight. Existing combat SP fuel meter must retain ownership.
            ResetTraversal();KeyPress(Key.F);UpdateHud();
            Need(Flying&&hud.FlightFuel.Flying&&hud.FlightFuel.CombatDrain&&
                !hud.AirWalkTime.Active&&hud.FlightFuel.FlightStatus=="−6 SP/s",
                "Normal combat flight fuel UI changed");
            GD.Print($"AIR WALK HUD COMPLETE actual combat ticks={activeTicks} pause=20 spent footing blocked, existing F fuel preserved");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

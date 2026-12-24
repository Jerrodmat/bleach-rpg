using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool FlightStepExitEnabled=OS.GetCmdlineUserArgs().Contains("--flight-step-exit");

    // EndFlight has already removed thrust and set the normal lockout.
    // Consume just this tick of the existing locked orbit. No correction
    // is banked if MoveAndSlide clips it against architecture.
    Vector3 FlightStepExit(Vector3 motion)
    {
        // Only SpendStep sets trackStep. Only a lock at BeginStep can
        // create an orbit, so this was a combat SP step, not travel.
        // Leave Skip Step, vertical input and pursuit to their own paths.
        var exit=body.Velocity;
        if(!FlightStepExitEnabled || dodge<=0 || !trackStep || !footwork.Orbiting ||
            verticalStep!=0 || stepLift!=0 || HeightStep || recovery>0 || body.IsOnFloor() ||
            !CombatStepBufferContext || j.IsDraftRehearsal || j.LocalRift ||
            RaidActive || WarActive || ContractActive || focus is not { Hp:>0 } target ||
            target==allyFocus || Friendly(target) || Shielded(target))return exit;
        return new(motion.X,exit.Y,motion.Z);
    }
}

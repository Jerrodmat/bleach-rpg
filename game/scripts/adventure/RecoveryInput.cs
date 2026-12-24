using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool GroundStepPriority =
        OS.GetCmdlineUserArgs().Contains("--ground-step-priority");

    // PressShift already checked local combat, lockout and current SP.
    // The first Bringer Light dodge can end three ticks before the next
    // paid step opens. A stale art can spend that step's SP in the gap.
    // Drop only the earlier optional command on this accepted ground tap.
    bool SupersedesGroundTechnique() =>
        GroundStepPriority && flow.BufferedSlot>4 && Form==4 &&
        dodge>0 && dash>dodge && steps.Count(time)==1 &&
        !InFlight && !Flying && !AirWalking && !WallRunning &&
        verticalStep==0 && stepLift==0 && !HeightStep &&
        !Input.IsKeyPressed(Key.Space) && !Input.IsKeyPressed(Key.Ctrl) &&
        !CanPursue && flow.CounterUntil<=time && perfectUntil<=time &&
        !guard && !j.IsDraftRehearsal && !j.LocalRift &&
        !RaidActive && !ContractActive && !WarActive;
}

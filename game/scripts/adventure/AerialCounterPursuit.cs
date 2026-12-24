using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool ProtectAerialCounter=OS.GetCmdlineUserArgs().Contains("--protect-aerial-counter");

    // A premature locked LMB would call Strike with no target, spending the
    // earned counter and the air finisher, then dropping flight. Decline only
    // while the same flying story guardian offers a paid step right now.
    // Unlocking must leave Closest and the lifted lastHit fallback available.
    bool AerialCounterOutsideReach()
    {
        if(!ProtectAerialCounter||groundPrecisionPursuit||
            focus is not {Boss:true,WorldId:7,IsRaid:false,Hp:>0} source||
            source!=counterTarget||source!=pursuitTarget||source.ContractGuardian||
            source.SignatureLocked||!source.A.Flying||!Flying||body.IsOnFloor()||flow.AirSpent||
            perfectUntil<=time||flow.CounterUntil<=time||dash>0||dodge>0||
            !CombatStepBufferContext||ContractActive||RaidActive||WarActive)return false;

        return CanPursue&&Engaged(source)&&CanFightHere(source,body.Position)&&
            source.A.Pos.DistanceTo(body.Position)>AttackBeat.Counter(Form).Range&&
            energy>=StepCost&&ClearFlightPath(body.Position,source.A.Pos);
    }
}

using System;

namespace Adventure;

// Presentation snapshot, never spends or regenerates a resource. Uses the
// same combat predicate and drain computation as the actual flight loop.
internal readonly record struct FlightHudFuel(bool Flying,bool CombatDrain,float Amount,float DrainRate)
{
    internal static FlightHudFuel Read(bool flying,bool combat,float spirit,float exertion,int control)
    {
        if(!flying)return default;
        float value=combat?spirit:exertion;
        return new(true,combat,float.IsFinite(value)?Math.Clamp(value,0,100):0,
            combat?FlightProgress.SpiritDrain(control):0);
    }
    internal string Label => CombatDrain
        ? $"{MathF.Ceiling(Amount):0} SP" : $"{MathF.Ceiling(Amount):0} exert.";
    internal string FlightStatus => CombatDrain ? $"−{DrainRate:0} SP/s" : "Active";
    internal bool Low => Amount<20f;
}

// An airborne foothold is a limited support window in combat, not the
// exertion pool or the sustained flight SP drain. Leaving combat pauses
// the controller's original timer; the HUD never resets or spends it.
internal readonly record struct AirWalkHudTime(bool Active,float Remaining,float Duration)
{
    internal static AirWalkHudTime Read(bool walking,bool combat,TraversalState traversal,int control)
    {
        if(!walking||!combat)return default;
        return new(true,traversal.AirWalkRemaining(control),TraversalState.AirWalkDuration(control));
    }
    internal string Label=>$"{MathF.Ceiling(Remaining*10f)/10f:0.0}s air";
    internal bool Low=>Remaining<=.25f;
}

using System;

namespace Adventure;

// Coordinates at the actual locked shield, not at the painted lane centre.
// Inclusive 45-degree rear sector, 3m horizontal and .5m vertical.
internal static class BruteHingeProgress
{
    public const float Radius=3f, Rear=.55f, Height=.5f;
    public static bool Eligible(float side,float forward,float height)=>
        float.IsFinite(side)&&float.IsFinite(forward)&&float.IsFinite(height)&&
        forward<=-Rear&&MathF.Abs(side)<=-forward&&side*side+forward*forward<=Radius*Radius&&
        MathF.Abs(height)<=Height;
}

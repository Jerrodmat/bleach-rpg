using System;

namespace Adventure;

internal static class ChimeLinkProgress
{
    public const float Radius=8f, Strain=6.5f, Mute=3f;
    public static bool Connected(float distanceSquared,bool clear)=>
        clear&&float.IsFinite(distanceSquared)&&distanceSquared>=0&&distanceSquared<Radius*Radius;
    public static bool Strained(float distanceSquared)=>
        distanceSquared>=Strain*Strain&&distanceSquared<Radius*Radius;
}

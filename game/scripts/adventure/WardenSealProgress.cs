using System;

namespace Adventure;

internal static class WardenSealProgress
{
    internal const float Lease=7, Cooldown=10, Prime=1.35f;
    internal static bool Priming(float now,float until,float prime)=>
        float.IsFinite(now)&&float.IsFinite(until)&&float.IsFinite(prime)&&until>now&&prime>now;
    internal static int ActiveSlot(int slot,float now,float until,float prime)=>
        slot is >=1 and <=4&&float.IsFinite(now)&&float.IsFinite(until)&&until>now&&
        !Priming(now,until,prime)?slot:0;
}

using System.Numerics;

namespace Adventure;

// Motion witness only. The live controller supplies actual grounded train RID
// and actual platform velocity. Crossing the ring in flight is never proof.
internal sealed class RailRideProgress
{
    internal const float Needed=12;
    internal float Distance {get;private set;}
    Vector3 last;
    bool continuing;
    internal void Reset(){Distance=0;continuing=false;last=default;}
    internal bool Step(Vector3 before,Vector3 after,bool supported,float platformZ,float dt)
    {
        if(!supported||!float.IsFinite(platformZ)||platformZ is <15 or >32||
            !float.IsFinite(dt)||dt<=0||dt>.25f||!Finite(before)||!Finite(after)||
            Vector3.Distance(before,after)>Math.Max(2,110*dt)||
            continuing&&Vector3.Distance(before,last)>.65f)
        {Reset();return false;}
        if(!continuing){continuing=true;last=after;return false;}
        // Only actual positive along-track displacement, bounded by the
        // physically measured platform's contribution. Sprinting on the roof
        // cannot manufacture extra carried distance or bridge an air gap.
        Distance=Math.Min(Needed,Distance+Math.Clamp(after.Z-before.Z,0,platformZ*dt));
        last=after;
        return Distance>=Needed;
    }
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
}

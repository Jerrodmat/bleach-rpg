using System;

namespace Adventure;

// Transient choice in the existing West Watch. A committed objective lasts
// at most two authored 3s capture windows; it never changes capture progress.
internal sealed class WestGuardPlan
{
    internal const float Commitment=2*WarCapture.HoldSeconds;
    internal int Ring {get;private set;}=-1;
    internal float Until {get;private set;}
    public void Reset(){Ring=-1;Until=0;}
    internal bool Active(float now,int near,int far)=>
        Ring is 0 or 1&&float.IsFinite(now)&&now<Until&&(Ring==0?near:far)<100;
    internal void Observe(float now,int occupied,int near,int far)
    {
        if(!float.IsFinite(now)||near>=100&&far>=100){Reset();return;}
        if(Active(now,near,far))return;
        Reset();
        occupied&=3;
        // Actual occupation is the only initial trigger. After a ring has
        // completed, an occupying player still gives the guard a clear
        // remaining objective rather than defending a secured circle.
        if(occupied==0)return;
        if(near>=100)Ring=1;
        else if(far>=100)Ring=0;
        else Ring=(occupied&1)!=0?0:1;
        Until=now+Commitment;
    }
}

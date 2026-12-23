using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Presentation only. The ordinary disc/tell and hit remain wholly owned
    // by Expedition. Direct beast pivots are the actual rendered claw rig.
    int flankClawSide=-1;
    float flankClawProgress,flankClawFollow;
    bool flankClawLoading;

    internal void TelegraphFlankClaw(int side,float progress)
    {
        if(!beast)return;
        flankClawSide=side;flankClawProgress=Mathf.Clamp(progress,0,1);
        flankClawLoading=true;flankClawFollow=0;
    }
    internal void FinishFlankClaw(int side)
    {
        if(!beast)return;
        flankClawSide=side;flankClawProgress=1;
        flankClawLoading=false;flankClawFollow=.24f;
    }
    internal void CancelFlankClaw()
    {
        flankClawSide=-1;flankClawLoading=false;flankClawFollow=0;
    }

    void FlankClawArms(float dt,ref Vector3 right,ref Vector3 left,
        out int side,out float weight,out float bend)
    {
        side=flankClawSide;weight=bend=0;
        if(!beast||side is <0 or >1)return;
        if(!flankClawLoading&&flankClawFollow<=0){CancelFlankClaw();side=-1;return;}
        // Opposite spawn slots mirror the same loaded raking silhouette.
        // Hold the visible cocked claw through the tell; cross the body
        // during its final beat, then recede through ordinary recovery.
        float hand=side==1?1:-1;
        float p=flankClawProgress;
        float snap=Mathf.SmoothStep(.76f,1,p);
        weight=flankClawLoading?Mathf.SmoothStep(0,.34f,p):
            1-Mathf.SmoothStep(.025f,.24f,.24f-flankClawFollow);
        var load=new Vector3(-.67f,hand*.42f,hand*1.03f);
        var rake=new Vector3(1.22f,-hand*.63f,-hand*.14f);
        var brace=new Vector3(.31f,-hand*.20f,-hand*.57f);
        var active=load.Lerp(rake,snap);
        if(side==1){right=right.Lerp(active,weight);left=left.Lerp(brace,weight*.55f);}
        else{left=left.Lerp(active,weight);right=right.Lerp(brace,weight*.55f);}
        head.Rotation+=new Vector3(-.10f,hand*.16f*(1-snap),hand*.06f)*weight;
        bend=Mathf.Lerp(.91f,.19f,snap);
        if(!flankClawLoading)flankClawFollow=Mathf.Max(0,flankClawFollow-dt);
    }
}

public partial class Expedition
{
    // Only stable ordinary field flankers; no party authority, story ambush,
    // training prop, contract, faction or already-special Hunter overlap.
    bool HuecoFlankingClaw(Foe f)=>j.Realm==2 && j.Awakened && !Online && !duel &&
        !inDojo && !j.OpeningActive && !f.Boss && !f.FieldGuard && f!=practice &&
        f.ContractKind<0 && OnWatch(f) && f.InvasionRole==RiftPhase.Quiet &&
        f.WorldId is 2 or 5;
    static int FlankClawSide(Foe f)=>f.WorldId==2?0:1;
}

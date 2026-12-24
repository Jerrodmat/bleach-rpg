using Godot;

namespace Adventure;

public partial class Expedition
{
    bool twinRiversActingEnabled=OS.GetCmdlineUserArgs().Contains("--twin-rivers-draw");

    // Recheck live controls every pose. A release that starts in combat,
    // reduced motion or shared play cannot be armed later by turning it off.
    internal bool TwinRiversCanAct(ReleaseRegalia live)=>
        twinRiversActingEnabled&&cinematic&&Released&&player.RegaliaFx==live&&
        Form==1&&!duel&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !j.OpeningActive&&life>0&&panel==null&&!Participating&&clash==null&&
        recovery<=0&&dodge<=0&&!guard&&!Flying&&!InFlight;

    void CueTwinRiversDraw()
    {
        if(twinRiversActingEnabled&&player.RegaliaFx is {Stage:Manifestation.Shikai,Ending:false} live&&
            live.RevealAge==0&&live.Visual.Equipped?.Name=="Twin Rivers"&&TwinRiversCanAct(live))
            live.TwinRiversSource=this;
    }
}

internal sealed partial class ReleaseRegalia
{
    // Owned by this particular accepted V, never by the school selection.
    // Hydrating, refitting or advancing a phase creates an unarmed owner.
    internal Expedition? TwinRiversSource;
}

internal sealed partial class Actor
{
    ReleaseGesture? TwinRiversDraw(bool moving,bool guarding,float mix)
    {
        if(RegaliaFx is not {TwinRiversSource:{} scene} live)return null;
        float t=live.RevealAge;
        if(live.Ending||live.Stage!=Manifestation.Shikai||t<0||t>=.87f||
            !scene.TwinRiversCanAct(live)||beast||!useSkeleton||TwinBladeSocket==null||
            moving||guarding||Dashing||InAir||Flying||OnWall||wind>.02f||air>.02f||
            LocalMotion.LengthSquared()>.04f||block>.015f||motion>.015f||
            Swing>0||mix>.005f||defense!=Defense.None||Flash>.001f||recoil>.025f||
            flinch.LengthSquared()>.0001f||crumple>.01f||ExpressionPreview!=0)
        {
            live.TwinRiversSource=null;
            return null;
        }

        // Gather the right grip against the ribs. As the paired steel appears
        // at .17, the right elbow leads the draw. Keep the second hilt low
        // until the cord opens, then lift it into a counter-diagonal guard.
        // Settle both arms before the ordinary Spread envelope fades out.
        float answer=Ramp(t,.25f,.45f);
        float settle=Ramp(t,.44f,.69f);
        var right=new Vector3(.96f,-.24f,1.38f).Lerp(new(.36f,-.14f,.78f),Ramp(t,.31f,.49f));
        var left=new Vector3(.24f,-.16f,-.44f).Lerp(new(1.11f,.18f,-1.31f),answer)
            .Lerp(new(.54f,.13f,-.97f),settle);
        var bend=new Vector2(.30f,1.12f).Lerp(new(.42f,.26f),answer)
            .Lerp(new(.59f,.48f),settle);
        var chest=new Vector3(.07f,-.15f,.12f).Lerp(new(-.04f,.17f,-.10f),answer)
            .Lerp(new(.02f,.13f,-.02f),settle);
        return new ReleaseGesture(
            new(.78f,.31f,.18f),new(.43f,-.22f,-.23f),right,left,
            new(1.29f,.88f),bend,new(.065f,-.19f,-.068f),chest,
            -.028f,Mathf.Lerp(.043f,-.023f,answer)*(1-settle));
    }
}

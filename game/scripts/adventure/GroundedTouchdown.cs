using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Optional local-player cosmetic ground catch. It observes a true body
    // floor edge from Expedition after MoveAndSlide, not !InAir (air walking
    // and wall support also make that false). No physical writes or queries.
    bool groundedTouchdownEnabled=OS.GetCmdlineUserArgs().Contains("grounded-touchdown");
    bool groundedTouchdownActive;
    float groundedTouchdownAge;
    int groundedTouchdownSupport;
    Vector3 touchdownLeft,touchdownRight;

    bool QuietTouchdown(bool guarding)
    {
        return !beast&&race is >=1 and <=5&&posed&&!InAir&&!OnWall&&!Flying&&!FastTravel&&!Dashing&&
            !guarding&&block<.12f&&rush<.15f&&LocalMotion.LengthSquared()<.49f&&
            defense==Defense.None&&Swing<=0&&hitStop<=0&&
            !(StrikeStep>0&&Skill==0&&attackAge<attackBeat.Recovery)&&
            !(RegaliaFx is {Ending:false} live&&live.RevealAge<.87f)&&
            Rig.VisualRoot.Quaternion.AngleTo(Quaternion.Identity)<.10f;
    }

    internal void ObserveGroundedTouchdown(bool wasAirborne,bool actualFloor,bool guarding)
    {
        if(!groundedTouchdownEnabled||!wasAirborne||!actualFloor)return;
        groundedTouchdownActive=false;
        // Prior visual pose must really have been airborne. Do not manufacture
        // a landing after air-walk, wall attachment or a floor teleport.
        if(!airborne||air<.55f||!QuietTouchdown(guarding)||currentMix>.012f)return;
        touchdownLeft=feet[0].Position;touchdownRight=feet[1].Position;
        groundedTouchdownSupport=feet[0].GlobalPosition.Y<=feet[1].GlobalPosition.Y?0:1;
        groundedTouchdownAge=0;
        groundedTouchdownActive=true;
    }

    void AdvanceGroundedTouchdown(float dt,bool moving,bool guarding,float mix)
    {
        if(!groundedTouchdownActive)return;
        if(moving||mix>.012f||!QuietTouchdown(guarding))
        {groundedTouchdownActive=false;return;}
        groundedTouchdownAge+=dt;
        if(groundedTouchdownAge>=.25f)groundedTouchdownActive=false;
    }

    float ShapeGroundedTouchdown(int index,float sole,ref Vector3 foot)
    {
        if(!groundedTouchdownActive)return 0;
        float t=groundedTouchdownAge;
        // The lower existing sole catches the real floor first. The higher
        // sole follows through a short measured catch; both remain grounded
        // while the original torso compression runs. Restore ordinary blend
        // only after its own air residual is negligible.
        float settle=index==groundedTouchdownSupport?Ramp(t,0,.016f):Ramp(t,.024f,.095f);
        float plant=settle*(1-Ramp(t,.165f,.25f));
        foot.Y=Mathf.Lerp(foot.Y,sole,plant);
        // Plant where the actual air foot was, not at a suddenly different
        // generic ground target. Settle its horizontal stance after contact.
        var prior=index==0?touchdownLeft:touchdownRight;
        float carry=1-Ramp(t,.040f,.22f);
        foot.X=Mathf.Lerp(foot.X,prior.X,carry);
        foot.Z=Mathf.Lerp(foot.Z,prior.Z,carry);
        return plant;
    }
}

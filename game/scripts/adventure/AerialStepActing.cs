using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    internal static bool AerialStepActingEnabled=OS.GetCmdlineUserArgs().Contains("aerial-step-acting");
    bool aerialStepArmed,aerialStepRequestedMotion;
    internal bool AerialStepActingArmed=>aerialStepArmed;
    Vector3 aerialStepBearing;
    int aerialStepLead;
    float aerialStepWeight,aerialStepMotionAge;

    internal void ClearAerialStepActing()
    {
        aerialStepArmed=aerialStepRequestedMotion=false;
        aerialStepBearing=Vector3.Zero;aerialStepWeight=aerialStepMotionAge=0;
    }

    internal void ArmAerialStepActing(bool accepted)
    {
        ClearAerialStepActing();
        aerialStepArmed=AerialStepActingEnabled&&accepted&&!beast&&race is >=1 and <=5;
    }

    internal void ObserveAerialStepRequest(bool requestedMotion)
    {
        aerialStepRequestedMotion=requestedMotion;
    }

    void UpdateAerialStepActing(float dt,bool guarding)
    {
        aerialStepWeight=0;
        if(!aerialStepArmed)return;
        if(!InAir||OnWall||guarding||Swing>0||defense!=Defense.Evade||
            Flash>.01f||crumple>.01f||flinch.LengthSquared()>.001f)
        {
            ClearAerialStepActing();
            return;
        }
        if(Dashing&&aerialStepRequestedMotion)
        {
            var actual=new Vector3(LocalMotion.X,0,LocalMotion.Z);
            // A real non-negligible request that collision consumes gets
            // no invented gesture. A naturally spent Sonído motion curve
            // instead keeps its already observed bearing and authored fade.
            if(actual.LengthSquared()<.25f)
            {
                if(aerialStepBearing!=Vector3.Zero)ClearAerialStepActing();
                return;
            }
            actual=actual.Normalized();
            if(aerialStepBearing==Vector3.Zero)
            {
                aerialStepBearing=actual;
                aerialStepMotionAge=0;
                // Lock the outside/lead knee once; the orbit may rotate
                // its bearing, but cannot switch the legs mid-step.
                aerialStepLead=Mathf.Abs(actual.X)>.28f?(actual.X>0?1:0):1;
            }
            else
            {
                aerialStepMotionAge+=dt;
                if(actual.Dot(aerialStepBearing)>.2f)
                    aerialStepBearing=aerialStepBearing.Lerp(actual,Ease(dt,20)).Normalized();
            }
        }
        if(aerialStepBearing==Vector3.Zero||defenseAge>=.275f)return;
        float sideBack=Ramp(Mathf.Max(Mathf.Abs(aerialStepBearing.X),aerialStepBearing.Z),.25f,.62f);
        // The opposite Quincy airborne stance needs a little more
        // continuity through the real movement entry. At 60 Hz a 50 ms
        // ease jumps .259 -> .741 in one frame; a 75 ms ease limits the
        // largest adjacent weight increment to about .33.
        aerialStepWeight=sideBack*Ramp(aerialStepMotionAge,0,.075f)*(1-Ramp(defenseAge,.15f,.275f));
    }

    void ShapeAerialStepLeg(int index,float sole,ref Vector3 target,ref float toe)
    {
        int side=2*index-1;
        bool lead=index==aerialStepLead;
        float chamber=Ramp(defenseAge,.015f,.075f)*(1-Ramp(defenseAge,.09f,.19f));
        float reach=Ramp(defenseAge,.035f,.11f);
        // Push the lead sole into the real movement line, tuck the other
        // knee against it. Both pass through the existing two-link IK.
        float span=lead?Mathf.Lerp(.22f,.36f,reach):-.20f;
        float lift=lead?.13f+.09f*chamber:.27f+.07f*chamber;
        var stride=new Vector3(side*.15f,sole+lift,0)+aerialStepBearing*span;
        target=target.Lerp(stride,aerialStepWeight);
        toe-=aerialStepWeight*(lead?.10f:.24f)*chamber;
    }
}

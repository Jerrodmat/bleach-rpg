using Godot;

namespace Adventure;

public partial class Expedition
{
    bool BenihimeRestructureActingActive(int id,School? school)=>
        ReleaseRegalia.BenihimeRestructureActingEnabled&&Form==1&&id==12&&
        Released&&release.Bankai&&school?.Name=="Red Loom"&&school.Play.AreaFor(id)==Area.Point&&
        !Guest&&!inDojo&&practice==null;
}

internal sealed partial class ReleaseRegalia
{
    internal static readonly bool BenihimeRestructureActingEnabled=
        OS.GetCmdlineUserArgs().Contains("benihime-restructure-acting");
    bool benihimeGestureActive,benihimeHealed;
    float benihimeGestureStart;
    Vector3? benihimeAcceptedPoint;
    bool benihimePoseApplied;
    Quaternion benihimeLeftOld,benihimeRightOld;
    Vector3 benihimeLeftPalmOld,benihimeRightPalmOld;

    void ClearBenihimeRestructureActing()
    {
        // Fold can occur before the next MoveBenihime tick. Restore the
        // exact immediately preceding ordinary pose then, not a neutral bind.
        if(benihimePoseApplied&&benihime is {} rig&&GodotObject.IsInstanceValid(rig.Body))
        {
            rig.LeftSleeve.Quaternion=benihimeLeftOld;rig.RightSleeve.Quaternion=benihimeRightOld;
            rig.LeftPalm.Rotation=benihimeLeftPalmOld;rig.RightPalm.Rotation=benihimeRightPalmOld;
        }
        benihimePoseApplied=false;
        benihimeGestureActive=benihimeHealed=false;benihimeGestureStart=0;
        benihimeAcceptedPoint=null;
    }

    bool BenihimeCanAct=>BenihimeRestructureActingEnabled&&Visual.Race==1&&Visual.Bankai&&
        Visual.Equipped?.Name=="Red Loom"&&!Ending&&benihime!=null;

    internal void CueBenihimeRestructureHit(Vector3 acceptedPoint)
    {
        if(!BenihimeCanAct||!acceptedPoint.IsFinite())return;
        benihimeGestureStart=clock;benihimeGestureActive=true;
        benihimeAcceptedPoint=acceptedPoint;benihimeHealed=false;
    }

    internal void CueBenihimeRestructureHeal(float actualHeal)
    {
        if(!BenihimeCanAct||!float.IsFinite(actualHeal)||actualHeal<=0)return;
        // Contact and real HP gain are synchronous owners in the existing
        // cast. Only combine the two beats for that same transaction.
        if(!benihimeGestureActive||Mathf.Abs(clock-benihimeGestureStart)>.00001f)
        {benihimeGestureStart=clock;benihimeGestureActive=true;benihimeAcceptedPoint=null;}
        benihimeHealed=true;
    }

    void ApplyBenihimeRestructureActing(BenihimeRig rig,float open)
    {
        // MoveBenihime has just written the original idle pose this tick.
        // Do not restore the previous tick's rotations on ordinary expiry.
        benihimePoseApplied=false;
        if(!benihimeGestureActive)return;
        float age=clock-benihimeGestureStart;
        if(!BenihimeCanAct||age<0||age>=.66f)
        {ClearBenihimeRestructureActing();return;}
        // Existing three closure births .18/.21/.24 occupy the expressive
        // middle of this beat. No impact, timer, or call is scheduled here.
        float w=Mathf.SmoothStep(.035f,.18f,age)*(1-Mathf.SmoothStep(.30f,.62f,age))*
            Mathf.SmoothStep(.12f,.52f,open);
        if(w<=.00001f)return;
        benihimeLeftOld=rig.LeftSleeve.Quaternion;benihimeRightOld=rig.RightSleeve.Quaternion;
        benihimeLeftPalmOld=rig.LeftPalm.Rotation;benihimeRightPalmOld=rig.RightPalm.Rotation;
        benihimePoseApplied=true;
        if(benihimeAcceptedPoint is {} target)
            AimBenihimeSleeve(rig.Body,rig.RightSleeve,rig.RightPalm,target,w,1.12f,.20f);
        if(benihimeHealed)
            AimBenihimeSleeve(rig.Body,rig.LeftSleeve,rig.LeftPalm,
                actor.Rig.UpperBodyPivot.GlobalPosition,w,.94f,.27f);
    }

    // Rotate the real existing sleeve/palm pivots only. No solver teleport,
    // no body transform, scale change, extra nodes, or weapon/contact path.
    // A far victim is only indicated, not depicted as physically touched.
    static void AimBenihimeSleeve(Node3D body,Node3D sleeve,Node3D palm,Vector3 point,
        float weight,float limit,float palmCurl)
    {
        var desired=body.ToLocal(point)-sleeve.Position;
        if(desired.LengthSquared()<.0001f)return;
        var original=sleeve.Quaternion;
        var down=(original*Vector3.Down).Normalized();
        var aim=desired.Normalized();
        float angle=down.AngleTo(aim);
        if(angle<.001f)return;
        var axis=down.Cross(aim);
        if(axis.LengthSquared()<.000001f)axis=down.Cross(Vector3.Right);
        if(axis.LengthSquared()<.000001f)axis=down.Cross(Vector3.Forward);
        var delta=new Quaternion(axis.Normalized(),Mathf.Min(angle,limit)*weight);
        sleeve.Quaternion=(delta*original).Normalized();
        // A tiny curl of the separate stitched hand gives a deliberate
        // closing cue while leaving all native finger/sleeve meshes intact.
        palm.Rotation+=new Vector3(palmCurl*weight,0,0);
    }
}

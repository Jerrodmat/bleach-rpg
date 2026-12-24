using Godot;

namespace Adventure;

public partial class Expedition
{
    // Explicitly used only by the real admitted CastTechnique transaction,
    // never the studio/direct AbilityEffect/guest/dojo/legacy art path.
    bool ShinsoAcceptedAxisActive(int id,School? school)=>
        ShinsoBladeArt.AcceptedAxisEnabled&&ShinsoBladeArt.Enabled&&Form==1&&
        id is 11 or 12&&Released&&school?.Name=="Viper Reed"&&!Guest&&!inDojo&&practice==null&&
        player.RegaliaFx?.ShinsoBladeAnchor!=null;
}

internal sealed partial class ReleaseRegalia
{
    Vector3? shinsoAcceptedWorldPoint;

    internal void CueShinsoAccepted(int id,Vector3 acceptedWorldPoint)
    {
        if(!ShinsoBladeArt.AcceptedAxisEnabled||!ShinsoBladeArt.Enabled||
           Visual.Equipped?.Name!="Viper Reed"||id is not (11 or 12)||
           ShinsoBladeAnchor is not {} anchor||!acceptedWorldPoint.IsFinite())return;
        var delta=acceptedWorldPoint-anchor.GlobalPosition;
        if(delta.LengthSquared()<.01f)return;
        // One actual accepted snapshot only. Never follow the living foe
        // after its reaction, death, or movement.
        shinsoCueStart=clock;shinsoCueId=id;
        shinsoCueDirection=delta.Normalized();
        shinsoAcceptedWorldPoint=acceptedWorldPoint;
    }

    internal bool TryShinsoAcceptedAim(out Vector3 point,out float weight)
    {
        point=Vector3.Zero;weight=0;
        if(shinsoAcceptedWorldPoint is not {} p||shinsoCueStart<0||Ending||
           actor.Swing<=0||actor.Dashing||actor.Skill!=(int)TechniqueShape.Shot||
           ShinsoBladeAnchor==null)return false;
        float age=Mathf.Max(0,clock-shinsoCueStart);
        // Same committed stretch pulse, no additional frame or strike window.
        weight=ShinsoBladeArt.Sample(age,Peak).X;
        point=p;
        return weight>.00001f;
    }
}

internal sealed partial class Actor
{
    Quaternion AimAcceptedShinsoWrist(Quaternion original)
    {
        if(RegaliaFx is not {} manifest||
           !manifest.TryShinsoAcceptedAim(out var point,out float weight)||
           manifest.ShinsoBladeAnchor is not {} anchor)return original;
        // The native visible hilt is the start. Transform the existing aim
        // into the wrist parent's actual basis, retaining the original roll
        // via a shortest-arc adjustment rather than rewriting the art clip.
        var delta=point-anchor.GlobalPosition;
        if(delta.LengthSquared()<.01f)return original;
        var desired=(elbows[1].GlobalBasis.Inverse()*delta).Normalized();
        var current=(original*Rig.WeaponSocket.Quaternion*Vector3.Up).Normalized();
        float angle=current.AngleTo(desired);
        if(angle<.001f)return original;
        var axis=current.Cross(desired);
        if(axis.LengthSquared()<.000001f)axis=current.Cross(Vector3.Right);
        if(axis.LengthSquared()<.000001f)axis=current.Cross(Vector3.Forward);
        return (new Quaternion(axis.Normalized(),Mathf.Min(angle,.85f)*weight)*original).Normalized();
    }
}

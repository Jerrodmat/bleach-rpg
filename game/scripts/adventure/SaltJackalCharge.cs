using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool SaltChargeActive,SaltChargeBlocked;
        public Vector3 SaltChargeOrigin,SaltChargeDestination;
    }

    static Vector3 SaltJackalWarningOrigin(Foe f)=>f.SaltChargeActive?f.SaltChargeOrigin:f.A.Pos;

    // The ordinary solo Salt Jackal is a launchable scout. Keep its old
    // lane and impact authority; only its physical rush becomes a swept
    // movement before the existing impact. Escort/duty/party stay legacy.
    void BeginSaltJackalCharge(Foe f,bool second)
    {
        if(Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||duel||inDojo||
            !ContractActive||contractEscort||writDuty!=null||f.ContractKind!=8||second||
            !f.Pattern.Lane||f.A.InAir||Mathf.Abs(f.A.Pos.Y-f.Home.Y)>.05f)return;
        f.SaltChargeActive=true;
        f.SaltChargeOrigin=f.A.Pos;
        var dir=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
        f.SaltChargeDestination=f.ContractCenter+dir*(f.Pattern.Depth-.5f);
        var end=f.SaltChargeDestination;
        f.SaltChargeBlocked=Mathf.Abs(end.X)>=WorldArt.Limit||Mathf.Abs(end.Z)>=WorldArt.Limit||
            !ClearContractMovementSegment(f.SaltChargeOrigin,end);
    }

    static void CancelSaltJackalCharge(Foe f)
    {
        if(!f.SaltChargeActive)return;
        f.SaltChargeActive=f.SaltChargeBlocked=false;
        f.A.Dashing=false;
        f.A.LocalMotion=Vector3.Zero;
    }

    void TickSaltJackalCharge(Foe f,float dt)
    {
        if(!f.SaltChargeActive)return;
        var a=f.A;
        if(Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||contractEscort||writDuty!=null||
            f.SaltChargeBlocked)
        {
            // A new obstacle/session cannot cause the old endpoint snap.
            f.SaltChargeBlocked=true;
            a.Dashing=false;a.LocalMotion=Vector3.Zero;
            return;
        }
        // The first .45 s is still a visible stationary warning. Only the
        // final .35 s moves the actor toward the original fixed lane end.
        float t=Mathf.Clamp(1-f.Windup/.35f,0,1);
        var next=f.SaltChargeOrigin.Lerp(f.SaltChargeDestination,Mathf.SmoothStep(0,1,t));
        var start=a.Pos;
        if(!ClearContractMovementSegment(start,next))
        {
            f.SaltChargeBlocked=true;
            a.Dashing=false;a.LocalMotion=Vector3.Zero;
            return;
        }
        a.Pos=next;
        var velocity=(next-start)/dt;
        a.Dashing=velocity.LengthSquared()>.01f;
        a.LocalMotion=velocity.Rotated(Vector3.Up,-a.Root.Rotation.Y);
    }
}

using Godot;

namespace Adventure;

public partial class Expedition
{
    // Native original Q/Z direct route stalled at the outer palace tower.
    // The actual old grounded route from the south edge of the Ribs melody
    // post went west at z=-91.75, then down the original x=0 arch passage.
    // Only this tested approach corridor is guided. No geometry, physics,
    // pathfinding, movement, reward, save field or new destination.
    internal static bool PaleCourtGateGuideRequested=
        OS.GetCmdlineUserArgs().Contains("--pale-court-gate-guide");
    static readonly Vector3 PaleGateLane=new(0,0,-91.75f);
    static readonly Vector3 PaleGateThrough=new(0,0,-126);

    static PinApproach? PaleCourtGateRoute(Vector3 p,Vector3 goal,bool enabled,int realm,int visitStep,
        bool grounded,bool solo)
    {
        if(!enabled||realm!=2||visitStep!=2||!grounded||!solo||
            goal!=RealmVisits.For(2)[2].Point||Mathf.Abs(p.Y)>.14f)return null;
        // The native full path covered the narrow lateral lane from the
        // actual Ribs E radius, not the unverified area behind other ribs.
        if(p.X>1.05f&&p.X<=39.5f&&Mathf.Abs(p.Z-PaleGateLane.Z)<=.6f)
            return new(PaleGateLane,"West path · Main gate","Via main gate");
        // Existing broad arch and its centerline, no need to keep a waypoint
        // once inside the old passage. The final original point remains
        // authoritative for arrival and the rain song.
        if(Mathf.Abs(p.X)<=1.2f&&p.Z<=-90.9f&&p.Z>-125.3f)
            return new(PaleGateThrough,"Through the main gate","Via main gate");
        return null;
    }

    PinApproach? PaleCourtGateApproach(Vector3 goal)=>PaleCourtGateRoute(body.Position,goal,
        PaleCourtGateGuideRequested,j.Realm,j.RealmVisitStep(j.Realm),
        body.IsOnFloor()&&!Flying&&!AirWalking,
        !duel&&!inDojo&&!Online&&!OnlineBusy&&!PartyJoined&&!Guest);
}

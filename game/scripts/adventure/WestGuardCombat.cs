using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly WestGuardPlan westGuardPlan=new();
    bool WestSolo=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1;
    Foe? WestDefender=>foes.Find(f=>f.WorldId==6&&!f.Boss&&!f.FieldGuard&&f.ContractKind<0);
    int? WestGuardRead()=>WestSolo&&capture is {} run&&WestDefender is {Hp:>0}&&
        westGuardPlan.Active(time,run.Percent(0),run.Percent(1))?westGuardPlan.Ring:null;

    // Slot six remains the actual ordinary Sentry and is never respawned,
    // relocated instantly, healed or given a new attack. It simply walks
    // toward the chosen objective when it is not already resolving combat.
    bool TickWestDefense(Foe f,Vector3 sensed,bool aggro,float dt)
    {
        if(f.WorldId!=6||WestDefender!=f||WestGuardRead() is not int ring||
            f.Hp<=0||life<=0||f.Windup>0||f.CastUntil>time||f.Stun>0||f.Vertical!=0||
            f.A.Pos.Y>.3f||body.Position.DistanceTo(westPost)>20)return false;
        var actor=f.A;
        var playerDelta=Flat(sensed-actor.Pos);
        // Leave in-range attack, warning, guard/parry and existing recovery
        // behavior to the normal Sentry implementation. No dodge prediction.
        if(aggro&&playerDelta.Length()<EnemyRadius(f)-.4f&&Mathf.Abs(sensed.Y-actor.Pos.Y)<=2.25f)
            return false;
        var outward=Flat(westRings[ring]-westPost).Normalized();
        var station=westRings[ring]+outward;
        var delta=Flat(station-actor.Pos);
        var dir=delta.Normalized();
        bool walking=delta.LengthSquared()>.01f;
        // Match ordinary Sentry movement speed and collision path. Blocked
        // roads fall straight back to the existing combat/return behavior.
        if(walking&&!ClearTownPath(actor.Pos,actor.Pos+dir*.7f))return false;
        float speed=2.1f*EnemyProgress.Pursuit(f.WorldId,j.Realm,delta.Length(),VeteranHunt(f));
        float stride=walking?Mathf.Min(delta.Length(),speed*dt):0;
        actor.Pos+=dir*stride;
        f.Delay-=dt;
        actor.Dashing=false;
        var face=walking?dir:playerDelta.Normalized();
        if(!face.IsZeroApprox())actor.Root.Rotation=Vector3.Up*Facing(face);
        actor.LocalMotion=walking?(dir*(stride/dt)).Rotated(Vector3.Up,-actor.Root.Rotation.Y):Vector3.Zero;
        actor.Tag.Text=(walking?"REINFORCING ":"HOLDING ")+(ring==0?"NEAR":"FAR");
        actor.Pose(time,dt,walking);
        return true;
    }
}

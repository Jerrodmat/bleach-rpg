using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool RivalGroundCastAuthorized,RivalGroundReady;
        public Vector3? RivalGroundGoal;
    }

    internal static readonly bool RivalGroundAdvanceEnabled=
        OS.GetCmdlineUserArgs().Contains("--rival-ground-advance");

    // Sole actual empowered local rival, not generic melee, a guardian,
    // an airborne canto or an elective X challenge.
    bool RivalGroundOwner(Foe f)=>RivalGroundAdvanceEnabled&&f==invader&&f.WorldId==9&&RivalAirSolo(f)&&
        !Participating&&!Flying&&!AirWalking&&!WallRunning&&!InFlight&&body.IsOnFloor()&&
        !f.A.InAir&&!f.A.Flying&&!f.RivalAirApproach&&
        Mathf.Abs(f.A.Pos.Y-f.Home.Y)<.15f&&Mathf.Abs(body.Position.Y-f.A.Pos.Y)<.65f&&
        f.Stun<=0&&f.Vertical==0&&f.Hp>0&&life>0;

    // Called only by the genuine committed lane's old impact resolution,
    // after the old ClearEnemyCast, Hurt and miss/punish outcome. A cancelled
    // cast, a contested shot, or damage taken from another source cannot arm.
    void ArmRivalGroundAdvance(Foe f)
    {
        if(RivalGroundOwner(f)&&Engaged(f)&&f.NextCast>time+1&&ClearTownPath(f.A.Pos,body.Position))
            f.RivalGroundReady=true;
    }

    static void ClearRivalGroundAdvance(Foe f)
    {
        f.RivalGroundCastAuthorized=f.RivalGroundReady=false;
        if(f.RivalGroundGoal==null)return;
        f.RivalGroundGoal=null;
        f.A.Dashing=false;
        f.A.LocalMotion=Vector3.Zero;
    }

    // Guard the ordinary reaction/air/cast priorities before they can skip
    // this optional motor. In particular a light hit can start a real
    // reaction without clearing a warning; never resume stale ground motion.
    void CancelInvalidRivalGroundAdvance(Foe f)
    {
        if(f.RivalGroundCastAuthorized&&(!RivalGroundOwner(f)||!Engaged(f)))
            f.RivalGroundCastAuthorized=false;
        if(!f.RivalGroundReady&&f.RivalGroundGoal==null)return;
        if(!RivalGroundOwner(f)||!Engaged(f)||f.Windup>0||f.CastUntil>0||
            f.NextCast<=time||f.RivalGroundGoal!=null&&f.Delay>0)
            ClearRivalGroundAdvance(f);
    }

    // Runs behind the original recovery, aerial pursuit, ranged commitment,
    // and hypnosis/misdirection decisions. Owns only a visible fixed motor;
    // it never paints or resolves a hit, spends a turn or changes a clock.
    bool TickRivalGroundAdvance(Foe f,Vector3 sensed,bool aggro,float dt)
    {
        if(!f.RivalGroundReady&&f.RivalGroundGoal==null)return false;
        if(!RivalGroundOwner(f)||!aggro||!sensed.IsEqualApprox(body.Position))
        {ClearRivalGroundAdvance(f);return false;}
        if(f.Delay>0||f.RivalOpening)return false; // preserve actual old post-Cero recovery
        var a=f.A;
        var start=a.Pos;
        if(f.RivalGroundGoal is not Vector3 goal)
        {
            if(!f.RivalGroundReady)return false;
            // One attempt at the first ordinary post-recovery decision.
            // Range, geometry and current training deflection can reject it,
            // never store it for another attack or later arbitrary approach.
            f.RivalGroundReady=false;
            var delta=Flat(body.Position-start);
            float gap=delta.Length();
            if(gap is <6 or >8.2f||f.NextCast<=time+1)return false;
            goal=start+delta/gap*Mathf.Min(6,gap-2.2f);
            if(Mathf.Abs(goal.X)>=WorldArt.Limit||Mathf.Abs(goal.Z)>=WorldArt.Limit||
                !ClearPhysicalMovementSegment(start,goal))return false;
            f.RivalGroundGoal=goal;
            // Show the initiation before any actual displacement. The same
            // existing dash pose/visual pulse advertise motion, not damage.
            a.Root.Rotation=Vector3.Up*Facing(delta);
            a.Dashing=true;a.LocalMotion=Vector3.Zero;
            a.Tag.Text="SONÍDO · CLOSING";
            Pulse(start,.9f,new Color("ef477a"),.22f);
            f.Delay-=dt;
            a.Pose(time,dt,false);
            return true;
        }
        var next=start.MoveToward(goal,9*dt);
        if(!ClearPhysicalMovementSegment(start,next))
        {
            // Do not turn the rejected swept step into an unchecked
            // ordinary displacement in the same attempted motor tick.
            // Next ordinary tick retains its old movement/attack rules.
            ClearRivalGroundAdvance(f);
            f.Delay-=dt;
            a.Tag.Text=FoeName(f);
            a.Pose(time,dt,false);
            return true;
        }
        var motion=(next-start)/dt;
        a.Pos=next;
        a.Dashing=true;
        if(motion.LengthSquared()>.001f)a.Root.Rotation=Vector3.Up*Facing(motion);
        a.LocalMotion=motion.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        a.Tag.Text="SONÍDO · CLOSING";
        f.Delay-=dt;
        a.Pose(time,dt,motion.LengthSquared()>.001f);
        // The old melee acquisition may act on the next ordinary tick, not
        // on the motion's terminal tick. Normal readable Crescent retained.
        if(next.DistanceSquaredTo(goal)<.000001f)ClearRivalGroundAdvance(f);
        return true;
    }
}

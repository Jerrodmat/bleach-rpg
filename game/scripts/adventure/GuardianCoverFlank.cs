using Godot;

namespace Adventure;

public partial class Expedition
{
    // Cover is still safe. This is only one short grounded reposition
    // during the next ordinary decision of an already engaged local
    // guardian, not a new turn, attack, timer, or alternative hit test.
    bool GuardianCoverFlankOwner(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&!Participating&&
        f.Boss&&f.WorldId==7&&f.Hp>0&&life>0&&Engaged(f)&&f.Mind.Turns>0&&
        f.SignatureUntil==0&&f.Windup<=0&&f.CastUntil<=0&&f.Delay<=0&&
        f.OpenUntil<=time&&f.ParriedUntil<=time&&f.ChoirBreathUntil<=time&&f.MeleeClashRestUntil<=time&&
        !f.Repositioning&&f.Echo==null&&f.Notes==0&&body.IsOnFloor()&&!InFlight&&
        !f.A.InAir&&!f.A.Flying&&body.Position.Y<.8f&&f.A.Pos.Y<.8f;

    bool TickGuardianCoverFlank(Foe f,float dt)
    {
        if(!GuardianCoverFlankOwner(f))
        {
            f.CoverFlankGoal=null;
            return false;
        }
        var a=f.A;
        var start=a.Pos;
        if(f.CoverFlankGoal is not Vector3 goal)
        {
            if(f.CoverFlankAttempted)return false;
            f.CoverFlankAttempted=true;
            var forward=Flat(body.Position-start).Normalized();
            if(forward.IsZeroApprox())return false;
            var side=forward.Cross(Vector3.Up);
            float best=float.PositiveInfinity;
            Vector3? chosen=null;
            // Choose exactly one verified waypoint <=6m away. A wide or
            // awkward obstacle retains the old fallback. Do not plan a
            // chain of waypoints or repeatedly search while occluded.
            foreach(float across in new[]{2.5f,4f,5.5f})
            foreach(float ahead in new[]{0f,1.25f,2f})
            foreach(int sign in new[]{-1,1})
            {
                var candidate=start+side*(sign*across)+forward*ahead;
                float distance=start.DistanceSquaredTo(candidate);
                if(distance>36||distance>=best||
                    Mathf.Abs(candidate.X)>=WorldArt.Limit||Mathf.Abs(candidate.Z)>=WorldArt.Limit||
                    Flat(candidate-f.Home).LengthSquared()>72*72||
                    !ClearPhysicalMovementSegment(start,candidate)||!ClearTownPath(candidate,body.Position))continue;
                best=distance;chosen=candidate;
            }
            if(chosen is not Vector3 next)return false;
            goal=next;f.CoverFlankGoal=goal;
        }
        // If new cover or player displacement invalidates this one route,
        // stop trying until ordinary clear sight is genuinely recovered.
        if(!ClearTownPath(goal,body.Position)||start.DistanceSquaredTo(goal)<.0025f)
        {
            f.CoverFlankGoal=null;
            return false;
        }
        var end=start.MoveToward(goal,3.9f*dt); // original ordinary guardian walking pace
        if(!ClearPhysicalMovementSegment(start,end))
        {
            f.CoverFlankGoal=null;
            return false;
        }
        a.Pos=end;
        var velocity=(end-start)/dt;
        a.Dashing=false;
        a.Root.Rotation=Vector3.Up*Facing(Flat(velocity));
        a.LocalMotion=velocity.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        a.Tag.Text=j.BossName;
        f.Delay-=dt;
        a.Pose(time,dt,true);
        return true;
    }
}

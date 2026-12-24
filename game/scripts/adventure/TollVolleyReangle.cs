using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public int TollReangleSign;
        public Vector3? TollReangleGoal;
    }

    // Discrete preview opt-in. Party/online, unrelated guardians, early
    // phase, signature replies and aerial priority retain the old motor.
    internal static readonly bool TollVolleyReangleEnabled=
        OS.GetCmdlineUserArgs().Contains("--toll-volley-reangle");

    bool TollReangleOwner(Foe f)=>TollVolleyReangleEnabled&&
        !Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&!Participating&&
        j.Realm==0&&f==Guardian&&f.Boss&&f.Hp>0&&life>0&&Engaged(f)&&
        f.Hp<=SignatureProgress.Gate(f.Max)&&f.SignatureUntil==0&&
        f.Windup<=0&&f.CastUntil<=0&&!f.Repositioning&&f.Echo==null&&f.Notes==0&&
        body.IsOnFloor()&&!Flying&&!AirWalking&&!WallRunning&&!InFlight&&
        !f.A.InAir&&!f.A.Flying&&body.Position.Y<.8f&&f.A.Pos.Y<.8f;

    static void ClearTollVolleyReangle(Foe f)
    {
        f.TollReangleSign=0;
        if(f.TollReangleGoal==null)return;
        f.TollReangleGoal=null;
        f.A.LocalMotion=Vector3.Zero;
    }

    bool TollReangleRange(Foe f)
    {
        float gap=Flat(body.Position-f.A.Pos).Length();
        return gap is >=5.5f and <=13f;
    }

    // Witness only a genuine ordinary late-phase Threefold Volley miss
    // between two of its committed lanes. Not a miss at the line end,
    // cover, guard, parry, timed dodge or the signature's special reply.
    void WitnessTollVolleyReangle(Foe f,bool inMark,bool visible,bool reply,bool avoided)
    {
        ClearTollVolleyReangle(f);
        var attack=f.AttackPlan;
        if(!TollReangleOwner(f)||attack.Move!=GuardianMove.Volley||reply||inMark||!visible||!avoided||
            Released||guard||dodge>0||time<evadeUntil||counterTarget==f&&perfectUntil>time||
            !ClearTownPath(f.Takeoff,body.Position)||!TollReangleRange(f))return;
        var offset=body.Position-f.Mark;
        float across=offset.Dot(f.StrikeAxis.Cross(Vector3.Up));
        float abs=Mathf.Abs(across);
        if(abs<=attack.Width||abs>=GuardianAttack.Spacing-attack.Width||
            Mathf.Abs(offset.Dot(f.StrikeAxis))>attack.Depth||Mathf.Abs(offset.Y)>attack.Height)return;
        f.TollReangleSign=across>0?1:-1;
    }

    // The observed reply belongs ONLY to the original missed-Volley
    // recovery. A player closing, taking cover, hitting, releasing, or
    // exhausting the existing deadline cancels it rather than banking it.
    void CancelInvalidTollVolleyReangle(Foe f)
    {
        if(f.TollReangleSign==0&&f.TollReangleGoal==null)return;
        if(!TollReangleOwner(f)||!TollReangleRange(f)||Released||f.Mind.Blocking>=.45f||
            !ClearTownPath(f.A.Pos,body.Position)||f.Mind.Last!=GuardianMove.Volley||
            f.OpenUntil<=0||time>f.OpenUntil+.6f||f.Delay<=0)
            ClearTollVolleyReangle(f);
    }

    // Only the .6s already added after an avoided strike is available.
    // Full existing +20% damage window, original clocks and attack choice
    // stay untouched. No collision or damage; one fixed, readable step.
    bool TickTollVolleyReangle(Foe f,float dt,bool exposed,bool marking)
    {
        if(f.TollReangleSign==0&&f.TollReangleGoal==null)return false;
        if(exposed)return false;
        if(marking||f.Delay<=0||!TollReangleOwner(f)||!TollReangleRange(f)||
            Released||f.Mind.Blocking>=.45f||!ClearTownPath(f.A.Pos,body.Position))
        {
            ClearTollVolleyReangle(f);
            return false;
        }
        var a=f.A;
        var start=a.Pos;
        if(f.TollReangleGoal is not Vector3 goal)
        {
            if(f.TollReangleSign==0)return false;
            var side=f.StrikeAxis.Cross(Vector3.Up);
            if(side.IsZeroApprox()){ClearTollVolleyReangle(f);return false;}
            // Angle away from the observed safe lane, not a live aim or
            // a damaging rush. More room for the player to chase the bow.
            goal=start-side.Normalized()*(f.TollReangleSign*1.7f);
            f.TollReangleSign=0;
            if(Mathf.Abs(goal.X)>=WorldArt.Limit||Mathf.Abs(goal.Z)>=WorldArt.Limit||
                Flat(goal-f.Home).LengthSquared()>72*72||
                !ClearPhysicalMovementSegment(start,goal)||!ClearTownPath(goal,body.Position))
            {
                ClearTollVolleyReangle(f);
                return false;
            }
            f.TollReangleGoal=goal;
            a.Tag.Text="RE-ANGLE · CLOSE IN";
            a.LocalMotion=Vector3.Zero;
            a.Pose(time,dt,false); // one visible initiation before displacement
            return true;
        }
        var end=start.MoveToward(goal,4.6f*dt);
        if(!ClearTownPath(goal,body.Position)||!ClearPhysicalMovementSegment(start,end))
        {
            // No unsafe generic displacement in the same failed swept step.
            ClearTollVolleyReangle(f);
            a.Tag.Text=j.BossName;
            a.Pose(time,dt,false);
            return true;
        }
        var velocity=(end-start)/dt;
        a.Pos=end;
        a.LocalMotion=velocity.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        a.Tag.Text="RE-ANGLE · CLOSE IN";
        a.Pose(time,dt,velocity.LengthSquared()>.01f);
        if(end.DistanceSquaredTo(goal)<.000001f)ClearTollVolleyReangle(f);
        return true;
    }
}

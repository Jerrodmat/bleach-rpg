using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public ContractEnemy ContractStats;
        public ContractAttack Pattern;
        public Vector3 ContractCenter, LastCaster;
        public float ContractHeading, ResistLaunchUntil, LastCastAt, TetherUntil, ExposedUntil, LastImpact;
        public bool Broken, SecondBeat, TetherMuted, Exposed;
        public MeshInstance3D? Tether, TetherRange;
        public Node3D? Banner;
        public Vector3 Signal => Home + new Vector3(3, 0, 3);
    }

    static bool ContractThreat(Foe f, Vector3 point)
    {
        var d = (point - f.ContractCenter).Rotated(Vector3.Up, -f.ContractHeading);
        return f.Pattern.Contains(f.ContractKind, d.X, -d.Z, d.Y, f.Broken);
    }

    string? ContractThreatHint()
    {
        Foe? next = null;
        foreach (var f in foes)
            if (f.ContractKind >= 0 && f.Hp > 0 && f.Windup > 0 &&
                (next == null || f.Windup < next.Windup) && InsideAttack(f)) next = f;
        if (next == null) return null;
        var behind = camera.IsPositionBehind(next.A.Pos + Vector3.Up) ? "Behind you   ·   " : "";
        return $"{behind}{next.ContractStats.Name}   /   {ContractCall(next)}   {next.Windup:0.0} s";
    }

    static string ContractCall(Foe f) => f.ContractKind switch
    {
        3 or 7 when f.SecondBeat => "DODGE THE ECHO",
        7 when f.Broken => "BANNER DOWN",
        11 when f.Broken => "ENTER THE GAP",
        _ => f.Pattern.Call
    };

    Foe? TetherTarget(Foe moth)
    {
        if (moth.Hp <= 0 || moth.TetherMuted) return null;
        foreach (var ally in foes)
            if (ally.ContractKind >= 0 && ally != moth && ally.Hp > 0 &&
                ally.A.Pos.DistanceSquaredTo(moth.A.Pos) < 64 && ClearTownPath(ally.A.Pos, moth.A.Pos))
                return ally;
        return null;
    }

    int ContractDamage(Foe f, int dealt, Vector3 origin)
    {
        if (f.Exposed) dealt = (dealt * 5 + 2) / 4;
        if (f.ContractKind == 2 && f.Windup > 0 && time >= f.GuardBrokenUntil &&
            Flat(origin - f.A.Pos).Dot(Vector3.Forward.Rotated(Vector3.Up, f.ContractHeading)) > 0)
            dealt = (dealt + 1) / 2;
        foreach (var moth in foes)
            if (moth.ContractKind == 1 && TetherTarget(moth) == f) return (dealt * 3 + 2) / 4;
        return dealt;
    }

    void ContractHit(Foe f, int slot, bool heavy, Vector3 origin)
    {
        if (Guest || f.Hp <= 0) return;
        switch (f.ContractKind)
        {
            case 1:
                f.TetherUntil = time + 3;
                f.TetherMuted = true;
                break;
            case 4 or 9 when f.Windup > 0:
                ClearWarning(f);
                f.Delay = .95f;
                break;
            case 6:
                if (slot > 0) { f.LastCastAt = time; f.LastCaster = origin; }
                if (f.Windup > 0 && slot == 0 && heavy)
                {
                    ClearWarning(f);
                    ExposeContractFoe(f, 1.5f);
                }
                break;
            case 7 or 11 when heavy && f.Windup > 0 && !f.SecondBeat && !f.Broken:
                f.Broken = true;
                if (f.ContractKind == 11)
                {
                    f.ContractHeading = Facing(Flat(origin - f.ContractCenter));
                    UpdateContractPaint(f);
                }
                Pulse(f.A.Pos, 2.3f, cyan);
                syncWorldAt = 0;
                break;
        }
    }

    void ExposeContractFoe(Foe f, float duration)
    {
        f.Exposed = true;
        f.ExposedUntil = time + duration;
        f.Delay = duration;
        f.A.Slam();
        Pulse(f.A.Pos, 2.75f, cyan);
    }

    bool CanPaintContract(Foe f)
    {
        foreach (var other in foes)
        {
            if (other == f || other.ContractKind < 0) continue;
            if (other.Windup <= 0 && other.LastImpact <= 0) continue;
            float next = other.Windup > 0 ? other.Windup : other.LastImpact - time;
            if (!ContractAttack.CanOverlap(Mathf.Abs(next - f.ContractStats.Warning),
                f.ContractStats.Damage, other.ContractStats.Damage, f.ContractTier)) return false;
        }
        return true;
    }

    void StartContractAttack(Foe f, Vector3 target, bool second)
    {
        var p = f.A.Pos;
        var dir = Flat(target - p).Normalized();
        if (dir.IsZeroApprox()) dir = Vector3.Forward.Rotated(Vector3.Up, f.A.Root.Rotation.Y);
        f.ContractHeading = Facing(dir);
        f.A.Root.Rotation = Vector3.Up * f.ContractHeading;
        f.Broken = false;
        f.SecondBeat = second;
        // Start the line slightly behind the attacker so close counters still work.
        if (f.Pattern.Lane) f.ContractCenter = p + dir * (f.Pattern.Depth - .5f);
        else if (f.ContractKind is 6 or 9 or 10)
        {
            if (f.ContractKind == 6 && f.LastCastAt > 0 && time - f.LastCastAt <= 3 &&
                p.DistanceSquaredTo(f.LastCaster) <= 169) target = f.LastCaster;
            f.ContractCenter = Flat(target) + Vector3.Up * p.Y;
        }
        else f.ContractCenter = p;
        f.Windup = f.Duration = second ? .92f : f.ContractStats.Warning;
        f.Delay = .7f; // Recovery if cancelled by a launch, finisher, or clash.
        f.Ring = false;
        PaintContract(f);
        syncWorldAt = 0;
    }

    void StrikeContract(Foe f, Vector3 target)
    {
        // Snapshot the first tell before the follow-up acquires a new target.
        var from = f.A.Pos;
        var center = f.ContractCenter;
        var heading = f.ContractHeading;
        bool broken = f.Broken;
        bool Hits(Vector3 point) {
            var d = (point - center).Rotated(Vector3.Up, -heading);
            return f.Pattern.Contains(f.ContractKind, d.X, -d.Z, d.Y, broken) && ClearTownPath(from, point) &&
            point.DistanceSquaredTo(mentorPos) > 16 && !InsideRaid(point);
        }
        int damage = ContractAttack.Damage(f.ContractKind, f.ContractStats.Damage, f.SecondBeat);
        bool signal = f.ContractKind == 3 && !f.SecondBeat && from.DistanceSquaredTo(f.Signal) > 4 &&
            ContractThreat(f, f.Signal) &&
            ClearTownPath(f.A.Pos, f.Signal);
        f.LastImpact = time;
        ClearWarning(f);
        f.A.Swing = .34f;
        if (f.Pattern.Lane)
        {
            var dir = Vector3.Forward.Rotated(Vector3.Up, f.ContractHeading);
            var end = f.ContractCenter + dir * f.Pattern.Depth;
            Beam(f.A.Pos, end, ember, .15f);
            if (f.ContractKind is 0 or 3 or 8)
            {
                var destination = signal ? f.Signal : end - dir * .5f;
                if (Mathf.Abs(destination.X) < WorldArt.Limit && Mathf.Abs(destination.Z) < WorldArt.Limit &&
                    ClearTownPath(f.A.Pos, destination)) f.A.Pos = destination;
            }
        }
        else
        {
            Pulse(f.ContractCenter, f.Pattern.Width, ember);
            if (f.ContractKind == 10 && ClearTownPath(f.A.Pos, f.ContractCenter)) f.A.Pos = f.ContractCenter;
        }
        f.Delay = f.Pattern.Recovery;
        if (f.ContractTier == 100 && f.Hp*2 <= f.Max) f.Delay *= .7f;
        bool follow = f.ContractKind is 3 or 7 && !f.SecondBeat && !f.Broken && !signal;
        if (signal || f.Broken && f.ContractKind == 7 || f.ContractKind == 10)
            ExposeContractFoe(f, signal ? 3 : f.Pattern.Recovery);
        if (follow) StartContractAttack(f, target, true);

        // Apply a knockout last. Hurt may reset or remove this entire wave.
        bool launcher=f.ContractGuardian && !follow && !f.Exposed && !broken;
        if (Hits(body.Position)) LauncherHit(f,damage,launcher);
        if (!OnlineHost) return;
        long protectedAlly = ShelterAlly(f);
        foreach (var (id, member) in PartyMembers)
            if (id != 1 && id != protectedAlly && member.Hp > 0 && Hits(member.Position))
                HitPartyMember(id,member,f,damage,launcher);
    }

    void TickContractFoe(Foe f, float dt)
    {
        if (f.Hp <= 0) return;
        f.TetherMuted = time < f.TetherUntil;
        f.Exposed = time < f.ExposedUntil;
        UpdateContractStyle(f);
        // Bind and pull effects should cancel paint rather than freeze a hit
        // and let it resolve simultaneously with a partner's scheduled swing.
        if (f.Windup > 0 && f.Stun > 0) ClearWarning(f);
        if (TickReaction(f, dt)) return;
        var a = f.A;
        a.LocalMotion = Vector3.Zero;
        var sensed = TrainingTarget(f);
        bool aggro = Engaged(f);
        if (OnlineHost) sensed = HuntTarget(f, sensed, ref aggro);
        if (aggro && !ClearTownPath(a.Pos, sensed)) aggro = false;
        if (f.Windup > 0)
        {
            f.Windup -= dt;
            if (f.Windup <= 0) { StrikeContract(f, sensed); return; }
            UpdateContractPaint(f);
            a.Pose(time, dt, false);
            return;
        }
        if (f.ContractGuardian && !f.Exposed && PursueInAir(f,sensed,aggro,dt,3)) return;
        f.Delay -= dt;
        if (f.Exposed) { a.Pose(time, dt, false); return; }
        var delta = Flat((aggro ? sensed : f.Home) - a.Pos);
        var gap = delta.Length();
        var forward = delta.Normalized();
        if (gap > .05f) a.Root.Rotation = Vector3.Up * Facing(forward);
        if (aggro && gap <= f.Pattern.Reach && Mathf.Abs(sensed.Y - a.Pos.Y) < 2.25f &&
            f.Delay <= 0 && CanPaintContract(f))
        {
            StartContractAttack(f, sensed, false);
            a.Pose(time, dt, false);
            return;
        }
        float stride = f.ContractKind is 0 or 8 ? 4.7f : 3.4f;
        // Once wounded, a champion can run down a backpedalling marksman.
        // Return to the usual approach before a telegraph can begin.
        if(aggro && f.Hp<f.Max && gap>f.Pattern.Reach+2 && (f.ContractGuardian||f.ContractElite))
            stride=f.ContractGuardian?7.8f:6.2f;
        var motion = gap > (aggro ? f.Pattern.Reach * .8f : .2f) ? forward * stride : Vector3.Zero;
        // Let the waiting jackal flank instead of stacking on its partner.
        if (aggro && f.ContractKind == 8 && gap < 6 && f.Delay <= 0)
            motion = forward.Cross(Vector3.Up) * (f.WorldId % 2 == 0 ? 3 : -3);
        if (motion != Vector3.Zero && ClearTownPath(a.Pos, a.Pos + motion.Normalized() * .6f))
        {
            var p = a.Pos + motion * dt;
            a.Pos = new(Mathf.Clamp(p.X, -WorldArt.Limit, WorldArt.Limit), p.Y,
                Mathf.Clamp(p.Z, -WorldArt.Limit, WorldArt.Limit));
            a.LocalMotion = motion.Rotated(Vector3.Up, -a.Root.Rotation.Y);
        }
        a.Pose(time, dt, a.LocalMotion.LengthSquared() > .01f);
    }
}

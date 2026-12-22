namespace BleachRpg.Core.Combat;

public enum ClashContactOutcome
{
    PendingGraceBuffer,
    ImmediateHit,
    DeflectAdvantage,
    MicroSparkDeflect,
    SwordClashStarted,
    EscapedWithZanzo
}

public enum BeatRating
{
    MissOrSpamLockout,
    Good,
    Perfect
}

public enum ClashWinner
{
    InProgress,
    FighterA,
    FighterB,
    DrawNeutralReset
}

public sealed class PendingMeleeHit
{
    public required string AttackerId { get; init; }
    public required string DefenderId { get; init; }
    public required float RawDamage { get; init; }
    public required float PostureDamage { get; init; }
    public required int AttackerWeightTier { get; init; }
    public required float AttackerReiatsuGrade { get; init; }
    public required int ResolveAtTick { get; init; }
}

/// <summary>
/// Anti-macro 3-Beat Blade-Lock Tempo Duel (2.2s = 132 ticks).
/// Replaces button mashing with server-seeded rhythmic converging rings + Tactical Reiatsu Surge.
/// </summary>
public sealed class SwordClashSession
{
    public const int TotalDurationTicks = 132;  // 2.2s @ 60Hz
    public const int HitstopTicks = 5;          // 83ms synced lock-in
    public const int PerfectWindowTicks = 4;    // ~67ms
    public const int GoodWindowTicks = 7;       // ~117ms
    public const int SpamLockoutTicks = 15;     // 250ms lockout defeats turbo macros

    public string ClashId { get; }
    public string FighterAId { get; }
    public string FighterBId { get; }
    public int StartTick { get; }
    public IReadOnlyList<int> BeatTicks { get; }

    public float MomentumA { get; private set; }
    public float MomentumB { get; private set; }
    public bool CoopAssistApplied { get; private set; }
    public ClashWinner Winner { get; private set; } = ClashWinner.InProgress;

    private int _lockoutUntilTickA;
    private int _lockoutUntilTickB;
    private readonly HashSet<int> _scoredBeatsA = new();
    private readonly HashSet<int> _scoredBeatsB = new();

    public SwordClashSession(string clashId, string fighterAId, string fighterBId, int startTick, int[]? customBeatOffsets = null)
    {
        ClashId = clashId;
        FighterAId = fighterAId;
        FighterBId = fighterBId;
        StartTick = startTick;
        int[] offsets = customBeatOffsets ?? new[] { 33, 76, 108 }; // ~0.55s, 1.27s, 1.80s
        BeatTicks = offsets.Select(o => startTick + o).ToArray();
    }

    public BeatRating SubmitTimingInput(
        string fighterId,
        int serverTick,
        AbilitySystemComponent fighterAsc,
        bool useReiatsuSurge = false)
    {
        if (Winner != ClashWinner.InProgress)
            return BeatRating.MissOrSpamLockout;

        bool isA = string.Equals(fighterId, FighterAId, StringComparison.Ordinal);
        bool isB = string.Equals(fighterId, FighterBId, StringComparison.Ordinal);
        if (!isA && !isB) return BeatRating.MissOrSpamLockout;

        ref int lockoutTick = ref (isA ? ref _lockoutUntilTickA : ref _lockoutUntilTickB);
        HashSet<int> scored = isA ? _scoredBeatsA : _scoredBeatsB;

        if (serverTick < lockoutTick)
            return BeatRating.MissOrSpamLockout;

        // Tactical Reiatsu Surge: burn 15% current Reiatsu to widen Perfect window by 30% & +25% push
        float surgePushMult = 1.0f;
        int perfectWindow = PerfectWindowTicks;
        if (useReiatsuSurge)
        {
            float currentReiatsu = fighterAsc.Attributes.GetCurrent(AttributeId.Reiatsu);
            float burn = currentReiatsu * 0.15f;
            if (burn >= 5f)
            {
                fighterAsc.Attributes.ModifyBase(AttributeId.Reiatsu, -burn);
                perfectWindow = (int)MathF.Ceiling(PerfectWindowTicks * 1.30f);
                surgePushMult = 1.25f;
            }
        }

        int nearestIndex = -1;
        int nearestDelta = int.MaxValue;
        for (int i = 0; i < BeatTicks.Count; i++)
        {
            if (scored.Contains(i)) continue;
            int delta = Math.Abs(serverTick - BeatTicks[i]);
            if (delta < nearestDelta)
            {
                nearestDelta = delta;
                nearestIndex = i;
            }
        }

        if (nearestIndex < 0 || nearestDelta > GoodWindowTicks)
        {
            lockoutTick = serverTick + SpamLockoutTicks;
            return BeatRating.MissOrSpamLockout;
        }

        scored.Add(nearestIndex);
        float poise = fighterAsc.Attributes.GetCurrent(AttributeId.ClashPoise);

        if (nearestDelta <= perfectWindow)
        {
            AddMomentum(isA, 35f * poise * surgePushMult);
            return BeatRating.Perfect;
        }

        AddMomentum(isA, 20f * poise * surgePushMult);
        return BeatRating.Good;
    }

    /// <summary>
    /// Co-op Synergy: a teammate landing a timed Kido/Cero/Arrow during a Boss Sword Clash
    /// injects bonus momentum to shatter the boss's posture meter!
    /// </summary>
    public void ApplyCoopAssist(string assistedFighterId, float bonusMomentum = 30f)
    {
        if (Winner != ClashWinner.InProgress || CoopAssistApplied) return;
        CoopAssistApplied = true;
        bool isA = string.Equals(assistedFighterId, FighterAId, StringComparison.Ordinal);
        AddMomentum(isA, bonusMomentum);
    }

    public ClashWinner EvaluateAtTick(int serverTick)
    {
        if (Winner != ClashWinner.InProgress)
            return Winner;

        if (serverTick < StartTick + TotalDurationTicks)
            return ClashWinner.InProgress;

        float total = MathF.Max(1f, MomentumA + MomentumB);
        float diffRatio = MathF.Abs(MomentumA - MomentumB) / total;

        Winner = diffRatio <= 0.10f
            ? ClashWinner.DrawNeutralReset
            : (MomentumA > MomentumB ? ClashWinner.FighterA : ClashWinner.FighterB);

        return Winner;
    }

    private void AddMomentum(bool isA, float amount)
    {
        if (isA) MomentumA += amount;
        else MomentumB += amount;
    }
}

/// <summary>
/// Server-authoritative 1D Beam Clash Tug-of-War entity (4.0s = 240 ticks).
/// Progress in [-1.0, +1.0]: +1.0 = Caster A wins, -1.0 = Caster B wins.
/// Supports continuous Reiatsu Pour, timed Resonance Pulses, 70% external DR,
/// and Co-op Raid Ally Beam Lock-on (+35% diminishing assist).
/// </summary>
public sealed class BeamClashEntity
{
    public const int MaxDurationTicks = 240; // 4.0s @ 60Hz
    public const float ExternalDamageReduction = 0.70f;

    public string ClashId { get; }
    public string CasterAId { get; }
    public string CasterBId { get; }
    public int StartTick { get; }
    public float Progress { get; private set; } // [-1.0, +1.0]
    public float Velocity { get; private set; }
    public ClashWinner Winner { get; private set; } = ClashWinner.InProgress;

    private readonly HashSet<string> _alliesA = new(StringComparer.Ordinal);
    private readonly HashSet<string> _alliesB = new(StringComparer.Ordinal);

    public BeamClashEntity(string clashId, string casterAId, string casterBId, int startTick, float initialBias = 0f)
    {
        ClashId = clashId;
        CasterAId = casterAId;
        CasterBId = casterBId;
        StartTick = startTick;
        Progress = Math.Clamp(initialBias, -0.35f, 0.35f);
    }

    public bool JoinBeamAssist(string allyId, bool sideA)
    {
        if (Winner != ClashWinner.InProgress) return false;
        return sideA ? _alliesA.Add(allyId) : _alliesB.Add(allyId);
    }

    public void TriggerResonancePulse(bool sideA, float pulseStrength = 0.14f)
    {
        if (Winner != ClashWinner.InProgress) return;
        Progress = Math.Clamp(Progress + (sideA ? pulseStrength : -pulseStrength), -1f, 1f);
        CheckThreshold();
    }

    public ClashWinner StepTick(
        int serverTick,
        AbilitySystemComponent ascA,
        AbilitySystemComponent ascB,
        bool pourA,
        bool pourB)
    {
        if (Winner != ClashWinner.InProgress)
            return Winner;

        float dt = CombatStateMachine.TickDeltaSeconds;
        float pushA = ComputePower(ascA, pourA, _alliesA.Count, dt);
        float pushB = ComputePower(ascB, pourB, _alliesB.Count, dt);

        Velocity = (pushA - pushB) * 0.008f;
        Progress = Math.Clamp(Progress + Velocity * dt, -1f, 1f);

        CheckThreshold();
        if (Winner == ClashWinner.InProgress && serverTick >= StartTick + MaxDurationTicks)
        {
            Winner = MathF.Abs(Progress) < 0.05f
                ? ClashWinner.DrawNeutralReset
                : (Progress > 0f ? ClashWinner.FighterA : ClashWinner.FighterB);
        }

        return Winner;
    }

    private static float ComputePower(AbilitySystemComponent asc, bool pouring, int allyCount, float dt)
    {
        float basePower = 50f + asc.Attributes.GetCurrent(AttributeId.ReiatsuGrade) * 0.8f
                        + asc.Attributes.GetCurrent(AttributeId.PillarArts) * 0.5f;

        if (pouring && asc.Attributes.GetCurrent(AttributeId.Reiatsu) > 1f)
        {
            asc.Attributes.ModifyBase(AttributeId.Reiatsu, -14f * dt);
            basePower *= 1.45f;
        }

        // Diminishing co-op beam assist (+35% first ally, +20% second, +10% additional)
        float assistMult = 1f;
        for (int i = 0; i < allyCount; i++)
            assistMult += i == 0 ? 0.35f : (i == 1 ? 0.20f : 0.10f);

        return basePower * assistMult;
    }

    private void CheckThreshold()
    {
        if (Progress >= 1f) Winner = ClashWinner.FighterA;
        else if (Progress <= -1f) Winner = ClashWinner.FighterB;
    }
}

/// <summary>
/// Server-authoritative Sword Clash & Grace-Buffer Arbiter.
/// Implements:
/// - Bounded RTT Grace Buffer: clamp(ceil(rttMs / 2 / 16.67) + 2, 2, 5) ticks (33-83ms cap)
/// - Anti-spam Clash ICD (7s = 420 ticks -> 0.12s Micro-Spark Deflect)
/// - "Favor the Escaper" Shunpo/Sonido Zanzo cancellation
/// </summary>
public sealed class ClashArbiter
{
    public const int ClashAntiSpamIcdTicks = 420; // 7 seconds @ 60Hz

    private readonly Dictionary<string, PendingMeleeHit> _pendingHitsByDefender = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _clashIcdUntilTick = new(StringComparer.Ordinal);

    public static int ComputeGraceTicks(float defenderRttMs)
    {
        int oneWayTicks = (int)MathF.Ceiling((defenderRttMs * 0.5f) / 16.67f);
        return Math.Clamp(oneWayTicks + 2, 2, 5); // 33ms min, 83ms max cap
    }

    public ClashContactOutcome EvaluateMeleeOverlap(
        int serverTick,
        AbilitySystemComponent attacker,
        AbilitySystemComponent defender,
        float rawDamage,
        float postureDamage,
        int attackerWeightTier,
        float defenderRttMs,
        out SwordClashSession? startedSession)
    {
        startedSession = null;

        // Case 1: Defender is already in Active/Parry (or was within 6-tick ring buffer)
        if (defender.CombatFsm.WasClashEligibleWithin(6, out CombatStateSnapshot defSnap))
        {
            return ResolveWeightAndStartClash(
                serverTick, attacker, defender, attackerWeightTier, defSnap.ClashWeightTier, out startedSession);
        }

        // Case 2: Defender is stunned, guard-broken, or mid-recovery -> immediate hit
        if (defender.CombatFsm.State is CombatState.HitstunStagger
            or CombatState.GuardBroken
            or CombatState.AttackRecovery
            or CombatState.DownedExecutable)
        {
            return ClashContactOutcome.ImmediateHit;
        }

        // Case 3: Defender is clash/escape eligible -> hold in bounded Server Grace Buffer
        int graceTicks = ComputeGraceTicks(defenderRttMs);
        _pendingHitsByDefender[defender.OwnerId] = new PendingMeleeHit
        {
            AttackerId = attacker.OwnerId,
            DefenderId = defender.OwnerId,
            RawDamage = rawDamage,
            PostureDamage = postureDamage,
            AttackerWeightTier = attackerWeightTier,
            AttackerReiatsuGrade = attacker.Attributes.GetCurrent(AttributeId.ReiatsuGrade),
            ResolveAtTick = serverTick + graceTicks
        };

        return ClashContactOutcome.PendingGraceBuffer;
    }

    /// <summary>
    /// Called when defender's Attack/Parry arrives during their grace buffer.
    /// Cancels PendingHit and promotes directly into a synced SwordClashSession!
    /// </summary>
    public ClashContactOutcome TryUpgradePendingHitToClash(
        int serverTick,
        AbilitySystemComponent attacker,
        AbilitySystemComponent defender,
        int defenderWeightTier,
        out SwordClashSession? startedSession)
    {
        startedSession = null;
        if (!_pendingHitsByDefender.TryGetValue(defender.OwnerId, out PendingMeleeHit? pending))
            return ClashContactOutcome.ImmediateHit;

        if (serverTick > pending.ResolveAtTick)
            return ClashContactOutcome.ImmediateHit;

        _pendingHitsByDefender.Remove(defender.OwnerId);
        return ResolveWeightAndStartClash(
            serverTick, attacker, defender, pending.AttackerWeightTier, defenderWeightTier, out startedSession);
    }

    /// <summary>
    /// Overwatch-style "Favor the Escaper": a Blink (Shunpo / Sonido / Hirenkyaku) arriving
    /// during the grace window cancels the pending strike and leaves a Zanzo afterimage!
    /// </summary>
    public bool TryCancelPendingHitWithBlink(int serverTick, string defenderId)
    {
        if (!_pendingHitsByDefender.TryGetValue(defenderId, out PendingMeleeHit? pending))
            return false;

        if (serverTick > pending.ResolveAtTick)
            return false;

        _pendingHitsByDefender.Remove(defenderId);
        return true;
    }

    public List<PendingMeleeHit> PopExpiredPendingHits(int serverTick)
    {
        List<PendingMeleeHit> expired = new();
        List<string> keys = new();

        foreach ((string defenderId, PendingMeleeHit hit) in _pendingHitsByDefender)
        {
            if (serverTick >= hit.ResolveAtTick)
            {
                expired.Add(hit);
                keys.Add(defenderId);
            }
        }

        foreach (string key in keys)
            _pendingHitsByDefender.Remove(key);

        return expired;
    }

    private ClashContactOutcome ResolveWeightAndStartClash(
        int serverTick,
        AbilitySystemComponent attacker,
        AbilitySystemComponent defender,
        int attackerWeight,
        int defenderWeight,
        out SwordClashSession? startedSession)
    {
        startedSession = null;

        // Weight asymmetry: Tier 2/3 beats Tier 1 via Deflect Advantage (no cheese light-spam lock)
        if (attackerWeight > defenderWeight)
            return ClashContactOutcome.DeflectAdvantage;

        string pairKey = MakePairKey(attacker.OwnerId, defender.OwnerId);
        if (_clashIcdUntilTick.TryGetValue(pairKey, out int icdUntil) && serverTick < icdUntil)
        {
            attacker.CombatFsm.ApplyHitstop(4);
            defender.CombatFsm.ApplyHitstop(4);
            return ClashContactOutcome.MicroSparkDeflect;
        }

        _clashIcdUntilTick[pairKey] = serverTick + ClashAntiSpamIcdTicks;
        attacker.CombatFsm.EnterSwordClashLock(SwordClashSession.HitstopTicks);
        defender.CombatFsm.EnterSwordClashLock(SwordClashSession.HitstopTicks);

        startedSession = new SwordClashSession(
            $"clash_{serverTick}_{pairKey}",
            attacker.OwnerId,
            defender.OwnerId,
            serverTick);

        return ClashContactOutcome.SwordClashStarted;
    }

    private static string MakePairKey(string a, string b) =>
        string.CompareOrdinal(a, b) <= 0 ? $"{a}:{b}" : $"{b}:{a}";
}

namespace BleachRpg.Core.Combat;

public enum CombatState
{
    Neutral,
    AttackWindup,
    AttackActive,
    AttackRecovery,
    ChantingCharging,
    Guarding,
    BlinkDash,
    HitstunStagger,
    GuardBroken,
    ClashSwordLock,
    ClashBeamStruggle,
    BanishedPhased,
    DownedExecutable
}

public enum BufferedInputKind
{
    None,
    LightAttack,
    HeavyAttack,
    GuardParry,
    BlinkDash,
    OverlayCancel,
    AbilitySlot
}

public readonly record struct BufferedInput(
    BufferedInputKind Kind,
    int ExpiresAtTick,
    string? AbilityId = null);

public readonly record struct CombatStateSnapshot(
    int Tick,
    CombatState State,
    int StateTicksElapsed,
    string? ActiveAbilityId,
    int ClashWeightTier,
    bool IsPerfectParryWindow);

/// <summary>
/// Deterministic 60Hz (16.67ms/tick) Combat State Machine.
/// - Actor-local Hitstop freezes combat timing without pausing the network/physics loop.
/// - 130ms (8-tick) Input Buffer ensures responsive cancels under MMO latency.
/// - 180ms (11-tick) Perfect Parry window on Guard start.
/// - 250ms (15-tick) Historical State Ring Buffer powers server clash validation.
/// </summary>
public sealed class CombatStateMachine
{
    public const int TickRateHz = 60;
    public const float TickDeltaSeconds = 1.0f / TickRateHz;
    public const int InputBufferTicks = 8;        // ~133ms
    public const int PerfectParryTicks = 11;      // ~183ms
    public const int HistoryCapacityTicks = 15;   // 250ms ring buffer
    public const int DefaultGuardBreakTicks = 72; // 1.2s heavy punish window

    private readonly CombatStateSnapshot[] _history = new CombatStateSnapshot[HistoryCapacityTicks];
    private int _historyCount;
    private int _historyHead;

    private int _windupTicks;
    private int _activeTicks;
    private int _recoveryTicks;
    private int _cancelableRecoveryTick;
    private int _durationTicks;

    public int CurrentTick { get; private set; }
    public CombatState State { get; private set; } = CombatState.Neutral;
    public int StateTicksElapsed { get; private set; }
    public int HitstopTicksRemaining { get; private set; }
    public string? ActiveAbilityId { get; private set; }
    public int ActiveClashWeightTier { get; private set; }
    public BufferedInput PendingInput { get; private set; } = new(BufferedInputKind.None, 0);

    public bool IsInHitstop => HitstopTicksRemaining > 0;
    public bool IsPerfectParryActive => State == CombatState.Guarding && StateTicksElapsed <= PerfectParryTicks;
    public bool IsRecoveryCancelOpen =>
        State == CombatState.AttackRecovery && StateTicksElapsed >= _cancelableRecoveryTick;

    public event Action<CombatState, CombatState>? OnStateChanged;

    public void ApplyHitstop(int ticks)
    {
        if (ticks > HitstopTicksRemaining)
            HitstopTicksRemaining = ticks;
    }

    public void BufferInput(BufferedInputKind kind, string? abilityId = null)
    {
        PendingInput = new BufferedInput(kind, CurrentTick + InputBufferTicks, abilityId);
    }

    public BufferedInput ConsumeBufferedInput()
    {
        if (PendingInput.Kind == BufferedInputKind.None || CurrentTick > PendingInput.ExpiresAtTick)
        {
            PendingInput = new BufferedInput(BufferedInputKind.None, 0);
            return PendingInput;
        }

        BufferedInput result = PendingInput;
        PendingInput = new BufferedInput(BufferedInputKind.None, 0);
        return result;
    }

    public void StartAttack(string abilityId, int windupTicks, int activeTicks, int recoveryTicks, int cancelableRecoveryTick, int clashWeightTier = 1)
    {
        ActiveAbilityId = abilityId;
        ActiveClashWeightTier = clashWeightTier;
        _windupTicks = Math.Max(1, windupTicks);
        _activeTicks = Math.Max(1, activeTicks);
        _recoveryTicks = Math.Max(1, recoveryTicks);
        _cancelableRecoveryTick = Math.Clamp(cancelableRecoveryTick, 0, _recoveryTicks);
        TransitionTo(CombatState.AttackWindup);
    }

    public void StartChanting(string abilityId)
    {
        ActiveAbilityId = abilityId;
        ActiveClashWeightTier = 0;
        TransitionTo(CombatState.ChantingCharging);
    }

    public void StartGuard()
    {
        ActiveAbilityId = null;
        ActiveClashWeightTier = 1;
        TransitionTo(CombatState.Guarding);
    }

    public void StopGuard()
    {
        if (State == CombatState.Guarding)
            ReturnToNeutral();
    }

    public void StartBlinkDash(string abilityId, int dashTicks = 10)
    {
        ActiveAbilityId = abilityId;
        ActiveClashWeightTier = 0;
        _durationTicks = Math.Max(1, dashTicks);
        TransitionTo(CombatState.BlinkDash);
    }

    public void EnterHitstun(int ticks)
    {
        ActiveAbilityId = null;
        ActiveClashWeightTier = 0;
        _durationTicks = Math.Max(1, ticks);
        TransitionTo(CombatState.HitstunStagger);
    }

    public void EnterGuardBroken(int ticks = DefaultGuardBreakTicks)
    {
        ActiveAbilityId = null;
        ActiveClashWeightTier = 0;
        _durationTicks = Math.Max(1, ticks);
        TransitionTo(CombatState.GuardBroken);
    }

    public void EnterSwordClashLock(int hitstopTicks = 5)
    {
        ApplyHitstop(hitstopTicks);
        TransitionTo(CombatState.ClashSwordLock);
    }

    public void EnterBeamStruggle()
    {
        TransitionTo(CombatState.ClashBeamStruggle);
    }

    public void EnterBanished(int durationTicks)
    {
        ActiveAbilityId = null;
        _durationTicks = Math.Max(1, durationTicks);
        TransitionTo(CombatState.BanishedPhased);
    }

    public void EnterDowned()
    {
        ActiveAbilityId = null;
        TransitionTo(CombatState.DownedExecutable);
    }

    public void ReturnToNeutral()
    {
        ActiveAbilityId = null;
        ActiveClashWeightTier = 0;
        TransitionTo(CombatState.Neutral);
    }

    public void StepTick(GameplayTagContainer? tags = null)
    {
        CurrentTick++;
        RecordSnapshot();

        // Expire stale buffered inputs
        if (PendingInput.Kind != BufferedInputKind.None && CurrentTick > PendingInput.ExpiresAtTick)
            PendingInput = new BufferedInput(BufferedInputKind.None, 0);

        // Actor-local hitstop pauses combat FSM progression while keeping input buffer live.
        if (HitstopTicksRemaining > 0)
        {
            HitstopTicksRemaining--;
            SyncStateTags(tags);
            return;
        }

        StateTicksElapsed++;

        switch (State)
        {
            case CombatState.AttackWindup:
                if (StateTicksElapsed >= _windupTicks)
                    TransitionTo(CombatState.AttackActive);
                break;

            case CombatState.AttackActive:
                if (StateTicksElapsed >= _activeTicks)
                    TransitionTo(CombatState.AttackRecovery);
                break;

            case CombatState.AttackRecovery:
                if (StateTicksElapsed >= _recoveryTicks)
                    ReturnToNeutral();
                break;

            case CombatState.BlinkDash:
            case CombatState.HitstunStagger:
            case CombatState.GuardBroken:
            case CombatState.BanishedPhased:
                if (StateTicksElapsed >= _durationTicks)
                    ReturnToNeutral();
                break;
        }

        SyncStateTags(tags);
    }

    /// <summary>
    /// Checks whether this fighter was in a clash-eligible state (AttackActive or PerfectParry)
    /// within the last <paramref name="lookbackTicks"/> ticks.
    /// </summary>
    public bool WasClashEligibleWithin(int lookbackTicks, out CombatStateSnapshot matchedSnapshot)
    {
        int checkCount = Math.Min(_historyCount, Math.Max(1, lookbackTicks));
        for (int i = 0; i < checkCount; i++)
        {
            int idx = (_historyHead - 1 - i + HistoryCapacityTicks) % HistoryCapacityTicks;
            CombatStateSnapshot snap = _history[idx];
            if (snap.State == CombatState.AttackActive || snap.IsPerfectParryWindow)
            {
                matchedSnapshot = snap;
                return true;
            }
        }

        matchedSnapshot = default;
        return false;
    }

    public void SyncStateTags(GameplayTagContainer? tags)
    {
        if (tags is null) return;

        tags.RemoveAllMatching("State.Combat");

        switch (State)
        {
            case CombatState.AttackWindup:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatWindup);
                break;
            case CombatState.AttackActive:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatActive);
                break;
            case CombatState.AttackRecovery:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatRecovery);
                break;
            case CombatState.ChantingCharging:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatChanting);
                break;
            case CombatState.Guarding:
                tags.AddTag(CoreTags.StateCombatGuarding);
                break;
            case CombatState.BlinkDash:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatBlink);
                break;
            case CombatState.HitstunStagger:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatHitstun);
                break;
            case CombatState.GuardBroken:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatGuardBroken);
                break;
            case CombatState.ClashSwordLock:
            case CombatState.ClashBeamStruggle:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatClashing);
                break;
            case CombatState.BanishedPhased:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatBanished);
                break;
            case CombatState.DownedExecutable:
                tags.AddTag(CoreTags.StateCombatBusy);
                tags.AddTag(CoreTags.StateCombatDowned);
                break;
        }
    }

    private void TransitionTo(CombatState next)
    {
        CombatState prev = State;
        State = next;
        StateTicksElapsed = 0;
        if (prev != next)
            OnStateChanged?.Invoke(prev, next);
    }

    private void RecordSnapshot()
    {
        _history[_historyHead] = new CombatStateSnapshot(
            CurrentTick,
            State,
            StateTicksElapsed,
            ActiveAbilityId,
            ActiveClashWeightTier,
            IsPerfectParryActive);

        _historyHead = (_historyHead + 1) % HistoryCapacityTicks;
        if (_historyCount < HistoryCapacityTicks)
            _historyCount++;
    }
}

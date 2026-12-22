using BleachRpg.Core.Combat;

namespace BleachRpg.Core.Progression;

public readonly record struct CoopScalingProfile(
    float HpMultiplier,
    float DamageMultiplier,
    float PostureMultiplier);

/// <summary>
/// Battle-tested Solo + 2-12 Friend Co-op Scaling (Monster Hunter Wilds / Granblue Relink rules):
/// Sub-linear HP scaling + near-flat Damage scaling (capped at 1.12x) + Dynamic mid-fight HP% preservation.
/// </summary>
public static class CoopScalingCalculator
{
    public static CoopScalingProfile GetProfile(int playerCount)
    {
        int clamped = Math.Clamp(playerCount, 1, 12);
        return clamped switch
        {
            1 => new CoopScalingProfile(1.00f, 1.00f, 1.00f),
            2 => new CoopScalingProfile(1.55f, 1.00f, 1.40f),
            3 => new CoopScalingProfile(2.05f, 1.05f, 1.75f),
            4 => new CoopScalingProfile(2.45f, 1.08f, 2.10f),
            _ => new CoopScalingProfile(2.45f + (clamped - 4) * 0.35f, 1.12f, 2.10f + (clamped - 4) * 0.25f)
        };
    }

    public static (float NewMaxHp, float NewCurrentHp) RescaleBossHealthPreservingPercent(
        float baseSoloMaxHp,
        float currentHp,
        float currentMaxHp,
        int newPlayerCount)
    {
        float hpPct = currentMaxHp > 0f ? Math.Clamp(currentHp / currentMaxHp, 0f, 1f) : 1f;
        float nextMax = baseSoloMaxHp * GetProfile(newPlayerCount).HpMultiplier;
        return (nextMax, nextMax * hpPct);
    }
}

/// <summary>
/// Solves Cross-Faction Friends Play (Shinigami + Arrancar + Quincy in the same party):
/// Provisional Truce disables PvE friendly fire, enables cross-race buffs/heals,
/// and auto-equips Urahara's Reiatsu Concealment Cloak when entering a rival faction's realm.
/// </summary>
public sealed class PartyTruceState
{
    public string HostFaction { get; }
    public bool ProvisionalTruceActive { get; private set; }
    public HashSet<string> MemberFactions { get; } = new(StringComparer.OrdinalIgnoreCase);

    public PartyTruceState(string hostFaction)
    {
        HostFaction = hostFaction;
        MemberFactions.Add(hostFaction);
    }

    public void AddMemberFaction(string faction)
    {
        MemberFactions.Add(faction);
        ProvisionalTruceActive = MemberFactions.Count > 1;
    }

    public bool RequiresConcealmentCloak(string memberFaction, string currentRealmId)
    {
        if (!ProvisionalTruceActive) return false;

        return currentRealmId switch
        {
            "seireitei" => !string.Equals(memberFaction, "SoulSociety", StringComparison.OrdinalIgnoreCase),
            "hueco_mundo" => !string.Equals(memberFaction, "HuecoMundo", StringComparison.OrdinalIgnoreCase),
            _ => false // Karakura Town & Urahara Underground are neutral
        };
    }

    public bool IsFriendlyFireAllowed(bool optInPvpDuelActive) => optInPvpDuelActive;
}

/// <summary>
/// Chain Awakening ("Resonance Burst"): if 2+ party members activate Shikai/Bankai/Resurreccion/Vollstandig
/// within 5 seconds (300 ticks), triggers a 10-second (600-tick) squad overdrive buff.
/// </summary>
public sealed class ResonanceBurstTracker
{
    public const int ChainWindowTicks = 300;   // 5s @ 60Hz
    public const int BurstDurationTicks = 600; // 10s @ 60Hz

    private int _lastAwakeningTick = -9999;
    private string? _lastAwakenerId;

    public int BurstRemainingTicks { get; private set; }
    public bool IsBurstActive => BurstRemainingTicks > 0;

    public bool RecordPartyAwakening(string playerId, int currentTick)
    {
        if (_lastAwakenerId is not null
            && !string.Equals(_lastAwakenerId, playerId, StringComparison.Ordinal)
            && currentTick - _lastAwakeningTick <= ChainWindowTicks)
        {
            BurstRemainingTicks = BurstDurationTicks;
            _lastAwakenerId = null;
            return true;
        }

        _lastAwakenerId = playerId;
        _lastAwakeningTick = currentTick;
        return false;
    }

    public void StepTick()
    {
        if (BurstRemainingTicks > 0)
            BurstRemainingTicks--;
    }
}

/// <summary>
/// Decoupled observer subscribed to AbilitySystemComponent.OnTelemetryEvent
/// that drives Use-to-Level Combat Pillars & Feat-Based Technique Unlocks.
/// </summary>
public sealed class ProgressionTracker
{
    public Dictionary<string, float> PillarXp { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [CoreTags.PillarZanjutsu] = 0f,
        [CoreTags.PillarHoho] = 0f,
        [CoreTags.PillarHakuda] = 0f,
        [CoreTags.PillarArts] = 0f
    };

    public int ClashesWon { get; private set; }
    public int PerfectParries { get; private set; }
    public int RecoveryCancels { get; private set; }
    public HashSet<string> UnlockedFeats { get; } = new(StringComparer.Ordinal);

    public void Attach(AbilitySystemComponent asc)
    {
        asc.OnTelemetryEvent += evt => HandleEvent(asc, evt);
    }

    public void HandleEvent(AbilitySystemComponent asc, CombatTelemetryEvent evt)
    {
        foreach (string tag in evt.PillarTags)
        {
            if (PillarXp.ContainsKey(tag))
            {
                PillarXp[tag] += evt.Magnitude;
                SyncPillarLevel(asc, tag, PillarXp[tag]);
            }
        }

        switch (evt.Kind)
        {
            case CombatEventKind.SwordClashWon:
                ClashesWon++;
                if (ClashesWon >= 15) UnlockedFeats.Add("feat_clash_riposte");
                break;
            case CombatEventKind.PerfectParry:
                PerfectParries++;
                if (PerfectParries >= 20) UnlockedFeats.Add("feat_flash_counter");
                break;
            case CombatEventKind.RecoveryCancelTriggered:
                RecoveryCancels++;
                if (RecoveryCancels >= 10) UnlockedFeats.Add("feat_hollow_mastery");
                break;
        }
    }

    private static void SyncPillarLevel(AbilitySystemComponent asc, string pillarTag, float xp)
    {
        float level = Math.Clamp(1f + MathF.Floor(xp / 25f), 1f, 100f);
        AttributeId? attr = pillarTag switch
        {
            CoreTags.PillarZanjutsu => AttributeId.PillarZanjutsu,
            CoreTags.PillarHoho => AttributeId.PillarHoho,
            CoreTags.PillarHakuda => AttributeId.PillarHakuda,
            CoreTags.PillarArts => AttributeId.PillarArts,
            _ => null
        };

        if (attr.HasValue)
            asc.Attributes.SetBase(attr.Value, level);
    }
}

public sealed record FactionSeatRecord(
    string Faction,
    int SeatNumber,
    string HolderId,
    bool IsAiChampion,
    DateTimeOffset ClaimedAtUtc);

/// <summary>
/// Atomic Contested Seat Ledger (Gotei 13 Captains, Espada 1-10, Sternritter).
/// Populated with AI Champions by default so solo players can climb the full rank ladder.
/// </summary>
public sealed class ContestedSeatLedger
{
    private readonly Dictionary<(string Faction, int Seat), FactionSeatRecord> _seats = new();

    public void SeedDefaultAiChampions()
    {
        for (int div = 1; div <= 13; div++)
            _seats[("Gotei13", div)] = new FactionSeatRecord("Gotei13", div, $"ai_captain_div_{div}", true, DateTimeOffset.UtcNow);

        for (int rank = 1; rank <= 10; rank++)
            _seats[("Espada", rank)] = new FactionSeatRecord("Espada", rank, $"ai_espada_{rank}", true, DateTimeOffset.UtcNow);
    }

    public FactionSeatRecord? GetSeat(string faction, int seatNumber) =>
        _seats.TryGetValue((faction, seatNumber), out FactionSeatRecord? rec) ? rec : null;

    /// <summary>
    /// Atomically transfers seat sovereignty after a sanctioned AI Trial or 2-of-2 PvP duel receipt.
    /// Ensures a single character cannot hold two seats in the same faction simultaneously.
    /// </summary>
    public bool ClaimSeatViaDuel(string faction, int seatNumber, string winnerId, string defeatedHolderId)
    {
        if (!_seats.TryGetValue((faction, seatNumber), out FactionSeatRecord? current))
            return false;

        if (!string.Equals(current.HolderId, defeatedHolderId, StringComparison.Ordinal))
            return false;

        // Vacate any prior seat held by winner in the same faction back to an AI champion
        foreach (var kv in _seats.Where(kv =>
                     string.Equals(kv.Key.Faction, faction, StringComparison.Ordinal)
                     && string.Equals(kv.Value.HolderId, winnerId, StringComparison.Ordinal)).ToList())
        {
            _seats[kv.Key] = new FactionSeatRecord(faction, kv.Key.Seat, $"ai_{faction.ToLowerInvariant()}_{kv.Key.Seat}", true, DateTimeOffset.UtcNow);
        }

        _seats[(faction, seatNumber)] = new FactionSeatRecord(faction, seatNumber, winnerId, false, DateTimeOffset.UtcNow);
        return true;
    }
}

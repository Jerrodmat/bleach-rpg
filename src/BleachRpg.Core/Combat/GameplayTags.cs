namespace BleachRpg.Core.Combat;

/// <summary>
/// Hierarchical dot-separated gameplay tag (e.g. "Stance.Blut.Vene", "Form.Release.Bankai").
/// Matches both exact tags and ancestor prefixes so "Stance.Blut" cleanly matches
/// both "Stance.Blut.Vene" and "Stance.Blut.Arterie".
/// </summary>
public readonly record struct GameplayTag
{
    public string Value { get; }

    public GameplayTag(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("GameplayTag cannot be empty.", nameof(value));
        Value = value.Trim();
    }

    public bool Matches(GameplayTag query)
    {
        if (string.Equals(Value, query.Value, StringComparison.OrdinalIgnoreCase))
            return true;

        return Value.Length > query.Value.Length
            && Value.StartsWith(query.Value, StringComparison.OrdinalIgnoreCase)
            && Value[query.Value.Length] == '.';
    }

    public bool Matches(string query) => Matches(new GameplayTag(query));

    public override string ToString() => Value;

    public static implicit operator GameplayTag(string value) => new(value);
}

/// <summary>
/// Reference-counted set of active GameplayTags on an AbilitySystemComponent.
/// Multiple sources (e.g. Bankai + Mask) can grant the same tag without premature removal.
/// </summary>
public sealed class GameplayTagContainer
{
    private readonly Dictionary<string, int> _counts = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> ActiveTags => _counts.Keys;

    public void AddTag(GameplayTag tag)
    {
        _counts.TryGetValue(tag.Value, out int count);
        _counts[tag.Value] = count + 1;
    }

    public void AddTags(IEnumerable<string> tags)
    {
        foreach (string tag in tags)
            AddTag(tag);
    }

    public void RemoveTag(GameplayTag tag)
    {
        if (!_counts.TryGetValue(tag.Value, out int count))
            return;

        if (count <= 1)
            _counts.Remove(tag.Value);
        else
            _counts[tag.Value] = count - 1;
    }

    public void RemoveTags(IEnumerable<string> tags)
    {
        foreach (string tag in tags)
            RemoveTag(tag);
    }

    public void RemoveAllMatching(GameplayTag parentQuery)
    {
        List<string>? toRemove = null;
        foreach (string active in _counts.Keys)
        {
            if (new GameplayTag(active).Matches(parentQuery))
            {
                toRemove ??= new List<string>();
                toRemove.Add(active);
            }
        }

        if (toRemove is null) return;
        foreach (string key in toRemove)
            _counts.Remove(key);
    }

    public bool HasTag(GameplayTag query)
    {
        foreach (string active in _counts.Keys)
        {
            if (new GameplayTag(active).Matches(query))
                return true;
        }
        return false;
    }

    public bool HasAll(IEnumerable<string> queries)
    {
        foreach (string q in queries)
        {
            if (!HasTag(q))
                return false;
        }
        return true;
    }

    public bool HasAny(IEnumerable<string> queries)
    {
        foreach (string q in queries)
        {
            if (HasTag(q))
                return true;
        }
        return false;
    }

    public void Clear() => _counts.Clear();
}

public static class CoreTags
{
    public const string StateCombatBusy = "State.Combat.Busy";
    public const string StateCombatWindup = "State.Combat.Windup";
    public const string StateCombatActive = "State.Combat.Active";
    public const string StateCombatRecovery = "State.Combat.Recovery";
    public const string StateCombatChanting = "State.Combat.Chanting";
    public const string StateCombatGuarding = "State.Combat.Guarding";
    public const string StateCombatClashing = "State.Combat.Clashing";
    public const string StateCombatGuardBroken = "State.Combat.GuardBroken";
    public const string StateCombatHitstun = "State.Combat.Hitstun";
    public const string StateCombatBlink = "State.Combat.Blink";
    public const string StateCombatBanished = "State.Combat.Banished";
    public const string StateCombatDowned = "State.Combat.Downed";
    public const string StateHyperArmor = "State.Combat.HyperArmor";

    public const string StanceBlut = "Stance.Blut";
    public const string StanceBlutVene = "Stance.Blut.Vene";
    public const string StanceBlutArterie = "Stance.Blut.Arterie";
    public const string StanceHierroHarden = "Stance.Hierro.Harden";

    public const string FormReleaseTier1 = "Form.Release.Tier1";
    public const string FormReleaseTier2 = "Form.Release.Tier2";
    public const string FormReleaseShikai = "Form.Release.Tier1.Shikai";
    public const string FormReleaseBankai = "Form.Release.Tier2.Bankai";
    public const string FormReleaseResurreccion = "Form.Release.Tier1.Resurreccion";
    public const string FormReleaseSegundaEtapa = "Form.Release.Tier2.SegundaEtapa";
    public const string FormReleaseSchrift = "Form.Release.Tier1.Schrift";
    public const string FormReleaseVollstandig = "Form.Release.Tier2.Vollstandig";
    public const string FormOverlayHollowMask = "Form.Overlay.HollowMask";

    public const string DebuffMaskFatigue = "Debuff.MaskFatigue";
    public const string DebuffReiatsuExhaustion = "Debuff.ReiatsuExhaustion";
    public const string KidoFullChant = "Kido.FullChant";
    public const string BeamClashEligible = "Beam.ClashEligible";

    public const string AbilityMelee = "Ability.Melee";
    public const string AbilityBeam = "Ability.Beam";
    public const string AbilityKido = "Ability.Kido";
    public const string AbilityHollowArt = "Ability.HollowArt";
    public const string AbilityQuincy = "Ability.Quincy";

    public const string PillarZanjutsu = "Pillar.Zanjutsu";
    public const string PillarHoho = "Pillar.Hoho";
    public const string PillarHakuda = "Pillar.Hakuda";
    public const string PillarArts = "Pillar.Arts";

    public const string RealmKarakura = "Realm.Karakura";
    public const string RealmSeireitei = "Realm.Seireitei";
    public const string RealmHuecoMundo = "Realm.HuecoMundo";
}

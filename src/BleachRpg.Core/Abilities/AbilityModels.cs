using System.Text.Json.Serialization;
using BleachRpg.Core.Combat;

namespace BleachRpg.Core.Abilities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AbilityPrimitive
{
    MeleeComboChain,
    DirectionalDash,
    ProjectileVolley,
    ChanneledBeam,
    HoldChargeModulated,
    BarrierAndZone,
    ToggleStance,
    SummonEntity,
    TransformationLayer
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HotbarSlotId
{
    Attack1,
    Attack2,
    Attack3,
    Attack4,
    Defense1,
    Defense2,
    Defense3,
    Defense4,
    OverlayCancel,
    ProgressiveRelease,
    Contextual
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HotbarLayerPriority
{
    BaseRace = 0,
    ReleaseTier1 = 10,
    ReleaseTier2 = 20,
    Overlay = 30,
    Contextual = 40
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ClashType
{
    None,
    Sword,
    Beam
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LocomotionProfile
{
    Ground,
    Flight3D
}

public sealed class ResourceCost
{
    public AttributeId Attribute { get; set; } = AttributeId.Reiatsu;
    public float Amount { get; set; }
}

public sealed class FrameTiming
{
    /// <summary>All combat timings are deterministic 60Hz integer ticks (1 tick = 16.67ms).</summary>
    public int WindupTicks { get; set; } = 8;
    public int ActiveTicks { get; set; } = 10;
    public int RecoveryTicks { get; set; } = 12;
    public int CancelableAtRecoveryTick { get; set; } = 4;
}

public sealed class ChargeTier
{
    public float HoldSeconds { get; set; }
    public float PowerMultiplier { get; set; } = 1.0f;
    public List<string> BonusTags { get; set; } = new();
    public string AudioCueId { get; set; } = string.Empty;
}

public sealed class ChargeProfile
{
    public float TapThresholdSeconds { get; set; } = 0.20f;
    public float MoveSpeedMultiplierWhileCharging { get; set; } = 0.45f;
    public float PoiseThreshold { get; set; } = 35f;
    public List<ChargeTier> Tiers { get; set; } = new();
}

public sealed class ClashConfig
{
    public ClashType ClashType { get; set; } = ClashType.None;
    public int WeightTier { get; set; } = 1; // 1 = Light, 2 = Heavy/Seele, 3 = Ult/GranRey
    public float BaseClashPower { get; set; } = 100f;
}

public sealed class GameplayEffectSpec
{
    public string Id { get; set; } = string.Empty;
    public float InstantDamage { get; set; }
    public float InstantPostureDamage { get; set; }
    public float InstantHealPercentMaxHp { get; set; }
    public float ExecuteHpThresholdPercent { get; set; }
    public float DurationSeconds { get; set; }
    public List<string> GrantedTags { get; set; } = new();
    public List<ModifierSpec> Modifiers { get; set; } = new();
}

public sealed class ModifierSpec
{
    public AttributeId Attribute { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ModifierOp Operation { get; set; } = ModifierOp.FlatAdd;
    public float Value { get; set; }
}

public sealed class MasteryXpConfig
{
    public float OnCast { get; set; } = 1f;
    public float OnHit { get; set; } = 3f;
    public float OnPerfectTiming { get; set; } = 6f;
}

public sealed class AbilityDefinition
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AbilityPrimitive Primitive { get; set; }
    public List<string> PillarTags { get; set; } = new();
    public List<string> AbilityTags { get; set; } = new();

    public List<string> RequiredTags { get; set; } = new();
    public List<string> BlockedByTags { get; set; } = new() { CoreTags.StateCombatBusy };
    public List<string> IgnoreBlockingTags { get; set; } = new();
    public List<string> CancelsAbilitiesWithTags { get; set; } = new();
    public List<string> GrantsOwnerTagsWhileActive { get; set; } = new();

    public List<ResourceCost> Costs { get; set; } = new();
    public float CooldownSeconds { get; set; }
    public float SwapIcdSeconds { get; set; }
    public string? StanceGroupTag { get; set; }
    public string? TransformationLayerId { get; set; }

    public FrameTiming Timing { get; set; } = new();
    public ChargeProfile? ChargeProfile { get; set; }
    public ClashConfig? ClashConfig { get; set; }
    public List<GameplayEffectSpec> PayloadEffects { get; set; } = new();
    public MasteryXpConfig MasteryXp { get; set; } = new();
}

public sealed class StackingModifierRule
{
    public string WhenOwnerHasTag { get; set; } = string.Empty;
    public GameplayEffectSpec ApplyEffect { get; set; } = new();
}

public sealed class TransformationLayerDefinition
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public HotbarLayerPriority Priority { get; set; } = HotbarLayerPriority.ReleaseTier1;
    public List<string> GrantedTags { get; set; } = new();
    public List<string> MutuallyExclusiveTags { get; set; } = new();
    public Dictionary<HotbarSlotId, string> HotbarOverrides { get; set; } = new();

    public List<GameplayEffectSpec> OnEnterEffects { get; set; } = new();
    public List<GameplayEffectSpec> PersistentEffects { get; set; } = new();
    public List<GameplayEffectSpec> OnExitEffects { get; set; } = new();
    public List<StackingModifierRule> StackingModifiers { get; set; } = new();

    public LocomotionProfile LocomotionProfile { get; set; } = LocomotionProfile.Ground;
    public string VisualPresetId { get; set; } = string.Empty;
    public string? DomainVolumeId { get; set; }
    public bool RequiresMaskStability { get; set; }
    public bool RequiresReiatsu { get; set; } = true;
}

public sealed class RaceArchetypeDefinition
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Faction { get; set; } = string.Empty;
    public string BaseLayerId { get; set; } = string.Empty;
    public string? Tier1ReleaseLayerId { get; set; }
    public string? Tier2ReleaseLayerId { get; set; }
    public string? OverlayLayerId { get; set; }
    public Dictionary<AttributeId, float> BaseAttributes { get; set; } = new();
    public List<string> InnateTags { get; set; } = new();
}

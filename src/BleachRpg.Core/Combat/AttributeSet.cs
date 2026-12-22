namespace BleachRpg.Core.Combat;

public enum AttributeId
{
    Health,
    MaxHealth,
    Reiatsu,
    MaxReiatsu,
    Reishi,
    MaxReishi,
    Posture,
    MaxPosture,
    MaskStability,
    MaxMaskStability,
    AttackPower,
    DamageMitigation,
    HierroArmor,
    HierroReflectPct,
    MoveSpeed,
    ClashPoise,
    ReiatsuGrade,
    ReiatsuRegenPerSec,
    ReiatsuDrainPerSec,
    MaskDrainPerSec,
    ReishiDensity,
    PillarZanjutsu,
    PillarHoho,
    PillarHakuda,
    PillarArts
}

public enum ModifierOp
{
    FlatAdd,
    PercentMult,
    Override
}

public sealed record AttributeModifier(
    string SourceId,
    AttributeId Attribute,
    ModifierOp Operation,
    float Value);

/// <summary>
/// Deterministic GAS Attribute & Modifier Pipeline:
/// Base -> FlatAdd -> PercentMult -> Override -> Clamp.
/// </summary>
public sealed class AttributeSet
{
    private readonly Dictionary<AttributeId, float> _baseValues = new();
    private readonly List<AttributeModifier> _modifiers = new();

    public AttributeSet()
    {
        SetBase(AttributeId.MaxHealth, 1000f);
        SetBase(AttributeId.Health, 1000f);
        SetBase(AttributeId.MaxReiatsu, 100f);
        SetBase(AttributeId.Reiatsu, 100f);
        SetBase(AttributeId.MaxReishi, 100f);
        SetBase(AttributeId.Reishi, 100f);
        SetBase(AttributeId.MaxPosture, 100f);
        SetBase(AttributeId.Posture, 100f);
        SetBase(AttributeId.MaxMaskStability, 100f);
        SetBase(AttributeId.MaskStability, 100f);
        SetBase(AttributeId.AttackPower, 100f);
        SetBase(AttributeId.DamageMitigation, 0f);
        SetBase(AttributeId.HierroArmor, 0f);
        SetBase(AttributeId.HierroReflectPct, 0f);
        SetBase(AttributeId.MoveSpeed, 7.5f);
        SetBase(AttributeId.ClashPoise, 1.0f);
        SetBase(AttributeId.ReiatsuGrade, 1f);
        SetBase(AttributeId.ReiatsuRegenPerSec, 6.0f);
        SetBase(AttributeId.ReiatsuDrainPerSec, 0f);
        SetBase(AttributeId.MaskDrainPerSec, 0f);
        SetBase(AttributeId.ReishiDensity, 1.0f);
        SetBase(AttributeId.PillarZanjutsu, 1f);
        SetBase(AttributeId.PillarHoho, 1f);
        SetBase(AttributeId.PillarHakuda, 1f);
        SetBase(AttributeId.PillarArts, 1f);
    }

    public void SetBase(AttributeId id, float value)
    {
        _baseValues[id] = ClampAttribute(id, value);
    }

    public float GetBase(AttributeId id) => _baseValues.GetValueOrDefault(id, 0f);

    public void ModifyBase(AttributeId id, float delta)
    {
        SetBase(id, GetBase(id) + delta);
    }

    public void AddModifier(AttributeModifier modifier)
    {
        _modifiers.Add(modifier);
    }

    public void RemoveModifiersBySource(string sourceId)
    {
        _modifiers.RemoveAll(m => string.Equals(m.SourceId, sourceId, StringComparison.Ordinal));
    }

    public IReadOnlyList<AttributeModifier> ActiveModifiers => _modifiers;

    public float GetCurrent(AttributeId id)
    {
        float value = GetBase(id);
        float flatSum = 0f;
        float multProduct = 1f;
        float? overrideValue = null;

        for (int i = 0; i < _modifiers.Count; i++)
        {
            AttributeModifier mod = _modifiers[i];
            if (mod.Attribute != id) continue;

            switch (mod.Operation)
            {
                case ModifierOp.FlatAdd:
                    flatSum += mod.Value;
                    break;
                case ModifierOp.PercentMult:
                    multProduct *= mod.Value;
                    break;
                case ModifierOp.Override:
                    overrideValue = mod.Value;
                    break;
            }
        }

        value = overrideValue ?? ((value + flatSum) * multProduct);
        return ClampAttribute(id, value);
    }

    /// <summary>
    /// Soft Reiatsu Crush scaling: preserves Bleach power hierarchy via a clamped sigmoid
    /// in [-0.35, +0.35] without ever granting invulnerability or making PvP duels unwinnable.
    /// </summary>
    public static float ComputeReiatsuCrushMultiplier(float attackerGrade, float defenderGrade, float scale = 35f)
    {
        float diff = (attackerGrade - defenderGrade) / MathF.Max(1f, scale);
        float sigmoidDelta = MathF.Tanh(diff) * 0.35f;
        return 1.0f + Math.Clamp(sigmoidDelta, -0.35f, 0.35f);
    }

    private float ClampAttribute(AttributeId id, float value)
    {
        return id switch
        {
            AttributeId.Health => Math.Clamp(value, 0f, GetBase(AttributeId.MaxHealth) > 0f ? GetCurrentUnclampedMax(AttributeId.MaxHealth) : float.MaxValue),
            AttributeId.Reiatsu => Math.Clamp(value, 0f, GetCurrentUnclampedMax(AttributeId.MaxReiatsu)),
            AttributeId.Reishi => Math.Clamp(value, 0f, GetCurrentUnclampedMax(AttributeId.MaxReishi)),
            AttributeId.Posture => Math.Clamp(value, 0f, GetCurrentUnclampedMax(AttributeId.MaxPosture)),
            AttributeId.MaskStability => Math.Clamp(value, 0f, GetCurrentUnclampedMax(AttributeId.MaxMaskStability)),
            AttributeId.DamageMitigation => Math.Clamp(value, -0.50f, 0.75f),
            AttributeId.HierroArmor => Math.Clamp(value, 0f, 0.50f),
            AttributeId.HierroReflectPct => Math.Clamp(value, 0f, 0.40f),
            AttributeId.ReiatsuGrade => Math.Clamp(value, 1f, 100f),
            AttributeId.MoveSpeed => Math.Clamp(value, 0.5f, 30f),
            _ => value
        };
    }

    private float GetCurrentUnclampedMax(AttributeId maxId)
    {
        float value = _baseValues.GetValueOrDefault(maxId, 100f);
        float flatSum = 0f;
        float multProduct = 1f;
        float? overrideValue = null;

        for (int i = 0; i < _modifiers.Count; i++)
        {
            AttributeModifier mod = _modifiers[i];
            if (mod.Attribute != maxId) continue;
            switch (mod.Operation)
            {
                case ModifierOp.FlatAdd: flatSum += mod.Value; break;
                case ModifierOp.PercentMult: multProduct *= mod.Value; break;
                case ModifierOp.Override: overrideValue = mod.Value; break;
            }
        }

        return MathF.Max(1f, overrideValue ?? ((value + flatSum) * multProduct));
    }
}

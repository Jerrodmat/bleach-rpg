using BleachRpg.Core.Abilities;

namespace BleachRpg.Core.Combat;

public enum CombatEventKind
{
    AbilityCast,
    AbilityHit,
    PerfectParry,
    SwordClashWon,
    BeamClashWon,
    TransformationEntered,
    TransformationExited,
    MaskShattered,
    RecoveryCancelTriggered,
    DevourExecuted,
    StanceToggled
}

public sealed record CombatTelemetryEvent(
    CombatEventKind Kind,
    string SourceId,
    IReadOnlyList<string> PillarTags,
    float Magnitude = 1f);

public sealed record AbilityActivationResult(
    bool Succeeded,
    string Reason,
    float ComputedPowerMultiplier = 1f,
    IReadOnlyList<string>? BonusTags = null,
    bool TriggeredRecoveryCancel = false);

internal sealed class ActiveTimedEffect
{
    public required string SourceId { get; init; }
    public required GameplayEffectSpec Spec { get; init; }
    public int TicksRemaining { get; set; }
}

internal sealed class ActiveChargeSession
{
    public required AbilityDefinition Ability { get; init; }
    public int TicksHeld { get; set; }
}

/// <summary>
/// Engine-agnostic Gameplay Ability System (GAS) Component.
/// Zero race-name switch statements: all 5 races, 9 primitives, Chant Mastery, Blut toggles,
/// Vaizard Mask recovery-cancels & dual drain, and Hollow evolutions run through tags,
/// attribute modifiers, and the Pure-Projection Layered Hotbar Stack.
/// </summary>
public sealed class AbilitySystemComponent
{
    private readonly Dictionary<string, AbilityDefinition> _abilityCatalog = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TransformationLayerDefinition> _layerCatalog = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _cooldownTicks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _stanceGroupIcdTicks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AbilityDefinition> _activeStances = new(StringComparer.Ordinal);
    private readonly List<ActiveTimedEffect> _timedEffects = new();
    private readonly HashSet<string> _activeStackingRuleSources = new(StringComparer.Ordinal);

    private ActiveChargeSession? _activeCharge;

    public string OwnerId { get; }
    public GameplayTagContainer Tags { get; } = new();
    public AttributeSet Attributes { get; } = new();
    public HotbarLayerStack Hotbar { get; } = new();
    public CombatStateMachine CombatFsm { get; } = new();

    public bool IsCharging => _activeCharge is not null;
    public string? ActiveChargingAbilityId => _activeCharge?.Ability.Id;
    public float CurrentChargeSeconds => _activeCharge is null ? 0f : _activeCharge.TicksHeld * CombatStateMachine.TickDeltaSeconds;

    public event Action<CombatTelemetryEvent>? OnTelemetryEvent;

    public AbilitySystemComponent(string ownerId)
    {
        OwnerId = ownerId;
    }

    public void RegisterAbilities(IEnumerable<AbilityDefinition> abilities)
    {
        foreach (AbilityDefinition ability in abilities)
            _abilityCatalog[ability.Id] = ability;
    }

    public void RegisterTransformations(IEnumerable<TransformationLayerDefinition> layers)
    {
        foreach (TransformationLayerDefinition layer in layers)
            _layerCatalog[layer.Id] = layer;
    }

    public AbilityDefinition? GetAbility(string abilityId) =>
        _abilityCatalog.TryGetValue(abilityId, out AbilityDefinition? def) ? def : null;

    public TransformationLayerDefinition? GetTransformation(string layerId) =>
        _layerCatalog.TryGetValue(layerId, out TransformationLayerDefinition? layer) ? layer : null;

    public void InitializeRace(RaceArchetypeDefinition race)
    {
        foreach ((AttributeId attr, float val) in race.BaseAttributes)
            Attributes.SetBase(attr, val);

        Tags.AddTags(race.InnateTags);

        if (_layerCatalog.TryGetValue(race.BaseLayerId, out TransformationLayerDefinition? baseLayer))
            ActivateTransformationLayer(baseLayer, skipCostCheck: true);
    }

    /// <summary>
    /// Permanently swaps Priority 0 (BaseRace) — e.g. Hollow Base -> Gillian -> Adjuchas -> Vasto Lorde -> Arrancar.
    /// </summary>
    public bool EvolveBaseLayer(string newBaseLayerId)
    {
        if (!_layerCatalog.TryGetValue(newBaseLayerId, out TransformationLayerDefinition? nextLayer))
            return false;

        if (nextLayer.Priority != HotbarLayerPriority.BaseRace)
            return false;

        TransformationLayerDefinition? currentBase = Hotbar.GetLayer(HotbarLayerPriority.BaseRace);
        if (currentBase is not null)
            DeactivateTransformationLayer(currentBase.Id);

        return ActivateTransformationLayer(nextLayer, skipCostCheck: true);
    }

    public int GetCooldownTicksRemaining(string abilityId) =>
        _cooldownTicks.GetValueOrDefault(abilityId, 0);

    public AbilityActivationResult TryActivateSlot(HotbarSlotId slot)
    {
        string? abilityId = Hotbar.ResolveSlot(slot);
        if (abilityId is null)
            return new AbilityActivationResult(false, $"No ability bound to slot {slot}.");

        return TryActivateAbility(abilityId);
    }

    public AbilityActivationResult TryActivateAbility(string abilityId)
    {
        if (!_abilityCatalog.TryGetValue(abilityId, out AbilityDefinition? def))
            return new AbilityActivationResult(false, $"Unknown ability '{abilityId}'.");

        CombatFsm.SyncStateTags(Tags);

        if (_cooldownTicks.TryGetValue(abilityId, out int cd) && cd > 0)
            return new AbilityActivationResult(false, "Ability is on cooldown.");

        if (!string.IsNullOrEmpty(def.StanceGroupTag)
            && _stanceGroupIcdTicks.TryGetValue(def.StanceGroupTag, out int icd) && icd > 0)
            return new AbilityActivationResult(false, "Stance swap internal cooldown active.");

        if (def.RequiredTags.Count > 0 && !Tags.HasAll(def.RequiredTags))
            return new AbilityActivationResult(false, "Missing required gameplay tags.");

        bool triggeredRecoveryCancel = CombatFsm.State == CombatState.AttackRecovery
            && def.IgnoreBlockingTags.Any(ig => new GameplayTag(CoreTags.StateCombatRecovery).Matches(ig));

        foreach (string blocker in def.BlockedByTags)
        {
            if (!Tags.HasTag(blocker)) continue;

            bool ignored = def.IgnoreBlockingTags.Any(ig => new GameplayTag(blocker).Matches(ig) || new GameplayTag(ig).Matches(blocker));
            if (ignored)
                continue;

            return new AbilityActivationResult(false, $"Blocked by tag '{blocker}'.");
        }

        // Check resource costs
        foreach (ResourceCost cost in def.Costs)
        {
            if (Attributes.GetCurrent(cost.Attribute) < cost.Amount)
                return new AbilityActivationResult(false, $"Insufficient {cost.Attribute}.");
        }

        // Handle cancellations (e.g. Vaizard Mask cancelling melee recovery, Blut Vene cancelling Arterie)
        if (def.CancelsAbilitiesWithTags.Count > 0)
        {
            CancelActiveStancesByTags(def.CancelsAbilitiesWithTags);

            if (triggeredRecoveryCancel && CombatFsm.State == CombatState.AttackRecovery)
            {
                CombatFsm.ReturnToNeutral();
                CombatFsm.ApplyHitstop(7); // ~117ms Roman-Cancel pop
                OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(
                    CombatEventKind.RecoveryCancelTriggered, def.Id, def.PillarTags));
            }
        }

        // Handle HoldChargeModulated entry (e.g. Kido Chant Mastery)
        if (def.Primitive == AbilityPrimitive.HoldChargeModulated && def.ChargeProfile is not null)
        {
            _activeCharge = new ActiveChargeSession { Ability = def, TicksHeld = 0 };
            CombatFsm.StartChanting(def.Id);
            CombatFsm.SyncStateTags(Tags);
            return new AbilityActivationResult(true, "Charge started.");
        }

        // Spend costs
        SpendCosts(def);

        // Apply cooldown
        if (def.CooldownSeconds > 0f)
            _cooldownTicks[def.Id] = (int)MathF.Ceiling(def.CooldownSeconds * CombatStateMachine.TickRateHz);

        // Execute primitive-specific behavior
        switch (def.Primitive)
        {
            case AbilityPrimitive.ToggleStance:
                ExecuteToggleStance(def);
                break;

            case AbilityPrimitive.TransformationLayer:
                if (string.IsNullOrEmpty(def.TransformationLayerId)
                    || !_layerCatalog.TryGetValue(def.TransformationLayerId, out TransformationLayerDefinition? layer))
                    return new AbilityActivationResult(false, "Missing transformation layer definition.");

                if (Hotbar.HasLayer(layer.Id))
                {
                    DeactivateTransformationLayer(layer.Id);
                }
                else
                {
                    if (!ActivateTransformationLayer(layer, skipCostCheck: false))
                        return new AbilityActivationResult(false, "Transformation blocked by mutually exclusive tag or depleted gauge.");
                }
                break;

            case AbilityPrimitive.DirectionalDash:
                CombatFsm.StartBlinkDash(def.Id, Math.Max(4, def.Timing.ActiveTicks));
                ApplyPayloadEffects(def, 1f);
                break;

            default:
                CombatFsm.StartAttack(
                    def.Id,
                    def.Timing.WindupTicks,
                    def.Timing.ActiveTicks,
                    def.Timing.RecoveryTicks,
                    def.Timing.CancelableAtRecoveryTick,
                    def.ClashConfig?.WeightTier ?? 1);
                ApplyPayloadEffects(def, 1f);
                break;
        }

        CombatFsm.SyncStateTags(Tags);
        OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(CombatEventKind.AbilityCast, def.Id, def.PillarTags, def.MasteryXp.OnCast));
        return new AbilityActivationResult(true, "Activated.", 1f, null, triggeredRecoveryCancel);
    }

    /// <summary>
    /// Releases a held HoldChargeModulated ability (e.g., Kido Chant Mastery:
    /// tap &lt; 0.2s = 0.75x instant Eishohaki; hold 0.9s = 1.0x; hold 1.8s = 1.30x Full Chant).
    /// </summary>
    public AbilityActivationResult ReleaseChargedAbility()
    {
        if (_activeCharge is null)
            return new AbilityActivationResult(false, "No charged ability active.");

        AbilityDefinition def = _activeCharge.Ability;
        float heldSeconds = _activeCharge.TicksHeld * CombatStateMachine.TickDeltaSeconds;
        _activeCharge = null;

        ChargeProfile profile = def.ChargeProfile!;
        float mult = 1.0f;
        List<string> bonusTags = new();

        if (profile.Tiers.Count > 0)
        {
            ChargeTier selected = profile.Tiers[0];
            foreach (ChargeTier tier in profile.Tiers.OrderBy(t => t.HoldSeconds))
            {
                if (heldSeconds >= tier.HoldSeconds)
                    selected = tier;
            }

            mult = selected.PowerMultiplier;
            bonusTags.AddRange(selected.BonusTags);
        }

        foreach (ResourceCost cost in def.Costs)
        {
            if (Attributes.GetCurrent(cost.Attribute) < cost.Amount)
            {
                CombatFsm.ReturnToNeutral();
                return new AbilityActivationResult(false, $"Insufficient {cost.Attribute} on release.");
            }
        }

        SpendCosts(def);
        if (def.CooldownSeconds > 0f)
            _cooldownTicks[def.Id] = (int)MathF.Ceiling(def.CooldownSeconds * CombatStateMachine.TickRateHz);

        CombatFsm.StartAttack(
            def.Id,
            Math.Max(2, def.Timing.WindupTicks / 2),
            def.Timing.ActiveTicks,
            def.Timing.RecoveryTicks,
            def.Timing.CancelableAtRecoveryTick,
            def.ClashConfig?.WeightTier ?? 2);

        ApplyPayloadEffects(def, mult);
        CombatFsm.SyncStateTags(Tags);

        OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(
            CombatEventKind.AbilityCast, def.Id, def.PillarTags, def.MasteryXp.OnCast * mult));

        return new AbilityActivationResult(true, $"Released at {mult:0.00}x power.", mult, bonusTags);
    }

    public void CancelChargedAbility()
    {
        if (_activeCharge is null) return;
        _activeCharge = null;
        if (CombatFsm.State == CombatState.ChantingCharging)
            CombatFsm.ReturnToNeutral();
        CombatFsm.SyncStateTags(Tags);
    }

    public bool ActivateTransformationLayer(TransformationLayerDefinition layer, bool skipCostCheck = false)
    {
        if (layer.MutuallyExclusiveTags.Count > 0 && Tags.HasAny(layer.MutuallyExclusiveTags))
            return false;

        if (!skipCostCheck)
        {
            if (layer.RequiresMaskStability && Attributes.GetCurrent(AttributeId.MaskStability) <= 5f)
                return false;
            if (layer.RequiresReiatsu && Attributes.GetCurrent(AttributeId.Reiatsu) <= 5f)
                return false;
        }

        // Replace existing layer at same priority cleanly
        TransformationLayerDefinition? existing = Hotbar.GetLayer(layer.Priority);
        if (existing is not null && !string.Equals(existing.Id, layer.Id, StringComparison.Ordinal))
            DeactivateTransformationLayer(existing.Id);

        Hotbar.PushLayer(layer);
        Tags.AddTags(layer.GrantedTags);

        string sourcePrefix = $"layer:{layer.Id}";
        foreach (GameplayEffectSpec onEnter in layer.OnEnterEffects)
            ApplyEffectSpec(onEnter, sourcePrefix, 1f);

        foreach (GameplayEffectSpec persistent in layer.PersistentEffects)
            ApplyPersistentEffectSpec(persistent, sourcePrefix);

        ReevaluateStackingModifiers();

        OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(
            CombatEventKind.TransformationEntered, layer.Id, new[] { CoreTags.PillarArts }));
        return true;
    }

    public void DeactivateTransformationLayer(string layerId, bool wasShattered = false)
    {
        TransformationLayerDefinition? layer = Hotbar.ActiveLayers.FirstOrDefault(l =>
            string.Equals(l.Id, layerId, StringComparison.Ordinal));
        if (layer is null) return;

        Hotbar.RemoveLayerById(layerId);
        Tags.RemoveTags(layer.GrantedTags);
        Attributes.RemoveModifiersBySource($"layer:{layer.Id}");

        foreach (GameplayEffectSpec onExit in layer.OnExitEffects)
            ApplyEffectSpec(onExit, $"layer_exit:{layer.Id}", 1f);

        ReevaluateStackingModifiers();

        OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(
            wasShattered ? CombatEventKind.MaskShattered : CombatEventKind.TransformationExited,
            layer.Id,
            new[] { CoreTags.PillarArts }));
    }

    /// <summary>
    /// Advances 1 deterministic 60Hz tick: cooldowns, chant timer, timed effects,
    /// passive Reiatsu/Reishi regen, transformation drain, and auto-revert checks.
    /// </summary>
    public void StepTick()
    {
        CombatFsm.StepTick(Tags);

        if (_activeCharge is not null)
            _activeCharge.TicksHeld++;

        TickDictionaryDown(_cooldownTicks);
        TickDictionaryDown(_stanceGroupIcdTicks);

        // Timed effects
        for (int i = _timedEffects.Count - 1; i >= 0; i--)
        {
            _timedEffects[i].TicksRemaining--;
            if (_timedEffects[i].TicksRemaining <= 0)
            {
                ActiveTimedEffect expired = _timedEffects[i];
                _timedEffects.RemoveAt(i);
                Tags.RemoveTags(expired.Spec.GrantedTags);
                Attributes.RemoveModifiersBySource(expired.SourceId);
            }
        }

        // Resource regen & transformation drain
        float dt = CombatStateMachine.TickDeltaSeconds;
        float reiatsuNet = (Attributes.GetCurrent(AttributeId.ReiatsuRegenPerSec)
                          - Attributes.GetCurrent(AttributeId.ReiatsuDrainPerSec)) * dt;
        Attributes.ModifyBase(AttributeId.Reiatsu, reiatsuNet);

        // Quincy ambient Reishi absorption scales with realm density
        float reishiRegen = 4.0f * Attributes.GetCurrent(AttributeId.ReishiDensity) * dt;
        Attributes.ModifyBase(AttributeId.Reishi, reishiRegen);

        // Mask stability drain (or slow recovery when unmasked & not fatigued)
        float maskDrain = Attributes.GetCurrent(AttributeId.MaskDrainPerSec);
        if (maskDrain > 0f)
        {
            Attributes.ModifyBase(AttributeId.MaskStability, -maskDrain * dt);
        }
        else if (!Tags.HasTag(CoreTags.DebuffMaskFatigue))
        {
            Attributes.ModifyBase(AttributeId.MaskStability, 5.0f * dt);
        }

        // Posture recovery when not guarding/broken
        if (CombatFsm.State == CombatState.Neutral)
            Attributes.ModifyBase(AttributeId.Posture, 12.0f * dt);

        // Auto-revert transformations when gauges deplete
        CheckGaugeDepletionReverts();
    }

    /// <summary>
    /// Applies incoming damage with Blut/Mitigation, Hierro Armor, Reiatsu Crush, and Mask Stability chip.
    /// Returns (FinalHpDamage, ReflectedMeleeDamage).
    /// </summary>
    public (float FinalDamage, float ReflectedDamage) ReceiveDamage(
        float rawDamage,
        float postureDamage,
        float attackerReiatsuGrade,
        bool isMelee)
    {
        float crushMult = AttributeSet.ComputeReiatsuCrushMultiplier(
            attackerReiatsuGrade, Attributes.GetCurrent(AttributeId.ReiatsuGrade));

        float mitigation = Attributes.GetCurrent(AttributeId.DamageMitigation);
        float hierro = isMelee ? Attributes.GetCurrent(AttributeId.HierroArmor) : Attributes.GetCurrent(AttributeId.HierroArmor) * 0.5f;
        float totalMitigation = Math.Clamp(mitigation + hierro, -0.50f, 0.80f);

        float scaledPosture = postureDamage * crushMult;

        if (CombatFsm.State == CombatState.Guarding)
        {
            if (CombatFsm.IsPerfectParryActive)
            {
                Attributes.ModifyBase(AttributeId.Reiatsu, 10f);
                OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(
                    CombatEventKind.PerfectParry, "perfect_parry", new[] { CoreTags.PillarZanjutsu, CoreTags.PillarHoho }, 6f));
                return (0f, 0f);
            }

            // Standard block absorbs health damage into posture drain (Hierro reduces posture chip)
            float chipPosture = scaledPosture * (1f - hierro);
            Attributes.ModifyBase(AttributeId.Posture, -chipPosture);
            if (Attributes.GetCurrent(AttributeId.Posture) <= 0f)
            {
                CombatFsm.EnterGuardBroken();
                Attributes.SetBase(AttributeId.Posture, Attributes.GetCurrent(AttributeId.MaxPosture));
            }
            return (0f, isMelee ? rawDamage * Attributes.GetCurrent(AttributeId.HierroReflectPct) : 0f);
        }

        float finalDamage = MathF.Max(1f, rawDamage * crushMult * (1f - totalMitigation));
        Attributes.ModifyBase(AttributeId.Health, -finalDamage);

        // Hits taken while wearing Hollow Mask chip Mask Stability
        if (Tags.HasTag(CoreTags.FormOverlayHollowMask))
            Attributes.ModifyBase(AttributeId.MaskStability, -(finalDamage * 0.04f));

        float reflected = isMelee ? rawDamage * Attributes.GetCurrent(AttributeId.HierroReflectPct) : 0f;
        return (finalDamage, reflected);
    }

    private void ExecuteToggleStance(AbilityDefinition def)
    {
        if (_activeStances.ContainsKey(def.Id))
        {
            DeactivateStance(def);
        }
        else
        {
            _activeStances[def.Id] = def;
            Tags.AddTags(def.GrantsOwnerTagsWhileActive);
            string sourceId = $"stance:{def.Id}";
            foreach (GameplayEffectSpec effect in def.PayloadEffects)
                ApplyPersistentEffectSpec(effect, sourceId);
        }

        if (!string.IsNullOrEmpty(def.StanceGroupTag) && def.SwapIcdSeconds > 0f)
            _stanceGroupIcdTicks[def.StanceGroupTag] = (int)MathF.Ceiling(def.SwapIcdSeconds * CombatStateMachine.TickRateHz);

        OnTelemetryEvent?.Invoke(new CombatTelemetryEvent(CombatEventKind.StanceToggled, def.Id, def.PillarTags));
    }

    private void DeactivateStance(AbilityDefinition def)
    {
        if (!_activeStances.Remove(def.Id)) return;
        Tags.RemoveTags(def.GrantsOwnerTagsWhileActive);
        Attributes.RemoveModifiersBySource($"stance:{def.Id}");
    }

    private void CancelActiveStancesByTags(IReadOnlyList<string> cancelQueries)
    {
        List<AbilityDefinition> toCancel = new();
        foreach (AbilityDefinition active in _activeStances.Values)
        {
            bool matches = cancelQueries.Any(query =>
                active.GrantsOwnerTagsWhileActive.Any(t => new GameplayTag(t).Matches(query))
                || active.AbilityTags.Any(t => new GameplayTag(t).Matches(query)));

            if (matches)
                toCancel.Add(active);
        }

        foreach (AbilityDefinition stance in toCancel)
            DeactivateStance(stance);
    }

    private void SpendCosts(AbilityDefinition def)
    {
        foreach (ResourceCost cost in def.Costs)
            Attributes.ModifyBase(cost.Attribute, -cost.Amount);
    }

    private void ApplyPayloadEffects(AbilityDefinition def, float powerMultiplier)
    {
        string sourceId = $"ability:{def.Id}:{CombatFsm.CurrentTick}";
        foreach (GameplayEffectSpec spec in def.PayloadEffects)
            ApplyEffectSpec(spec, sourceId, powerMultiplier);
    }

    private void ApplyEffectSpec(GameplayEffectSpec spec, string sourceId, float powerMultiplier)
    {
        if (spec.InstantHealPercentMaxHp > 0f)
        {
            float heal = Attributes.GetCurrent(AttributeId.MaxHealth) * spec.InstantHealPercentMaxHp * powerMultiplier;
            Attributes.ModifyBase(AttributeId.Health, heal);
        }

        if (spec.DurationSeconds > 0f)
        {
            Tags.AddTags(spec.GrantedTags);
            foreach (ModifierSpec mod in spec.Modifiers)
                Attributes.AddModifier(new AttributeModifier(sourceId, mod.Attribute, mod.Operation, mod.Value));

            _timedEffects.Add(new ActiveTimedEffect
            {
                SourceId = sourceId,
                Spec = spec,
                TicksRemaining = (int)MathF.Ceiling(spec.DurationSeconds * CombatStateMachine.TickRateHz)
            });
        }
    }

    private void ApplyPersistentEffectSpec(GameplayEffectSpec spec, string sourceId)
    {
        Tags.AddTags(spec.GrantedTags);
        foreach (ModifierSpec mod in spec.Modifiers)
            Attributes.AddModifier(new AttributeModifier(sourceId, mod.Attribute, mod.Operation, mod.Value));
    }

    private void ReevaluateStackingModifiers()
    {
        foreach (string sourceId in _activeStackingRuleSources)
            Attributes.RemoveModifiersBySource(sourceId);
        _activeStackingRuleSources.Clear();

        foreach (TransformationLayerDefinition layer in Hotbar.ActiveLayers)
        {
            for (int i = 0; i < layer.StackingModifiers.Count; i++)
            {
                StackingModifierRule rule = layer.StackingModifiers[i];
                if (!string.IsNullOrEmpty(rule.WhenOwnerHasTag) && Tags.HasTag(rule.WhenOwnerHasTag))
                {
                    string sourceId = $"stack:{layer.Id}:{i}";
                    _activeStackingRuleSources.Add(sourceId);
                    foreach (ModifierSpec mod in rule.ApplyEffect.Modifiers)
                        Attributes.AddModifier(new AttributeModifier(sourceId, mod.Attribute, mod.Operation, mod.Value));
                }
            }
        }
    }

    private void CheckGaugeDepletionReverts()
    {
        List<(string LayerId, bool Shattered)> toRemove = new();

        foreach (TransformationLayerDefinition layer in Hotbar.ActiveLayers)
        {
            if (layer.Priority == HotbarLayerPriority.BaseRace) continue;

            if (layer.RequiresMaskStability && Attributes.GetCurrent(AttributeId.MaskStability) <= 0f)
                toRemove.Add((layer.Id, true));
            else if (layer.RequiresReiatsu && Attributes.GetCurrent(AttributeId.Reiatsu) <= 0f)
                toRemove.Add((layer.Id, false));
        }

        foreach ((string layerId, bool shattered) in toRemove)
            DeactivateTransformationLayer(layerId, shattered);
    }

    private static void TickDictionaryDown(Dictionary<string, int> dict)
    {
        if (dict.Count == 0) return;
        List<string>? expired = null;
        foreach (string key in dict.Keys.ToList())
        {
            int next = dict[key] - 1;
            if (next <= 0)
            {
                expired ??= new List<string>();
                expired.Add(key);
            }
            else
            {
                dict[key] = next;
            }
        }

        if (expired is null) return;
        foreach (string key in expired)
            dict.Remove(key);
    }
}

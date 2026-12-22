using BleachRpg.Core.Abilities;
using BleachRpg.Core.Combat;
using BleachRpg.Core.Data;
using BleachRpg.Core.Progression;
using Xunit;

namespace BleachRpg.Core.Tests;

public sealed class CombatAndSystemsTests
{
    private static BleachDataPack LoadCanonicalPack()
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "game", "data")))
        {
            DirectoryInfo? parent = Directory.GetParent(dir);
            Assert.NotNull(parent);
            dir = parent!.FullName;
        }
        return DataPackLoader.LoadFromDirectory(Path.Combine(dir, "game", "data"));
    }

    private static AbilitySystemComponent CreateFighter(string id, string raceId, BleachDataPack pack)
    {
        var asc = new AbilitySystemComponent(id);
        asc.RegisterAbilities(pack.Abilities.Values);
        asc.RegisterTransformations(pack.Transformations.Values);
        asc.InitializeRace(pack.Races[raceId]);
        return asc;
    }

    [Fact]
    public void DataPack_LoadsAllCanonRacesAbilitiesAndTransformations()
    {
        BleachDataPack pack = LoadCanonicalPack();

        Assert.True(pack.Abilities.Count >= 18);
        Assert.True(pack.Transformations.Count >= 9);
        Assert.Contains("shinigami", pack.Races.Keys);
        Assert.Contains("arrancar", pack.Races.Keys);
        Assert.Contains("quincy", pack.Races.Keys);
    }

    [Fact]
    public void HotbarLayerStack_BankaiAndVaizardMask_ExpireOutOfOrderWithoutCorruptingSlots()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent ichigo = CreateFighter("ichigo", "shinigami", pack);

        Assert.Equal("shinigami_iai_flash_draw", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack1));
        Assert.Equal("kido_hado_31_shakkaho", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack3));

        // Activate Shikai -> Bankai -> Vaizard Hollow Mask
        Assert.True(ichigo.TryActivateAbility("toggle_release_shikai").Succeeded);
        Assert.Equal("shikai_getsuga_tensho", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack1));

        Assert.True(ichigo.TryActivateAbility("toggle_release_bankai").Succeeded);
        Assert.Equal("bankai_kuroi_getsuga", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack1));

        Assert.True(ichigo.TryActivateAbility("vaizard_activate_hollow_mask").Succeeded);
        // Mask overrides Attack3/4 while passing Bankai Attack1 through cleanly!
        Assert.Equal("bankai_kuroi_getsuga", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack1));
        Assert.Equal("hollow_cero", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack3));
        Assert.Equal("hollow_bala", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack4));

        // Verify declarative Bankai + Mask dual drain stacking (2.0x multiplier)
        Assert.Equal(15.0f, ichigo.Attributes.GetCurrent(AttributeId.ReiatsuDrainPerSec), precision: 2); // (1.5 + 6.0) * 2.0
        Assert.Equal(10.0f, ichigo.Attributes.GetCurrent(AttributeId.MaskDrainPerSec), precision: 2);    // 5.0 * 2.0

        // Expire Bankai BEFORE Mask -> Attack1 drops cleanly to Shikai while Mask Cero stays intact
        ichigo.DeactivateTransformationLayer("layer_bankai_tensa");
        Assert.Equal("shikai_getsuga_tensho", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack1));
        Assert.Equal("hollow_cero", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack3));
        Assert.Equal(5.0f, ichigo.Attributes.GetCurrent(AttributeId.MaskDrainPerSec), precision: 2);

        // Expire Mask -> Attack3 cleanly returns to Base Shakkaho
        ichigo.DeactivateTransformationLayer("layer_vaizard_hollow_mask");
        Assert.Equal("kido_hado_31_shakkaho", ichigo.Hotbar.ResolveSlot(HotbarSlotId.Attack3));
    }

    [Fact]
    public void VaizardMask_CancelsMeleeRecoveryFramesWithHitstop()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent vaizard = CreateFighter("shinji", "shinigami", pack);

        Assert.True(vaizard.TryActivateAbility("shinigami_iai_flash_draw").Succeeded);
        // Step through windup (8) + active (10) into Recovery
        for (int i = 0; i < 19; i++) vaizard.StepTick();
        Assert.Equal(CombatState.AttackRecovery, vaizard.CombatFsm.State);

        AbilityActivationResult res = vaizard.TryActivateAbility("vaizard_activate_hollow_mask");
        Assert.True(res.Succeeded);
        Assert.True(res.TriggeredRecoveryCancel);
        Assert.Equal(CombatState.Neutral, vaizard.CombatFsm.State);
        Assert.True(vaizard.CombatFsm.IsInHitstop);
        Assert.True(vaizard.Tags.HasTag(CoreTags.FormOverlayHollowMask));
    }

    [Fact]
    public void KidoChantMastery_TapYields75Percent_FullChantYields130PercentAndTag()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent byakuya = CreateFighter("byakuya", "shinigami", pack);

        // Tap (<0.2s) -> Eishohaki 0.75x
        Assert.True(byakuya.TryActivateAbility("kido_hado_31_shakkaho").Succeeded);
        for (int i = 0; i < 4; i++) byakuya.StepTick();
        AbilityActivationResult tapResult = byakuya.ReleaseChargedAbility();
        Assert.True(tapResult.Succeeded);
        Assert.Equal(0.75f, tapResult.ComputedPowerMultiplier, precision: 2);
        Assert.Contains("Kido.Eishohaki", tapResult.BonusTags!);

        // Wait cooldown + recovery (300 ticks = 5s)
        for (int i = 0; i < 300; i++) byakuya.StepTick();

        // Full Chant (>1.8s = 110 ticks) -> 1.30x + Kido.FullChant
        Assert.True(byakuya.TryActivateAbility("kido_hado_31_shakkaho").Succeeded);
        for (int i = 0; i < 110; i++) byakuya.StepTick();
        AbilityActivationResult fullChant = byakuya.ReleaseChargedAbility();
        Assert.True(fullChant.Succeeded);
        Assert.Equal(1.30f, fullChant.ComputedPowerMultiplier, precision: 2);
        Assert.Contains(CoreTags.KidoFullChant, fullChant.BonusTags!);
    }

    [Fact]
    public void QuincyBlutStances_EnforceMutualExclusionSwapIcd_AndVollstandigEnablesFlight3D()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent uryu = CreateFighter("uryu", "quincy", pack);

        Assert.True(uryu.TryActivateAbility("quincy_blut_vene").Succeeded);
        Assert.True(uryu.Tags.HasTag(CoreTags.StanceBlutVene));
        Assert.Equal(0.35f, uryu.Attributes.GetCurrent(AttributeId.DamageMitigation), precision: 2);

        // Immediate macro-flip blocked by 0.35s swap ICD
        Assert.False(uryu.TryActivateAbility("quincy_blut_arterie").Succeeded);

        // Step 22 ticks (~0.37s) -> swap succeeds & cancels Blut Vene cleanly
        for (int i = 0; i < 22; i++) uryu.StepTick();
        Assert.True(uryu.TryActivateAbility("quincy_blut_arterie").Succeeded);
        Assert.False(uryu.Tags.HasTag(CoreTags.StanceBlutVene));
        Assert.True(uryu.Tags.HasTag(CoreTags.StanceBlutArterie));
        Assert.Equal(105f * 1.30f, uryu.Attributes.GetCurrent(AttributeId.AttackPower), precision: 2);

        // Vollstandig switches locomotion to Flight3D
        Assert.Equal(LocomotionProfile.Ground, uryu.Hotbar.ResolveLocomotionProfile());
        Assert.True(uryu.TryActivateAbility("quincy_toggle_vollstandig").Succeeded);
        Assert.Equal(LocomotionProfile.Flight3D, uryu.Hotbar.ResolveLocomotionProfile());
    }

    [Fact]
    public void ArrancarResurreccion_Heals25Percent_AndHollowCanEvolveBaseLayerAtomically()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent grimmjow = CreateFighter("grimmjow", "arrancar", pack);

        grimmjow.Attributes.SetBase(AttributeId.Health, 500f);
        Assert.True(grimmjow.TryActivateAbility("arrancar_toggle_resurreccion").Succeeded);
        // 500 + 25% of 1150 (287.5) = 787.5
        Assert.Equal(787.5f, grimmjow.Attributes.GetCurrent(AttributeId.Health), precision: 1);

        // Hollow -> Arrancar permanent BaseRace evolution
        var hollow = new AbilitySystemComponent("hollow_1");
        hollow.RegisterAbilities(pack.Abilities.Values);
        hollow.RegisterTransformations(pack.Transformations.Values);
        hollow.ActivateTransformationLayer(pack.Transformations["layer_base_hollow"], skipCostCheck: true);
        Assert.True(hollow.Tags.HasTag("Race.Hollow"));

        Assert.True(hollow.EvolveBaseLayer("layer_base_arrancar"));
        Assert.False(hollow.Tags.HasTag("Race.Hollow"));
        Assert.True(hollow.Tags.HasTag("Race.Arrancar"));
        Assert.Equal("arrancar_hierro_harden", hollow.Hotbar.ResolveSlot(HotbarSlotId.Defense1));
    }

    [Fact]
    public void SwordClashArbiter_GraceWindowPromotesClash_DefeatsSpam_AndFavorsShunpoEscaper()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent a = CreateFighter("ichigo", "shinigami", pack);
        AbilitySystemComponent b = CreateFighter("grimmjow", "arrancar", pack);
        var arbiter = new ClashArbiter();

        Assert.Equal(2, ClashArbiter.ComputeGraceTicks(0f));   // 33ms min (local loopback)
        Assert.Equal(3, ClashArbiter.ComputeGraceTicks(10f));  // 50ms low-RTT LAN
        Assert.Equal(5, ClashArbiter.ComputeGraceTicks(120f)); // 83ms max cap

        // Contact while B is Neutral -> enters PendingGraceBuffer
        ClashContactOutcome contact = arbiter.EvaluateMeleeOverlap(
            serverTick: 100, a, b, rawDamage: 120f, postureDamage: 30f, attackerWeightTier: 2, defenderRttMs: 80f, out _);
        Assert.Equal(ClashContactOutcome.PendingGraceBuffer, contact);

        // B's swing arrives 2 ticks later -> upgrades into synced SwordClashSession!
        ClashContactOutcome upgraded = arbiter.TryUpgradePendingHitToClash(
            serverTick: 102, a, b, defenderWeightTier: 2, out SwordClashSession? session);
        Assert.Equal(ClashContactOutcome.SwordClashStarted, upgraded);
        Assert.NotNull(session);
        Assert.Equal(CombatState.ClashSwordLock, a.CombatFsm.State);
        Assert.Equal(CombatState.ClashSwordLock, b.CombatFsm.State);

        // Fighter B spams early -> locked out; Fighter A hits beats with Reiatsu Surge -> wins!
        Assert.Equal(BeatRating.MissOrSpamLockout, session!.SubmitTimingInput("grimmjow", session.BeatTicks[0] - 20, b));
        Assert.Equal(BeatRating.Perfect, session.SubmitTimingInput("ichigo", session.BeatTicks[0], a, useReiatsuSurge: true));
        Assert.Equal(BeatRating.Perfect, session.SubmitTimingInput("ichigo", session.BeatTicks[1], a));
        Assert.Equal(ClashWinner.FighterA, session.EvaluateAtTick(session.StartTick + SwordClashSession.TotalDurationTicks));

        // Verify "Favor the Escaper" Shunpo Zanzo cancels a pending strike cleanly
        b.CombatFsm.ReturnToNeutral();
        Assert.Equal(ClashContactOutcome.PendingGraceBuffer,
            arbiter.EvaluateMeleeOverlap(600, a, b, 120f, 30f, 1, 60f, out _));
        Assert.True(arbiter.TryCancelPendingHitWithBlink(602, b.OwnerId));
        Assert.Empty(arbiter.PopExpiredPendingHits(610));
    }

    [Fact]
    public void BeamClashEntity_CoopAllyAssistFlipsStruggleIntoVictory()
    {
        BleachDataPack pack = LoadCanonicalPack();
        AbilitySystemComponent player = CreateFighter("player", "shinigami", pack);
        AbilitySystemComponent boss = CreateFighter("ulquiorra", "arrancar", pack);
        boss.Attributes.SetBase(AttributeId.ReiatsuGrade, 45f);
        player.Attributes.SetBase(AttributeId.ReiatsuGrade, 30f);

        var clash = new BeamClashEntity("beam_1", player.OwnerId, boss.OwnerId, startTick: 0, initialBias: -0.10f);
        // Two co-op friends lock their beams onto the clash sphere!
        Assert.True(clash.JoinBeamAssist("friend_quincy", sideA: true));
        Assert.True(clash.JoinBeamAssist("friend_vaizard", sideA: true));
        clash.TriggerResonancePulse(sideA: true);

        ClashWinner winner = ClashWinner.InProgress;
        for (int t = 1; t <= BeamClashEntity.MaxDurationTicks && winner == ClashWinner.InProgress; t++)
            winner = clash.StepTick(t, player, boss, pourA: true, pourB: true);

        Assert.Equal(ClashWinner.FighterA, winner);
    }

    [Fact]
    public void CoopScaling_CrossFactionTruce_ReiatsuCrushCap_AndContestedSeatsWorkCleanly()
    {
        // Sub-linear HP & capped Boss Damage
        CoopScalingProfile p4 = CoopScalingCalculator.GetProfile(4);
        Assert.Equal(2.45f, p4.HpMultiplier, precision: 2);
        Assert.Equal(1.08f, p4.DamageMultiplier, precision: 2);
        Assert.Equal(1.12f, CoopScalingCalculator.GetProfile(12).DamageMultiplier, precision: 2);

        // Mid-fight dynamic rescale preserves HP%
        (float newMax, float newCur) = CoopScalingCalculator.RescaleBossHealthPreservingPercent(10000f, 5000f, 10000f, 2);
        Assert.Equal(15500f, newMax, precision: 1);
        Assert.Equal(7750f, newCur, precision: 1);

        // Cross-faction party truce & concealment cloak
        var truce = new PartyTruceState("SoulSociety");
        truce.AddMemberFaction("HuecoMundo");
        Assert.True(truce.ProvisionalTruceActive);
        Assert.True(truce.RequiresConcealmentCloak("HuecoMundo", "seireitei"));
        Assert.False(truce.RequiresConcealmentCloak("HuecoMundo", "karakura_town"));

        // Reiatsu Crush soft scaling never exceeds +/-35%
        Assert.InRange(AttributeSet.ComputeReiatsuCrushMultiplier(100f, 1f), 1.0f, 1.35f);
        Assert.InRange(AttributeSet.ComputeReiatsuCrushMultiplier(1f, 100f), 0.65f, 1.0f);

        // Atomic Contested Seat Ledger (AI champions seeded for solo play; no double seats)
        var ledger = new ContestedSeatLedger();
        ledger.SeedDefaultAiChampions();
        Assert.True(ledger.GetSeat("Gotei13", 11)!.IsAiChampion);
        Assert.True(ledger.ClaimSeatViaDuel("Gotei13", 11, "player_kenpachi", "ai_captain_div_11"));
        Assert.Equal("player_kenpachi", ledger.GetSeat("Gotei13", 11)!.HolderId);
        Assert.True(ledger.ClaimSeatViaDuel("Gotei13", 1, "player_kenpachi", "ai_captain_div_1"));
        Assert.True(ledger.GetSeat("Gotei13", 11)!.IsAiChampion); // Vacated old seat back to AI
    }
}

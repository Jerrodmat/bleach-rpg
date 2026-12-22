using BleachRpg.Core.AI;
using BleachRpg.Core.Combat;
using BleachRpg.Core.Data;
using BleachRpg.Core.Netcode;
using BleachRpg.Core.Progression;
using Xunit;

namespace BleachRpg.Core.Tests;

public sealed class AiAndPersistenceTests
{
    private static BleachDataPack LoadPack()
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "game", "data")))
            dir = Directory.GetParent(dir)!.FullName;
        return DataPackLoader.LoadFromDirectory(Path.Combine(dir, "game", "data"));
    }

    private static AbilitySystemComponent MakeAsc(string id, string race, BleachDataPack pack)
    {
        var asc = new AbilitySystemComponent(id);
        asc.RegisterAbilities(pack.Abilities.Values);
        asc.RegisterTransformations(pack.Transformations.Values);
        asc.InitializeRace(pack.Races[race]);
        return asc;
    }

    [Fact]
    public void BossAiBrain_TriggersPhase2ResurreccionAt60Pct_AndPhase3GranReyCeroAt28Pct()
    {
        BleachDataPack pack = LoadPack();
        AbilitySystemComponent grimmjow = MakeAsc("boss_grimmjow", "arrancar", pack);
        var brain = new BossAiBrain();

        // Phase 1 full HP
        Assert.Equal(BossPhase.Phase1Sealed, brain.CurrentPhase);

        // Drop below 60% HP -> must immediately trigger Phase 2 Resurreccion
        grimmjow.Attributes.SetBase(AttributeId.Health, grimmjow.Attributes.GetCurrent(AttributeId.MaxHealth) * 0.55f);
        AiDecision p2 = brain.StepDecision(grimmjow, 6.0f, false, false, false);
        Assert.Equal(AiIntentKind.TriggerPhaseTransform, p2.Intent);
        Assert.Equal("arrancar_toggle_resurreccion", p2.AbilityId);
        Assert.Equal(BossPhase.Phase2Resurreccion, brain.CurrentPhase);

        // Drop below 28% HP -> triggers Phase 3 Desperation Gran Rey Cero beam telegraph!
        grimmjow.Attributes.SetBase(AttributeId.Health, grimmjow.Attributes.GetCurrent(AttributeId.MaxHealth) * 0.25f);
        AiDecision p3 = brain.StepDecision(grimmjow, 6.0f, false, false, false);
        Assert.Equal(AiIntentKind.TelegraphBeamAttack, p3.Intent);
        Assert.Equal(BossPhase.Phase3Desperation, brain.CurrentPhase);
        Assert.True(p3.TelegraphTicks >= 40);
    }

    [Fact]
    public void SquadmateAiBrain_AssistsSwordClash_BeamClash_AndChainsVollstandigAwakening()
    {
        BleachDataPack pack = LoadPack();
        AbilitySystemComponent uryu = MakeAsc("ally_uryu", "quincy", pack);
        var brain = new SquadmateAiBrain("Uryu Ishida", SquadmateRole.QuincyMarksman);

        // Priority 1: Co-op Sword Clash Posture Shatter Assist
        AiDecision clashHelp = brain.StepDecision(uryu, 10f, playerInSwordClash: true, swordClashAssistAvailable: true, false, false, false);
        Assert.Equal(AiIntentKind.CoopClashAssist, clashHelp.Intent);

        // Priority 2: Co-op Beam Clash Assist
        AiDecision beamHelp = brain.StepDecision(uryu, 10f, false, false, playerInBeamClash: true, beamClashAssistAvailable: true, false);
        Assert.Equal(AiIntentKind.CoopBeamAssist, beamHelp.Intent);

        // Priority 3: Chain Awakening -> Vollstandig + Resonance Burst!
        AiDecision awaken = brain.StepDecision(uryu, 10f, false, false, false, false, playerRecentlyAwakened: true);
        Assert.Equal(AiIntentKind.TriggerPhaseTransform, awaken.Intent);
        Assert.Equal("quincy_toggle_vollstandig", awaken.AbilityId);

        var resonance = new ResonanceBurstTracker();
        Assert.False(resonance.RecordPartyAwakening("player_ichigo", 100));
        Assert.True(resonance.RecordPartyAwakening("ally_uryu", 220)); // Within 5s (300 ticks)
        Assert.True(resonance.IsBurstActive);
    }

    [Fact]
    public async Task LocalJsonPersistenceProvider_SavesLoads_AndRejectsStaleSaveVersions()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"bleach_rpg_test_{Guid.NewGuid():N}");
        try
        {
            var provider = new LocalJsonPersistenceProvider(tempDir);
            var v2 = new CharacterSaveSnapshot(
                "char_ichigo", "acc_local", "Ichigo", "shinigami", 35, 18f, 14f, 10f, 12f,
                RealmId.HuecoMundo, SaveVersion: 2, DateTimeOffset.UtcNow);

            Assert.True(await provider.SaveCharacterAsync(v2));

            // Stale version 1 must be rejected cleanly
            var staleV1 = v2 with { ReiatsuGrade = 1, SaveVersion = 1 };
            Assert.False(await provider.SaveCharacterAsync(staleV1));

            CharacterSaveSnapshot? loaded = await provider.LoadCharacterAsync("char_ichigo");
            Assert.NotNull(loaded);
            Assert.Equal(35, loaded!.ReiatsuGrade);
            Assert.Equal(RealmId.HuecoMundo, loaded.CurrentRealm);
            Assert.Equal(2, loaded.SaveVersion);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}

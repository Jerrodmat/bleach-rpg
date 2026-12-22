using BleachRpg.Core.Abilities;
using BleachRpg.Core.Combat;

namespace BleachRpg.Core.AI;

public enum BossPhase
{
    Phase1Sealed = 1,
    Phase2Resurreccion = 2,
    Phase3Desperation = 3
}

public enum AiIntentKind
{
    Idle,
    Approach,
    StrafeCircle,
    RetreatKite,
    SonidoFlank,
    MeleeCombo,
    TelegraphClashStrike,
    FireProjectile,
    TelegraphBeamAttack,
    GuardStance,
    TriggerPhaseTransform,
    CoopClashAssist,
    CoopBeamAssist
}

public readonly record struct AiDecision(
    AiIntentKind Intent,
    string? AbilityId = null,
    string? Callout = null,
    int TelegraphTicks = 0);

/// <summary>
/// Deterministic 60Hz Multi-Phase Rival Boss Brain (e.g. Grimmjow Jaegerjaquez — Sexta Espada).
/// Enforces boss phase gates (cannot be one-shot past Resurreccion transition),
/// commits to single targets during combos (anti-chaos co-op rule), and emits readable
/// Clash &amp; Beam telegraphs so solo and co-op players get thrilling Bleach duels.
/// </summary>
public sealed class BossAiBrain
{
    public string BossName { get; }
    public BossPhase CurrentPhase { get; private set; } = BossPhase.Phase1Sealed;
    public int DecisionCooldownTicks { get; private set; }
    public int StrafeDirection { get; private set; } = 1;
    public bool Phase2Triggered { get; private set; }
    public bool Phase3Triggered { get; private set; }

    private int _attackCycleCounter;
    private int _strafeFlipTicks = 150;

    public BossAiBrain(string bossName = "Grimmjow Jaegerjaquez (Espada #6)")
    {
        BossName = bossName;
    }

    public AiDecision StepDecision(
        AbilitySystemComponent bossAsc,
        float distanceToTarget,
        bool targetIsAttacking,
        bool activeSwordClash,
        bool activeBeamClash)
    {
        if (activeSwordClash || activeBeamClash)
            return new AiDecision(AiIntentKind.Idle);

        if (bossAsc.CombatFsm.State is CombatState.GuardBroken
            or CombatState.HitstunStagger
            or CombatState.AttackWindup
            or CombatState.AttackActive
            or CombatState.AttackRecovery
            or CombatState.BanishedPhased)
        {
            return new AiDecision(AiIntentKind.Idle);
        }

        // Phase gate transitions (preserves boss drama even vs high-grade friends)
        float hpRatio = bossAsc.Attributes.GetCurrent(AttributeId.Health)
                      / MathF.Max(1f, bossAsc.Attributes.GetCurrent(AttributeId.MaxHealth));

        if (!Phase2Triggered && hpRatio <= 0.60f)
        {
            Phase2Triggered = true;
            CurrentPhase = BossPhase.Phase2Resurreccion;
            DecisionCooldownTicks = 45;
            return new AiDecision(
                AiIntentKind.TriggerPhaseTransform,
                "arrancar_toggle_resurreccion",
                $"⚡ {BossName}: GRIND, PANTERA!! (Phase 2 — Resurrección! +25% HP)");
        }

        if (!Phase3Triggered && Phase2Triggered && hpRatio <= 0.28f)
        {
            Phase3Triggered = true;
            CurrentPhase = BossPhase.Phase3Desperation;
            DecisionCooldownTicks = 30;
            return new AiDecision(
                AiIntentKind.TelegraphBeamAttack,
                "hollow_cero",
                $"🔴 {BossName}: GRAN REY CERO!! Intercept with a Beam Art [4] or [1]!",
                TelegraphTicks: 54);
        }

        _strafeFlipTicks--;
        if (_strafeFlipTicks <= 0)
        {
            StrafeDirection *= -1;
            _strafeFlipTicks = 110;
        }

        if (DecisionCooldownTicks > 0)
        {
            DecisionCooldownTicks--;
            return distanceToTarget > 5.0f
                ? new AiDecision(AiIntentKind.Approach)
                : new AiDecision(AiIntentKind.StrafeCircle);
        }

        // Defensive Hierro Guard reflex when player spams up close
        if (targetIsAttacking && distanceToTarget < 4.5f && (_attackCycleCounter % 3 == 0))
        {
            _attackCycleCounter++;
            DecisionCooldownTicks = 36;
            return new AiDecision(AiIntentKind.GuardStance, "arrancar_hierro_harden", "🛡 Grimmjow hardened Hierro!");
        }

        // Far range -> Sonido flank or Cero/Bala pressure
        if (distanceToTarget > 8.5f)
        {
            _attackCycleCounter++;
            if (_attackCycleCounter % 2 == 0)
            {
                DecisionCooldownTicks = 34;
                return new AiDecision(AiIntentKind.SonidoFlank, "hoho_shunpo", "💨 Grimmjow: SONÍDO!");
            }

            if (CurrentPhase >= BossPhase.Phase2Resurreccion || _attackCycleCounter % 3 == 1)
            {
                DecisionCooldownTicks = 78;
                return new AiDecision(
                    AiIntentKind.TelegraphBeamAttack,
                    "hollow_cero",
                    "🔴 GRIMMJOW CHARGING CERO! Fire [4] Raikoho or [1] Getsuga to BEAM CLASH!",
                    TelegraphTicks: 52);
            }

            DecisionCooldownTicks = 44;
            return new AiDecision(AiIntentKind.FireProjectile, "hollow_bala", "💥 Grimmjow fired Bala!");
        }

        // Mid/Close range -> Alternate Telegraphed Clash Strike & Fast Melee Combos
        _attackCycleCounter++;
        int cadence = CurrentPhase == BossPhase.Phase3Desperation ? 36 : (CurrentPhase == BossPhase.Phase2Resurreccion ? 46 : 58);

        if (_attackCycleCounter % 2 == 0)
        {
            DecisionCooldownTicks = cadence + 28;
            return new AiDecision(
                AiIntentKind.TelegraphClashStrike,
                "shinigami_iai_flash_draw",
                "⚔ GOLD CLASH TELEGRAPH! Press [LMB]/[RMB] to BLADE LOCK or [Shift] Zanzo!",
                TelegraphTicks: CurrentPhase == BossPhase.Phase3Desperation ? 22 : 28);
        }

        DecisionCooldownTicks = cadence;
        return new AiDecision(AiIntentKind.MeleeCombo, "shinigami_senmaioroshi");
    }

    public void Reset()
    {
        CurrentPhase = BossPhase.Phase1Sealed;
        Phase2Triggered = false;
        Phase3Triggered = false;
        DecisionCooldownTicks = 45;
        _attackCycleCounter = 0;
    }
}

public enum SquadmateRole
{
    QuincyMarksman,
    VaizardBrawler
}

/// <summary>
/// Recruitable Solo/Co-op AI Squadmate Brain (Granblue Relink / Xenoverse 2 pattern).
/// Supports solo players in raids with intelligent spacing, Co-op Sword Clash Posture Shatter assists,
/// Co-op Beam Clash lock-on assists, and synchronized Awakening releases.
/// </summary>
public sealed class SquadmateAiBrain
{
    public string Name { get; }
    public SquadmateRole Role { get; }
    public int ActionCooldownTicks { get; private set; }
    public bool HasReleasedForm { get; private set; }

    public SquadmateAiBrain(string name, SquadmateRole role)
    {
        Name = name;
        Role = role;
    }

    public AiDecision StepDecision(
        AbilitySystemComponent allyAsc,
        float distanceToBoss,
        bool playerInSwordClash,
        bool swordClashAssistAvailable,
        bool playerInBeamClash,
        bool beamClashAssistAvailable,
        bool playerRecentlyAwakened)
    {
        if (allyAsc.CombatFsm.IsInHitstop)
            return new AiDecision(AiIntentKind.Idle);

        // Priority 1: Co-op Sword Clash Posture Shatter Assist!
        if (playerInSwordClash && swordClashAssistAvailable)
        {
            ActionCooldownTicks = 50;
            return new AiDecision(
                AiIntentKind.CoopClashAssist,
                Role == SquadmateRole.QuincyMarksman ? "quincy_heilig_pfeil" : "hollow_bala",
                $"⚡ CO-OP CLASH ASSIST! {Name} shattered the boss's balance (+30 Clash Momentum)!");
        }

        // Priority 2: Co-op Beam Clash Assist!
        if (playerInBeamClash && beamClashAssistAvailable)
        {
            ActionCooldownTicks = 60;
            return new AiDecision(
                AiIntentKind.CoopBeamAssist,
                Role == SquadmateRole.QuincyMarksman ? "kido_hado_63_raikoho" : "hollow_cero",
                $"⚡ BEAM ASSIST! {Name} locked their beam onto the clash sphere (+35% Push)!");
        }

        // Priority 3: Chain Awakening Resonance Burst!
        if (playerRecentlyAwakened && !HasReleasedForm && allyAsc.Attributes.GetCurrent(AttributeId.Reiatsu) >= 25f)
        {
            HasReleasedForm = true;
            ActionCooldownTicks = 45;
            string releaseAbility = Role == SquadmateRole.QuincyMarksman
                ? "quincy_toggle_vollstandig"
                : "vaizard_activate_hollow_mask";
            string callout = Role == SquadmateRole.QuincyMarksman
                ? $"🕊 {Name}: QUINCY VOLLSTÄNDIG! (Chain Awakening Resonance Burst!)"
                : $"👹 {Name}: HOLLOW MASK! (Chain Awakening Resonance Burst!)";
            return new AiDecision(AiIntentKind.TriggerPhaseTransform, releaseAbility, callout);
        }

        if (ActionCooldownTicks > 0)
        {
            ActionCooldownTicks--;
            if (Role == SquadmateRole.QuincyMarksman)
            {
                if (distanceToBoss < 7.5f) return new AiDecision(AiIntentKind.RetreatKite);
                if (distanceToBoss > 15.0f) return new AiDecision(AiIntentKind.Approach);
                return new AiDecision(AiIntentKind.StrafeCircle);
            }
            return distanceToBoss > 3.6f
                ? new AiDecision(AiIntentKind.Approach)
                : new AiDecision(AiIntentKind.StrafeCircle);
        }

        if (Role == SquadmateRole.QuincyMarksman)
        {
            // Toggle Blut Arterie for offense when safe, Blut Vene when low HP
            float hpPct = allyAsc.Attributes.GetCurrent(AttributeId.Health) / MathF.Max(1f, allyAsc.Attributes.GetCurrent(AttributeId.MaxHealth));
            if (hpPct < 0.45f && !allyAsc.Tags.HasTag(CoreTags.StanceBlutVene))
            {
                ActionCooldownTicks = 30;
                return new AiDecision(AiIntentKind.GuardStance, "quincy_blut_vene");
            }
            if (hpPct >= 0.45f && !allyAsc.Tags.HasTag(CoreTags.StanceBlutArterie))
            {
                ActionCooldownTicks = 30;
                return new AiDecision(AiIntentKind.GuardStance, "quincy_blut_arterie");
            }

            ActionCooldownTicks = 75;
            return new AiDecision(AiIntentKind.FireProjectile, "quincy_heilig_pfeil");
        }
        else
        {
            if (distanceToBoss > 4.2f)
                return new AiDecision(AiIntentKind.Approach);

            ActionCooldownTicks = 64;
            return new AiDecision(AiIntentKind.MeleeCombo, "shinigami_iai_flash_draw");
        }
    }
}

using BleachRpg.Core.Abilities;
using BleachRpg.Core.AI;
using BleachRpg.Core.Combat;
using BleachRpg.Core.Data;
using BleachRpg.Core.Netcode;
using BleachRpg.Core.Progression;
using BleachRpg.GodotGame.Audio;
using BleachRpg.GodotGame.Net;
using BleachRpg.GodotGame.Realms;
using BleachRpg.GodotGame.UI;
using Godot;

namespace BleachRpg.GodotGame.Combat;

internal sealed class SquadmateActor
{
    public required AbilitySystemComponent Asc { get; init; }
    public required SquadmateAiBrain Brain { get; init; }
    public required CharacterBody3D Body { get; set; }
    public required FighterVisualRig Rig { get; set; }
    public required Color ReiatsuColor { get; init; }
}

/// <summary>
/// Full Playable Phase 0/1 Vertical Slice Controller:
/// - Articulated 3D anime fighters with live procedural combat animations &amp; synthesized SFX
/// - Autonomous 3-Phase Boss AI (Grimmjow — Sealed -> Resurreccion Pantera -> Gran Rey Cero)
/// - Recruitable AI Squadmates (Uryu Quincy + Shinji Vaizard) with dynamic Co-op Scaling,
///   Cross-Faction Provisional Truce, Clash/Beam Assists, and Chain Awakening Resonance Bursts
/// - All 3 Playable Races live-swappable (Shinigami/Vaizard, Arrancar, Quincy w/ 3D Flight)
/// - All 3 Isolated Realms (Karakura Town, Seireitei, Hueco Mundo)
/// - Live ENet Host/Join Multiplayer Peer Sync + Atomic Contested Seat Claim + Local JSON Saves
/// </summary>
public partial class Gate0SandboxController : Node
{
    private const float BossBaseSoloHp = 1800f;

    private UnifiedServerBootstrap _net = null!;
    private RealmManager _realms = null!;
    private CombatHud _hud = null!;
    private ProceduralAnimeAudio _sfx = null!;
    private BleachDataPack _dataPack = null!;
    private LocalJsonPersistenceProvider _persistence = null!;

    private AbilitySystemComponent _playerAsc = null!;
    private AbilitySystemComponent _bossAsc = null!;
    private BossAiBrain _bossBrain = null!;
    private ProgressionTracker _progression = null!;
    private ClashArbiter _clashArbiter = null!;
    private ContestedSeatLedger _seatLedger = null!;
    private ResonanceBurstTracker _resonanceTracker = null!;
    private PartyTruceState _truceState = null!;

    private readonly List<SquadmateActor> _squadmates = new();
    private readonly Dictionary<long, (CharacterBody3D Body, FighterVisualRig Rig)> _remotePeerAvatars = new();

    private CharacterBody3D _playerBody = null!;
    private CharacterBody3D _bossBody = null!;
    private FighterVisualRig _playerRig = null!;
    private FighterVisualRig _bossRig = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _clashVfxOrb = null!;
    private MeshInstance3D? _domainBankaiDome;

    private Shader _celShader = null!;
    private Shader _outlineShader = null!;
    private Shader _energyShader = null!;
    private Shader _domainShader = null!;

    private SwordClashSession? _activeSwordClash;
    private BeamClashEntity? _activeBeamClash;

    private readonly string[] _raceOrder = { "shinigami", "arrancar", "quincy" };
    private int _currentRaceIndex;
    private int _serverTick;
    private int _bossBeamTelegraphTicks;
    private int _bossClashTelegraphTicks;
    private int _playerLastAwakeningTick = -9999;
    private long _saveVersion = 1;
    private float _cameraShakeStrength;
    private bool _lockedOn = true;
    private bool _squadEnabled;
    private bool _bossDefeated;
    private string _claimedSeatBadge = "Unseated";

    public override void _Ready()
    {
        InputBindingsBootstrap.EnsureAllBindings();

        _celShader = GD.Load<Shader>("res://shaders/bleach_cel.gdshader");
        _outlineShader = GD.Load<Shader>("res://shaders/bleach_outline.gdshader");
        _energyShader = GD.Load<Shader>("res://shaders/bleach_energy_beam.gdshader");
        _domainShader = GD.Load<Shader>("res://shaders/bleach_domain_dome.gdshader");

        _net = GetNode<UnifiedServerBootstrap>("UnifiedServerBootstrap");
        _realms = GetNode<RealmManager>("RealmManager");
        _hud = GetNode<CombatHud>("CombatHud");
        _sfx = GetNode<ProceduralAnimeAudio>("ProceduralAnimeAudio");
        _hud.OnQuickCommandClicked += ExecuteQuickCommand;

        _dataPack = DataPackLoader.LoadFromDirectory(ProjectSettings.GlobalizePath("res://data"));
        _persistence = new LocalJsonPersistenceProvider(ProjectSettings.GlobalizePath("user://saves"));

        _seatLedger = new ContestedSeatLedger();
        _seatLedger.SeedDefaultAiChampions();
        _clashArbiter = new ClashArbiter();
        _resonanceTracker = new ResonanceBurstTracker();
        _progression = new ProgressionTracker();

        InitializePlayerRace("shinigami");
        InitializeBoss();

        _realms.OnRealmChanged += HandleRealmChanged;
        _net.OnRemoteVfxBroadcast += HandleRemotePeerVfx;

        SpawnWorldActorsInRealm(_realms.ActiveRealm);
        _hud.SetBanner("⚔ VERTICAL SLICE LIVE — Duel 3-Phase Grimmjow! [F1] AI Squad · [F2] Switch Race · [G] 3 Realms · [V] Release · [R] Cancel");
    }

    public override void _PhysicsProcess(double delta)
    {
        _serverTick++;
        float dt = (float)delta;
        float timeSec = _serverTick * CombatStateMachine.TickDeltaSeconds;

        HandleGlobalFunctionHotkeys();

        if (_activeSwordClash is not null)
        {
            StepActiveSwordClash();
        }
        else if (_activeBeamClash is not null)
        {
            StepActiveBeamClash();
        }
        else
        {
            ProcessPlayerCombatInputs(dt);
            if (!_bossDefeated)
            {
                StepAutonomousBossAi(dt);
                StepBossTelegraphs();
            }
        }

        StepAiSquadmates(dt);

        // Step authoritative 60Hz GAS simulation
        _playerAsc.StepTick();
        if (!_bossDefeated)
            _bossAsc.StepTick();
        _resonanceTracker.StepTick();

        // Check Boss Defeat -> Atomic Contested Seat #6 Claim + Persistent Save!
        if (!_bossDefeated && _bossAsc.Attributes.GetCurrent(AttributeId.Health) <= 0f)
            HandleBossDefeated();

        // Resolve expired Server Grace Buffer pending hits
        foreach (PendingMeleeHit hit in _clashArbiter.PopExpiredPendingHits(_serverTick))
        {
            AbilitySystemComponent target = hit.DefenderId == _playerAsc.OwnerId ? _playerAsc : _bossAsc;
            CharacterBody3D targetBody = target == _playerAsc ? _playerBody : _bossBody;
            (float dmg, float reflected) = target.ReceiveDamage(hit.RawDamage, hit.PostureDamage, hit.AttackerReiatsuGrade, isMelee: true);

            if (dmg > 0f)
            {
                _sfx.Play(AnimeSfxKind.HitImpact);
                _cameraShakeStrength = Mathf.Max(_cameraShakeStrength, 0.25f);
                VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), targetBody.GlobalPosition, $"-{dmg:0}", new Color(1f, 0.30f, 0.22f));
            }
            else
            {
                _sfx.Play(AnimeSfxKind.PerfectParry);
                VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), targetBody.GlobalPosition, "GUARD / PARRY!", new Color(0.35f, 0.90f, 1f));
            }

            if (reflected > 0f && target == _playerAsc)
                _bossAsc.ReceiveDamage(reflected, 5f, _playerAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), false);
        }

        // Broadcast local state over ENet when hosting/joined &amp; sync remote friend avatars
        if (_serverTick % 2 == 0)
        {
            _net.BroadcastLocalState(
                _playerBody.GlobalPosition,
                _playerBody.Rotation.Y,
                (int)_playerAsc.CombatFsm.State,
                _playerAsc.Tags.HasTag(CoreTags.FormReleaseBankai),
                _playerAsc.Tags.HasTag(CoreTags.FormOverlayHollowMask),
                _realms.ActiveRealm);
        }
        SyncRemoteMultiplayerAvatars();

        SyncAllRigVisuals(timeSec);
        UpdateCamera(dt);

        int partySize = 1 + _squadmates.Count + _net.RemotePeers.Count;
        string raceName = _dataPack.Races[_raceOrder[_currentRaceIndex]].DisplayName;
        _hud.Refresh(
            _playerAsc, _bossAsc, _bossBrain, _dataPack,
            _realms.ActiveRealm, _net.StatusLabel, raceName,
            partySize, _truceState.ProvisionalTruceActive, _resonanceTracker.IsBurstActive,
            _claimedSeatBadge, _lockedOn, _activeSwordClash, _activeBeamClash, _serverTick);
    }

    private void HandleGlobalFunctionHotkeys()
    {
        if (Input.IsActionJustPressed("lock_on")) _lockedOn = !_lockedOn;
        if (Input.IsActionJustPressed("realm_portal_toggle")) ExecuteQuickCommand("realm_portal_toggle");
        if (Input.IsActionJustPressed("toggle_squad")) ExecuteQuickCommand("toggle_squad");
        if (Input.IsActionJustPressed("cycle_race")) ExecuteQuickCommand("cycle_race");
        if (Input.IsActionJustPressed("save_char")) ExecuteQuickCommand("save_char");
        if (Input.IsActionJustPressed("respawn_boss")) ExecuteQuickCommand("respawn_boss");
        if (Input.IsActionJustPressed("net_host")) ExecuteQuickCommand("net_host");
        if (Input.IsActionJustPressed("net_join")) ExecuteQuickCommand("net_join");
        if (Input.IsActionJustPressed("net_solo")) ExecuteQuickCommand("net_solo");
        if (Input.IsActionJustPressed("trigger_boss_clash")) ExecuteQuickCommand("trigger_boss_clash");
        if (Input.IsActionJustPressed("trigger_boss_beam")) ExecuteQuickCommand("trigger_boss_beam");
    }

    private void ExecuteQuickCommand(string cmd)
    {
        switch (cmd)
        {
            case "realm_portal_toggle":
                _sfx.Play(AnimeSfxKind.GargantaTear);
                _hud.TriggerInkImpactFlash(0.09f);
                _realms.CycleNextRealm();
                break;

            case "toggle_squad":
                ToggleAiSquadmates();
                break;

            case "cycle_race":
                _currentRaceIndex = (_currentRaceIndex + 1) % _raceOrder.Length;
                InitializePlayerRace(_raceOrder[_currentRaceIndex]);
                SpawnWorldActorsInRealm(_realms.ActiveRealm);
                _sfx.Play(AnimeSfxKind.BankaiBurst, 1.15f);
                _hud.TriggerInkImpactFlash(0.07f);
                _hud.SetBanner($"🔄 Switched Playable Race -> {_dataPack.Races[_raceOrder[_currentRaceIndex]].DisplayName}!");
                break;

            case "save_char":
                SaveCharacterSnapshot();
                break;

            case "respawn_boss":
                InitializeBoss();
                RescaleBossForPartySize();
                _hud.SetBanner("⚔ Grimmjow Jaegerjaquez respawned for another duel!");
                break;

            case "net_host":
                if (_net.StartHostServer() == Error.Ok)
                    _hud.SetBanner("🌐 Hosting ENet Server on UDP :7777 — Open a 2nd instance & click [Join Local]!");
                break;

            case "net_join":
                if (_net.JoinServer("127.0.0.1") == Error.Ok)
                    _hud.SetBanner("🌐 Joined Host at 127.0.0.1:7777!");
                break;

            case "net_solo":
                _net.StartSoloLoopback();
                _hud.SetBanner("🏠 Returned to Solo Loopback (60Hz Authoritative).");
                break;

            case "trigger_boss_clash":
                if (!_bossDefeated && _activeSwordClash is null && _activeBeamClash is null)
                {
                    _bossClashTelegraphTicks = 26;
                    _sfx.Play(AnimeSfxKind.SwordSlash, 0.85f);
                    _hud.SetBanner("⚔ GOLD CLASH TELEGRAPH! Press [LMB] or [RMB] to CLASH or [Shift] Shunpo!");
                }
                break;

            case "trigger_boss_beam":
                if (!_bossDefeated && _activeSwordClash is null && _activeBeamClash is null)
                {
                    _bossBeamTelegraphTicks = 50;
                    _sfx.Play(AnimeSfxKind.CeroCharge);
                    _hud.SetBanner("🔴 GRIMMJOW CHARGING CERO! Fire [4] Raikoho or [1] Getsuga to BEAM CLASH!");
                }
                break;
        }
    }

    private void ProcessPlayerCombatInputs(float dt)
    {
        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        Color playerColor = GetCurrentRaceColor();

        // Guard / Perfect Parry (RMB)
        if (Input.IsActionJustPressed("guard_parry"))
        {
            // Upgrading a pending boss clash strike via RMB parry!
            ClashContactOutcome upgraded = _clashArbiter.TryUpgradePendingHitToClash(
                _serverTick, _bossAsc, _playerAsc, defenderWeightTier: 2, out SwordClashSession? clash);
            if (upgraded == ClashContactOutcome.SwordClashStarted && clash is not null)
            {
                BeginSwordClashVisuals(clash);
                return;
            }
            _playerAsc.CombatFsm.StartGuard();
        }
        else if (Input.IsActionJustReleased("guard_parry"))
        {
            _playerAsc.CombatFsm.StopGuard();
        }

        // Blink-Dash (Shift): Shunpo / Sonido / Hirenkyaku -> Zanzo escape!
        if (Input.IsActionJustPressed("blink_dash"))
        {
            if (_playerAsc.IsCharging)
                _playerAsc.CancelChargedAbility();

            if (_playerAsc.TryActivateAbility("hoho_shunpo").Succeeded)
            {
                _sfx.Play(AnimeSfxKind.ShunpoZip);
                bool dodged = _clashArbiter.TryCancelPendingHitWithBlink(_serverTick, _playerAsc.OwnerId);
                FighterVisualFactory.SpawnZanzoAfterimage(realmRoot, _playerBody.GlobalPosition, _playerBody.Rotation.Y, playerColor);

                Vector3 dashDir = ReadMovementInput();
                if (dashDir.LengthSquared() < 0.01f)
                    dashDir = -_playerBody.GlobalTransform.Basis.Z;
                _playerBody.Velocity = dashDir.Normalized() * 30f;
                _playerBody.MoveAndSlide();

                if (dodged)
                {
                    VfxFactory.SpawnFloatingText(realmRoot, _playerBody.GlobalPosition, "ZANZO!", new Color(0.3f, 0.9f, 1f), 54);
                    _hud.SetBanner("⚡ ZANZO! Shunpo canceled Grimmjow's strike with an afterimage!");
                }
            }
        }

        // Progressive Release (V): Shikai -> Bankai | Resurreccion | Vollstandig 3D Flight
        if (Input.IsActionJustPressed("progressive_release"))
            HandlePlayerProgressiveRelease();

        // Instant Overlay / Stance Flip (R): Vaizard Hollow Mask OR Quincy Blut Vene <-> Arterie
        if (Input.IsActionJustPressed("overlay_cancel"))
            HandlePlayerOverlayOrStanceFlip();

        // Light (LMB) &amp; Heavy (E)
        if (Input.IsActionJustPressed("light_attack"))
            ExecutePlayerMelee("shinigami_iai_flash_draw", 2, 110f, 28f);

        if (Input.IsActionJustPressed("heavy_attack"))
            ExecutePlayerMelee("shinigami_senmaioroshi", 2, 145f, 44f);

        // Attack Hotbar 1-4
        if (Input.IsActionJustPressed("attack_1")) FireHotbarSlot(HotbarSlotId.Attack1);
        if (Input.IsActionJustPressed("attack_2")) FireHotbarSlot(HotbarSlotId.Attack2);

        if (Input.IsActionJustPressed("attack_3"))
        {
            AbilityActivationResult r = _playerAsc.TryActivateSlot(HotbarSlotId.Attack3);
            if (r.Succeeded && _playerAsc.IsCharging)
            {
                _sfx.Play(AnimeSfxKind.KidoChime);
                _hud.SetBanner("🔥 CHANTING HADO #31... Tap = 75% Eishohaki | Hold 1.8s = 130% FULL CHANT!");
            }
            else if (r.Succeeded)
            {
                ResolveOffensiveArtEffect(HotbarSlotId.Attack3);
            }
        }
        else if (Input.IsActionJustReleased("attack_3") && _playerAsc.IsCharging)
        {
            AbilityActivationResult rel = _playerAsc.ReleaseChargedAbility();
            if (rel.Succeeded)
            {
                _sfx.Play(AnimeSfxKind.BeamRoar, rel.ComputedPowerMultiplier >= 1.25f ? 0.85f : 1.15f);
                VfxFactory.SpawnEnergyProjectile(realmRoot, _energyShader, _playerBody.GlobalPosition, _bossBody.GlobalPosition,
                    new Color(1.0f, 0.24f, 0.12f), radius: 0.48f * rel.ComputedPowerMultiplier);

                float dmg = 145f * rel.ComputedPowerMultiplier * (_resonanceTracker.IsBurstActive ? 1.25f : 1f);
                ApplyDamageToBoss(dmg, 35f * rel.ComputedPowerMultiplier, isMelee: false);
                _hud.SetBanner($"🔥 SHAKKAHO! {rel.Reason} ({dmg:0} dmg)");
            }
        }

        if (Input.IsActionJustPressed("attack_4")) FireHotbarSlot(HotbarSlotId.Attack4);

        // Defense Hotbar (Q / F / X)
        if (Input.IsActionJustPressed("defense_1")) FireHotbarSlot(HotbarSlotId.Defense1);
        if (Input.IsActionJustPressed("defense_2")) FireHotbarSlot(HotbarSlotId.Defense2);
        if (Input.IsActionJustPressed("defense_3")) FireHotbarSlot(HotbarSlotId.Defense3);

        // Locomotion (Ground OR Vollstandig 3D Flight!)
        if (!_playerAsc.CombatFsm.IsInHitstop)
        {
            Vector3 moveDir = ReadMovementInput();
            float speed = _playerAsc.Attributes.GetCurrent(AttributeId.MoveSpeed) * (_resonanceTracker.IsBurstActive ? 1.18f : 1f);
            if (_playerAsc.IsCharging) speed *= 0.45f;

            bool isFlying = _playerAsc.Hotbar.ResolveLocomotionProfile() == LocomotionProfile.Flight3D;
            Vector3 vel = _playerBody.Velocity;
            vel.X = moveDir.X * speed;
            vel.Z = moveDir.Z * speed;

            if (isFlying)
            {
                float vert = 0f;
                if (Input.IsActionPressed("jump_ascend")) vert += 1f;
                if (Input.IsActionPressed("flight_descend")) vert -= 1f;
                vel.Y = vert * (speed * 0.85f);
            }
            else
            {
                if (!_playerBody.IsOnFloor())
                    vel.Y -= 22f * dt;
                else if (Input.IsActionJustPressed("jump_ascend"))
                    vel.Y = 8.8f;
            }

            _playerBody.Velocity = vel;
            _playerBody.MoveAndSlide();

            if (_lockedOn && !_bossDefeated)
            {
                Vector3 toBoss = _bossBody.GlobalPosition - _playerBody.GlobalPosition;
                toBoss.Y = 0f;
                if (toBoss.LengthSquared() > 0.01f)
                    _playerBody.LookAt(_playerBody.GlobalPosition + toBoss, Vector3.Up);
            }
            else if (moveDir.LengthSquared() > 0.01f)
            {
                _playerBody.LookAt(_playerBody.GlobalPosition + moveDir, Vector3.Up);
            }
        }
    }

    private void HandlePlayerProgressiveRelease()
    {
        string raceId = _raceOrder[_currentRaceIndex];

        if (raceId == "shinigami" && _playerAsc.Tags.HasTag(CoreTags.FormReleaseBankai))
        {
            _playerAsc.DeactivateTransformationLayer("layer_bankai_tensa");
            _playerAsc.DeactivateTransformationLayer("layer_shikai_zangetsu");
            ClearDomainBankaiDome();
            _hud.SetBanner("Sealed Zanpakuto.");
            return;
        }

        AbilityActivationResult rel = _playerAsc.TryActivateSlot(HotbarSlotId.ProgressiveRelease);
        if (!rel.Succeeded) return;

        _sfx.Play(AnimeSfxKind.BankaiBurst);
        _hud.TriggerInkImpactFlash(0.095f);
        _cameraShakeStrength = 0.45f;
        _playerLastAwakeningTick = _serverTick;
        VfxFactory.SpawnSparkBurst(_realms.GetRealmRoot(_realms.ActiveRealm), _playerBody.GlobalPosition + Vector3.Up * 1.4f, GetCurrentRaceColor(), 18);

        if (_resonanceTracker.RecordPartyAwakening(_playerAsc.OwnerId, _serverTick))
            TriggerResonanceBurstAnnouncement();

        if (_playerAsc.Tags.HasTag(CoreTags.FormReleaseBankai))
        {
            ClearDomainBankaiDome();
            _domainBankaiDome = VfxFactory.CreateDomainBankaiDome(_realms.GetRealmRoot(_realms.ActiveRealm), _domainShader, _playerBody.GlobalPosition);
            _hud.SetBanner("🔥 BANKAI: TENSA ZANGETSU! (Domain Dome Active!)");
        }
        else if (_playerAsc.Tags.HasTag(CoreTags.FormReleaseShikai))
        {
            _hud.SetBanner("⚡ SHIKAI: ZANGETSU! ([1] Getsuga Tensho Unlocked!)");
        }
        else if (_playerAsc.Tags.HasTag(CoreTags.FormReleaseResurreccion))
        {
            VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _playerBody.GlobalPosition, "+25% HP RESURRECCIÓN!", new Color(0.25f, 1f, 0.55f), 50);
            _hud.SetBanner("🔥 RESURRECCIÓN! +25% HP Restored &amp; Cero Oscuras Ready!");
        }
        else if (_playerAsc.Tags.HasTag(CoreTags.FormReleaseVollstandig))
        {
            _hud.SetBanner("🕊 QUINCY: VOLLSTÄNDIG! (3D Flight Active — Space Ascend / Ctrl Descend!)");
        }
        else
        {
            _hud.SetBanner("Returned to Base Form.");
        }
    }

    private void HandlePlayerOverlayOrStanceFlip()
    {
        if (_playerAsc.Tags.HasTag("Race.Quincy"))
        {
            string target = _playerAsc.Tags.HasTag(CoreTags.StanceBlutVene) ? "quincy_blut_arterie" : "quincy_blut_vene";
            if (_playerAsc.TryActivateAbility(target).Succeeded)
            {
                _sfx.Play(AnimeSfxKind.KidoChime, target == "quincy_blut_arterie" ? 1.25f : 0.85f);
                _hud.SetBanner(target == "quincy_blut_arterie"
                    ? "⚔ BLUT ARTERIE (+30% ATK / -15% DEF)"
                    : "🛡 BLUT VENE (+35% DEF / -15% ATK)");
            }
            return;
        }

        AbilityActivationResult maskRes = _playerAsc.TryActivateSlot(HotbarSlotId.OverlayCancel);
        if (!maskRes.Succeeded) return;

        _sfx.Play(AnimeSfxKind.BankaiBurst, 1.35f);
        _hud.TriggerInkImpactFlash(0.065f);
        _cameraShakeStrength = 0.28f;
        _hud.SetBanner(maskRes.TriggeredRecoveryCancel
            ? "👹 HOLLOW MASK RECOVERY CANCEL! (Frame-Positive Roman Cancel!)"
            : (_playerAsc.Tags.HasTag(CoreTags.FormOverlayHollowMask)
                ? "👹 VAIZARD HOLLOW MASK! ([3] Cero / [4] Bala Override Active!)"
                : "Hollow Mask dismissed."));
    }

    private void ExecutePlayerMelee(string abilityId, int weightTier, float rawDmg, float postureDmg)
    {
        // Upgrade a pending Boss clash hit directly into a synced 3-Beat Sword Clash!
        ClashContactOutcome upgraded = _clashArbiter.TryUpgradePendingHitToClash(
            _serverTick, _bossAsc, _playerAsc, weightTier, out SwordClashSession? clash);
        if (upgraded == ClashContactOutcome.SwordClashStarted && clash is not null)
        {
            BeginSwordClashVisuals(clash);
            return;
        }

        if (!_playerAsc.TryActivateAbility(abilityId).Succeeded) return;

        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        _sfx.Play(AnimeSfxKind.SwordSlash, 0.95f + (_serverTick % 5) * 0.04f);
        VfxFactory.SpawnSlashArc(realmRoot, _energyShader, _playerBody.GlobalPosition, _playerBody.Rotation.Y, GetCurrentRaceColor(),
            scale: _playerAsc.Tags.HasTag(CoreTags.FormReleaseBankai) ? 2.2f : 1.55f);
        _net.BroadcastAbilityVfx(abilityId, _playerBody.GlobalPosition, _playerBody.Rotation.Y);

        if (!_bossDefeated && _playerBody.GlobalPosition.DistanceTo(_bossBody.GlobalPosition) <= 4.8f)
        {
            float scale = (_playerAsc.Attributes.GetCurrent(AttributeId.AttackPower) / 100f) * (_resonanceTracker.IsBurstActive ? 1.25f : 1f);
            ApplyDamageToBoss(rawDmg * scale, postureDmg, isMelee: true);
            _playerAsc.CombatFsm.ApplyHitstop(3);
        }
    }

    private void FireHotbarSlot(HotbarSlotId slot)
    {
        AbilityActivationResult res = _playerAsc.TryActivateSlot(slot);
        if (!res.Succeeded) return;

        string? id = _playerAsc.Hotbar.ResolveSlot(slot);
        if (id == "kido_bakudo_81_danku")
        {
            _sfx.Play(AnimeSfxKind.KidoChime, 0.9f);
            VfxFactory.SpawnDankuBarrier(_realms.GetRealmRoot(_realms.ActiveRealm), _energyShader, _playerBody.GlobalPosition, _playerBody.Rotation.Y);
            _hud.SetBanner("🛡 BAKUDO #81: DANKU! (Projectile &amp; Beam Wall Active!)");
            return;
        }

        if (id == "kido_kaido_heal")
        {
            _sfx.Play(AnimeSfxKind.KidoChime, 1.3f);
            VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _playerBody.GlobalPosition, "+20% KAIDO HEAL", new Color(0.25f, 1f, 0.55f));
            return;
        }

        if (id is "arrancar_hierro_harden" or "quincy_blut_vene" or "quincy_blut_arterie")
        {
            _sfx.Play(AnimeSfxKind.KidoChime);
            _hud.SetBanner($"Activated {_dataPack.Abilities[id].DisplayName}!");
            return;
        }

        ResolveOffensiveArtEffect(slot);
    }

    private void ResolveOffensiveArtEffect(HotbarSlotId slot)
    {
        string? abilityId = _playerAsc.Hotbar.ResolveSlot(slot);
        if (abilityId is null || !_dataPack.Abilities.TryGetValue(abilityId, out AbilityDefinition? def)) return;

        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        Color color = GetCurrentRaceColor();
        _net.BroadcastAbilityVfx(abilityId, _playerBody.GlobalPosition, _playerBody.Rotation.Y);

        // Intercept Grimmjow's telegraphed Cero with any Beam.ClashEligible art!
        if (_bossBeamTelegraphTicks > 0 && def.AbilityTags.Contains(CoreTags.BeamClashEligible))
        {
            _bossBeamTelegraphTicks = 0;
            StartBeamClash();
            return;
        }

        bool isMelee = def.Primitive == AbilityPrimitive.MeleeComboChain;
        if (def.Primitive == AbilityPrimitive.ChanneledBeam)
        {
            _sfx.Play(AnimeSfxKind.BeamRoar);
            VfxFactory.SpawnVolumetricBeam(realmRoot, _energyShader, _playerBody.GlobalPosition, _bossBody.GlobalPosition, color);
        }
        else if (def.Primitive == AbilityPrimitive.ProjectileVolley)
        {
            _sfx.Play(AnimeSfxKind.SwordSlash, 1.25f);
            VfxFactory.SpawnEnergyProjectile(realmRoot, _energyShader, _playerBody.GlobalPosition, _bossBody.GlobalPosition, color,
                radius: 0.36f, isCrescentWave: abilityId.Contains("getsuga"));
        }
        else
        {
            _sfx.Play(AnimeSfxKind.SwordSlash);
            VfxFactory.SpawnSlashArc(realmRoot, _energyShader, _playerBody.GlobalPosition, _playerBody.Rotation.Y, color, 1.85f);
        }

        float dist = _playerBody.GlobalPosition.DistanceTo(_bossBody.GlobalPosition);
        if (!_bossDefeated && dist <= (isMelee ? 5.0f : 32.0f))
        {
            float baseDmg = def.PayloadEffects.FirstOrDefault()?.InstantDamage ?? 110f;
            float postureDmg = def.PayloadEffects.FirstOrDefault()?.InstantPostureDamage ?? 28f;
            float scale = (_playerAsc.Attributes.GetCurrent(AttributeId.AttackPower) / 100f) * (_resonanceTracker.IsBurstActive ? 1.25f : 1f);
            ApplyDamageToBoss(baseDmg * scale, postureDmg, isMelee);
            _playerAsc.CombatFsm.ApplyHitstop(isMelee ? 3 : 2);
            if (baseDmg >= 190f)
                _hud.TriggerInkImpactFlash(0.055f);
        }
    }

    private void StepAutonomousBossAi(float dt)
    {
        float dist = _bossBody.GlobalPosition.DistanceTo(_playerBody.GlobalPosition);
        bool playerAttacking = _playerAsc.CombatFsm.State is CombatState.AttackWindup or CombatState.AttackActive;
        AiDecision decision = _bossBrain.StepDecision(_bossAsc, dist, playerAttacking, _activeSwordClash is not null, _activeBeamClash is not null);

        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        Vector3 toPlayer = _playerBody.GlobalPosition - _bossBody.GlobalPosition;
        toPlayer.Y = 0f;
        Vector3 dir = toPlayer.LengthSquared() > 0.01f ? toPlayer.Normalized() : Vector3.Forward;

        if (dir.LengthSquared() > 0.01f)
            _bossBody.LookAt(_bossBody.GlobalPosition + dir, Vector3.Up);

        switch (decision.Intent)
        {
            case AiIntentKind.TriggerPhaseTransform:
                if (decision.AbilityId is not null)
                    _bossAsc.TryActivateAbility(decision.AbilityId);
                _sfx.Play(AnimeSfxKind.BankaiBurst, 0.78f);
                _hud.TriggerInkImpactFlash(0.10f);
                _cameraShakeStrength = 0.55f;
                VfxFactory.SpawnSparkBurst(realmRoot, _bossBody.GlobalPosition + Vector3.Up * 1.5f, new Color(0.20f, 0.75f, 1.0f), 22);
                VfxFactory.SpawnFloatingText(realmRoot, _bossBody.GlobalPosition, "RESURRECCIÓN: PANTERA!", new Color(0.25f, 0.85f, 1.0f), 58);
                if (decision.Callout is not null) _hud.SetBanner(decision.Callout);
                break;

            case AiIntentKind.TelegraphClashStrike:
                _bossClashTelegraphTicks = decision.TelegraphTicks;
                _sfx.Play(AnimeSfxKind.KidoChime, 0.72f);
                VfxFactory.SpawnSparkBurst(realmRoot, _bossBody.GlobalPosition + Vector3.Up * 1.6f, new Color(1.0f, 0.85f, 0.18f), 10);
                if (decision.Callout is not null) _hud.SetBanner(decision.Callout);
                break;

            case AiIntentKind.TelegraphBeamAttack:
                _bossBeamTelegraphTicks = decision.TelegraphTicks;
                _sfx.Play(AnimeSfxKind.CeroCharge);
                if (decision.Callout is not null) _hud.SetBanner(decision.Callout);
                break;

            case AiIntentKind.SonidoFlank:
                _sfx.Play(AnimeSfxKind.ShunpoZip, 0.82f);
                FighterVisualFactory.SpawnZanzoAfterimage(realmRoot, _bossBody.GlobalPosition, _bossBody.Rotation.Y, new Color(0.95f, 0.15f, 0.25f));
                Vector3 flankTarget = _playerBody.GlobalPosition - dir * 3.4f;
                _bossBody.GlobalPosition = new Vector3(Mathf.Clamp(flankTarget.X, -22f, 22f), _bossBody.GlobalPosition.Y, Mathf.Clamp(flankTarget.Z, -22f, 22f));
                break;

            case AiIntentKind.FireProjectile:
                _sfx.Play(AnimeSfxKind.SwordSlash, 1.3f);
                VfxFactory.SpawnEnergyProjectile(realmRoot, _energyShader, _bossBody.GlobalPosition, _playerBody.GlobalPosition, new Color(0.95f, 0.16f, 0.22f), 0.30f);
                (float bDmg, _) = _playerAsc.ReceiveDamage(68f, 18f, _bossAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), false);
                if (bDmg > 0f)
                    VfxFactory.SpawnFloatingText(realmRoot, _playerBody.GlobalPosition, $"-{bDmg:0}", new Color(1f, 0.3f, 0.25f));
                break;

            case AiIntentKind.GuardStance:
                if (decision.AbilityId is not null) _bossAsc.TryActivateAbility(decision.AbilityId);
                break;

            case AiIntentKind.MeleeCombo:
                _sfx.Play(AnimeSfxKind.SwordSlash, 0.85f);
                VfxFactory.SpawnSlashArc(realmRoot, _energyShader, _bossBody.GlobalPosition, _bossBody.Rotation.Y, new Color(0.95f, 0.16f, 0.24f), 1.65f);
                if (dist <= 4.4f)
                {
                    ClashContactOutcome res = _clashArbiter.EvaluateMeleeOverlap(
                        _serverTick, _bossAsc, _playerAsc, 88f, 24f, attackerWeightTier: 1, defenderRttMs: 40f, out SwordClashSession? clash);
                    if (res == ClashContactOutcome.SwordClashStarted && clash is not null)
                        BeginSwordClashVisuals(clash);
                }
                break;

            case AiIntentKind.Approach:
                MoveAiBody(_bossBody, dir * 6.2f, dt);
                break;

            case AiIntentKind.StrafeCircle:
                Vector3 right = new Vector3(-dir.Z, 0f, dir.X) * _bossBrain.StrafeDirection;
                MoveAiBody(_bossBody, right * 4.4f, dt);
                break;
        }
    }

    private void StepAiSquadmates(float dt)
    {
        if (_squadmates.Count == 0 || _bossDefeated) return;
        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        bool recentlyAwakened = (_serverTick - _playerLastAwakeningTick) <= ResonanceBurstTracker.ChainWindowTicks;

        foreach (SquadmateActor ally in _squadmates)
        {
            ally.Asc.StepTick();
            float dist = ally.Body.GlobalPosition.DistanceTo(_bossBody.GlobalPosition);
            Vector3 toBoss = _bossBody.GlobalPosition - ally.Body.GlobalPosition;
            toBoss.Y = 0f;
            Vector3 dir = toBoss.LengthSquared() > 0.01f ? toBoss.Normalized() : Vector3.Forward;
            if (dir.LengthSquared() > 0.01f)
                ally.Body.LookAt(ally.Body.GlobalPosition + dir, Vector3.Up);

            AiDecision dec = ally.Brain.StepDecision(
                ally.Asc, dist,
                _activeSwordClash is not null, _activeSwordClash is { CoopAssistApplied: false },
                _activeBeamClash is not null, _activeBeamClash is not null,
                recentlyAwakened);

            switch (dec.Intent)
            {
                case AiIntentKind.CoopClashAssist when _activeSwordClash is not null:
                    _activeSwordClash.ApplyCoopAssist(_playerAsc.OwnerId, 30f);
                    _sfx.Play(AnimeSfxKind.KidoChime, 1.35f);
                    VfxFactory.SpawnEnergyProjectile(realmRoot, _energyShader, ally.Body.GlobalPosition, _bossBody.GlobalPosition, ally.ReiatsuColor, 0.34f);
                    VfxFactory.SpawnFloatingText(realmRoot, _bossBody.GlobalPosition, "CO-OP ASSIST! +30", ally.ReiatsuColor, 50);
                    if (dec.Callout is not null) _hud.SetBanner(dec.Callout);
                    break;

                case AiIntentKind.CoopBeamAssist when _activeBeamClash is not null:
                    if (_activeBeamClash.JoinBeamAssist(ally.Asc.OwnerId, sideA: true))
                    {
                        _sfx.Play(AnimeSfxKind.BeamRoar, 1.25f);
                        VfxFactory.SpawnVolumetricBeam(realmRoot, _energyShader, ally.Body.GlobalPosition, _clashVfxOrb.GlobalPosition, ally.ReiatsuColor, 0.28f, 0.65f);
                        if (dec.Callout is not null) _hud.SetBanner(dec.Callout);
                    }
                    break;

                case AiIntentKind.TriggerPhaseTransform when dec.AbilityId is not null:
                    if (ally.Asc.TryActivateAbility(dec.AbilityId).Succeeded)
                    {
                        _sfx.Play(AnimeSfxKind.BankaiBurst, 1.2f);
                        if (_resonanceTracker.RecordPartyAwakening(ally.Asc.OwnerId, _serverTick))
                            TriggerResonanceBurstAnnouncement();
                        if (dec.Callout is not null) _hud.SetBanner(dec.Callout);
                    }
                    break;

                case AiIntentKind.FireProjectile:
                    VfxFactory.SpawnEnergyProjectile(realmRoot, _energyShader, ally.Body.GlobalPosition, _bossBody.GlobalPosition, ally.ReiatsuColor, 0.25f);
                    ApplyDamageToBoss(42f, 10f, isMelee: false);
                    break;

                case AiIntentKind.MeleeCombo:
                    VfxFactory.SpawnSlashArc(realmRoot, _energyShader, ally.Body.GlobalPosition, ally.Body.Rotation.Y, ally.ReiatsuColor, 1.3f);
                    ApplyDamageToBoss(52f, 14f, isMelee: true);
                    break;

                case AiIntentKind.Approach:
                    MoveAiBody(ally.Body, dir * 6.0f, dt);
                    break;

                case AiIntentKind.RetreatKite:
                    MoveAiBody(ally.Body, -dir * 5.2f, dt);
                    break;

                case AiIntentKind.StrafeCircle:
                    MoveAiBody(ally.Body, new Vector3(-dir.Z, 0f, dir.X) * 3.8f, dt);
                    break;
            }
        }
    }

    private void StepBossTelegraphs()
    {
        if (_bossClashTelegraphTicks > 0)
        {
            _bossClashTelegraphTicks--;
            if (_bossClashTelegraphTicks == 0)
            {
                ClashContactOutcome outcome = _clashArbiter.EvaluateMeleeOverlap(
                    _serverTick, _bossAsc, _playerAsc, 140f, 38f, attackerWeightTier: 2, defenderRttMs: 60f, out SwordClashSession? clash);
                if (outcome == ClashContactOutcome.SwordClashStarted && clash is not null)
                    BeginSwordClashVisuals(clash);
            }
        }

        if (_bossBeamTelegraphTicks > 0)
        {
            _bossBeamTelegraphTicks--;
            if (_bossBeamTelegraphTicks == 0)
            {
                Node3D root = _realms.GetRealmRoot(_realms.ActiveRealm);
                _sfx.Play(AnimeSfxKind.BeamRoar, 0.8f);
                VfxFactory.SpawnVolumetricBeam(root, _energyShader, _bossBody.GlobalPosition, _playerBody.GlobalPosition, new Color(0.98f, 0.12f, 0.18f), 0.55f);
                (float dmg, _) = _playerAsc.ReceiveDamage(190f, 48f, _bossAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), false);
                _cameraShakeStrength = 0.42f;
                VfxFactory.SpawnFloatingText(root, _playerBody.GlobalPosition, $"-{dmg:0} CERO!", new Color(1f, 0.15f, 0.2f), 54);
                _hud.SetBanner($"🔴 Grimmjow's Cero hit for {dmg:0}! (Fire [4] or [1] during charge to Beam Clash!)");
            }
        }
    }

    private void BeginSwordClashVisuals(SwordClashSession session)
    {
        _activeSwordClash = session;
        _sfx.Play(AnimeSfxKind.SwordClash);
        _hud.TriggerInkImpactFlash(0.09f);
        _cameraShakeStrength = 0.40f;
        _clashVfxOrb.Visible = true;
        _clashVfxOrb.GlobalPosition = (_playerBody.GlobalPosition + _bossBody.GlobalPosition) * 0.5f + new Vector3(0f, 1.35f, 0f);
        VfxFactory.SpawnSparkBurst(_realms.GetRealmRoot(_realms.ActiveRealm), _clashVfxOrb.GlobalPosition, new Color(1f, 0.85f, 0.35f), 16);
        _hud.SetBanner("⚔ BLADE LOCK! Tap [LMB] on the 3 Rhythmic Beats (Hold [Shift] = Reiatsu Surge)!");
    }

    private void StepActiveSwordClash()
    {
        if (_activeSwordClash is null) return;

        if (_serverTick % 12 == 0)
            VfxFactory.SpawnSparkBurst(_realms.GetRealmRoot(_realms.ActiveRealm), _clashVfxOrb.GlobalPosition, new Color(1f, 0.78f, 0.25f), 4);

        if (Input.IsActionJustPressed("light_attack") || Input.IsActionJustPressed("guard_parry"))
        {
            bool surge = Input.IsActionPressed("blink_dash");
            BeatRating rating = _activeSwordClash.SubmitTimingInput(_playerAsc.OwnerId, _serverTick, _playerAsc, surge);
            if (rating == BeatRating.Perfect)
            {
                _sfx.Play(AnimeSfxKind.SwordClash, 1.18f);
                _hud.TriggerInkImpactFlash(0.045f);
                _cameraShakeStrength = 0.32f;
                _hud.SetBanner(surge ? "🔥 PERFECT REIATSU SURGE BEAT!" : "✨ PERFECT CLASH BEAT!");
            }
            else if (rating == BeatRating.Good)
            {
                _sfx.Play(AnimeSfxKind.SwordClash, 0.96f);
                _hud.SetBanner("✓ GOOD CLASH BEAT!");
            }
            else
            {
                _hud.SetBanner("✕ EARLY SPAM LOCKOUT (250ms — Time the beat!)");
            }
        }

        if (_activeSwordClash.BeatTicks.Contains(_serverTick))
            _activeSwordClash.SubmitTimingInput(_bossAsc.OwnerId, _serverTick + 5, _bossAsc);

        ClashWinner winner = _activeSwordClash.EvaluateAtTick(_serverTick);
        if (winner != ClashWinner.InProgress)
        {
            _clashVfxOrb.Visible = false;
            _playerAsc.CombatFsm.ReturnToNeutral();
            _bossAsc.CombatFsm.ReturnToNeutral();
            _hud.TriggerInkImpactFlash(0.095f);
            _sfx.Play(AnimeSfxKind.BankaiBurst, 1.15f);

            if (winner == ClashWinner.FighterA || _activeSwordClash.MomentumA > _activeSwordClash.MomentumB)
            {
                _bossAsc.CombatFsm.EnterGuardBroken();
                ApplyDamageToBoss(150f, 80f, isMelee: true);
                _progression.HandleEvent(_playerAsc, new CombatTelemetryEvent(CombatEventKind.SwordClashWon, "clash", new[] { CoreTags.PillarZanjutsu }, 10f));
                VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _bossBody.GlobalPosition, "GUARD BROKEN!", new Color(1f, 0.85f, 0.2f), 58);
                _hud.SetBanner("🏆 SWORD CLASH WON! Grimmjow GUARD BROKEN (1.2s Punish Window)!");
            }
            else if (winner == ClashWinner.DrawNeutralReset)
            {
                _hud.SetBanner("⚔ CLASH DRAW — Explosive Neutral Reset!");
            }
            else
            {
                _playerAsc.CombatFsm.EnterGuardBroken();
                _hud.SetBanner("💥 CLASH LOST — Guard Broken!");
            }

            _activeSwordClash = null;
        }
    }

    private void StartBeamClash()
    {
        _activeBeamClash = new BeamClashEntity($"beam_{_serverTick}", _playerAsc.OwnerId, _bossAsc.OwnerId, _serverTick);
        _playerAsc.CombatFsm.EnterBeamStruggle();
        _bossAsc.CombatFsm.EnterBeamStruggle();
        _clashVfxOrb.Visible = true;
        _sfx.Play(AnimeSfxKind.BeamRoar);
        _hud.TriggerInkImpactFlash(0.095f);
        _cameraShakeStrength = 0.45f;
        _hud.SetBanner("⚡ BEAM CLASH! Hold [LMB] (Pour Reiatsu) + Tap [SPACE] (Resonance Pulses)!");
    }

    private void StepActiveBeamClash()
    {
        if (_activeBeamClash is null) return;

        bool pour = Input.IsActionPressed("light_attack");
        if (Input.IsActionJustPressed("jump_ascend"))
        {
            _activeBeamClash.TriggerResonancePulse(sideA: true, 0.14f);
            _sfx.Play(AnimeSfxKind.KidoChime, 1.4f);
            _hud.TriggerInkImpactFlash(0.04f);
            _cameraShakeStrength = 0.25f;
        }

        ClashWinner winner = _activeBeamClash.StepTick(_serverTick, _playerAsc, _bossAsc, pourA: pour, pourB: true);

        Vector3 mid = _playerBody.GlobalPosition.Lerp(_bossBody.GlobalPosition, (_activeBeamClash.Progress + 1f) * 0.5f);
        _clashVfxOrb.GlobalPosition = mid + new Vector3(0f, 1.35f, 0f);
        _clashVfxOrb.Scale = Vector3.One * (1.25f + Mathf.Abs(_activeBeamClash.Progress) * 1.25f);

        if (_serverTick % 10 == 0)
        {
            Node3D root = _realms.GetRealmRoot(_realms.ActiveRealm);
            VfxFactory.SpawnVolumetricBeam(root, _energyShader, _playerBody.GlobalPosition, _clashVfxOrb.GlobalPosition, GetCurrentRaceColor(), 0.30f, 0.18f);
            VfxFactory.SpawnVolumetricBeam(root, _energyShader, _bossBody.GlobalPosition, _clashVfxOrb.GlobalPosition, new Color(0.98f, 0.12f, 0.20f), 0.32f, 0.18f);
        }

        if (winner != ClashWinner.InProgress)
        {
            _clashVfxOrb.Visible = false;
            _clashVfxOrb.Scale = Vector3.One;
            _playerAsc.CombatFsm.ReturnToNeutral();
            _bossAsc.CombatFsm.ReturnToNeutral();
            _hud.TriggerInkImpactFlash(0.10f);
            _sfx.Play(AnimeSfxKind.BankaiBurst);

            if (winner == ClashWinner.FighterA)
            {
                ApplyDamageToBoss(320f, 90f, isMelee: false);
                _hud.SetBanner("🏆 BEAM CLASH VICTORY! Your Reiatsu obliterated Grimmjow's Cero!");
            }
            else
            {
                _playerAsc.ReceiveDamage(210f, 65f, _bossAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), false);
                _hud.SetBanner("💥 BEAM CLASH LOST! Cero blasted through!");
            }

            _activeBeamClash = null;
        }
    }

    private void ApplyDamageToBoss(float rawDmg, float postureDmg, bool isMelee)
    {
        if (_bossDefeated) return;

        // Enforce Phase 2 Resurreccion gate so high-level players never skip phase drama
        float beforeHp = _bossAsc.Attributes.GetCurrent(AttributeId.Health);
        float maxHp = _bossAsc.Attributes.GetCurrent(AttributeId.MaxHealth);
        (float dmg, float reflected) = _bossAsc.ReceiveDamage(rawDmg, postureDmg, _playerAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), isMelee);

        if (!_bossBrain.Phase2Triggered && beforeHp > maxHp * 0.58f && _bossAsc.Attributes.GetCurrent(AttributeId.Health) < maxHp * 0.55f)
            _bossAsc.Attributes.SetBase(AttributeId.Health, maxHp * 0.56f);

        if (dmg > 0f)
        {
            _sfx.Play(AnimeSfxKind.HitImpact);
            _cameraShakeStrength = Mathf.Max(_cameraShakeStrength, 0.18f);
            VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _bossBody.GlobalPosition, $"-{dmg:0}", new Color(1.0f, 0.84f, 0.25f));
        }

        if (reflected > 0f)
            _playerAsc.ReceiveDamage(reflected, 4f, _bossAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade), false);
    }

    private void HandleBossDefeated()
    {
        _bossDefeated = true;
        _bossAsc.CombatFsm.EnterDowned();
        _sfx.Play(AnimeSfxKind.BankaiBurst, 0.75f);
        _hud.TriggerInkImpactFlash(0.12f);

        // Claim Contested Seat #6 (Espada) on atomic ledger &amp; level up Reiatsu Grade
        if (_seatLedger.ClaimSeatViaDuel("Espada", 6, _playerAsc.OwnerId, "ai_espada_6"))
            _claimedSeatBadge = "Espada #6 (Sovereign!)";

        _playerAsc.Attributes.ModifyBase(AttributeId.ReiatsuGrade, 5f);
        SaveCharacterSnapshot();
        VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _bossBody.GlobalPosition, "VICTORY! SEAT #6 CLAIMED!", new Color(1f, 0.9f, 0.3f), 60);
        _hud.SetBanner("🏆 GRIMMJOW DEFEATED! Claimed Contested Seat #6 · +5 Reiatsu Grade · Saved! (Press [F4] to Rematch)");
    }

    private void ToggleAiSquadmates()
    {
        _squadEnabled = !_squadEnabled;
        ClearSquadmateNodes();

        if (_squadEnabled)
        {
            var uryuAsc = CreateAsc("ally_uryu", "quincy");
            var shinjiAsc = CreateAsc("ally_shinji", "shinigami");
            _squadmates.Add(new SquadmateActor
            {
                Asc = uryuAsc,
                Brain = new SquadmateAiBrain("Uryu Ishida", SquadmateRole.QuincyMarksman),
                Body = null!,
                Rig = null!,
                ReiatsuColor = new Color(0.20f, 0.85f, 1.0f)
            });
            _squadmates.Add(new SquadmateActor
            {
                Asc = shinjiAsc,
                Brain = new SquadmateAiBrain("Shinji Hirako", SquadmateRole.VaizardBrawler),
                Body = null!,
                Rig = null!,
                ReiatsuColor = new Color(0.95f, 0.80f, 0.20f)
            });

            _truceState.AddMemberFaction("Wandenreich");
            _truceState.AddMemberFaction("SoulSociety");
            SpawnSquadmatesInRealm(_realms.ActiveRealm);
            RescaleBossForPartySize();
            _hud.SetBanner("🤝 AI SQUAD DEPLOYED (Uryu + Shinji)! Cross-Faction Truce ON · Dynamic 3P Boss Scaling (2.05x HP)!");
        }
        else
        {
            _truceState = new PartyTruceState(_dataPack.Races[_raceOrder[_currentRaceIndex]].Faction);
            RescaleBossForPartySize();
            _hud.SetBanner("Solo Mode restored (Boss dynamically rescaled back to 1.00x HP preserving HP%).");
        }
    }

    private void RescaleBossForPartySize()
    {
        int partySize = 1 + _squadmates.Count + _net.RemotePeers.Count;
        (float nextMax, float nextCur) = CoopScalingCalculator.RescaleBossHealthPreservingPercent(
            BossBaseSoloHp,
            _bossAsc.Attributes.GetCurrent(AttributeId.Health),
            _bossAsc.Attributes.GetCurrent(AttributeId.MaxHealth),
            partySize);
        _bossAsc.Attributes.SetBase(AttributeId.MaxHealth, nextMax);
        _bossAsc.Attributes.SetBase(AttributeId.Health, nextCur);
    }

    private void TriggerResonanceBurstAnnouncement()
    {
        _sfx.Play(AnimeSfxKind.BankaiBurst, 1.4f);
        _hud.TriggerInkImpactFlash(0.10f);
        VfxFactory.SpawnFloatingText(_realms.GetRealmRoot(_realms.ActiveRealm), _playerBody.GlobalPosition, "🔥 CHAIN RESONANCE BURST!", new Color(1.0f, 0.88f, 0.25f), 58);
    }

    private void SaveCharacterSnapshot()
    {
        _saveVersion++;
        var snap = new CharacterSaveSnapshot(
            _playerAsc.OwnerId,
            "local_account",
            "Player",
            _raceOrder[_currentRaceIndex],
            (int)_playerAsc.Attributes.GetCurrent(AttributeId.ReiatsuGrade),
            _playerAsc.Attributes.GetCurrent(AttributeId.PillarZanjutsu),
            _playerAsc.Attributes.GetCurrent(AttributeId.PillarHoho),
            _playerAsc.Attributes.GetCurrent(AttributeId.PillarHakuda),
            _playerAsc.Attributes.GetCurrent(AttributeId.PillarArts),
            _realms.ActiveRealm,
            _saveVersion,
            DateTimeOffset.UtcNow);
        _ = _persistence.SaveCharacterAsync(snap);
        _hud.SetBanner($"💾 Saved {snap.RaceId} (Grade {snap.ReiatsuGrade}, v{snap.SaveVersion}) to user://saves/");
    }

    private void HandleRealmChanged(RealmId nextRealm, float reishiDensity)
    {
        _playerAsc.Attributes.SetBase(AttributeId.ReishiDensity, reishiDensity);
        _bossAsc.Attributes.SetBase(AttributeId.ReishiDensity, reishiDensity);
        foreach (SquadmateActor ally in _squadmates)
            ally.Asc.Attributes.SetBase(AttributeId.ReishiDensity, reishiDensity);

        _net.SetPeerRealm(1, nextRealm);
        SpawnWorldActorsInRealm(nextRealm);
        string cloak = _truceState.RequiresConcealmentCloak(_dataPack.Races[_raceOrder[_currentRaceIndex]].Faction, nextRealm.ToString().ToLowerInvariant())
            ? " · Concealment Cloak ON"
            : "";
        _hud.SetBanner($"🌀 REALM -> {nextRealm} (Isolated World3D @ (0,0,0), Reishi {reishiDensity:0.00}x{cloak})");
    }

    private void HandleRemotePeerVfx(long peerId, string abilityId, Vector3 pos, float yaw)
    {
        if (_net.GetPeerRealm(peerId) != _realms.ActiveRealm) return;
        VfxFactory.SpawnSlashArc(_realms.GetRealmRoot(_realms.ActiveRealm), _energyShader, pos, yaw, new Color(0.25f, 0.88f, 1.0f), 1.6f);
    }

    private void SyncRemoteMultiplayerAvatars()
    {
        Node3D realmRoot = _realms.GetRealmRoot(_realms.ActiveRealm);
        foreach ((long peerId, RemotePeerSnapshot snap) in _net.RemotePeers)
        {
            bool sameRealm = snap.Realm == _realms.ActiveRealm;
            if (!_remotePeerAvatars.TryGetValue(peerId, out var avatar))
            {
                if (!sameRealm) continue;
                CharacterBody3D body = CreateActorBody($"remote_peer_{peerId}", snap.Position);
                realmRoot.AddChild(body);
                FighterVisualRig rig = FighterVisualFactory.BuildStylizedFighter(
                    body, _celShader, _outlineShader,
                    new Color(0.10f, 0.14f, 0.22f), new Color(0.95f, 0.95f, 0.98f),
                    new Color(0.15f, 0.20f, 0.30f), new Color(0.22f, 0.85f, 1.0f));
                avatar = (body, rig);
                _remotePeerAvatars[peerId] = avatar;
            }

            avatar.Body.Visible = sameRealm;
            if (sameRealm)
            {
                avatar.Body.GlobalPosition = avatar.Body.GlobalPosition.Lerp(snap.Position, 0.35f);
                avatar.Body.Rotation = new Vector3(0f, snap.Yaw, 0f);
                avatar.Rig.HollowMaskNode.Visible = snap.HasMask;
                avatar.Rig.AuraRingMesh.Visible = snap.HasBankai || snap.HasMask;
            }
        }
    }

    private void SpawnWorldActorsInRealm(RealmId realm)
    {
        Node3D realmRoot = _realms.GetRealmRoot(realm);

        ClearDomainBankaiDome();
        _playerBody?.QueueFree();
        _bossBody?.QueueFree();
        _camera?.QueueFree();
        _clashVfxOrb?.QueueFree();
        foreach (var avatar in _remotePeerAvatars.Values)
            avatar.Body.QueueFree();
        _remotePeerAvatars.Clear();

        string raceId = _raceOrder[_currentRaceIndex];
        (Color outfit, Color sash, Color hair, Color reiatsu, bool mask, bool bow) = raceId switch
        {
            "arrancar" => (new Color(0.92f, 0.93f, 0.96f), new Color(0.08f, 0.09f, 0.12f), new Color(0.12f, 0.14f, 0.18f), new Color(0.16f, 0.95f, 0.45f), true, false),
            "quincy" => (new Color(0.95f, 0.96f, 0.99f), new Color(0.18f, 0.45f, 0.92f), new Color(0.12f, 0.16f, 0.28f), new Color(0.20f, 0.85f, 1.0f), false, true),
            _ => (new Color(0.07f, 0.08f, 0.11f), new Color(0.92f, 0.93f, 0.95f), new Color(0.96f, 0.46f, 0.12f), new Color(1.0f, 0.44f, 0.10f), false, false)
        };

        _playerBody = CreateActorBody("player_fighter", new Vector3(0f, 1.0f, 5.5f));
        realmRoot.AddChild(_playerBody);
        _playerRig = FighterVisualFactory.BuildStylizedFighter(
            _playerBody, _celShader, _outlineShader, outfit, sash, hair, reiatsu, mask, bow);

        _bossBody = CreateActorBody("boss_grimmjow", new Vector3(0f, 1.0f, -5.5f));
        realmRoot.AddChild(_bossBody);
        _bossRig = FighterVisualFactory.BuildStylizedFighter(
            _bossBody, _celShader, _outlineShader,
            outfitColor: new Color(0.92f, 0.93f, 0.96f),
            accentSashColor: new Color(0.08f, 0.09f, 0.12f),
            hairColor: new Color(0.24f, 0.65f, 0.96f),
            reiatsuColor: new Color(0.95f, 0.14f, 0.22f),
            startWithMaskVisible: true);
        _bossBody.LookAt(_playerBody.GlobalPosition, Vector3.Up);

        if (_squadEnabled)
            SpawnSquadmatesInRealm(realm);

        _camera = new Camera3D
        {
            Name = "combat_camera",
            Current = true,
            Fov = 64f,
            Position = new Vector3(0f, 4.4f, 12.0f)
        };
        realmRoot.AddChild(_camera);

        _clashVfxOrb = new MeshInstance3D
        {
            Name = "clash_vfx_orb",
            Visible = false,
            Mesh = new SphereMesh { Radius = 0.70f, Height = 1.4f },
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(1.0f, 0.86f, 0.35f),
                EmissionEnabled = true,
                Emission = new Color(1.0f, 0.60f, 0.14f),
                EmissionEnergyMultiplier = 5.5f
            }
        };
        realmRoot.AddChild(_clashVfxOrb);
    }

    private void SpawnSquadmatesInRealm(RealmId realm)
    {
        Node3D realmRoot = _realms.GetRealmRoot(realm);
        for (int i = 0; i < _squadmates.Count; i++)
        {
            SquadmateActor ally = _squadmates[i];
            ally.Body?.QueueFree();
            Vector3 spawnPos = new Vector3(i == 0 ? -5.5f : 5.5f, 1.0f, 4.5f);
            ally.Body = CreateActorBody($"squad_{i}", spawnPos);
            realmRoot.AddChild(ally.Body);

            bool isQuincy = ally.Brain.Role == SquadmateRole.QuincyMarksman;
            ally.Rig = FighterVisualFactory.BuildStylizedFighter(
                ally.Body, _celShader, _outlineShader,
                outfitColor: isQuincy ? new Color(0.95f, 0.96f, 0.99f) : new Color(0.08f, 0.09f, 0.12f),
                accentSashColor: isQuincy ? new Color(0.18f, 0.45f, 0.92f) : new Color(0.92f, 0.82f, 0.25f),
                hairColor: isQuincy ? new Color(0.12f, 0.16f, 0.28f) : new Color(0.94f, 0.80f, 0.25f),
                reiatsuColor: ally.ReiatsuColor,
                startWithMaskVisible: false,
                isQuincyBowDefault: isQuincy);
        }
    }

    private void ClearSquadmateNodes()
    {
        foreach (SquadmateActor ally in _squadmates)
            ally.Body?.QueueFree();
        _squadmates.Clear();
    }

    private void SyncAllRigVisuals(float timeSec)
    {
        bool hasBankai = _playerAsc.Tags.HasTag(CoreTags.FormReleaseBankai);
        bool hasShikai = _playerAsc.Tags.HasTag(CoreTags.FormReleaseShikai);
        bool hasMask = _playerAsc.Tags.HasTag(CoreTags.FormOverlayHollowMask);
        bool hasRes = _playerAsc.Tags.HasTag(CoreTags.FormReleaseResurreccion);
        bool hasVoll = _playerAsc.Tags.HasTag(CoreTags.FormReleaseVollstandig);

        _playerRig.HollowMaskNode.Visible = hasMask || _playerAsc.Tags.HasTag("Race.Arrancar");
        _playerRig.AuraRingMesh.Visible = hasShikai || hasBankai || hasMask || hasRes || hasVoll || _resonanceTracker.IsBurstActive;
        _playerRig.AuraRingMesh.RotateY(0.07f);
        _playerRig.SwordBladeMesh.Scale = new Vector3(hasShikai && !hasBankai ? 2.1f : 1.0f, hasBankai ? 1.50f : (hasShikai ? 1.25f : 1.0f), 1.0f);

        Color rim = hasBankai
            ? new Color(0.95f, 0.08f, 0.16f)
            : (hasShikai ? new Color(0.20f, 0.72f, 1.0f) : GetCurrentRaceColor());
        _playerRig.BodyMaterial.SetShaderParameter("reiatsu_rim_color", rim);
        _playerRig.BladeMaterial.SetShaderParameter("reiatsu_rim_color", rim);
        _playerRig.BodyMaterial.SetShaderParameter("hit_flash_amount", _playerAsc.CombatFsm.IsInHitstop ? 0.65f : 0.0f);

        FighterVisualFactory.AnimateRigPose(_playerRig, _playerAsc, timeSec, Mathf.Clamp(_playerBody.Velocity.Length() / 10f, 0f, 1f));

        // Boss Visuals
        bool bossRes = _bossAsc.Tags.HasTag(CoreTags.FormReleaseResurreccion);
        _bossRig.AuraRingMesh.Visible = bossRes || _bossClashTelegraphTicks > 0 || _bossBeamTelegraphTicks > 0;
        _bossRig.AuraRingMesh.RotateY(-0.08f);
        _bossRig.BodyMaterial.SetShaderParameter("reiatsu_rim_color",
            _bossClashTelegraphTicks > 0 ? new Color(1.0f, 0.85f, 0.15f)
            : (bossRes ? new Color(0.20f, 0.78f, 1.0f) : new Color(0.95f, 0.14f, 0.22f)));
        FighterVisualFactory.AnimateRigPose(_bossRig, _bossAsc, timeSec, Mathf.Clamp(_bossBody.Velocity.Length() / 10f, 0f, 1f));

        // Squadmate Visuals
        foreach (SquadmateActor ally in _squadmates)
        {
            if (ally.Rig is null) continue;
            ally.Rig.HollowMaskNode.Visible = ally.Asc.Tags.HasTag(CoreTags.FormOverlayHollowMask);
            ally.Rig.AuraRingMesh.Visible = ally.Asc.Tags.HasTag(CoreTags.FormOverlayHollowMask)
                || ally.Asc.Tags.HasTag(CoreTags.FormReleaseVollstandig)
                || _resonanceTracker.IsBurstActive;
            ally.Rig.AuraRingMesh.RotateY(0.06f);
            FighterVisualFactory.AnimateRigPose(ally.Rig, ally.Asc, timeSec, Mathf.Clamp(ally.Body.Velocity.Length() / 10f, 0f, 1f));
        }
    }

    private void UpdateCamera(float dt)
    {
        Vector3 focus = _lockedOn && !_bossDefeated
            ? _playerBody.GlobalPosition.Lerp(_bossBody.GlobalPosition, 0.36f) + new Vector3(0f, 1.45f, 0f)
            : _playerBody.GlobalPosition + new Vector3(0f, 1.55f, 0f);

        Vector3 offset = _lockedOn && !_bossDefeated
            ? (_playerBody.GlobalPosition - _bossBody.GlobalPosition).Normalized() * 7.2f + new Vector3(2.4f, 3.6f, 0f)
            : new Vector3(0f, 3.8f, 7.8f);

        if (offset.LengthSquared() < 1f)
            offset = new Vector3(0f, 3.8f, 7.8f);

        Vector3 shake = Vector3.Zero;
        if (_cameraShakeStrength > 0.005f)
        {
            shake = new Vector3(
                MathF.Sin(_serverTick * 1.9f) * _cameraShakeStrength,
                MathF.Cos(_serverTick * 2.3f) * _cameraShakeStrength,
                0f);
            _cameraShakeStrength = Mathf.Max(0f, _cameraShakeStrength - dt * 2.4f);
        }

        _camera.GlobalPosition = _camera.GlobalPosition.Lerp(_playerBody.GlobalPosition + offset, Mathf.Clamp(dt * 8.5f, 0f, 1f)) + shake;
        _camera.LookAt(focus, Vector3.Up);
    }

    private Vector3 ReadMovementInput()
    {
        float x = Input.GetAxis("move_left", "move_right");
        float z = Input.GetAxis("move_forward", "move_back");
        if (Mathf.IsZeroApprox(x) && Mathf.IsZeroApprox(z))
            return Vector3.Zero;

        Basis camBasis = _camera.GlobalTransform.Basis;
        Vector3 forward = new Vector3(camBasis.Z.X, 0f, camBasis.Z.Z).Normalized();
        Vector3 right = new Vector3(camBasis.X.X, 0f, camBasis.X.Z).Normalized();
        return (right * x + forward * z).Normalized();
    }

    private Color GetCurrentRaceColor() => _raceOrder[_currentRaceIndex] switch
    {
        "arrancar" => new Color(0.16f, 0.95f, 0.45f),
        "quincy" => new Color(0.20f, 0.85f, 1.0f),
        _ => new Color(1.0f, 0.44f, 0.10f)
    };

    private void InitializePlayerRace(string raceId)
    {
        _playerAsc = CreateAsc("player_local", raceId);
        _playerAsc.Attributes.SetBase(AttributeId.ReiatsuGrade, 25f);
        _progression.Attach(_playerAsc);
        _truceState = new PartyTruceState(_dataPack.Races[raceId].Faction);
        if (_squadEnabled)
        {
            _truceState.AddMemberFaction("Wandenreich");
            _truceState.AddMemberFaction("SoulSociety");
        }
    }

    private void InitializeBoss()
    {
        _bossDefeated = false;
        _bossAsc = CreateAsc("boss_grimmjow", "arrancar");
        _bossAsc.Attributes.SetBase(AttributeId.ReiatsuGrade, 28f);
        _bossAsc.Attributes.SetBase(AttributeId.MaxHealth, BossBaseSoloHp);
        _bossAsc.Attributes.SetBase(AttributeId.Health, BossBaseSoloHp);
        _bossBrain = new BossAiBrain();
    }

    private void ClearDomainBankaiDome()
    {
        _domainBankaiDome?.QueueFree();
        _domainBankaiDome = null;
    }

    private AbilitySystemComponent CreateAsc(string id, string raceId)
    {
        var asc = new AbilitySystemComponent(id);
        asc.RegisterAbilities(_dataPack.Abilities.Values);
        asc.RegisterTransformations(_dataPack.Transformations.Values);
        asc.InitializeRace(_dataPack.Races[raceId]);
        return asc;
    }

    private static void MoveAiBody(CharacterBody3D body, Vector3 horizVel, float dt)
    {
        Vector3 vel = body.Velocity;
        vel.X = horizVel.X;
        vel.Z = horizVel.Z;
        if (!body.IsOnFloor())
            vel.Y -= 22f * dt;
        body.Velocity = vel;
        body.MoveAndSlide();
    }

    private static CharacterBody3D CreateActorBody(string name, Vector3 startPos)
    {
        var body = new CharacterBody3D { Name = name, Position = startPos };
        body.AddChild(new CollisionShape3D
        {
            Position = new Vector3(0f, 1.0f, 0f),
            Shape = new CapsuleShape3D { Radius = 0.42f, Height = 1.85f }
        });
        return body;
    }
}

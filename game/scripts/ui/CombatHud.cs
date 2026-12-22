using BleachRpg.Core.Abilities;
using BleachRpg.Core.AI;
using BleachRpg.Core.Combat;
using BleachRpg.Core.Data;
using BleachRpg.Core.Netcode;
using BleachRpg.Core.Progression;
using Godot;

namespace BleachRpg.GodotGame.UI;

/// <summary>
/// Sleek Tite Kubo High-Contrast Ink &amp; Reiatsu Visual HUD:
/// - Top Boss Nameplate + Phase Badge + Crimson HP Bar
/// - Bottom-Left Player Gauges (HP, Reiatsu/Reishi, Posture, Mask Stability, Chant Bar)
/// - Bottom-Center Visual 4+4 Hotbar Card Dock (live cooldowns &amp; dynamic Shikai/Bankai/Mask swaps)
/// - Center Converging Sword Clash Beat Bar &amp; Beam Clash Tug-of-War Bar
/// - Top-Right Telemetry Card (Realm, Squad Scaling, Contested Seat, Pillars, ENet Mode)
/// - Full-screen 2-3 Frame B&amp;W Manga Ink Impact Flash
/// </summary>
public partial class CombatHud : CanvasLayer
{
    private ColorRect _inkFlashRect = null!;
    private ShaderMaterial _inkFlashMaterial = null!;

    // Top Boss Bar
    private Label _bossTitleLabel = null!;
    private ProgressBar _bossHpBar = null!;

    // Top-Right Info Panel
    private Label _telemetryLabel = null!;

    // Center Callouts &amp; Clash Widgets
    private Label _bannerLabel = null!;
    private VBoxContainer _clashPanel = null!;
    private Label _clashTitleLabel = null!;
    private ProgressBar _clashProgressBar = null!;

    // Bottom-Left Player Gauges
    private Label _playerFormLabel = null!;
    private ProgressBar _hpBar = null!;
    private ProgressBar _reiatsuBar = null!;
    private ProgressBar _postureBar = null!;
    private ProgressBar _maskBar = null!;
    private ProgressBar _chantBar = null!;

    // Bottom-Center Visual Hotbar Cards
    private readonly Dictionary<HotbarSlotId, (PanelContainer Panel, Label KeyLabel, Label NameLabel)> _hotbarCards = new();
    private Label _controlsFooter = null!;

    private float _flashTimeRemaining;

    public event Action<string>? OnQuickCommandClicked;

    public override void _Ready()
    {
        // Full-screen B&amp;W Manga Ink Impact Flash
        _inkFlashMaterial = new ShaderMaterial
        {
            Shader = GD.Load<Shader>("res://shaders/bleach_ink_flash.gdshader")
        };
        _inkFlashRect = new ColorRect
        {
            Name = "ink_impact_flash",
            Material = _inkFlashMaterial,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _inkFlashRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_inkFlashRect);

        var rootMargin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rootMargin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        rootMargin.AddThemeConstantOverride("margin_left", 22);
        rootMargin.AddThemeConstantOverride("margin_right", 22);
        rootMargin.AddThemeConstantOverride("margin_top", 16);
        rootMargin.AddThemeConstantOverride("margin_bottom", 14);
        AddChild(rootMargin);

        var rootVBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rootVBox.AddThemeConstantOverride("separation", 8);
        rootMargin.AddChild(rootVBox);

        // TOP ROW: Boss Bar (Center-Left) + Realm/Net Telemetry (Right)
        var topRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        topRow.AddThemeConstantOverride("separation", 18);
        rootVBox.AddChild(topRow);

        var bossPanel = CreateInkPanel(new Color(0.04f, 0.04f, 0.06f, 0.84f), new Color(0.95f, 0.16f, 0.22f, 0.95f));
        bossPanel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        topRow.AddChild(bossPanel);

        var bossVBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bossPanel.AddChild(bossVBox);
        _bossTitleLabel = MakeLabel(15, new Color(0.98f, 0.92f, 0.92f));
        bossVBox.AddChild(_bossTitleLabel);
        _bossHpBar = CreateStyledBar(new Color(0.88f, 0.12f, 0.20f), 18);
        bossVBox.AddChild(_bossHpBar);

        var telemetryPanel = CreateInkPanel(new Color(0.04f, 0.05f, 0.08f, 0.84f), new Color(0.30f, 0.72f, 1.0f, 0.90f));
        telemetryPanel.CustomMinimumSize = new Vector2(430, 0);
        topRow.AddChild(telemetryPanel);
        _telemetryLabel = MakeLabel(12, new Color(0.86f, 0.94f, 1.0f));
        telemetryPanel.AddChild(_telemetryLabel);

        // CLICKABLE QUICK-ACTION BAR (MacBook F-key friendly — FocusMode.None never steals combat input!)
        var quickRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        quickRow.AddThemeConstantOverride("separation", 6);
        rootVBox.AddChild(quickRow);
        AddQuickButton(quickRow, "AI Squad (F1)", "toggle_squad", new Color(0.20f, 0.85f, 1.0f));
        AddQuickButton(quickRow, "Switch Race (F2)", "cycle_race", new Color(1.0f, 0.55f, 0.14f));
        AddQuickButton(quickRow, "Cycle Realm (G)", "realm_portal_toggle", new Color(0.75f, 0.42f, 1.0f));
        AddQuickButton(quickRow, "Force Clash (K)", "trigger_boss_clash", new Color(1.0f, 0.82f, 0.22f));
        AddQuickButton(quickRow, "Force Cero (B)", "trigger_boss_beam", new Color(0.95f, 0.18f, 0.26f));
        AddQuickButton(quickRow, "Save (F3)", "save_char", new Color(0.22f, 0.86f, 0.48f));
        AddQuickButton(quickRow, "Rematch (F4)", "respawn_boss", new Color(0.95f, 0.35f, 0.25f));
        AddQuickButton(quickRow, "Host :7777 (F5)", "net_host", new Color(0.40f, 0.72f, 1.0f));
        AddQuickButton(quickRow, "Join Local (F6)", "net_join", new Color(0.40f, 0.72f, 1.0f));
        AddQuickButton(quickRow, "Solo (F7)", "net_solo", new Color(0.65f, 0.70f, 0.78f));

        // BANNER CALLOUT
        _bannerLabel = MakeLabel(19, new Color(1.0f, 0.76f, 0.24f));
        _bannerLabel.HorizontalAlignment = HorizontalAlignment.Center;
        rootVBox.AddChild(_bannerLabel);

        // CENTER CLASH DUEL PANEL (Sword Clash &amp; Beam Clash)
        _clashPanel = new VBoxContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _clashPanel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _clashPanel.CustomMinimumSize = new Vector2(640, 0);
        var clashBox = CreateInkPanel(new Color(0.03f, 0.03f, 0.05f, 0.92f), new Color(1.0f, 0.55f, 0.12f, 1.0f));
        var clashInner = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _clashTitleLabel = MakeLabel(17, Colors.White);
        _clashTitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _clashProgressBar = CreateStyledBar(new Color(1.0f, 0.50f, 0.12f), 24);
        clashInner.AddChild(_clashTitleLabel);
        clashInner.AddChild(_clashProgressBar);
        clashBox.AddChild(clashInner);
        _clashPanel.AddChild(clashBox);
        rootVBox.AddChild(_clashPanel);

        // EXPAND SPACER
        var spacer = new Control
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        rootVBox.AddChild(spacer);

        // BOTTOM ROW: Player Gauges (Left) + Visual Hotbar Cards (Right)
        var bottomRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bottomRow.AddThemeConstantOverride("separation", 16);
        rootVBox.AddChild(bottomRow);

        var gaugesPanel = CreateInkPanel(new Color(0.04f, 0.04f, 0.07f, 0.88f), new Color(1.0f, 0.45f, 0.12f, 0.95f));
        gaugesPanel.CustomMinimumSize = new Vector2(315, 0);
        bottomRow.AddChild(gaugesPanel);

        var gaugesVBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        gaugesVBox.AddThemeConstantOverride("separation", 5);
        gaugesPanel.AddChild(gaugesVBox);

        _playerFormLabel = MakeLabel(13, new Color(1.0f, 0.85f, 0.45f));
        gaugesVBox.AddChild(_playerFormLabel);

        _hpBar = CreateLabeledBar(gaugesVBox, "HP", new Color(0.16f, 0.82f, 0.44f));
        _reiatsuBar = CreateLabeledBar(gaugesVBox, "REIATSU", new Color(1.0f, 0.45f, 0.12f));
        _postureBar = CreateLabeledBar(gaugesVBox, "POSTURE", new Color(0.92f, 0.86f, 0.35f));
        _maskBar = CreateLabeledBar(gaugesVBox, "MASK", new Color(0.92f, 0.16f, 0.28f));
        _chantBar = CreateLabeledBar(gaugesVBox, "CHANT", new Color(0.28f, 0.78f, 1.0f));
        _chantBar.Visible = false;

        // Visual 4+4 Hotbar Card Dock
        var hotbarContainer = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkEnd,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        hotbarContainer.AddThemeConstantOverride("separation", 6);
        bottomRow.AddChild(hotbarContainer);

        var atkRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        atkRow.AddThemeConstantOverride("separation", 6);
        hotbarContainer.AddChild(atkRow);
        AddHotbarCard(atkRow, HotbarSlotId.Attack1, "1", new Color(1.0f, 0.45f, 0.14f));
        AddHotbarCard(atkRow, HotbarSlotId.Attack2, "2", new Color(1.0f, 0.45f, 0.14f));
        AddHotbarCard(atkRow, HotbarSlotId.Attack3, "3 (HOLD)", new Color(1.0f, 0.45f, 0.14f));
        AddHotbarCard(atkRow, HotbarSlotId.Attack4, "4 (BEAM)", new Color(1.0f, 0.45f, 0.14f));
        AddHotbarCard(atkRow, HotbarSlotId.ProgressiveRelease, "V (RELEASE)", new Color(0.95f, 0.15f, 0.24f));

        var defRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        defRow.AddThemeConstantOverride("separation", 6);
        hotbarContainer.AddChild(defRow);
        AddHotbarCard(defRow, HotbarSlotId.Defense1, "Q", new Color(0.22f, 0.78f, 1.0f));
        AddHotbarCard(defRow, HotbarSlotId.Defense2, "F", new Color(0.22f, 0.78f, 1.0f));
        AddHotbarCard(defRow, HotbarSlotId.Defense3, "X", new Color(0.22f, 0.78f, 1.0f));
        AddHotbarCard(defRow, HotbarSlotId.OverlayCancel, "R (CANCEL)", new Color(0.88f, 0.22f, 0.92f));

        // COMPACT CONTROLS FOOTER
        _controlsFooter = MakeLabel(12, new Color(0.75f, 0.80f, 0.88f));
        _controlsFooter.HorizontalAlignment = HorizontalAlignment.Center;
        _controlsFooter.Text =
            "WASD Move | LMB Slash | E Heavy | RMB Guard/Parry | Shift Shunpo | Tab Lock-On | G Cycle 3 Realms | " +
            "F1 AI Squad (Uryu+Shinji) | F2 Switch Race (Shinigami/Arrancar/Quincy) | F3 Save | F4 Respawn Boss | F5 Host / F6 Join / F7 Solo | K Clash / B Cero";
        rootVBox.AddChild(_controlsFooter);
    }

    public override void _Process(double delta)
    {
        if (_flashTimeRemaining > 0f)
        {
            _flashTimeRemaining = Mathf.Max(0f, _flashTimeRemaining - (float)delta);
            float intensity = Mathf.Clamp(_flashTimeRemaining / 0.085f, 0f, 1f);
            _inkFlashMaterial.SetShaderParameter("flash_intensity", intensity);
        }
    }

    public void TriggerInkImpactFlash(float durationSec = 0.08f)
    {
        _flashTimeRemaining = Mathf.Max(_flashTimeRemaining, durationSec);
        _inkFlashMaterial.SetShaderParameter("flash_intensity", 1.0f);
    }

    public void SetBanner(string message) => _bannerLabel.Text = message;

    public void Refresh(
        AbilitySystemComponent player,
        AbilitySystemComponent boss,
        BossAiBrain bossBrain,
        BleachDataPack pack,
        RealmId realm,
        string netStatus,
        string raceDisplayName,
        int partySize,
        bool truceActive,
        bool resonanceActive,
        string seatBadge,
        bool lockedOn,
        SwordClashSession? swordClash,
        BeamClashEntity? beamClash,
        int currentTick)
    {
        // Boss Header &amp; HP Bar
        float bHp = boss.Attributes.GetCurrent(AttributeId.Health);
        float bMax = boss.Attributes.GetCurrent(AttributeId.MaxHealth);
        string phaseTag = bossBrain.CurrentPhase switch
        {
            BossPhase.Phase3Desperation => "PHASE 3: GRAN REY DESPERATION",
            BossPhase.Phase2Resurreccion => "PHASE 2: RESURRECCIÓN (PANTERA)",
            _ => "PHASE 1: SEALED"
        };
        _bossTitleLabel.Text = $"{bossBrain.BossName}   |   {phaseTag}   |   {bHp:0} / {bMax:0} HP ({boss.CombatFsm.State})";
        _bossHpBar.MaxValue = MathF.Max(1f, bMax);
        _bossHpBar.Value = bHp;

        // Top-Right Telemetry
        float reishi = player.Attributes.GetCurrent(AttributeId.ReishiDensity);
        float hpMult = CoopScalingCalculator.GetProfile(partySize).HpMultiplier;
        string truceText = truceActive ? " | TRUCE: ON" : "";
        string resText = resonanceActive ? " | 🔥 RESONANCE BURST!" : "";
        _telemetryLabel.Text =
            $"{netStatus}   |   REALM: {realm} ({reishi:0.00}x Reishi)\n" +
            $"PARTY: {partySize}P (Boss HP {hpMult:0.00}x){truceText}{resText}   |   SEAT: {seatBadge}\n" +
            $"GRADE {player.Attributes.GetCurrent(AttributeId.ReiatsuGrade):0}  |  " +
            $"ZAN {player.Attributes.GetCurrent(AttributeId.PillarZanjutsu):0} · HOH {player.Attributes.GetCurrent(AttributeId.PillarHoho):0} · " +
            $"HAK {player.Attributes.GetCurrent(AttributeId.PillarHakuda):0} · ART {player.Attributes.GetCurrent(AttributeId.PillarArts):0}  |  LOCK:{(lockedOn ? "ON" : "OFF")}";

        // Player Gauges
        string activeForms = string.Join(" + ", player.Hotbar.ActiveLayers.Select(l => l.DisplayName));
        _playerFormLabel.Text = $"{raceDisplayName}  —  {activeForms}";

        _hpBar.MaxValue = player.Attributes.GetCurrent(AttributeId.MaxHealth);
        _hpBar.Value = player.Attributes.GetCurrent(AttributeId.Health);

        bool isQuincy = player.Tags.HasTag("Race.Quincy");
        _reiatsuBar.MaxValue = isQuincy ? player.Attributes.GetCurrent(AttributeId.MaxReishi) : player.Attributes.GetCurrent(AttributeId.MaxReiatsu);
        _reiatsuBar.Value = isQuincy ? player.Attributes.GetCurrent(AttributeId.Reishi) : player.Attributes.GetCurrent(AttributeId.Reiatsu);

        _postureBar.MaxValue = player.Attributes.GetCurrent(AttributeId.MaxPosture);
        _postureBar.Value = player.Attributes.GetCurrent(AttributeId.Posture);

        _maskBar.MaxValue = player.Attributes.GetCurrent(AttributeId.MaxMaskStability);
        _maskBar.Value = player.Attributes.GetCurrent(AttributeId.MaskStability);

        _chantBar.Visible = player.IsCharging;
        if (player.IsCharging)
        {
            _chantBar.MaxValue = 1.8f;
            _chantBar.Value = Mathf.Clamp(player.CurrentChargeSeconds, 0f, 1.8f);
        }

        // Update Visual Hotbar Cards
        IReadOnlyDictionary<HotbarSlotId, string> projected = player.Hotbar.ProjectAllSlots();
        foreach ((HotbarSlotId slot, var card) in _hotbarCards)
        {
            if (projected.TryGetValue(slot, out string? abilityId)
                && pack.Abilities.TryGetValue(abilityId, out AbilityDefinition? def))
            {
                int cd = player.GetCooldownTicksRemaining(abilityId);
                card.NameLabel.Text = cd > 0 ? $"{def.DisplayName}\n({cd / 60f:0.0}s)" : def.DisplayName;
                card.Panel.Modulate = cd > 0 ? new Color(0.55f, 0.55f, 0.60f, 0.90f) : Colors.White;
            }
            else
            {
                card.NameLabel.Text = "—";
                card.Panel.Modulate = new Color(0.45f, 0.45f, 0.50f, 0.65f);
            }
        }

        // Center Clash Overlay
        if (swordClash is not null)
        {
            _clashPanel.Visible = true;
            int nextDelta = swordClash.BeatTicks.Where(b => b >= currentTick - 6).Select(b => b - currentTick).DefaultIfEmpty(0).First();
            _clashTitleLabel.Text =
                $"⚔ 3-BEAT SWORD CLASH! Tap [LMB] at 0 (+Shift = Surge) — Beat in {nextDelta}t | YOU {swordClash.MomentumA:0} vs BOSS {swordClash.MomentumB:0}";
            _clashProgressBar.MinValue = 0f;
            _clashProgressBar.MaxValue = 100f;
            float total = MathF.Max(1f, swordClash.MomentumA + swordClash.MomentumB);
            _clashProgressBar.Value = (swordClash.MomentumA / total) * 100f;
        }
        else if (beamClash is not null)
        {
            _clashPanel.Visible = true;
            _clashTitleLabel.Text =
                $"⚡ BEAM CLASH TUG-OF-WAR! Hold [LMB] (Pour) + Tap [SPACE] (Resonance Pulse)  [{beamClash.Progress:+0.00;-0.00}]";
            _clashProgressBar.MinValue = -1f;
            _clashProgressBar.MaxValue = 1f;
            _clashProgressBar.Value = beamClash.Progress;
        }
        else
        {
            _clashPanel.Visible = false;
        }
    }

    private void AddQuickButton(HBoxContainer row, string labelText, string commandId, Color borderColor)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.07f, 0.11f, 0.92f),
            BorderColor = borderColor,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        };
        var hover = (StyleBoxFlat)style.Duplicate();
        hover.BgColor = new Color(0.14f, 0.16f, 0.24f, 0.96f);

        var btn = new Button
        {
            Text = labelText,
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        btn.AddThemeFontSizeOverride("font_size", 11);
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeStyleboxOverride("normal", style);
        btn.AddThemeStyleboxOverride("hover", hover);
        btn.AddThemeStyleboxOverride("pressed", hover);
        btn.Pressed += () => OnQuickCommandClicked?.Invoke(commandId);
        row.AddChild(btn);
    }

    private void AddHotbarCard(HBoxContainer row, HotbarSlotId slot, string keyText, Color borderColor)
    {
        var panel = CreateInkPanel(new Color(0.05f, 0.06f, 0.09f, 0.90f), borderColor);
        panel.CustomMinimumSize = new Vector2(146, 56);
        var vbox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var keyLbl = MakeLabel(11, borderColor);
        keyLbl.Text = $"[{keyText}]";
        var nameLbl = MakeLabel(12, Colors.White);
        nameLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        vbox.AddChild(keyLbl);
        vbox.AddChild(nameLbl);
        panel.AddChild(vbox);
        row.AddChild(panel);
        _hotbarCards[slot] = (panel, keyLbl, nameLbl);
    }

    private static ProgressBar CreateLabeledBar(VBoxContainer parent, string caption, Color fillColor)
    {
        var hbox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var lbl = MakeLabel(11, new Color(0.84f, 0.88f, 0.94f));
        lbl.Text = caption;
        lbl.CustomMinimumSize = new Vector2(64, 0);
        var bar = CreateStyledBar(fillColor, 14);
        bar.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        hbox.AddChild(lbl);
        hbox.AddChild(bar);
        parent.AddChild(hbox);
        return bar;
    }

    private static ProgressBar CreateStyledBar(Color fillColor, int height)
    {
        var bg = new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.11f, 0.15f, 0.95f),
            BorderColor = new Color(0.32f, 0.35f, 0.42f, 0.9f),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1
        };
        var fill = new StyleBoxFlat { BgColor = fillColor };

        var bar = new ProgressBar
        {
            CustomMinimumSize = new Vector2(0, height),
            ShowPercentage = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        bar.AddThemeStyleboxOverride("background", bg);
        bar.AddThemeStyleboxOverride("fill", fill);
        return bar;
    }

    private static PanelContainer CreateInkPanel(Color bgColor, Color borderColor)
    {
        var style = new StyleBoxFlat
        {
            BgColor = bgColor,
            BorderColor = borderColor,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 6,
            ContentMarginBottom = 6
        };
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private static Label MakeLabel(int fontSize, Color color)
    {
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.02f, 0.04f, 0.95f));
        label.AddThemeConstantOverride("outline_size", 3);
        return label;
    }
}

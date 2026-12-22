using BleachRpg.Core.Netcode;
using Godot;

namespace BleachRpg.GodotGame.Realms;

/// <summary>
/// Full 3-Realm Split-Party Manager using isolated SubViewport(OwnWorld3D = true) spaces:
/// - Karakura Town (Human World — 0.75x Reishi): Midnight urban plaza, streetlamps, catenary powerlines.
/// - Seireitei (Soul Society — 1.25x Reishi): Golden-hour white compound walls, crimson Torii gate, sakura trees.
/// - Hueco Mundo (Las Noches — 1.40x Reishi): Stark white quartz sands, pitch-black sky, giant moon, monolith pillars.
/// Every realm runs centered at (0,0,0) in its own isolated Jolt physics world!
/// </summary>
public partial class RealmManager : Node
{
    public RealmId ActiveRealm { get; private set; } = RealmId.KarakuraTown;

    private readonly Dictionary<RealmId, SubViewport> _realmViewports = new();
    private readonly Dictionary<RealmId, SubViewportContainer> _realmContainers = new();
    private readonly Dictionary<RealmId, Node3D> _realmRoots = new();

    private Shader _celShader = null!;
    private Shader _outlineShader = null!;

    public event Action<RealmId, float>? OnRealmChanged;

    public override void _Ready()
    {
        _celShader = GD.Load<Shader>("res://shaders/bleach_cel.gdshader");
        _outlineShader = GD.Load<Shader>("res://shaders/bleach_outline.gdshader");

        CreateIsolatedRealm(RealmId.KarakuraTown, BuildKarakuraTownGeometry);
        CreateIsolatedRealm(RealmId.Seireitei, BuildSeireiteiGeometry);
        CreateIsolatedRealm(RealmId.HuecoMundo, BuildHuecoMundoGeometry);

        SetVisibleRealm(RealmId.KarakuraTown);
    }

    public Node3D GetRealmRoot(RealmId realm) => _realmRoots[realm];

    public static float GetRealmReishiDensity(RealmId realm) => realm switch
    {
        RealmId.KarakuraTown => 0.75f,
        RealmId.Seireitei => 1.25f,
        RealmId.HuecoMundo => 1.40f,
        _ => 1.00f
    };

    public void CycleNextRealm()
    {
        RealmId next = ActiveRealm switch
        {
            RealmId.KarakuraTown => RealmId.Seireitei,
            RealmId.Seireitei => RealmId.HuecoMundo,
            _ => RealmId.KarakuraTown
        };
        SetVisibleRealm(next);
    }

    public void SetVisibleRealm(RealmId realm)
    {
        ActiveRealm = realm;
        foreach ((RealmId id, SubViewportContainer container) in _realmContainers)
        {
            bool active = id == realm;
            container.Visible = active;
            _realmViewports[id].RenderTargetUpdateMode = active
                ? SubViewport.UpdateMode.Always
                : SubViewport.UpdateMode.Disabled;
        }

        OnRealmChanged?.Invoke(realm, GetRealmReishiDensity(realm));
    }

    private void CreateIsolatedRealm(RealmId realmId, Action<Node3D> buildEnvironment)
    {
        var container = new SubViewportContainer
        {
            Name = $"container_{realmId.ToString().ToLowerInvariant()}",
            Stretch = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        container.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(container);

        var viewport = new SubViewport
        {
            Name = $"viewport_{realmId.ToString().ToLowerInvariant()}",
            OwnWorld3D = true,
            HandleInputLocally = false,
            Msaa3D = Viewport.Msaa.Msaa2X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };

        // CRITICAL: Attach SubViewport to SceneTree & touch World3D.Space BEFORE instancing physics bodies!
        container.AddChild(viewport);
        _ = viewport.FindWorld3D().Space;

        var root = new Node3D { Name = $"realm_root_{realmId.ToString().ToLowerInvariant()}" };
        viewport.AddChild(root);

        buildEnvironment(root);

        _realmContainers[realmId] = container;
        _realmViewports[realmId] = viewport;
        _realmRoots[realmId] = root;
    }

    private void BuildKarakuraTownGeometry(Node3D root)
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.032f, 0.048f, 0.105f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.18f, 0.24f, 0.36f),
            AmbientLightEnergy = 0.55f,
            GlowEnabled = true,
            GlowIntensity = 0.75f,
            GlowBloom = 0.28f
        };
        root.AddChild(new WorldEnvironment { Environment = env });

        root.AddChild(new DirectionalLight3D
        {
            LightColor = new Color(0.84f, 0.90f, 1.0f),
            LightEnergy = 1.45f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-48f, -35f, 0f)
        });

        AddStaticBox(root, "karakura_ground", new Vector3(58f, 1f, 58f), new Vector3(0f, -0.5f, 0f),
            new Color(0.13f, 0.15f, 0.19f), new Color(0.22f, 0.56f, 1.0f), 0.30f);

        Vector3[] buildings =
        {
            new(-17f, 4.0f, -16f), new(17f, 5.2f, -15f),
            new(-19f, 3.2f, 14f), new(18f, 4.0f, 15f), new(0f, 2.8f, -22f)
        };
        for (int i = 0; i < buildings.Length; i++)
        {
            Vector3 p = buildings[i];
            AddStaticBox(root, $"karakura_block_{i}", new Vector3(7f, p.Y * 2f, 7f), p,
                new Color(0.17f, 0.19f, 0.25f), new Color(0.32f, 0.65f, 1.0f), 0.5f);
        }

        // Stylized Utility Poles + Warm Anime Streetlamps
        Vector3[] poles = { new(-12f, 0f, -11f), new(12f, 0f, -11f), new(-12f, 0f, 11f), new(12f, 0f, 11f) };
        foreach (Vector3 polePos in poles)
        {
            AddStaticBox(root, "utility_pole", new Vector3(0.28f, 7.5f, 0.28f), polePos + new Vector3(0f, 3.75f, 0f),
                new Color(0.20f, 0.21f, 0.24f), new Color(0.4f, 0.6f, 0.9f), 0.4f);

            root.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.28f, Height = 0.56f },
                Position = polePos + new Vector3(0f, 7.6f, 0f),
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = new Color(1.0f, 0.86f, 0.52f),
                    EmissionEnabled = true,
                    Emission = new Color(1.0f, 0.78f, 0.35f),
                    EmissionEnergyMultiplier = 3.2f
                }
            });
        }

        // Overhead Catenary Powerline Silhouette
        root.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(24f, 0.06f, 0.06f) },
            Position = new Vector3(0f, 7.1f, -11f),
            MaterialOverride = CreateCelMaterial(new Color(0.06f, 0.06f, 0.08f), new Color(0.3f, 0.5f, 0.9f), 0.2f)
        });
    }

    private void BuildSeireiteiGeometry(Node3D root)
    {
        // Golden-hour Soul Society sky + stark white plastered walls + crimson Torii gate + sakura canopies
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.45f, 0.62f, 0.85f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.85f, 0.78f, 0.68f),
            AmbientLightEnergy = 0.65f,
            GlowEnabled = true,
            GlowIntensity = 0.70f,
            GlowBloom = 0.25f
        };
        root.AddChild(new WorldEnvironment { Environment = env });

        root.AddChild(new DirectionalLight3D
        {
            LightColor = new Color(1.0f, 0.92f, 0.76f),
            LightEnergy = 1.65f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-36f, -45f, 0f)
        });

        // Pale Stone Seireitei Courtyard
        AddStaticBox(root, "seireitei_courtyard", new Vector3(60f, 1f, 60f), new Vector3(0f, -0.5f, 0f),
            new Color(0.80f, 0.79f, 0.75f), new Color(1.0f, 0.78f, 0.40f), 0.30f);

        // White Compound Perimeter Walls with Dark Kawara Tiled Roof Caps
        AddStaticBox(root, "seireitei_wall_west", new Vector3(1.6f, 5.5f, 44f), new Vector3(-21f, 2.75f, 0f),
            new Color(0.94f, 0.93f, 0.90f), new Color(0.95f, 0.75f, 0.45f), 0.35f);
        AddStaticBox(root, "seireitei_roof_west", new Vector3(2.8f, 0.8f, 45f), new Vector3(-21f, 5.8f, 0f),
            new Color(0.16f, 0.20f, 0.28f), new Color(0.6f, 0.75f, 1.0f), 0.4f);

        AddStaticBox(root, "seireitei_wall_east", new Vector3(1.6f, 5.5f, 44f), new Vector3(21f, 2.75f, 0f),
            new Color(0.94f, 0.93f, 0.90f), new Color(0.95f, 0.75f, 0.45f), 0.35f);
        AddStaticBox(root, "seireitei_roof_east", new Vector3(2.8f, 0.8f, 45f), new Vector3(21f, 5.8f, 0f),
            new Color(0.16f, 0.20f, 0.28f), new Color(0.6f, 0.75f, 1.0f), 0.4f);

        // Iconic Vermilion Torii Gate at North End
        Color vermilion = new(0.82f, 0.14f, 0.12f);
        AddStaticBox(root, "torii_pillar_l", new Vector3(0.9f, 9.5f, 0.9f), new Vector3(-4.5f, 4.75f, -18f), vermilion, new Color(1f, 0.5f, 0.3f), 0.6f);
        AddStaticBox(root, "torii_pillar_r", new Vector3(0.9f, 9.5f, 0.9f), new Vector3(4.5f, 4.75f, -18f), vermilion, new Color(1f, 0.5f, 0.3f), 0.6f);
        AddStaticBox(root, "torii_lintel_top", new Vector3(13.5f, 1.0f, 1.3f), new Vector3(0f, 9.5f, -18f), vermilion, new Color(1f, 0.5f, 0.3f), 0.7f);
        AddStaticBox(root, "torii_lintel_mid", new Vector3(11.0f, 0.7f, 0.9f), new Vector3(0f, 7.6f, -18f), vermilion, new Color(1f, 0.5f, 0.3f), 0.6f);

        // Stylized Sakura Trees (Senbonzakura Vibe!)
        Vector3[] trees = { new(-13f, 0f, -13f), new(13f, 0f, -13f), new(-14f, 0f, 12f), new(14f, 0f, 12f) };
        foreach (Vector3 pos in trees)
        {
            AddStaticBox(root, "sakura_trunk", new Vector3(0.75f, 4.4f, 0.75f), pos + new Vector3(0f, 2.2f, 0f),
                new Color(0.28f, 0.18f, 0.14f), new Color(1f, 0.75f, 0.6f), 0.3f);

            root.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 3.2f, Height = 4.6f },
                Position = pos + new Vector3(0f, 5.6f, 0f),
                MaterialOverride = CreateCelMaterial(new Color(0.98f, 0.68f, 0.78f), new Color(1.0f, 0.85f, 0.92f), 0.9f)
            });
        }
    }

    private void BuildHuecoMundoGeometry(Node3D root)
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.008f, 0.008f, 0.015f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.32f, 0.34f, 0.42f),
            AmbientLightEnergy = 0.45f,
            GlowEnabled = true,
            GlowIntensity = 0.85f,
            GlowBloom = 0.35f
        };
        root.AddChild(new WorldEnvironment { Environment = env });

        root.AddChild(new DirectionalLight3D
        {
            LightColor = new Color(0.95f, 0.97f, 1.0f),
            LightEnergy = 1.65f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-38f, 25f, 0f)
        });

        AddStaticBox(root, "hueco_quartz_floor", new Vector3(64f, 1f, 64f), new Vector3(0f, -0.5f, 0f),
            new Color(0.88f, 0.90f, 0.94f), new Color(0.80f, 0.92f, 1.0f), 0.45f);

        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.Tau / 6f;
            Vector3 pillarPos = new(Mathf.Cos(angle) * 19f, 7.0f, Mathf.Sin(angle) * 19f);
            AddStaticBox(root, $"las_noches_pillar_{i}", new Vector3(2.4f, 14f, 2.4f), pillarPos,
                new Color(0.93f, 0.94f, 0.97f), new Color(0.95f, 0.20f, 0.25f), 0.65f);
        }

        // Giant Las Noches Archway + Crescent Moon
        AddStaticBox(root, "las_noches_arch", new Vector3(16f, 2.2f, 3.0f), new Vector3(0f, 13.5f, -19f),
            new Color(0.94f, 0.95f, 0.98f), new Color(0.95f, 0.22f, 0.28f), 0.65f);

        root.AddChild(new MeshInstance3D
        {
            Name = "hueco_giant_moon",
            Mesh = new SphereMesh { Radius = 8.2f, Height = 16.4f },
            Position = new Vector3(0f, 21f, -42f),
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(0.96f, 0.98f, 1.0f),
                EmissionEnabled = true,
                Emission = new Color(0.95f, 0.98f, 1.0f),
                EmissionEnergyMultiplier = 2.0f
            }
        });
    }

    private void AddStaticBox(
        Node3D parent,
        string name,
        Vector3 size,
        Vector3 position,
        Color albedo,
        Color rimColor,
        float rimIntensity)
    {
        var body = new StaticBody3D { Name = name, Position = position };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = CreateCelMaterial(albedo, rimColor, rimIntensity)
        });
        parent.AddChild(body);
    }

    public ShaderMaterial CreateCelMaterial(Color albedo, Color rimColor, float rimIntensity = 1.5f)
    {
        var outline = new ShaderMaterial { Shader = _outlineShader };
        outline.SetShaderParameter("outline_width", 0.022f);

        var mat = new ShaderMaterial { Shader = _celShader, NextPass = outline };
        mat.SetShaderParameter("albedo_color", albedo);
        mat.SetShaderParameter("reiatsu_rim_color", rimColor);
        mat.SetShaderParameter("reiatsu_rim_intensity", rimIntensity);
        return mat;
    }
}

using Godot;

namespace BleachRpg.GodotGame.Combat;

/// <summary>
/// High-Impact Stylized Anime VFX Factory ($0 procedural meshes + shaders):
/// Curved Getsuga/Zanjutsu slash arcs, volumetric Cero/Raikoho beams, Bakudo #81 Danku walls,
/// Domain Bankai inner domes, clash spark bursts, and 3D floating combat popups.
/// </summary>
public static class VfxFactory
{
    public static void SpawnSlashArc(
        Node3D realmRoot,
        Shader energyShader,
        Vector3 origin,
        float yawRadians,
        Color color,
        float scale = 1.6f,
        float tiltDegrees = 18f)
    {
        var mat = new ShaderMaterial { Shader = energyShader };
        mat.SetShaderParameter("core_color", new Color(1.0f, 0.96f, 0.90f));
        mat.SetShaderParameter("outer_color", color);
        mat.SetShaderParameter("energy_intensity", 3.6f);
        mat.SetShaderParameter("alpha_fade", 1.0f);

        var arc = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.85f, OuterRadius = 1.25f, Rings = 24, RingSegments = 12 },
            Position = origin + new Vector3(0f, 1.25f, 0f),
            Rotation = new Vector3(Mathf.DegToRad(tiltDegrees), yawRadians, 0f),
            Scale = new Vector3(scale * 0.55f, 0.14f, scale * 1.25f),
            MaterialOverride = mat
        };
        realmRoot.AddChild(arc);

        Vector3 forward = new Vector3(-Mathf.Sin(yawRadians), 0f, -Mathf.Cos(yawRadians));
        Tween tw = realmRoot.CreateTween();
        tw.TweenProperty(arc, "position", arc.Position + forward * 1.9f, 0.18f);
        tw.Parallel().TweenProperty(arc, "scale", new Vector3(scale * 1.45f, 0.06f, scale * 1.55f), 0.18f);
        tw.Parallel().TweenMethod(
            Callable.From<float>(v => mat.SetShaderParameter("alpha_fade", v)),
            1.0f, 0.0f, 0.18f);
        tw.TweenCallback(Callable.From(() => arc.QueueFree()));
    }

    public static void SpawnEnergyProjectile(
        Node3D realmRoot,
        Shader energyShader,
        Vector3 startPos,
        Vector3 targetPos,
        Color color,
        float radius = 0.35f,
        float duration = 0.32f,
        bool isCrescentWave = false)
    {
        var mat = new ShaderMaterial { Shader = energyShader };
        mat.SetShaderParameter("core_color", Colors.White);
        mat.SetShaderParameter("outer_color", color);
        mat.SetShaderParameter("energy_intensity", 4.2f);
        mat.SetShaderParameter("alpha_fade", 1.0f);

        Mesh mesh = isCrescentWave
            ? new BoxMesh { Size = new Vector3(0.28f, 2.2f, 1.15f) }
            : new SphereMesh { Radius = radius, Height = radius * 2f };

        var proj = new MeshInstance3D
        {
            Mesh = mesh,
            Position = startPos + new Vector3(0f, 1.3f, 0f),
            MaterialOverride = mat
        };
        realmRoot.AddChild(proj);

        Vector3 end = targetPos + new Vector3(0f, 1.3f, 0f);
        if (startPos.DistanceSquaredTo(targetPos) > 0.05f)
            proj.LookAt(end, Vector3.Up);

        Tween tw = realmRoot.CreateTween();
        tw.TweenProperty(proj, "position", end, duration);
        tw.TweenCallback(Callable.From(() =>
        {
            SpawnSparkBurst(realmRoot, end, color, 8);
            proj.QueueFree();
        }));
    }

    public static void SpawnVolumetricBeam(
        Node3D realmRoot,
        Shader energyShader,
        Vector3 startPos,
        Vector3 endPos,
        Color color,
        float radius = 0.42f,
        float duration = 0.45f)
    {
        Vector3 a = startPos + new Vector3(0f, 1.3f, 0f);
        Vector3 b = endPos + new Vector3(0f, 1.3f, 0f);
        float len = Mathf.Max(0.5f, a.DistanceTo(b));

        var mat = new ShaderMaterial { Shader = energyShader };
        mat.SetShaderParameter("core_color", Colors.White);
        mat.SetShaderParameter("outer_color", color);
        mat.SetShaderParameter("energy_intensity", 4.8f);
        mat.SetShaderParameter("alpha_fade", 1.0f);

        var pivot = new Node3D { Position = a };
        realmRoot.AddChild(pivot);
        if (len > 0.1f)
            pivot.LookAt(b, Vector3.Up);

        var cyl = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius * 1.15f, Height = len },
            RotationDegrees = new Vector3(90f, 0f, 0f),
            Position = new Vector3(0f, 0f, -len * 0.5f),
            MaterialOverride = mat
        };
        pivot.AddChild(cyl);

        Tween tw = realmRoot.CreateTween();
        tw.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter("alpha_fade", v)), 1.0f, 0.0f, duration);
        tw.Parallel().TweenProperty(cyl, "scale", new Vector3(1.5f, 1.0f, 1.5f), duration);
        tw.TweenCallback(Callable.From(() => pivot.QueueFree()));
    }

    public static void SpawnDankuBarrier(Node3D realmRoot, Shader energyShader, Vector3 casterPos, float yawRadians)
    {
        var mat = new ShaderMaterial { Shader = energyShader };
        mat.SetShaderParameter("core_color", new Color(0.85f, 0.98f, 1.0f));
        mat.SetShaderParameter("outer_color", new Color(0.18f, 0.78f, 1.0f));
        mat.SetShaderParameter("energy_intensity", 2.4f);
        mat.SetShaderParameter("alpha_fade", 0.72f);

        Vector3 forward = new Vector3(-Mathf.Sin(yawRadians), 0f, -Mathf.Cos(yawRadians));
        var wall = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(4.2f, 3.2f, 0.16f) },
            Position = casterPos + forward * 2.1f + new Vector3(0f, 1.65f, 0f),
            Rotation = new Vector3(0f, yawRadians, 0f),
            MaterialOverride = mat
        };
        realmRoot.AddChild(wall);

        Tween tw = realmRoot.CreateTween();
        tw.TweenInterval(2.2f);
        tw.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter("alpha_fade", v)), 0.72f, 0.0f, 0.3f);
        tw.TweenCallback(Callable.From(() => wall.QueueFree()));
    }

    public static MeshInstance3D CreateDomainBankaiDome(Node3D realmRoot, Shader domainShader, Vector3 center)
    {
        var mat = new ShaderMaterial { Shader = domainShader };
        mat.SetShaderParameter("dome_opacity", 0.0f);

        var dome = new MeshInstance3D
        {
            Name = "domain_bankai_dome",
            Mesh = new SphereMesh { Radius = 24f, Height = 48f, RadialSegments = 32, Rings = 16 },
            Position = center,
            MaterialOverride = mat
        };
        realmRoot.AddChild(dome);

        Tween tw = realmRoot.CreateTween();
        tw.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter("dome_opacity", v)), 0.0f, 0.72f, 0.35f);
        return dome;
    }

    public static void SpawnSparkBurst(Node3D realmRoot, Vector3 worldPos, Color color, int count = 12)
    {
        var rng = new Random();
        for (int i = 0; i < count; i++)
        {
            var spark = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.08f, 0.55f) },
                Position = worldPos,
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = Colors.White,
                    EmissionEnabled = true,
                    Emission = color,
                    EmissionEnergyMultiplier = 5.0f
                }
            };
            realmRoot.AddChild(spark);

            Vector3 dir = new Vector3(
                (float)(rng.NextDouble() * 2.0 - 1.0),
                (float)(rng.NextDouble() * 1.4 + 0.1),
                (float)(rng.NextDouble() * 2.0 - 1.0)).Normalized();

            if (dir.LengthSquared() > 0.01f)
                spark.LookAt(worldPos + dir, Vector3.Up);

            Tween tw = realmRoot.CreateTween();
            tw.TweenProperty(spark, "position", worldPos + dir * (float)(1.8 + rng.NextDouble() * 2.4), 0.24f);
            tw.Parallel().TweenProperty(spark, "scale", Vector3.Zero, 0.24f);
            tw.TweenCallback(Callable.From(() => spark.QueueFree()));
        }
    }

    public static void SpawnFloatingText(Node3D realmRoot, Vector3 worldPos, string text, Color color, int fontSize = 44)
    {
        var label = new Label3D
        {
            Text = text,
            Position = worldPos + new Vector3(0f, 2.35f, 0f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FontSize = fontSize,
            Modulate = color,
            OutlineModulate = new Color(0.02f, 0.02f, 0.04f),
            OutlineSize = 10
        };
        realmRoot.AddChild(label);

        Tween tw = realmRoot.CreateTween();
        tw.TweenProperty(label, "position", label.Position + new Vector3(0f, 1.35f, 0f), 0.72f);
        tw.Parallel().TweenProperty(label, "modulate:a", 0.0f, 0.72f);
        tw.TweenCallback(Callable.From(() => label.QueueFree()));
    }
}

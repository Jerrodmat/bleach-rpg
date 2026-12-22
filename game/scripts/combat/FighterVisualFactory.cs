using BleachRpg.Core.Abilities;
using BleachRpg.Core.Combat;
using Godot;

namespace BleachRpg.GodotGame.Combat;

public sealed class FighterVisualRig
{
    public required Node3D VisualRoot { get; init; }
    public required Node3D UpperBodyPivot { get; init; }
    public required Node3D RightArmPivot { get; init; }
    public required Node3D LeftArmPivot { get; init; }
    public required Node3D WeaponSocket { get; init; }
    public required MeshInstance3D SwordBladeMesh { get; init; }
    public required MeshInstance3D QuincyBowMesh { get; init; }
    public required Node3D HollowMaskNode { get; init; }
    public required Node3D VollstandigWingsNode { get; init; }
    public required MeshInstance3D ReishiFootholdDisc { get; init; }
    public required MeshInstance3D AuraRingMesh { get; init; }
    public required MeshInstance3D ChantOrbMesh { get; init; }
    public required ShaderMaterial BodyMaterial { get; init; }
    public required ShaderMaterial BladeMaterial { get; init; }
}

/// <summary>
/// Procedural Stylized Articulated Anime Humanoid Rig Factory ($0 / 100% Code).
/// Builds multi-joint Shihakusho / Arrancar / Quincy silhouettes with spiky hair, glowing eyes,
/// modular Zanpakuto (blade + tsuba + hilt), Hollow Mask, Vollstandig wings + halo,
/// and drives crisp 60Hz procedural anime poses directly from CombatStateMachine!
/// </summary>
public static class FighterVisualFactory
{
    public static FighterVisualRig BuildStylizedFighter(
        Node3D ownerBody,
        Shader celShader,
        Shader outlineShader,
        Color outfitColor,
        Color accentSashColor,
        Color hairColor,
        Color reiatsuColor,
        bool startWithMaskVisible = false,
        bool isQuincyBowDefault = false)
    {
        var visualRoot = new Node3D { Name = "visual_root" };
        ownerBody.AddChild(visualRoot);

        ShaderMaterial bodyMat = MakeCel(celShader, outlineShader, outfitColor, reiatsuColor, 1.5f);
        ShaderMaterial sashMat = MakeCel(celShader, outlineShader, accentSashColor, reiatsuColor, 1.2f);
        ShaderMaterial skinMat = MakeCel(celShader, outlineShader, new Color(0.96f, 0.85f, 0.77f), reiatsuColor, 0.9f);
        ShaderMaterial hairMat = MakeCel(celShader, outlineShader, hairColor, reiatsuColor, 1.4f);
        ShaderMaterial bladeMat = MakeCel(celShader, outlineShader, new Color(0.90f, 0.93f, 0.98f), reiatsuColor, 2.5f);
        ShaderMaterial maskMat = MakeCel(celShader, outlineShader, new Color(0.97f, 0.97f, 0.99f), new Color(0.95f, 0.10f, 0.18f), 2.1f);

        // Stylized Wide Hakama / Lower Legs Silhouette
        var leftLeg = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.28f, Height = 0.86f },
            Position = new Vector3(-0.18f, 0.44f, 0f),
            MaterialOverride = bodyMat
        };
        var rightLeg = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.28f, Height = 0.86f },
            Position = new Vector3(0.18f, 0.44f, 0f),
            MaterialOverride = bodyMat
        };
        visualRoot.AddChild(leftLeg);
        visualRoot.AddChild(rightLeg);

        // Articulated Upper Body Pivot (twists dramatically on sword slashes & dashes!)
        var upperBody = new Node3D { Name = "upper_body_pivot", Position = new Vector3(0f, 0.92f, 0f) };
        visualRoot.AddChild(upperBody);

        // Torso Shihakusho / Arrancar Jacket / Quincy Tunic
        upperBody.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.56f, 0.72f, 0.34f) },
            Position = new Vector3(0f, 0.34f, 0f),
            MaterialOverride = bodyMat
        });

        // Waist Obi Sash / Haori Accent Band
        upperBody.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.60f, 0.14f, 0.38f) },
            Position = new Vector3(0f, 0.04f, 0f),
            MaterialOverride = sashMat
        });

        // Flowing Back Coat / Haori Panel
        upperBody.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.58f, 0.82f, 0.06f) },
            Position = new Vector3(0f, 0.05f, 0.20f),
            RotationDegrees = new Vector3(10f, 0f, 0f),
            MaterialOverride = sashMat
        });

        // Head + Anime Glowing Eyes + Spiky Hair Crown
        var headPivot = new Node3D { Name = "head_pivot", Position = new Vector3(0f, 0.86f, 0f) };
        upperBody.AddChild(headPivot);

        headPivot.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f },
            MaterialOverride = skinMat
        });

        // Glowing Anime Eye Slits
        StandardMaterial3D eyeMat = MakeEmissive(reiatsuColor, 3.8f);
        headPivot.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.03f, 0.04f) },
            Position = new Vector3(-0.07f, 0.02f, -0.20f),
            MaterialOverride = eyeMat
        });
        headPivot.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.03f, 0.04f) },
            Position = new Vector3(0.07f, 0.02f, -0.20f),
            MaterialOverride = eyeMat
        });

        // Layered Spiky Anime Hair
        headPivot.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.24f, Height = 0.30f },
            Position = new Vector3(0f, 0.09f, 0.03f),
            MaterialOverride = hairMat
        });
        Vector3[] spikeOffsets =
        {
            new(0f, 0.26f, -0.04f), new(-0.14f, 0.22f, 0.02f),
            new(0.14f, 0.22f, 0.02f), new(0f, 0.16f, 0.20f)
        };
        for (int i = 0; i < spikeOffsets.Length; i++)
        {
            headPivot.AddChild(new MeshInstance3D
            {
                Mesh = new PrismMesh { Size = new Vector3(0.15f, 0.22f, 0.15f) },
                Position = spikeOffsets[i],
                RotationDegrees = new Vector3(i == 3 ? 55f : -12f, 0f, i == 1 ? 26f : (i == 2 ? -26f : 0f)),
                MaterialOverride = hairMat
            });
        }

        // Detailed Hollow Mask Node (white bone faceplate + crimson stripes)
        var hollowMaskNode = new Node3D
        {
            Name = "hollow_mask_node",
            Position = new Vector3(0f, 0.01f, -0.19f),
            Visible = startWithMaskVisible
        };
        hollowMaskNode.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.34f, 0.14f) },
            MaterialOverride = maskMat
        });
        hollowMaskNode.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.26f, 0.16f) },
            Position = new Vector3(-0.11f, 0f, -0.01f),
            RotationDegrees = new Vector3(0f, 0f, 12f),
            MaterialOverride = MakeEmissive(new Color(0.95f, 0.08f, 0.15f), 2.2f)
        });
        headPivot.AddChild(hollowMaskNode);

        // Articulated Right Arm + Zanpakuto Socket
        var rightArm = new Node3D { Name = "right_arm_pivot", Position = new Vector3(0.36f, 0.60f, 0f) };
        upperBody.AddChild(rightArm);
        rightArm.AddChild(new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.09f, Height = 0.56f },
            Position = new Vector3(0f, -0.24f, -0.08f),
            RotationDegrees = new Vector3(22f, 0f, 0f),
            MaterialOverride = bodyMat
        });

        var weaponSocket = new Node3D
        {
            Name = "weapon_socket",
            Position = new Vector3(0.04f, -0.46f, -0.24f),
            RotationDegrees = new Vector3(-55f, 0f, -12f)
        };
        rightArm.AddChild(weaponSocket);

        // Tsuka (Hilt) + Tsuba (Guard) + Curved Zanpakuto Blade
        weaponSocket.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 0.34f },
            Position = new Vector3(0f, -0.14f, 0f),
            MaterialOverride = sashMat
        });
        weaponSocket.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.03f, 0.18f) },
            Position = new Vector3(0f, 0.03f, 0f),
            MaterialOverride = MakeCel(celShader, outlineShader, new Color(0.15f, 0.14f, 0.12f), reiatsuColor, 1.5f)
        });
        var bladeMesh = new MeshInstance3D
        {
            Name = "zanpakuto_blade",
            Mesh = new BoxMesh { Size = new Vector3(0.055f, 1.55f, 0.11f) },
            Position = new Vector3(0f, 0.80f, 0f),
            MaterialOverride = bladeMat,
            Visible = !isQuincyBowDefault
        };
        weaponSocket.AddChild(bladeMesh);

        // Quincy Glowing Reishi Spirit Bow (toggles when playing Quincy!)
        var quincyBow = new MeshInstance3D
        {
            Name = "quincy_spirit_bow",
            Mesh = new TorusMesh { InnerRadius = 0.55f, OuterRadius = 0.65f },
            Position = new Vector3(0f, 0.25f, -0.25f),
            RotationDegrees = new Vector3(0f, 90f, 0f),
            Scale = new Vector3(0.55f, 1.25f, 1.0f),
            MaterialOverride = MakeEmissive(new Color(0.18f, 0.82f, 1.0f), 4.0f),
            Visible = isQuincyBowDefault
        };
        weaponSocket.AddChild(quincyBow);

        // Articulated Left Arm + Kido/Cero Chant Spell Orb
        var leftArm = new Node3D { Name = "left_arm_pivot", Position = new Vector3(-0.36f, 0.60f, 0f) };
        upperBody.AddChild(leftArm);
        leftArm.AddChild(new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.09f, Height = 0.56f },
            Position = new Vector3(0f, -0.24f, -0.06f),
            RotationDegrees = new Vector3(16f, 0f, 0f),
            MaterialOverride = bodyMat
        });
        var chantOrb = new MeshInstance3D
        {
            Name = "chant_spell_orb",
            Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f },
            Position = new Vector3(0f, -0.52f, -0.22f),
            Visible = false,
            MaterialOverride = MakeEmissive(new Color(1.0f, 0.35f, 0.10f), 5.0f)
        };
        leftArm.AddChild(chantOrb);

        // Quincy Vollstandig Reishi Wings + Floating Heiligenschein Halo (Back Socket)
        var wingsNode = new Node3D { Name = "vollstandig_wings_node", Position = new Vector3(0f, 0.55f, 0.24f), Visible = false };
        StandardMaterial3D wingMat = MakeEmissive(new Color(0.20f, 0.86f, 1.0f), 4.2f);
        wingsNode.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1.65f, 0.42f, 0.05f) },
            Position = new Vector3(-0.92f, 0.25f, 0.12f),
            RotationDegrees = new Vector3(0f, 22f, 20f),
            MaterialOverride = wingMat
        });
        wingsNode.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1.65f, 0.42f, 0.05f) },
            Position = new Vector3(0.92f, 0.25f, 0.12f),
            RotationDegrees = new Vector3(0f, -22f, -20f),
            MaterialOverride = wingMat
        });
        wingsNode.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.34f, OuterRadius = 0.42f },
            Position = new Vector3(0f, 0.85f, -0.18f),
            MaterialOverride = wingMat
        });
        upperBody.AddChild(wingsNode);

        // Glowing Reishi Foothold Disc (appears beneath feet during 3D Flight!)
        var footholdDisc = new MeshInstance3D
        {
            Name = "reishi_foothold_disc",
            Mesh = new CylinderMesh { TopRadius = 0.72f, BottomRadius = 0.72f, Height = 0.04f },
            Position = new Vector3(0f, 0.03f, 0f),
            Visible = false,
            MaterialOverride = MakeEmissive(new Color(0.20f, 0.88f, 1.0f), 3.6f)
        };
        visualRoot.AddChild(footholdDisc);

        // Ground Reiatsu Aura Ring (Shikai / Bankai / Mask / Resurreccion)
        var auraRing = new MeshInstance3D
        {
            Name = "reiatsu_aura_ring",
            Mesh = new TorusMesh { InnerRadius = 0.72f, OuterRadius = 0.96f },
            Position = new Vector3(0f, 0.07f, 0f),
            Visible = false,
            MaterialOverride = MakeEmissive(reiatsuColor, 3.6f)
        };
        visualRoot.AddChild(auraRing);

        return new FighterVisualRig
        {
            VisualRoot = visualRoot,
            UpperBodyPivot = upperBody,
            RightArmPivot = rightArm,
            LeftArmPivot = leftArm,
            WeaponSocket = weaponSocket,
            SwordBladeMesh = bladeMesh,
            QuincyBowMesh = quincyBow,
            HollowMaskNode = hollowMaskNode,
            VollstandigWingsNode = wingsNode,
            ReishiFootholdDisc = footholdDisc,
            AuraRingMesh = auraRing,
            ChantOrbMesh = chantOrb,
            BodyMaterial = bodyMat,
            BladeMaterial = bladeMat
        };
    }

    /// <summary>
    /// Procedural 60Hz Anime Combat Pose Animator driven directly by CombatStateMachine.
    /// Zero Animator state-web bloat: snappy pose-to-pose anime silhouettes!
    /// </summary>
    public static void AnimateRigPose(FighterVisualRig rig, AbilitySystemComponent asc, float timeSeconds, float speedNorm)
    {
        CombatState state = asc.CombatFsm.State;
        bool flight = asc.Hotbar.ResolveLocomotionProfile() == LocomotionProfile.Flight3D;

        rig.VollstandigWingsNode.Visible = flight || asc.Tags.HasTag(CoreTags.FormReleaseVollstandig);
        rig.ReishiFootholdDisc.Visible = flight;
        rig.ChantOrbMesh.Visible = asc.IsCharging || state == CombatState.ClashBeamStruggle;
        if (rig.ChantOrbMesh.Visible)
        {
            float pulse = 1.0f + MathF.Sin(timeSeconds * 18f) * 0.25f + asc.CurrentChargeSeconds * 0.55f;
            rig.ChantOrbMesh.Scale = Vector3.One * pulse;
        }

        // Target pose angles (upper body, right sword arm, left spell arm)
        Vector3 bodyRot = new(speedNorm * -10f, 0f, 0f);
        Vector3 rArmRot = new(MathF.Sin(timeSeconds * 3f) * 4f, 0f, 0f);
        Vector3 lArmRot = new(-MathF.Sin(timeSeconds * 3f) * 4f, 0f, 0f);

        switch (state)
        {
            case CombatState.AttackWindup:
                bodyRot = new Vector3(-8f, -38f, 0f);
                rArmRot = new Vector3(95f, -35f, -45f);
                lArmRot = new Vector3(40f, 25f, 0f);
                break;

            case CombatState.AttackActive:
                bodyRot = new Vector3(-14f, 48f, 0f);
                rArmRot = new Vector3(-88f, 55f, 40f);
                lArmRot = new Vector3(-30f, -20f, 0f);
                break;

            case CombatState.AttackRecovery:
                bodyRot = new Vector3(-6f, 28f, 0f);
                rArmRot = new Vector3(-45f, 35f, 25f);
                break;

            case CombatState.Guarding:
                bodyRot = new Vector3(4f, -15f, 0f);
                rArmRot = new Vector3(62f, 52f, 58f);
                lArmRot = new Vector3(55f, -32f, 0f);
                break;

            case CombatState.ChantingCharging:
            case CombatState.ClashBeamStruggle:
                bodyRot = new Vector3(-6f, 18f, 0f);
                lArmRot = new Vector3(88f, 0f, 0f);
                rArmRot = new Vector3(72f, 10f, 0f);
                break;

            case CombatState.ClashSwordLock:
                float tremble = MathF.Sin(timeSeconds * 55f) * 4.5f;
                bodyRot = new Vector3(-16f, 12f + tremble, 0f);
                rArmRot = new Vector3(76f + tremble, 38f, 32f);
                lArmRot = new Vector3(68f, -25f, 0f);
                break;

            case CombatState.GuardBroken:
            case CombatState.HitstunStagger:
                bodyRot = new Vector3(26f, 0f, MathF.Sin(timeSeconds * 16f) * 8f);
                rArmRot = new Vector3(-25f, 0f, -35f);
                lArmRot = new Vector3(-25f, 0f, 35f);
                break;

            case CombatState.BlinkDash:
                bodyRot = new Vector3(-28f, 0f, 0f);
                rArmRot = new Vector3(-55f, 0f, -18f);
                lArmRot = new Vector3(-55f, 0f, 18f);
                break;
        }

        // Smooth blend (frozen cleanly during Hitstop!)
        if (!asc.CombatFsm.IsInHitstop)
        {
            rig.UpperBodyPivot.RotationDegrees = rig.UpperBodyPivot.RotationDegrees.Lerp(bodyRot, 0.34f);
            rig.RightArmPivot.RotationDegrees = rig.RightArmPivot.RotationDegrees.Lerp(rArmRot, 0.42f);
            rig.LeftArmPivot.RotationDegrees = rig.LeftArmPivot.RotationDegrees.Lerp(lArmRot, 0.34f);
        }

        rig.VisualRoot.Position = flight
            ? new Vector3(0f, 0.55f + MathF.Sin(timeSeconds * 4.2f) * 0.14f, 0f)
            : Vector3.Zero;
    }

    public static void SpawnZanzoAfterimage(Node3D realmRoot, Vector3 worldPos, float yawRadians, Color color)
    {
        var ghost = new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.34f, Height = 1.72f },
            Position = worldPos + new Vector3(0f, 0.96f, 0f),
            Rotation = new Vector3(0f, yawRadians, 0f),
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(color.R, color.G, color.B, 0.58f),
                EmissionEnabled = true,
                Emission = color,
                EmissionEnergyMultiplier = 2.8f
            }
        };
        realmRoot.AddChild(ghost);

        Tween tween = realmRoot.CreateTween();
        tween.TweenProperty(ghost, "scale", new Vector3(1.16f, 1.05f, 1.16f), 0.36f);
        tween.Parallel().TweenProperty(ghost.MaterialOverride, "albedo_color:a", 0.0f, 0.36f);
        tween.TweenCallback(Callable.From(() => ghost.QueueFree()));
    }

    private static ShaderMaterial MakeCel(Shader cel, Shader outline, Color albedo, Color rim, float rimIntensity)
    {
        var outlineMat = new ShaderMaterial { Shader = outline };
        outlineMat.SetShaderParameter("outline_width", 0.020f);

        var mat = new ShaderMaterial { Shader = cel, NextPass = outlineMat };
        mat.SetShaderParameter("albedo_color", albedo);
        mat.SetShaderParameter("reiatsu_rim_color", rim);
        mat.SetShaderParameter("reiatsu_rim_intensity", rimIntensity);
        return mat;
    }

    private static StandardMaterial3D MakeEmissive(Color color, float energy) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color(color.R, color.G, color.B, 0.90f),
        EmissionEnabled = true,
        Emission = color,
        EmissionEnergyMultiplier = energy
    };
}

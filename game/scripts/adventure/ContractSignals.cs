using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // Every accessory is a child of its owner. Removing a wave frees even the
    // stationary signal and the world-space tether with the original actor.
    static MeshInstance3D ContractPart(Node3D owner, Mesh mesh, Material paint, Vector3 p, float tilt = 0)
    {
        var part = new MeshInstance3D {
            Mesh = mesh, MaterialOverride = paint, Position = p, RotationDegrees = Vector3.Back * tilt,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        owner.AddChild(part);
        return part;
    }

    void StyleContractFoe(Foe f)
    {
        f.ContractStats = Contracts.Enemy(f.ContractTier, f.ContractKind);
        f.Pattern = ContractAttack.For(f.ContractKind);
        var actor = f.A;
        var upper = actor.Rig.UpperBodyPivot;
        Color color = f.ContractKind switch
        {
            1 => new("73ffd3"), 6 => new("e59bff"), 9 => new("ffa98a"),
            < 4 => new("ffb74b"), < 8 => new("93d6ff"), _ => new("ffeaba")
        };
        var ink = Glow(color.Darkened(.78f));
        var light = Glow(color);
        actor.Rig.BodyMaterial.SetShaderParameter("pigment", color.Darkened(.7f));
        actor.Tag.Modulate = color;
        if (f.ContractElite) actor.Root.Scale *= 1.26f;
        if (f.ContractKind is 0 or 8) actor.Root.Scale *= .85f;
        switch (f.ContractKind)
        {
            case 0 or 8: // rail fins and backwards swept quills
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 3; i++)
                        ContractPart(upper, new PrismMesh { Size = new(.13f, .46f, .14f) }, i == 1 ? ink : light,
                            new(s * (.38f + i * .055f), .65f - .12f * i, .16f), s * (f.ContractKind == 8 ? -40 : -75));
                break;
            case 1:
                for (int s = -1; s <= 1; s += 2)
                {
                    var wing = ContractPart(upper, new SphereMesh { Radius = .32f, Height = 1.35f },
                        light, new(.59f * s, .74f, .28f), -55 * s);
                    wing.Scale = new(1, 1, .1f);
                    ContractPart(wing, new SphereMesh { Radius = .16f, Height = .88f }, ink, new(0, .07f, 0));
                }
                f.Tether = ContractPart(actor.Root, new BoxMesh(), Glow(color), default);
                f.Tether.TopLevel = true;
                f.Tether.Hide();
                f.TetherRange = ContractPart(actor.Root, new TorusMesh {
                    InnerRadius = 7.95f, OuterRadius = 8, Rings = 64, RingSegments = 6
                }, light, default);
                f.TetherRange.TopLevel = true;
                f.TetherRange.Hide();
                break;
            case 2:
                for (int s = -1; s <= 1; s += 2)
                {
                    var shield = ContractPart(upper, new BoxMesh { Size = new(.47f, 1.1f, .14f) },
                        ink, new(s * .49f, .27f, -.39f), -10 * s);
                    for (int i = -1; i <= 1; i++)
                        ContractPart(shield, new BoxMesh { Size = new(.42f, .085f, .02f) }, light, new(0, i * .28f, -.08f), -18);
                }
                break;
            case 3:
                var signal = ContractPart(actor.Root, new CylinderMesh {
                    TopRadius = .08f, BottomRadius = .16f, Height = 2
                }, ink, default);
                signal.TopLevel = true;
                signal.GlobalTransform = new(Basis.Identity, f.Signal + Vector3.Up);
                f.SignalPaint=Glow(cyan);
                ContractPart(signal, new SphereMesh { Radius = .25f, Height = .5f }, f.SignalPaint, Vector3.Up);
                ContractPart(signal, new TorusMesh { InnerRadius = .88f, OuterRadius = .95f }, f.SignalPaint, Vector3.Down * .93f);
                f.SignalText=Actor.Label(signal, "BAIT CHARGE", 1.6f, cyan);
                UpdateConductorSignal(f);
                break;
            case 4 or 5 or 7:
                var staff = ContractPart(upper, new CylinderMesh {
                    TopRadius = .04f, BottomRadius = .045f, Height = 2.4f
                }, ink, new(.62f, .45f, -.22f), -10);
                if (f.ContractKind == 7)
                    f.Banner = ContractPart(staff, new BoxMesh { Size = new(.54f, .88f, .04f) },
                        light, new(.27f, .72f, 0));
                else ContractPart(staff, new CylinderMesh {
                    TopRadius = 0, BottomRadius = f.ContractKind == 4 ? .17f : .09f, Height = .52f
                }, light, Vector3.Up * 1.46f);
                break;
            case 6 or 9:
                for (int i = 0; i < 2; i++)
                    ContractPart(upper, new TorusMesh { InnerRadius = .66f + .16f * i, OuterRadius = .7f + .16f * i },
                        light, new(0, .67f, .32f)).RotationDegrees = Vector3.Right * (f.ContractKind == 6 ? 90 : 28);
                break;
            case 10 or 11:
                for (int i = -1; i <= 1; i++)
                {
                    var spire=ContractPart(upper, new PrismMesh { Size = new(.21f, i == 0 ? 1.23f : .91f, .24f) },
                        light, new(i * .41f, f.ContractKind == 11 ? 1.05f : .82f, .36f), -i * 20);
                    if(f.ContractKind==11 && i==0)f.CrownSpire=spire;
                }
                if(f.ContractKind==11)
                {
                    // Actual central crown joint, not another floating marker.
                    // The two short split stumps remain through recovery and
                    // are refilled when the next authored tell starts.
                    f.CrownFracture=new Node3D{Name="SaltCrown_Fracture",Position=new(0,.44f,.36f)};
                    upper.AddChild(f.CrownFracture);
                    ContractPart(f.CrownFracture,new PrismMesh{Size=new(.12f,.32f,.22f)},light,new(-.045f,.15f,0),-17);
                    ContractPart(f.CrownFracture,new PrismMesh{Size=new(.11f,.22f,.18f)},light,new(.052f,.11f,0),24);
                    ContractPart(f.CrownFracture,new PrismMesh{Size=new(.04f,.17f,.08f)},ink,new(.005f,.11f,.018f),11);
                    UpdateSaltCrownSpire(f);
                }
                break;
        }
    }

    static void UpdateSaltCrownSpire(Foe f)
    {
        if(f.CrownSpire==null||f.CrownFracture==null)return;
        f.CrownSpire.Visible=!f.Broken;
        f.CrownFracture.Visible=f.Broken;
    }

    // The Conductor has signal-bait counterplay, not the heavy-interrupt
    // target used by the banner and spire guardians. Idle/echo/exposed
    // labels update normally; only evaluate a first locked lane when its
    // existing start/snapshot actually commits, not on every physics tick.
    void UpdateConductorSignal(Foe f,bool committed=false)
    {
        if(f.SignalText==null||f.SignalPaint==null)return;
        string text;Color tone;
        if(f.Exposed){text="SIGNAL GROUNDED · OPEN";tone=cyan;}
        else if(f.Windup>0&&f.SecondBeat){text="ECHO · NO BAIT";tone=new("d49aff");}
        else if(f.Windup>0)
        {
            if(!committed)return;
            // The lane starts at the locked takeoff; derive it from the
            // existing replicated center/heading rather than a guest's
            // interpolated actor position. No new network bit is needed.
            var dir=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
            var start=Guest?f.ContractCenter-dir*(f.Pattern.Depth-.5f):f.A.Pos;
            if(start.DistanceSquaredTo(f.Signal)<=4)
            {text="TOO CLOSE · DODGE";tone=new("ef986e");}
            else if(SignalCanCatch(f,start)){text="SIGNAL IN LINE";tone=cyan;}
            else{text="LINE LOCKED · DODGE";tone=new("ef986e");}
        }
        else if(f.A.Pos.DistanceSquaredTo(f.Signal)<=4)
        {text="LEAD IT AWAY";tone=new("ef986e");}
        else{text="BAIT CHARGE";tone=new("ffcd68");}
        f.SignalText.Text=text;f.SignalText.Modulate=tone;
        f.SignalPaint.AlbedoColor=f.SignalPaint.Emission=tone;
    }

    void UpdateContractStyle(Foe f)
    {
        if (f.Banner != null) f.Banner.Visible = !f.Broken;
        UpdateSaltCrownSpire(f);
        UpdateConductorSignal(f);
        f.A.Tag.Text = f.Windup > 0 ? ContractCall(f) : f.Exposed ? "EXPOSED   +25%" : FoeName(f);
        if (f.Tether == null || f.TetherRange == null) return;
        f.TetherRange.Visible = !f.TetherMuted;
        f.TetherRange.GlobalTransform = new(Basis.Identity, f.A.Pos + Vector3.Up * .065f);
        if (TetherTarget(f) is not { } ally) { f.Tether.Hide(); return; }
        var axis = ally.A.Pos - f.A.Pos;
        if (axis.LengthSquared() < .01f) { f.Tether.Hide(); return; }
        var basis = Basis.LookingAt(axis, Mathf.Abs(axis.Normalized().Y) > .99f ? Vector3.Right : Vector3.Up);
        f.Tether.GlobalTransform = new(basis, f.A.Pos + axis * .5f + Vector3.Up * 1.15f);
        f.Tether.Scale = new(.05f, .05f, axis.Length());
        // Only this private line changes tint; wing/range materials retain
        // their original appearance. Party lines keep the original mint.
        var line=(StandardMaterial3D)f.Tether.MaterialOverride;
        var tone=ChimeSolo(f)&&ChimeLinkProgress.Strained(axis.LengthSquared())?new Color("ffcc80"):new Color("73ffd3");
        line.AlbedoColor=line.Emission=tone;
        f.Tether.Show();
    }

    // The four transient bits travel with the same packet as the locked aim.
    static int ContractFlags(Foe f) =>
        (f.SecondBeat ? 1 : 0) | (f.Broken ? 2 : 0) | (f.TetherMuted ? 4 : 0) | (f.Exposed ? 8 : 0);

    void MirrorContractWarning(Foe f, Vector3 center, float heading, float remaining, float duration, int flags)
    {
        bool second = (flags & 1) != 0;
        if (f.SecondBeat != second || remaining <= 0 || duration <= 0) ClearWarning(f);
        f.SecondBeat = second;
        f.Broken = (flags & 2) != 0;
        UpdateSaltCrownSpire(f);
        f.TetherMuted = (flags & 4) != 0;
        f.Exposed = (flags & 8) != 0;
        if (remaining <= 0 || duration <= 0){UpdateConductorSignal(f);return;}
        f.ContractCenter = center;
        f.ContractHeading = heading;
        f.Windup = remaining;
        f.Duration = duration;
        if (f.Warning == null) PaintContract(f);
        else{UpdateContractPaint(f);UpdateConductorSignal(f,true);}
    }

    void TickContractReplica(Foe f) => UpdateContractStyle(f);

    void PaintContract(Foe f)
    {
        var material = new ShaderMaterial { Shader = contractShader };
        float width = f.Pattern.Width, depth = f.Pattern.Lane ? f.Pattern.Depth : width;
        material.SetShaderParameter("extent", new Vector2(width, depth));
        material.SetShaderParameter("lane", f.Pattern.Lane);
        material.SetShaderParameter("echo", f.SecondBeat);
        material.SetShaderParameter("burrow",f.ContractKind==10);
        f.Warning = new MeshInstance3D {
            Mesh = new PlaneMesh { Size = new(width * 2, depth * 2) }, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(f.Warning);
        UpdateContractPaint(f);
        PaintBruteHinge(f);
        UpdateConductorSignal(f,true);
        audio.Play(AnimeSfxKind.KidoChime, f.SecondBeat ? 1.3f : .88f, -10);
    }

    static void UpdateContractPaint(Foe f)
    {
        if (f.Warning == null) return;
        f.Warning.Position = f.ContractCenter + Vector3.Up * .082f;
        f.Warning.Rotation = Vector3.Up * f.ContractHeading;
        var paint = (ShaderMaterial)f.Warning.MaterialOverride;
        paint.SetShaderParameter("progress", 1 - f.Windup / f.Duration);
        paint.SetShaderParameter("gap", f.Broken && f.ContractKind == 11);
        // Only banner/spire have the existing heavy-hit interrupt. The
        // Conductor's signal bait is represented by its own real marker.
        paint.SetShaderParameter("interruptible", f.ContractKind is 7 or 11 && !f.SecondBeat && !f.Broken);
    }

    readonly Shader contractShader = new() { Code = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never;
        uniform bool lane;
        uniform bool gap;
        uniform bool echo;
        uniform bool interruptible;
        uniform bool burrow;
        uniform vec2 extent;
        uniform float progress;
        varying vec2 p;
        void vertex() { p = VERTEX.xz / extent; }
        void fragment() {
            float d = lane ? max(abs(p.x), abs(p.y)) : length(p);
            if (d > 1.) discard;
            bool safe = gap && p.y < 0. && abs(p.x) <= -p.y * .57735;
            float sweep = lane ? .5 - .5 * p.y : d;
            float front = 1. - smoothstep(.006, .035, abs(progress - sweep));
            float line = max(step(.965, d), front);
            vec3 base = echo ? vec3(.7,.09,1.) : vec3(1.,.09,.02);
            ALBEDO = safe ? vec3(.1,1.,.84) : mix(base, vec3(1.,.79,.32), line);
            ALPHA = safe ? .25 : min(.95, .21 + progress * .26 + line * .62);
            if (burrow) {
                // The old filled red disc and its border remain. Two pale,
                // broken soil ridges converge WITHIN that exact disc only;
                // nothing outside the authoritative circle is painted.
                float travel = mix(.82,.015,clamp(progress,0.,1.));
                float jag = .045*sin(p.y*17.) + .018*sin(p.y*39.);
                float ridge = 1. - smoothstep(.025,.075,abs(abs(p.x)-travel-jag));
                float vein = 1. - smoothstep(.008,.024,abs(abs(p.x)-travel-jag));
                ALBEDO = mix(ALBEDO,vec3(.98,.78,.46),ridge*.72);
                ALBEDO = mix(ALBEDO,vec3(1.,.96,.82),vein);
                ALPHA = min(.95,max(ALPHA,.82*ridge));
            }
            vec2 local = p * extent - vec2(0.,lane ? extent.y - .5 : 0.);
            if (interruptible && abs(length(local) - 1.45) < .07 && min(abs(local.x),abs(local.y)) > .22) {
                ALBEDO = vec3(.98,.96,.74);
                ALPHA = .94;
            }
        }
        """ };
}

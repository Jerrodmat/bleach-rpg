using BleachRpg.GodotGame.Audio;
using Godot;
using Stick = System.Numerics.Vector2;

namespace Adventure;

public partial class Expedition
{
    Footwork footwork = new();
    Vector3 stepOrigin;
    float stepYaw;
    Node3D? echo;
    StandardMaterial3D? echoInk;
    readonly List<(MeshInstance3D Source, MeshInstance3D Shadow)> echoParts = [];

    int StepCost => duel ? 15 : (TravelStep ? 8 : j.Stats.DodgeCost) + steps.Surcharge(time,j.Movement.Footwork);
    float StepCooldown => stepRecovery;

    void ConfigureFootwork()
    {
        echo?.QueueFree();
        echo = null;
        echoInk = null;
        echoParts.Clear();
        hud.Controls[3] = Form switch
        {
            1 => "Shift Shunpo", 2 => "Shift Hirenkyaku", 3 or 5 => "Shift Sonído",
            4 => "Shift Bringer Light", _ => "Shift Dodge"
        };
        var disc = player.Rig.ReishiFootholdDisc;
        disc.Mesh = new TorusMesh { InnerRadius = .59f, OuterRadius = .65f, Rings = 36, RingSegments = 6 };
        disc.MaterialOverride = Glow(SpiritTone.Lightened(.35f));
    }

    static Stick MovementInput()
    {
        static int Axis(Key positive, Key negative) =>
            (Input.IsKeyPressed(positive) ? 1 : 0) - (Input.IsKeyPressed(negative) ? 1 : 0);
        return new(Axis(Key.D, Key.A), Axis(Key.W, Key.S));
    }

    static Vector3 WorldMotion(Stick local, float angle) =>
        new Vector3(local.X, 0, -local.Y).Rotated(Vector3.Up, angle);

    void BeginStep()
    {
        stepOrigin = body.Position;
        if(!duel)PreparePursuit();
        var target = focus == null ? Vector3.Zero : Flat(focus.A.Pos - stepOrigin);
        stepYaw = Form != 0 && target.Length() >= .75f ? Facing(target) : yaw;
        footwork.Begin(Form, duel, MovementInput(), target.Length(), TravelStep ? j.Mobility.StepRange : 0);
        EvadeCue(WorldMotion(footwork.Heading, stepYaw));
        if (!duel && Form!=0 && j.Movement.Footwork==3 && !footwork.Feinting){
            echoUntil=time+.23f;
            LeaveEcho();
        }
        switch (Form)
        {
            case 2:
                audio.Play(AnimeSfxKind.ShunpoZip, 1.28f, -10);
                audio.Play(AnimeSfxKind.KidoChime, 1.6f, -15);
                break;
            case 3:
                audio.Play(AnimeSfxKind.ShunpoZip, .66f);
                if (footwork.Feinting) LeaveEcho();
                break;
            case 4:
                audio.Play(AnimeSfxKind.KidoChime, footwork.Cooldown < .3f ? 1.29f : 1.65f, -11);
                Pulse(stepOrigin, .64f, SpiritTone, .19f);
                break;
            case 5:
                audio.Play(AnimeSfxKind.ShunpoZip, .82f, -6);
                break;
            default:
                audio.Play(AnimeSfxKind.ShunpoZip);
                break;
        }
    }

    Vector3 StepVelocity(float dt, Stick input)
    {
        var travel = footwork.Travel(dodge, dt, input);
        return WorldMotion(travel, stepYaw) / dt;
    }

    void ShowFooting()
    {
        if (echo != null)
        {
            echo.Visible = footwork.Feinting || time<echoUntil;
            if (echo.Visible)
                echoInk!.AlbedoColor = new Color(SpiritTone.Darkened(.55f),
                    .54f * Mathf.Min(1, Mathf.Max(footwork.FeintRemaining,echoUntil-time) / (Footwork.FeintDuration - .08f)));
        }
        var disc = player.Rig.ReishiFootholdDisc;
        bool glide = Form == 2 && dodge > 0 && !duel;
        disc.Visible = glide || AirWalking;
        if (!disc.Visible) return;
        disc.Scale = new(.85f, 1, glide ? 1.6f : .85f);
    }

    void LeaveEcho()
    {
        if (echo == null) BuildEcho();
        echo!.Position = stepOrigin;
        foreach (var (source, shadow) in echoParts)
        {
            shadow.Visible = source.IsVisibleInTree();
            if (shadow.Visible) shadow.GlobalTransform = source.GlobalTransform;
        }
        echo.ResetPhysicsInterpolation();
    }

    // Reuse one silhouette per outfit. It shares the large rigid meshes and
    // has no particles, animation or collision nodes.
    void BuildEcho()
    {
        echo = new Node3D();
        worldActors.AddChild(echo);
        echoInk = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        };
        foreach (var node in player.Rig.VisualRoot.FindChildren("*", "MeshInstance3D", true, false))
        {
            var part = (MeshInstance3D)node;
            if (part == player.Rig.ReishiFootholdDisc || part.Mesh is null or ImmediateMesh ||
                part.GetAabb().Size.LengthSquared() < .10f) continue;
            var shadow = new MeshInstance3D {
                Mesh = part.Mesh, MaterialOverride = echoInk,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            echo.AddChild(shadow);
            echoParts.Add((part, shadow));
        }
    }
}

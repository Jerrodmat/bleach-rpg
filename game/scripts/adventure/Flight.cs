using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    float flightClearance, flightLockout;

    void ToggleFlight()
    {
        if (duel || j.OpeningActive || Participating) return;
        if (Flying) { EndFlight(); return; }
        if (Form == 0) { Notify("Awaken to unlock flight"); return; }
        if (recovery>0 || dodge>0 || time<flightLockout) return;
        bool combat = MovementCombat;
        if (flow.AirSpent || combat && AirSpent)
        {
            Notify("Land to renew your footing");
            return;
        }
        if (!traversal.Launch(Form,duel,combat,energy,body.IsOnFloor()))
        {
            Notify(combat ? "Flight needs 10 SP" : "Recover exertion to take off");
            return;
        }
        if (combat) energy -= TraversalState.CatchCost;
        body.Velocity = Flat(body.Velocity);
        Pulse(body.Position,.74f,SpiritTone,.22f);
        audio.Play(AnimeSfxKind.KidoChime,1.18f,-11);
    }

    void EndFlight()
    {
        traversal.StopFlight();
        // A cancelled climb shouldn't throw the player another building higher.
        body.Velocity = Flat(body.Velocity).LimitLength(j.Mobility.SprintSpeed)
            + Vector3.Up * Mathf.Clamp(body.Velocity.Y,-24,0);
        pitch = Mathf.Max(-.16f,pitch);
        flightLockout = time+.25f;
    }

    float ClearanceBelow()
    {
        var origin = body.Position + Vector3.Up*.06f;
        using var ray = PhysicsRayQueryParameters3D.Create(origin,origin+Vector3.Down*120,1,[body.GetRid()]);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count==0 ? 120 : Mathf.Max(0,body.Position.Y-hit["position"].AsVector3().Y);
    }

    Vector3 Fly(Vector3 motion, Vector3 dir, float dt, MobilityStats stats, bool combat, bool climb, bool descend)
    {
        flightClearance = ClearanceBelow();
        if (combat && energy<=0)
        {
            EndFlight();
            Notify("Out of spirit   ·   Flight ended");
            return FlightStepExit(motion);
        }
        // Retain committed attack lunges and three-dimensional pursuit.
        if (dodge>0 || recovery>0) return Flat(motion);

        int lift = descend ? -1 : climb ? 1 : 0;
        float pace = guard ? 3 : combat ? traversal.Traveling ? 10 : 6.4f :
            Traveling ? traversal.SpeedLimit : stats.SprintSpeed;
        float vertical = combat ? 5 : TraversalState.Ascent(stats,Form);
        bool boost = Traveling && !combat && !traversal.Winded;
        var local = dir.Rotated(Vector3.Up,-yaw);
        float? height = focus == null ? null : focus.A.Pos.Y-body.Position.Y;
        float? gap = focus==null?null:Flat(focus.A.Pos-body.Position).Length();
        var aim = FlightProgress.Goal(local.X,-local.Z,lift,pitch,pace,vertical,height,boost,gap);
        var goal = new Vector3(aim.X,aim.Y,aim.Z).Rotated(Vector3.Up,yaw);
        if (traversal.TakingOff && lift==0) goal.Y=9;

        // Brake each axis independently. Raising the camera or letting go of
        // Space should level out without killing forward momentum.
        var prior = player.Dashing ? Vector3.Zero : body.Velocity;
        float accel = TraversalState.Acceleration(stats,Form);
        float brake = TraversalState.Brake(stats,Form);
        var horizontal = Flat(prior);
        var desired = Flat(goal);
        if (combat) horizontal=horizontal.LimitLength(pace);
        bool turning = horizontal.Dot(desired)<.96f*horizontal.Length()*desired.Length();
        if (turning) accel *= 1.35f+.3f*stats.Control+(Form==2?.65f:0);
        bool slowing = horizontal.LengthSquared()>desired.LengthSquared()+.01f;
        var result = horizontal.MoveToward(desired,dt*(slowing ? brake : accel));
        float verticalBrake = Mathf.Max(120,Mathf.Abs(prior.Y)*12);
        result.Y = Mathf.MoveToward(prior.Y,goal.Y,dt*(Mathf.Abs(goal.Y)<Mathf.Abs(prior.Y) ?
            verticalBrake : Mathf.Max(82,accel)));
        if (result.Y<0)
            result.Y=-FlightProgress.ApproachSurface(-result.Y,flightClearance);
        else
            result.Y=FlightProgress.ApproachSurface(result.Y,TraversalCeiling-body.Position.Y);
        return result;
    }

    void TouchDown()
    {
        traversal.StopFlight();
        pitch=Mathf.Max(-.16f,pitch);
        Pulse(body.Position,.74f,SpiritTone,.21f);
        audio.Play(AnimeSfxKind.ShunpoZip,.76f,-17);
    }

    string FlightHint()
    {
        if (body.Position.Y>=TraversalCeiling-.1f) return "Flight ceiling    ·    Ctrl  Descend";
        if (focus!=null) return "Flight    ·    W  Match height    /    Ctrl  Descend    /    F  Drop";
        if (MovementCombat) return $"Flight    ·    −{FlightProgress.SpiritDrain(j.Movement.Control)} SP/s    /    F  Drop";
        if (traversal.Winded) return "Cruising    ·    Boost recharges at 35";
        if (Traveling) return "Boost    ·    Look up or down to steer    /    Release to brake";
        return "Flight    ·    Space  Rise    /    Ctrl  Descend    /    Shift  Boost    /    F  Drop";
    }
}

using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    const float TraversalCeiling = FlightProgress.Ceiling;
    TraversalState traversal = new();
    bool AirWalking => traversal.AirWalking && !body.IsOnFloor();
    bool Flying => traversal.Flying;
    bool AirSpent => traversal.AirSpent && !body.IsOnFloor();
    bool Traveling => traversal.Traveling;
    bool WallRunning => traversal.WallRunning && body.IsOnWall() && !body.IsOnFloor();
    float Exertion => traversal.Exertion;
    Vector3 FloorMotion => body.IsOnFloor() ? body.GetPlatformVelocity() : Vector3.Zero;
    float TravelSpeed => Flying ? body.GetRealVelocity().Length() : Flat(body.GetRealVelocity()-FloorMotion).Length();
    bool SpendExertion(float cost) => traversal.Spend(cost);
    void ResetTraversal()
    {
        traversal = new();
        flightClearance = 0;
        flightLockout = 0;
    }

    void CatchAir()
    {
        if (body.IsOnFloor() || recovery > 0 || flow.AirSpent || AirWalking || Flying) return;
        bool combat = MovementCombat;
        if (WallRunning && !combat)
        {
            var normal = Flat(body.GetWallNormal()).Normalized();
            float push = Form == 4 ? 18 : 12;
            var tangent = Flat(body.Velocity).Slide(normal).LimitLength(push * .6f);
            body.Velocity = normal * push + tangent + Vector3.Up * (Form == 4 ? 11 : 8);
            traversal.Rebound();
            audio.Play(AnimeSfxKind.ShunpoZip, 1.3f, -10);
        }
        else if (traversal.Catch(Form, duel, combat, energy))
        {
            if (combat) energy -= TraversalState.CatchCost;
            body.Velocity = Flat(body.Velocity);
            audio.Play(AnimeSfxKind.KidoChime, 1.45f, -13);
        }
    }

    // All travel, wall contact and braking feed the existing MoveAndSlide sweep.
    // No transform writes or saved displacement to apply after hitting an obstacle.
    Vector3 Traverse(Vector3 movement, Vector3 dir, float dt, bool sprintHeld, bool combat)
    {
        if (duel) return movement;
        var stats = j.Mobility;
        bool climbing = panel == null && Input.IsKeyPressed(Key.Space);
        bool descending = panel == null && Input.IsKeyPressed(Key.Ctrl);
        bool sprint = panel == null && sprintHeld && (dir != Vector3.Zero || Flying && climbing!=descending) && !guard && dodge <= 0;
        var normal = body.IsOnWall() ? Flat(body.GetWallNormal()).Normalized() : Vector3.Zero;
        bool supported = AirWalking;
        traversal.Tick(dt, stats, Form, combat, body.IsOnFloor(), recovery > 0, sprint,
            !descending && dir.Dot(normal) < -.08f, player.Dashing ? 0 : TravelSpeed);
        if (Flying) return Fly(movement,dir,dt,stats,combat,climbing,descending);
        // Losing a rising foothold must not convert ascent speed into a free jump.
        // Vertical steps and deliberate attack launches have their own velocities.
        if (supported && !AirWalking && recovery <= 0) movement.Y = Mathf.Min(0, movement.Y);
        if (dodge > 0) return AirWalking ? Flat(movement) : movement;
        if (recovery > 0) return movement;

        if (traversal.WallRunning)
        {
            // Bias slightly into the surface so Godot refreshes the normal every tick.
            // A direct approach climbs. At an angle the player runs along the face.
            var tangent = dir.Slide(normal);
            float pace = Mathf.Min(stats.SprintSpeed, 17);
            return tangent * pace - normal + Vector3.Up * pace * (1 - .8f * tangent.Length());
        }
        if (AirWalking)
        {
            bool rise = panel == null && traversal.RisingAllowed && Input.IsKeyPressed(Key.Space);
            float vertical = combat ? 5 : TraversalState.Ascent(stats, Form);
            movement.Y = descending ? -vertical * 1.5f : rise ? vertical : 0;
        }
        else if (descending && Form != 0 && !body.IsOnFloor() && !combat)
            movement.Y = Mathf.Min(movement.Y, -24);

        // Discard the final frame of a flash step as an acceleration source.
        var previous = player.Dashing ? Flat(movement) : Flat(body.Velocity);
        if (traversal.Rebounding) return previous + Vector3.Up * movement.Y;
        if (Traveling)
        {
            float pace = traversal.SpeedLimit;
            float acceleration = TraversalState.Acceleration(stats, Form);
            // Accelerate out of a turn faster than from rest. Quincies can carve
            // particularly tight arcs without sacrificing their entire glide.
            if (previous.Dot(dir) < previous.Length() * .95f)
                acceleration *= 1 + .3f * stats.Control + (Form == 2 ? 1 : 0);
            var velocity = previous.LimitLength(pace).MoveToward(dir * pace, acceleration * dt);
            return velocity + Vector3.Up * movement.Y;
        }
        if (guard || combat)
            return Flat(movement).LimitLength(guard ? 3 : 6.4f) + Vector3.Up * movement.Y;
        if (previous.LengthSquared() > 6.4f * 6.4f)
        {
            var braking = previous.MoveToward(dir * 6.4f, TraversalState.Brake(stats, Form) * dt);
            return braking + Vector3.Up * movement.Y;
        }
        return movement;
    }
}

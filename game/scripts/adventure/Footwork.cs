using System;
using System.Numerics;

namespace Adventure;

// Local coordinates at takeoff are (right, forward). Return deltas, never absolute
// destinations, so a wall that eats part of a step cannot cause a catch-up teleport.
internal sealed class Footwork
{
    public const float Duration = .19f;
    const float Reach = 6f;
    const float ShunpoApproach = 8f;
    const float DodgeReach = 4.37f;
    const float StopDistance = 1.6f;

    public Vector2 Heading { get; private set; }
    public bool Orbiting => arc != 0;
    public const float FeintDuration = .32f;
    public float FeintRemaining { get; private set; }
    public bool Feinting => FeintRemaining > 0;
    public float Cooldown { get; private set; } = .68f;
    float followup;
    float arc, radius, reach;
    int form;
    bool steer;

    public void Begin(int route, bool duel, Vector2 input, float targetDistance, float travelRange = 0)
    {
        form = route;
        bool awakened = !duel && form != 0;
        bool locked = targetDistance > 0;
        steer = awakened && form == 2 && !locked;
        FeintRemaining = awakened && form == 3 ? FeintDuration : 0;
        // Bringer Light kicks off a second surface. A pair always ends in
        // a full recharge, and waiting out the first step resets the pair.
        bool quick = awakened && form == 4 && followup <= 0;
        Cooldown = duel ? 1 : quick ? .24f : .68f;
        followup = quick ? .68f : 0;
        reach = awakened ? Reach : DodgeReach;
        if (awakened && !locked && travelRange > 0) reach = travelRange;
        arc = 0;
        Heading = input == Vector2.Zero
            ? (locked ? Vector2.UnitX : Vector2.UnitY)
            : Vector2.Normalize(input);
        if (!awakened || targetDistance < .75f) return;

        // Turn a close forward step into a flank instead of crossing the target.
        if (Heading == Vector2.UnitY && targetDistance <= StopDistance + .35f)
            Heading = Vector2.UnitX;
        if (Heading.Y == 0)
        {
            radius = targetDistance;
            arc = Heading.X * MathF.Min(Reach / radius, MathF.PI * (form == 5 ? .75f : .5f));
        }
        else if (Heading == Vector2.UnitY)
            reach = MathF.Min(form == 1 ? ShunpoApproach : Reach, targetDistance - StopDistance);
    }

    float Progress(float seconds)
    {
        float t = Math.Clamp(seconds / Duration, 0, 1);
        static float Smooth(float x) => x * x * (3 - 2 * x);
        return form switch
        {
            1 => 1 - MathF.Pow(1 - t, 2.45f),
            2 => Smooth(t),
            3 => Smooth(Math.Clamp((t - .12f) / .79f, 0, 1)),
            4 => 1 - (1 - t) * (1 - t),
            5 => Smooth(Math.Clamp((t - .07f) / .72f, 0, 1)),
            _ => t * (1.5f - .5f * t)
        };
    }

    // In the vertical plane of the attack, end at sword distance on the
    // target's level. Entire displacement, including ascent, uses one budget.
    public static Vector2 ElevatedApproach(int route, float horizontal, float height, float pursuitRange = 0)
    {
        float limit = pursuitRange > 0 ? pursuitRange : route == 1 ? ShunpoApproach : Reach;
        var path = new Vector2(horizontal - StopDistance, height);
        return path.LengthSquared() > limit * limit ? Vector2.Normalize(path) * limit : path;
    }

    public (float From, float To) ProgressInterval(float remaining, float dt)
    {
        // The controller decrements before moving. Finish the fractional tail
        // on the last active tick, independently of the world clock's precision.
        float from = Progress(Duration - remaining - dt);
        float to = remaining <= dt ? 1 : Progress(Duration - remaining);
        return (from, to);
    }

    public Vector2 Travel(float remaining, float dt, Vector2 input)
    {
        var (from, to) = ProgressInterval(remaining, dt);
        if (Orbiting)
        {
            Vector2 Offset(float t) => new(MathF.Sin(arc * t), 1 - MathF.Cos(arc * t));
            return radius * (Offset(to) - Offset(from));
        }
        if (steer && input != Vector2.Zero)
        {
            float angle = MathF.Atan2(Heading.Y, Heading.X);
            float turn = MathF.IEEERemainder(MathF.Atan2(input.Y, input.X) - angle, MathF.Tau);
            angle += Math.Clamp(turn, -8 * dt, 8 * dt);
            Heading = new(MathF.Cos(angle), MathF.Sin(angle));
        }
        return Heading * (reach * (to - from));
    }

    public void Tick(float dt)
    {
        followup = MathF.Max(0, followup - dt);
        FeintRemaining = MathF.Max(0, FeintRemaining - dt);
    }
}

// The final step always gets a full recovery. Free refreshes from perfect
// timing still work via the existing dash timer, without extending the chain.
internal sealed class StepChain
{
    float expires;
    int used;
    public int Count(float now) => now < expires ? used : 0;
    public int Surcharge(float now, int footwork) => Count(now) * (footwork >= 2 ? 1 : 2);
    public float Spend(float now, int capacity, int footwork, float cooldown)
    {
        used = Count(now) + 1;
        bool last = used >= capacity;
        expires = now + (last ? .68f : .6f);
        return last ? .68f : MathF.Min(cooldown, footwork == 3 ? .22f : .32f);
    }
}

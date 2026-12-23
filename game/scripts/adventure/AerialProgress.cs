using System;

namespace Adventure;

// The host and single-player simulation use the same vertical limits for a
// telegraph. The ring's safe center is measured along its plane, even in air.
internal static class AerialProgress
{
    public static bool InBlast(float horizontal, float height, float radius, bool ring) =>
        MathF.Abs(height) <= MathF.Min(radius, 2.25f) &&
        horizontal <= radius && (!ring || horizontal >= 2.35f);

    // Ignore a normal jump. Once aloft, follow all the way down to landing.
    public static bool Pursue(bool boss, float height, float target) =>
        boss && (height > .05f || target >= 1.75f);

    // Detection remains local. Once a fight starts, climbing straight up
    // cannot shed a boss, but horizontal travel can still break pursuit.
    public static bool InRange(bool boss, bool tracking, bool injured, float radius,
        float horizontalSquared, float height, float homeSquared)
    {
        float distanceSquared = horizontalSquared + height*height;
        if (!boss) return distanceSquared < radius*radius || injured && distanceSquared < 48*48;
        if (homeSquared > 72*72) return false;
        if (tracking || injured) return horizontalSquared < 48*48;
        return horizontalSquared < radius*radius && MathF.Abs(height) <= 28;
    }

    public static float ChaseDistance(float distance, float dt, bool burst)
    {
        float speed = burst ? 52 : 21;
        return Math.Min(distance, Math.Min(speed, 7 + distance*7)*dt);
    }

    public static float DiveHeight(float start, float end, float t)
    {
        float apex = Math.Min(FlightProgress.Ceiling, Math.Max(start, end+6));
        if (t < .32f)
        {
            float rise = t/.32f;
            return start + (apex-start)*rise*(2-rise);
        }
        float fall = Math.Clamp((t-.62f)/.38f,0,1);
        return apex + (end-apex)*fall*fall;
    }

    // Integrate the target's ballistic reaction and drag over the step. The
    // resulting displacement is committed at takeoff so a wall can stop it.
    public static float InterceptHeight(float height, float vertical) =>
        MathF.Max(0, height + Footwork.Duration * (vertical - 11.5f * Footwork.Duration));
    public static float ShoveTravel => (1 - MathF.Exp(-9 * Footwork.Duration)) / 9;
    public static float PursuitWindow(int points) => points < 1 ? 0 : .6f + .1f * points;
    public static float PursuitRange(int points) => points < 1 ? 0 : 6 + 3 * points;

}

namespace Adventure;

internal static class StreetShift
{
    internal static bool Working(int job, float hour) => job switch
    {
        0 => hour is >= 8 and < 19, // Print shop
        1 => hour is >= 5 and < 17, // Deliveries
        2 => hour is >= 18 or < 8, // Night shift
        _ => hour is >= 6 and < 9 or >= 14 and < 21
    };

    internal static bool Meeting(TownQuarter quarter, float hour) => quarter switch
    {
        TownQuarter.Market => hour is >= 12 and < 23,
        TownQuarter.Campus => hour is >= 7 and < 9 or >= 13 and < 19,
        TownQuarter.Riverside => hour is >= 5 and < 20,
        TownQuarter.OldTown => hour is >= 6 and < 18,
        TownQuarter.Central => hour is >= 8 and < 22,
        TownQuarter.Industrial => hour is >= 17 or < 9,
        _ => hour is >= 6 and < 21
    };
}

// Signed X travel keeps the braking math the same on both carriageways.
// Vehicles have no collision bodies. The moving visual waits for pedestrians.
internal sealed class TownService(bool eastbound)
{
    internal const float Repeat = 352;
    internal int Direction => eastbound ? 1 : -1;
    internal float Lane => Row * WorldLayout.BlockSize - Direction * 1.85f;
    internal bool Bus => eastbound && Row % 2 == 0;
    internal int Row { get; private set; }
    internal float X { get; private set; }
    internal float Speed { get; private set; }
    internal bool Visible { get; private set; }
    internal float Bumper => Bus ? 3.95f : 1.86f;
    internal bool Wrapped { get; private set; }
    float lastTime;
    float offset;
    float clearance;

    // Each vehicle represents one train of repeated services. The spacing is
    // greater than twice the draw radius, so wrapping is always out of view.
    internal static float Schedule(float seconds, int row, bool bus, bool east)
    {
        float t = seconds + row * 13.7f;
        if (!bus) return 9.1f * t + (east ? 53 : -47);
        // Two seconds of braking, four seconds at the kerb, two pulling away.
        const float cycle = Repeat / 8 + 6;
        t += .25f;
        float lap = MathF.Floor(t / cycle);
        t -= lap * cycle;
        float d = t < 2 ? -2 * (2 - t) * (2 - t) :
            t < 6 ? 0 : t < 8 ? 2 * (t - 6) * (t - 6) : 8 * (t - 7);
        return 24 + lap * Repeat + d;
    }

    internal void Prepare(float seconds, float playerX, int row)
    {
        Wrapped = !Visible || Row != row || MathF.Abs(seconds - lastTime) > .6f;
        Row = row;
        clearance = float.PositiveInfinity;
        if (!Wrapped) return;
        offset = 0;
        float x = Direction * Schedule(seconds, Row, Bus, eastbound);
        X = x + Repeat * MathF.Round((playerX - x) / Repeat);
        Speed = MathF.Max(0, .5f * (Schedule(seconds + .1f, Row, Bus, eastbound) -
                                  Schedule(seconds - .1f, Row, Bus, eastbound)) * 10);
    }

    internal void YieldTo(float x, float y, float z, float margin = 1.7f)
    {
        if (y < -1.8f || y > (Bus ? 3.1f : 1.9f) || MathF.Abs(z - Lane) > margin) return;
        float ahead = Direction * (x - X);
        if (ahead < -Bumper) return;
        clearance = MathF.Min(clearance, MathF.Max(0, ahead - Bumper - margin));
    }

    internal void Move(float seconds, float dt, float x, float z, float hour)
    {
        float scheduled = Schedule(seconds, Row, Bus, eastbound);
        if (!Wrapped)
        {
            float desired = scheduled - Schedule(lastTime, Row, Bus, eastbound) + offset;
            // Recover lost time gently, then return to the shared clock.
            float speed = MathF.Min(11, MathF.Min( Speed + dt * 4, MathF.Sqrt(9 * clearance)));
            float forward = Math.Clamp(desired, 0, MathF.Min(dt * speed, clearance));
            offset = MathF.Max(0, desired - forward);
            X += Direction * forward;
            Speed = dt > 0 ? forward / dt : 0;
            if (MathF.Abs(X - x) >= Repeat / 2)
            {
                X += Repeat * MathF.Round((x - X) / Repeat);
                Wrapped = true;
            }
        }
        lastTime = seconds;
        bool onDuty = hour is >= 5 and < 23 || (!eastbound && Row % 2 == 0);
        // Let the last visible service leave the scene before ending the shift.
        Visible = (onDuty || (Visible && !Wrapped)) && MathF.Abs(X - x) < 149 &&
                  MathF.Abs(Lane - z) < 134 && MathF.Abs(X) <= WorldLayout.Limit &&
                  Math.Abs(Row) <= WorldLayout.Edge;
    }
}

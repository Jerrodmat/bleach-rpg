using System;

namespace Adventure;

// Transient movement state. Landing renews the foothold, never the exertion reserve.
internal sealed class TraversalState
{
    public const float CatchCost = 10;
    public const float CombatDuration = .65f;
    // Read-only presentation uses the very same limit as the support timer.
    internal static float AirWalkDuration(int control)=>CombatDuration+.15f*control;
    internal float AirWalkRemaining(int control)=>Math.Max(0,AirWalkDuration(control)-combatTime);
    public float Exertion { get; private set; } = 100;
    public bool AirSpent { get; private set; }
    public bool AirWalking { get; private set; }
    public bool Flying { get; private set; }
    public bool TakingOff => Flying && launchTime > 0;
    float launchTime;
    public bool WallRunning { get; private set; }
    public bool Traveling { get; private set; }
    public float SpeedLimit { get; private set; }
    public bool Winded { get; private set; }
    public bool RisingAllowed => airTime >= .15f;
    public bool Rebounding => reboundTime > 0;
    float sprintTime, airTime, combatTime, reboundTime;

    public bool Spend(float cost)
    {
        if (Winded || cost > Exertion || cost < 0) return false;
        Exertion -= cost;
        if (Exertion == 0) Winded = true;
        return true;
    }

    public bool Catch(int form, bool duel, bool combat, float spirit)
    {
        if (form == 0 || duel || Flying || AirSpent || (combat ? spirit < CatchCost : !Spend(CatchCost))) return false;
        AirWalking = AirSpent = true;
        airTime = combatTime = reboundTime = 0;
        return true;
    }

    public bool Launch(int form, bool duel, bool combat, float spirit, bool grounded)
    {
        if (form == 0 || duel || Flying || (combat && AirSpent && !grounded)) return false;
        if (combat ? spirit < CatchCost : !Spend(CatchCost)) return false;
        Flying = AirSpent = true;
        WallRunning = AirWalking = false;
        reboundTime = 0;
        launchTime = grounded ? .32f : 0;
        return true;
    }

    public void StopFlight()
    {
        Flying = false;
        launchTime = 0;
    }

    public void Interrupt()
    {
        StopFlight();
        Traveling = AirWalking = WallRunning = false;
        reboundTime = sprintTime = 0;
    }

    public void Rebound()
    {
        WallRunning = false;
        reboundTime = .18f;
    }

    public void Tick(float dt, MobilityStats stats, int form, bool combat, bool grounded,
        bool attack, bool sprint, bool pushingWall, float speed)
    {
        if (grounded && !TakingOff)
        {
            StopFlight();
            AirSpent = false;
            reboundTime = 0;
        }
        launchTime = Math.Max(0, launchTime - dt);
        if (grounded || attack) AirWalking = false;
        // A released direction should not brake the impulse on the first frame.
        if (combat || attack) reboundTime = 0;
        else reboundTime = Math.Max(0, reboundTime - dt);

        Traveling = sprint && !attack;
        WallRunning = !Flying && Traveling && !combat && !grounded && !Rebounding && !Winded &&
            pushingWall && (stats.Control >= 1 || form == 4);
        if (WallRunning) AirWalking = false;
        sprintTime = Traveling && !combat && !WallRunning && !Winded ? sprintTime + dt : 0;
        SpeedLimit = combat ? Math.Min(stats.SprintSpeed, 10) :
            sprintTime >= .28f && form != 0 ? stats.TravelSpeed : stats.SprintSpeed;

        float drain = 0;
        if (AirWalking)
        {
            airTime += dt;
            // Briefly leaving combat cannot renew the timer for this flight.
            if (combat) combatTime += dt;
            if (combatTime >= AirWalkDuration(stats.Control)) AirWalking = false;
            else if (!combat && stats.Control < 3)
                drain += (16 - 4 * stats.Control) * (form == 2 ? .6f : 1);
        }
        if (WallRunning) drain += form == 4 ? 12 : 20;
        // Charge only actual motion. A blocked sprint never drains the reserve.
        if (Traveling && !combat && !Winded && !WallRunning)
            drain += Math.Max(0, speed - stats.SprintSpeed) * (.28f - .04f * stats.Velocity)
                * (Flying ? 1.25f - .15f * stats.Control : 1);
        Exertion = Math.Clamp(Exertion + dt * (drain > 0 ? -drain : 15), 0, 100);
        if (Exertion <= 0)
        {
            Winded = true;
            AirWalking = WallRunning = false;
            SpeedLimit = Math.Min(SpeedLimit, stats.SprintSpeed);
        }
        else if (Exertion >= 35) Winded = false;
    }

    public static float Acceleration(MobilityStats stats, int form) =>
        (42 + 14 * stats.Velocity + stats.TravelSpeed * .8f) * (form == 3 ? 1.35f : 1);

    public static float Brake(MobilityStats stats, int form) =>
        Math.Max(90, stats.TravelSpeed * (stats.Control >= 2 ? 12 : 6)) * (form == 1 ? 1.3f : 1);

    public static float Ascent(MobilityStats stats, int form) =>
        (6 + stats.Rank + (stats.Control >= 2 ? 6 : 0)) * (form == 5 ? 1.35f : 1);
}

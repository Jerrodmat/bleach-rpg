using System;
using System.Numerics;

namespace Adventure;

internal enum TollPattern { Classic, FootprintOnly, Returning }

// The last disc is a union with the regular annulus. Zero means no extra disc.
internal readonly record struct TollFootprint(float Inner, float Outer, float Disc)
{
    public float Distance(float r)
    {
        float band = Inner == 0 ? r - Outer : Math.Max(Inner - r, r - Outer);
        return Disc > 0 ? Math.Min(band, r - Disc) : band;
    }
}

internal enum TollOutcome { Standard, Avoided, Guarded, Hit, Interrupted }

// One authored phrase at the same health gate in each realm. The host and
// every telegraph use these distances in metres, relative to the guardian.
internal static class SignatureProgress
{
    public const float Recovery = 2.2f;
    public const float ShortRecovery = .8f;
    public const float Radius = 11;
    public const float Bar = 1.55f;
    public const float Shelter = 2.25f;
    public static int Gate(int max) => max * 55 / 100;
    public static int Count(int realm) => realm == 0 ? 3 : 2;
    public static float Seconds(int realm, int beat) => realm switch
    {
        0 => beat == 0 ? 2 : 1.25f,
        1 => beat == 0 ? 2 : 1.7f,
        _ => 2.45f
    };
    public static float Remaining(int realm, int beat)
    {
        float seconds = 0;
        for (int i=beat;i<Count(realm);i++) seconds+=Seconds(realm,i);
        return seconds;
    }
    public static int Beat(int realm,float left)
    {
        int beat=0;
        while (beat+1<Count(realm) && left<=Remaining(realm,beat+1)) beat++;
        return beat;
    }

    public static TollPattern SelectPattern(int realm, bool online, bool classic, bool footprintOnly) =>
        realm != 0 || online || classic ? TollPattern.Classic :
        footprintOnly ? TollPattern.FootprintOnly : TollPattern.Returning;

    public static TollFootprint Band(int beat, TollPattern pattern = TollPattern.Classic) =>
        beat switch {
            0 => new(0,4,0), 1 => new(4,8,0),
            _ => new(8,Radius,pattern == TollPattern.Classic ? 0 : 4)
        };

    public static TollOutcome ResolveToll(TollPattern pattern, bool damaged, bool guarded) =>
        pattern != TollPattern.Returning ? TollOutcome.Standard :
        guarded ? TollOutcome.Guarded : damaged ? TollOutcome.Hit : TollOutcome.Avoided;

    public static float Stagger(TollOutcome outcome) =>
        outcome is TollOutcome.Hit or TollOutcome.Interrupted ? ShortRecovery : Recovery;

    public static string OpeningCue(TollOutcome outcome) => outcome switch
    {
        TollOutcome.Avoided => "Toll avoided · Full stagger",
        TollOutcome.Guarded => "Toll guarded · Full stagger",
        TollOutcome.Hit => "Toll hit · Short stagger · Volley next",
        TollOutcome.Interrupted => "Toll hit · Volley cancelled",
        _ => "Staggered"
    };

    public static int Damage(int hp, int max, int incoming, bool locked, bool exposed)
    {
        if (incoming <= 0 || locked || hp <= 0) return 0;
        int gate = Gate(max);
        int cap = hp > gate ? hp - gate : hp;
        return (int)Math.Min(cap, exposed ? incoming * 5L / 4 : incoming);
    }

    public static Vector2 Refuge(int beat, int index)
    {
        float angle = (2 * index + beat) * MathF.PI / 3;
        return new(5 * MathF.Sin(angle),5 * MathF.Cos(angle));
    }

    // Negative distance is danger. The shader receives the same radii and
    // shelter centers, so the warning edges coincide with the damage check.
    public static float SignedDistance(int realm, int beat, float x, float z, TollPattern pattern = TollPattern.Classic)
    {
        float r = MathF.Sqrt(x*x + z*z);
        if (realm == 0) return Band(beat,pattern).Distance(r);
        if (realm == 1)
        {
            float lane = beat == 0 ? Math.Min(Math.Abs(x),Math.Abs(z)) :
                Math.Min(Math.Abs(x+z),Math.Abs(x-z)) / MathF.Sqrt(2);
            return Math.Max(r-Radius,lane-Bar);
        }
        float nearest = float.MaxValue;
        for (int i=0;i<3;i++)
            nearest = Math.Min(nearest,Vector2.Distance(new(x,z),Refuge(beat,i)));
        return Math.Max(r-Radius,Shelter-nearest);
    }

    public static bool Hits(int realm, int beat, float x, float y, float z, TollPattern pattern = TollPattern.Classic) =>
        Math.Abs(y) <= 2.25f && SignedDistance(realm,beat,x,z,pattern) <= 0;

    public static string Title(int realm) => realm switch
    {
        0 => "Three tolls", 1 => "Prison lattice", _ => "Silent chorus"
    };
    public static string Cue(int realm,int beat,TollPattern pattern = TollPattern.Classic) => realm switch
    {
        0 when Band(beat,pattern).Disc > 0 => "Stand between the rings",
        0 => beat == 0 ? "Step outside the disc" : "Move inside the ring",
        1 => beat == 0 ? "Move diagonally off the cross" : "Leave the X",
        _ => beat == 0 ? "Enter a mint circle" : "Change circles"
    };
}

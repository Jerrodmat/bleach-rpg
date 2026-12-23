using System;

namespace Adventure;

// Absolute heights keep the two fighters in sync across physics tick rates.
internal readonly record struct LaunchProgress(float Top, float Landing)
{
    public const float StepStart=.16f, StepEnd=.33f, First=.49f, Second=.76f, Smash=1.08f;
    public const float Range=5.5f;
    public float Bounce => Math.Min(.75f,FlightProgress.Ceiling-Top);
    public float Impact => Smash + Math.Clamp((Top-Landing)/65f,.26f,1.45f);
    public float Finish => Impact+.20f;
    public static bool CanEscape(float elapsed) => elapsed>=StepStart && elapsed<Smash;
    public static bool CanLaunch(bool boss, bool shielded, bool staggered, bool playerAttack,
        float gap, float height) => boss && !shielded && (!playerAttack || staggered) &&
        gap<=Range && height<=FlightProgress.Ceiling-4;

    public static float Step(float t)
    {
        float u=Math.Clamp((t-StepStart)/(StepEnd-StepStart),0,1);
        return u*u*(3-2*u);
    }

    public float VictimHeight(float start,float t)
    {
        if(t<StepEnd)
        {
            float remaining=1-Math.Clamp(t/StepEnd,0,1);
            return Top-(Top-start)*remaining*remaining;
        }
        // Each hit lifts the victim briefly before the overhead strike.
        if(t<Smash)
        {
            float u=t<First ? 0 : t<Second ? (t-First)/(Second-First) : (t-Second)/(Smash-Second);
            return Top+4*u*(1-u)*Bounce;
        }
        float drop=Math.Clamp((t-Smash)/(Impact-Smash),0,1);
        return Top-(Top-Landing)*drop*(.65f+.35f*drop);
    }

    public float AttackerHeight(float start,float floor,float t)
    {
        if(t<StepEnd)return start+(Top-start)*Step(t);
        float drop=Math.Clamp((t-Smash-.09f)/(Impact-Smash+.07f),0,1);
        return Top+(floor-Top)*drop*drop;
    }
}

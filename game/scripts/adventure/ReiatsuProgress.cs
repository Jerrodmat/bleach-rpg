using System;

namespace Adventure;

// Transient encounter state. Durations advance only with the adventure clock.
internal sealed class ReiatsuProgress
{
    public enum Action { Suppress, Burst, Recovering, LowSpirit }
    public const int SuppressCost = 10, BurstCost = 15;
    public const float ShockRadius = 6f, Stagger = 1.3f;
    public float Hidden { get; private set; }
    public float Loud { get; private set; }
    public float Recovery { get; private set; }

    public Action Press(float spirit)
    {
        if (Recovery > 0) return Action.Recovering;
        if (!float.IsFinite(spirit) || spirit < (Hidden > 0 ? BurstCost : SuppressCost))
            return Action.LowSpirit;
        if (Hidden <= 0)
        {
            Hidden = 8;
            return Action.Suppress;
        }
        Hidden = 0;
        Loud = 4;
        Recovery = 10;
        return Action.Burst;
    }

    public void Tick(float seconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) return;
        if (Hidden > 0 && seconds >= Hidden) Recovery = Hidden + 6;
        Hidden = Math.Max(0, Hidden - seconds);
        Loud = Math.Max(0, Loud - seconds);
        Recovery = Math.Max(0, Recovery - seconds);
    }

    // Damaged foes continue tracking through Expedition.Engaged regardless of distance.
    public float Radius(bool boss, bool rival) => boss ? 16 : rival ? 9 :
        Hidden > 0 ? 2.5f : Loud > 0 ? 16 : 9;

    public int BreakCover(int damage, bool unaware)
    {
        if (Hidden <= 0) return damage;
        Hidden = 0;
        Recovery = 6;
        return unaware ? damage + (damage * 35 + 50) / 100 : damage;
    }
}

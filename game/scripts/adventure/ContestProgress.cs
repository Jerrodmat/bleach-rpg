using System;

namespace Adventure;

internal enum AttackTier { Blade, Bala, Bolt, Cero, GranRey }

// Both sides use the same units. A technique changes the strength entering
// the collision, independently of the victim's guard and damage mitigation.
internal readonly record struct AttackContest(int FirstPower, int SecondPower)
{
    public static int Rating(int strength, AttackTier tier) => checked(strength * (tier switch
    {
        AttackTier.Bolt => 11,
        AttackTier.Cero => 24,
        AttackTier.GranRey => 40,
        _ => 10
    }));

    public static AttackContest Compare(int firstPower, int secondPower)
    {
        if (firstPower <= 0 || secondPower <= 0)
            throw new ArgumentOutOfRangeException(firstPower <= 0 ? nameof(firstPower) : nameof(secondPower));
        return new(firstPower, secondPower);
    }

    int High => Math.Max(FirstPower, SecondPower);
    int Low => Math.Min(FirstPower, SecondPower);
    // Inclusive. The weaker attack must reach 80% of its opponent's impact.
    public bool Close => 5L * Low >= 4L * High;
    public bool FirstWins => !Close && FirstPower > SecondPower;
    public float Remaining => Close ? 0 : (High - Low) / (float)High;
    public int BlockedPercent => (int)MathF.Round((1 - Remaining) * 100);
}

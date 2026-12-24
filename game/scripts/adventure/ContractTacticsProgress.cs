using System;

namespace Adventure;

// Dimensions are measured from the centre of the painted area. A zero depth
// denotes a circular marker. Heading is locked when the paint goes down.
internal readonly record struct ContractAttack(
    float Width, float Depth, float Reach, float Recovery, string Call)
{
    public bool Lane => Depth > 0;
    public static ContractAttack For(int kind) => kind switch
    {
        0 => new(1.25f, 4, 7, 1.2f, "SIDESTEP"),
        1 => new(4, 0, 3.5f, 2, "LEAVE THE PULSE"),
        2 => new(2.8f, 2.7f, 4, 2, "FLANK"),
        3 => new(1.8f, 6, 10, 1.5f, "DODGE THE TRAIN"),
        4 => new(1.1f, 8.5f, 15, 1.35f, "CROSS THE LINE"),
        5 => new(1.4f, 3.5f, 6, 1.45f, "PARRY OR CIRCLE"),
        6 => new(3, 0, 10, 1.5f, "FINISH OR LEAVE"),
        7 => new(1.9f, 5, 9, 1.7f, "BREAK THE BANNER"),
        8 => new(1.45f, 3.5f, 6, 1.25f, "HOWL"),
        9 => new(3.3f, 0, 13, 1.7f, "LEAVE THE SAND"),
        10 => new(3.6f, 0, 10, 2.2f, "LEAVE / JUMP / PARRY"),
        11 => new(8, 0, 7, 1.85f, "JUMP THE WAVE"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    internal static float Height(int kind) => kind is 10 or 11 ? .8f : 2.25f;

    public bool Contains(int kind, float side, float forward, float height, bool broken)
    {
        if (MathF.Abs(height) > Height(kind)) return false;
        if (Lane) return MathF.Abs(side) <= Width && MathF.Abs(forward) <= Depth;
        // A shattered spire opens a 60 degree wedge centred on the attacker.
        if (kind == 11 && CrownGap(side,forward,height,broken)) return false;
        return side * side + forward * forward <= Width * Width;
    }

    // The intentional counter is the safe wedge itself, NOT merely standing
    // beyond the radius or floating above the ground wave. Same shape as Hits.
    public bool CrownGap(float side,float forward,float height,bool broken) =>
        broken && MathF.Abs(height)<=.8f && forward>0 &&
        MathF.Abs(side)<=forward*.57735f && side*side+forward*forward<=Width*Width;

    // The two guardian impacts share one primary damage budget. Breaking the
    // tell prevents the second impact, rather than concentrating both into one.
    public static int Damage(int kind, int amount, bool echo) =>
        kind is 3 or 7 ? (amount + (echo ? 0 : 1)) / 2 : amount;

    public static bool CanOverlap(float delta, int first, int second, int tier) =>
        delta >= .68f && (delta >= 1.04f || (first + second) * 100 <= 35 * (12 * tier + 108));
}

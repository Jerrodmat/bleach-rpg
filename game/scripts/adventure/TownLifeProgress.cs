using System.Text.Json.Serialization;

namespace Adventure;

// IDs double as the order of the clues. Keep these stable across saves.
internal enum BusSite { Crossing, School, Tea, Clinic, Finished }

public sealed partial class Journey
{
    [JsonInclude] private int LastBusStep { get; set; }
    internal BusSite NextBusSite => LastBusStep is >= 0 and <= 4 ? (BusSite)LastBusStep : BusSite.Crossing;
    internal bool BusRestored => NextBusSite == BusSite.Finished;

    internal string FindBusClue(BusSite site, bool sensed)
    {
        if (Route == 0 || Realm != 0 || BusRestored || site != NextBusSite) return "";
        if (site is BusSite.School or BusSite.Clinic && !sensed) return "";
        LastBusStep = (int)site + 1;
        return site switch
        {
            BusSite.Crossing => "Route 7   ·   Hold Q at the school stop",
            BusSite.School => "Route 7   ·   Find cold tea on the west road",
            BusSite.Tea => "Route 7   ·   Hold Q at the clinic stop",
            _ => Reward(20, 8, "Route 7 reopened   ·   +8 coins")
        };
    }
}

// A small actor pool represents repeated sidewalk traffic. A copy only changes
// blocks when both the old and new positions are at least 64 m away.
internal readonly record struct FootTraffic(bool AlongX, float Lane, float Start, float End,
    float Speed, float Wait, float Offset)
{
    internal static readonly FootTraffic[] Schedules =
    [
        new(true, -5.8f, 10, 38, 1.35f, 5, 9),
        new(true, -5.8f, 57, 119, 1.6f, 7, 35),
        new(false, -6, 10, 117, 1.8f, 4, 63),
        new(false, 5.8f, 10, 117, 1.4f, 8, 16)
    ];

    internal (float X, float Z, int Direction) At(float time, float playerX, float playerZ)
    {
        const int block = WorldLayout.BlockSize;
        static float Nearest(float position, float player) =>
            position + block * MathF.Round((player - position) / block);
        float leg = (End - Start) / Speed;
        float phase = (time + Offset) % (2 * (leg + Wait));
        if (phase < 0) phase += 2 * (leg + Wait);
        int direction = phase < leg + Wait ? 1 : -1;
        if (direction < 0) phase -= leg + Wait;
        float delta = MathF.Min(phase, leg) * Speed;
        float cursor = direction > 0 ? Start + delta : End - delta;
        return (Nearest(AlongX ? cursor : Lane, playerX),
            Nearest(AlongX ? Lane : cursor, playerZ), phase < leg ? direction : 0);
    }

    internal static bool Clear(float x, float z)
    {
        if (MathF.Abs(x) > WorldLayout.Limit || MathF.Abs(z) > WorldLayout.Limit) return false;
        return x is not (> 228 and < 284) and not (> 42 and < 54);
    }
}

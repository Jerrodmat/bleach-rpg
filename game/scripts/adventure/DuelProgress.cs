using System;

namespace Adventure;

// Scores and hit counts are local to the viewer. Both peers commit the same
// round result from the host, with the health values in opposite order.
public sealed class DuelProgress
{
    public const int RoundSeconds = 75;
    public const int CountdownSeconds = 3;
    public int Serial { get; private set; } = 1;
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Round => Math.Min(3, Wins + Losses + 1);
    public bool Complete => Wins == 2 || Losses == 2;
    public bool Ready { get; private set; }
    public bool OpponentReady { get; private set; }
    public bool CountingDown => !Fighting && Ready && OpponentReady;
    public bool Fighting { get; private set; }
    public string Result { get; private set; } = "";
    public int Hits { get; private set; }
    public int Parries { get; private set; }
    public int Healing { get; private set; }
    public bool UsedWard { get; private set; }
    public string Advice => Hits == 0 ? "Aim 1 at your opponent within 20 m to open from a distance."
        : !UsedWard ? "Try 3 after losing 40 HP. It heals and halves incoming damage for five seconds."
        : Parries == 0 ? "Tap RMB just before a basic hit lands. Press LMB to counter."
        : "Bait a dodge with a basic attack, then aim 4 within 20 m during recovery.";

    public bool Confirm(int serial, bool opponent)
    {
        if (serial != Serial || Fighting || (opponent ? OpponentReady : Ready)) return false;
        if (opponent) OpponentReady = true;
        else Ready = true;
        if (CountingDown && Complete) Wins = Losses = 0;
        return true;
    }

    public bool Start(int serial)
    {
        if (!CountingDown || serial != Serial) return false;
        Fighting = true;
        Result = "";
        Hits = Parries = Healing = 0;
        UsedWard = false;
        return true;
    }

    public void RecordStrike(int slot, float restored, float dealt)
    {
        if (!Fighting) return;
        if (dealt > 0) Hits++;
        if (slot != 3) return;
        UsedWard = true;
        Healing += (int)MathF.Round(restored);
    }

    public void Parry()
    {
        if (Fighting) Parries++;
    }

    public bool Finish(int serial, float hp, float otherHp)
    {
        if (!Fighting || serial != Serial) return false;
        Fighting = Ready = OpponentReady = false;
        Serial++;
        int round = Round;
        if (hp > otherHp) Wins++;
        if (hp < otherHp) Losses++;
        Result = hp == otherHp ? $"Round {round} drawn" :
            (Complete ? "Match" : $"Round {round}") + (hp > otherHp ? " won" : " lost");
        return true;
    }
}

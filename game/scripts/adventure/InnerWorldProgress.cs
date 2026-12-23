using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    [JsonInclude] private int BellflowerRank { get; set; }
    public int SpiritBond => Awakened && Route == 1 && BellflowerRank is >= 1 and <= 3
        ? Math.Min(BellflowerRank, BondLimit) : 0;
    int BondLimit => !Awakened || Route != 1 ? 0 : !OriginComplete ? 1 : Cleared < 2 ? 2 : 3;
    public bool CanDeepenBond => SpiritBond < BondLimit;
    public bool AcceptBellflower(BellflowerTrial trial)
    {
        if (!CanDeepenBond || !trial.Won || trial.Rank != SpiritBond + 1) return false;
        BellflowerRank = trial.Rank;
        return true;
    }

    public readonly record struct BondEffect(int Spirit, float SweepSeconds, float WardSeconds);
    public BondEffect BellflowerEffect(bool finisher, bool counter)
    {
        int rank = SpiritBond;
        if (rank == 0 || !(finisher || counter)) return default;
        return new(8, rank >= 2 ? 1.5f : 0, rank >= 3 && counter ? 2 : 0);
    }
}

/// <summary>Transient practice. Only completed lessons persist. A missed beat ends the attempt.</summary>
public sealed class BellflowerTrial
{
    public enum Result { Waiting, Ready, Early, Late, Success }
    public int Rank { get; }
    public int Hits { get; private set; }
    public int Goal => Rank + 2;
    public bool Won => Hits == Goal;
    public float Elapsed { get; private set; }
    public float Window => Rank switch { 1 => .24f, 2 => .19f, _ => .155f };
    public float Impact => (Rank, Hits) switch
    {
        (_, 0) => 1.5f,
        (1, _) => 1.24f,
        (2, 1 or 3) or (3, 2) => 1.12f,
        (3, 1 or 4) => .89f,
        _ => 1.43f
    };
    public Result State { get; private set; }
    public BellflowerTrial(int rank)
    {
        if (rank is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(rank));
        Rank = rank;
    }

    public void Tick(float dt)
    {
        if (State is not (Result.Waiting or Result.Ready) || dt <= 0) return;
        Elapsed += dt;
        if (Elapsed > Impact + Window) State = Result.Late;
        else if (Elapsed >= Impact - Window) State = Result.Ready;
    }

    public bool Answer()
    {
        if (State == Result.Waiting) State = Result.Early;
        if (State != Result.Ready) return false;
        Hits++;
        Elapsed = 0;
        State = Won ? Result.Success : Result.Waiting;
        return true;
    }
}

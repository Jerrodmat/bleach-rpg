using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Adventure;

// Save order. Every form uses all four disciplines.
public enum Discipline { Zanjutsu, Hoho, Hakuda, Arts }

public readonly record struct Build(int Zanjutsu, int Hoho, int Hakuda, int Arts)
{
    public const int Limit = 3;
    public int Spent => Zanjutsu + Hoho + Hakuda + Arts;
    public int this[Discipline d] => d switch
    {
        Discipline.Zanjutsu => Zanjutsu,
        Discipline.Hoho => Hoho,
        Discipline.Hakuda => Hakuda,
        Discipline.Arts => Arts,
        _ => throw new ArgumentOutOfRangeException(nameof(d))
    };

    public bool Valid(int budget, int limit = Limit) =>
        Zanjutsu >= 0 && Zanjutsu <= limit && Hoho >= 0 && Hoho <= limit &&
        Hakuda >= 0 && Hakuda <= limit && Arts >= 0 && Arts <= limit && Spent <= budget;

    public Build Adjust(Discipline d, int delta, int budget, int limit = Limit)
    {
        var next = d switch
        {
            Discipline.Zanjutsu => this with { Zanjutsu = Zanjutsu + delta },
            Discipline.Hoho => this with { Hoho = Hoho + delta },
            Discipline.Hakuda => this with { Hakuda = Hakuda + delta },
            Discipline.Arts => this with { Arts = Arts + delta },
            _ => this
        };
        return next.Valid(budget, limit) ? next : this;
    }
}

// PvE only. Ranks are permanent. Two invested points enable a technique.
public readonly record struct TrainingStats(Build Points, Build Ranks, Build Training = default, int BaseHp = 0)
{
    public int CoreBonus(Discipline d) => 6 * Points[d] + 2 * Ranks[d];
    public int TrainingBonus(Discipline d) => Training[d] + Math.Min(10,Training[d]);
    public int Bonus(Discipline d) => CoreBonus(d) + TrainingBonus(d);
    public int Health => 12 * Points.Hakuda + 4 * Ranks.Hakuda +
        (BaseHp * TrainingBonus(Discipline.Hakuda) + 100) / 200;
    public int DodgeCost => 15 - 2 * Points.Hoho - Ranks.Hoho;
    public bool Technique(Discipline d) => Points[d] >= 2;
    public int Damage(int damage, Discipline d) => (damage * (100 + Bonus(d)) + 50) / 100;
    public bool RefreshShot(bool finisher) => finisher && Technique(Discipline.Zanjutsu);
    public bool RefreshDash => Technique(Discipline.Hoho);
    public int CounterHealAmount => Math.Max(12,(BaseHp*3+50)/100);
    public int CounterHeal => Technique(Discipline.Hakuda) ? CounterHealAmount : 0;
    public int WardHeal => Math.Max(40,(BaseHp*12+50)/100);
    public float ArtCooldown(float seconds, bool linked) => linked && Technique(Discipline.Arts) ? seconds * .5f : seconds;
}

public sealed partial class Journey
{
    public const int FocusCap = 6;
    private static readonly int[] Thresholds = [1, 5, 12, 25, 50];
    [JsonInclude] private int[] Uses { get; set; } = new int[4];
    [JsonInclude] public Build BuildA { get; private set; }
    [JsonInclude] public Build BuildB { get; private set; }
    [JsonInclude] public bool UsingB { get; private set; }

    public int Focus => Route == 0 ? 0 : Math.Min(Level, FocusCap);
    public Build ActiveBuild => UsingB ? BuildB : BuildA;
    public int Available => Focus - ActiveBuild.Spent;
    // The core ward's authored duration and currently effective (including
    // contract sync) healing are shared by combat and both skill books.
    internal static int CoreWardDuration(int form) => form==5 ? 8 : 5;
    internal string CoreWardLesson => $"Restore up to {Stats.WardHeal} HP (12% base HP; min 40). " +
        $"Halve incoming damage for {CoreWardDuration(Route)} s. Use after taking a hit.";
    public bool InTraining => !OpeningActive && Route != 0 && Training < TrialGoal;
    public int Count(Discipline d) => Uses[(int)d];
    public int Rank(Discipline d)
    {
        int rank = 0;
        while (rank < Thresholds.Length && Count(d) >= Thresholds[rank]) rank++;
        return rank;
    }
    public int NextRank(Discipline d) => Thresholds[Math.Min(Rank(d), Thresholds.Length - 1)];
    public TrainingStats Stats => new(ActiveBuild, new(Rank(Discipline.Zanjutsu), Rank(Discipline.Hoho),
        Rank(Discipline.Hakuda), Rank(Discipline.Arts)), CombatPlan.Points, BaseHp);

    public bool Equip(Build a, Build b, bool useB)
    {
        if (!a.Valid(Focus) || !b.Valid(Focus)) return false;
        (BuildA, BuildB, UsingB) = (a, b, useB);
        return true;
    }

    public string DrillHints(bool sparring)
    {
        var hints = new List<string> { $"Choose any {TrialGoal - Training} remaining" };
        if (Count(Discipline.Zanjutsu) == 0) hints.Add("LMB  ·  Land a ground strike");
        if (Count(Discipline.Arts) == 0) hints.Add($"{KeyForArt(1)}  ·  Hit with Palm Bolt");
        if (Count(Discipline.Hoho) == 0) hints.Add("Space then LMB  ·  Air strike");
        if (Count(Discipline.Hakuda) == 0) hints.Add(sparring ? "F then hold RMB  ·  Block" : "Hold RMB  ·  Block a hit");
        return string.Join("\n", hints);
    }

    public readonly record struct Gain(bool Changed, string Notice);
    public Gain RecordUse(Discipline d, bool practice)
    {
        if (IsDraftRehearsal || Route == 0 || !Enum.IsDefined(d) || Count(d) >= Thresholds[^1]) return default;
        bool first = Count(d) == 0;
        // Each lesson counts once. Only live opponents advance mastery past the first rank.
        if (practice && !first) return default;
        int before = Rank(d);
        Uses[(int)d]++;
        if (first && InTraining)
        {
            Training++;
            return new(true, Reward(15, 0, $"{d} · Drill {Training}/{TrialGoal}"));
        }
        return new(true, Rank(d) > before ? $"{d} · Mastery {Rank(d)}" : "");
    }

    private void ValidateTraining()
    {
        // Old saves keep their original drill credit. Missing fields default to unspent points.
        if (Route == 0 || Uses is not { Length: 4 } || Array.Exists(Uses, n => n < 0 || n > Thresholds[^1])
            || (InTraining && Array.FindAll(Uses, n => n > 0).Length > Training))
            Uses = new int[4];
        if (!BuildA.Valid(Focus)) BuildA = default;
        if (!BuildB.Valid(Focus)) BuildB = default;
        ValidateTrainingPlans();
    }
}

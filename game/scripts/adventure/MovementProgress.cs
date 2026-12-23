using System;
using System.Text.Json.Serialization;

namespace Adventure;

// One movement build per journey, shared by both combat builds. Mastery never depends
// on the equipped build, so switching focus can't invalidate spent points.
public readonly record struct MovementBuild(int Velocity, int Control, int Footwork, int Style)
{
    public const int Limit = 3;
    public int Spent => Velocity + Control + Footwork;
    public bool Valid(int rank) =>
        Velocity is >= 0 and <= Limit && Control is >= 0 and <= Limit &&
        Footwork is >= 0 and <= Limit && Spent <= rank &&
        Style is >= 0 and <= 4 && (Style == 0 || Style < rank);
}

public readonly record struct MobilityStats(int Rank, string Title, int Velocity, int Control,
    int Footwork, int Style, float SprintSpeed, float TravelSpeed, float StepRange, int Steps);

public sealed partial class Journey
{
    // World traversal ceilings. Do not scale locked combat distance with these.
    readonly record struct MovementTier(string Name, int Xp, int Sprint, int Travel, float Range, int Steps);
    static readonly MovementTier[] Tiers =
    [
        new("Untrained",   0,  9,   0,  4.37f, 1),
        new("Novice",      0, 12,  18,  8,     1),
        new("Apprentice", 20, 15,  28, 12,     2),
        new("Adept",      60, 18,  40, 18,     3),
        new("Expert",    140, 22,  55, 25,     4),
        new("Master",    260, 26,  75, 35,     5),
        new("Grandmaster",450,30, 100, 50,     7)
    ];
    [JsonInclude] public int MovementXp { get; private set; }
    [JsonInclude] public MovementBuild Movement { get; private set; }
    [JsonInclude] private int[] CircuitTimes { get; set; } = new int[3];
    public int BestCircuitMs => CircuitTimes[Realm];
    public bool RecordCircuit(int milliseconds)
    {
        if (!Awakened || milliseconds <= 0 || (BestCircuitMs > 0 && milliseconds >= BestCircuitMs)) return false;
        CircuitTimes[Realm] = milliseconds;
        return true;
    }
    public int HohoCredit => Awakened ? 10 * Rank(Discipline.Hoho) : 0;
    public int MovementScore => Math.Min(Tiers[^1].Xp, MovementXp + HohoCredit);
    public int MovementRank
    {
        get
        {
            if (!Awakened) return 0;
            int score = MovementScore, rank = 1;
            while (rank + 1 < Tiers.Length && score >= Tiers[rank + 1].Xp) rank++;
            return rank;
        }
    }
    public int NextMovementXp => Tiers[Math.Min(MovementRank + 1, Tiers.Length - 1)].Xp;
    public MobilityStats Mobility => PreviewMovement(Movement);

    public MobilityStats PreviewMovement(MovementBuild draft)
    {
        int rank = MovementRank;
        if (!draft.Valid(rank)) draft = default;
        var tier = Tiers[rank];
        int capacity = Math.Min(MovementBuild.Limit, rank);
        float speed = (10 - capacity + draft.Velocity) / 10f;
        float reach = (10 - capacity + draft.Footwork) / 10f;
        int reserve = Math.Clamp(rank - 1, 0, MovementBuild.Limit);
        int chain = tier.Steps - Math.Max(0, reserve - draft.Footwork);
        if (Awakened && Route == 4) chain = Math.Max(chain, 2); // Bringer Light
        return new(rank, tier.Name, draft.Velocity, draft.Control, draft.Footwork, draft.Style,
            tier.Sprint * speed, tier.Travel * speed, tier.Range * reach, chain);
    }

    public bool EquipMovement(MovementBuild draft)
    {
        if (!Awakened || !draft.Valid(MovementRank)) return false;
        Movement = draft;
        return true;
    }

    public Gain RecordMovement(int xp)
    {
        if (IsDraftRehearsal || !Awakened || xp <= 0 || MovementScore == Tiers[^1].Xp) return default;
        int before = MovementRank;
        MovementXp += Math.Min(xp, Tiers[^1].Xp - MovementScore);
        return new(true, MovementRank > before ? $"{Mobility.Title} movement   ·   N to invest" : "");
    }

    void ValidateMovement()
    {
        if (!Awakened || CircuitTimes is not { Length: 3 } || Array.Exists(CircuitTimes, n => n < 0))
            CircuitTimes = new int[3];
        if (!Awakened || MovementXp < 0 || MovementXp > Tiers[^1].Xp) MovementXp = 0;
        if (!Movement.Valid(MovementRank)) Movement = default;
    }
}

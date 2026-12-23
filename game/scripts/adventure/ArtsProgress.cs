using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    public const int ArtTrained = 5, ArtMastered = 15;
    [JsonInclude] private int[] Casts { get; set; } = new int[4];

    public int ArtUses(int slot) => Awakened && Unlocked(slot) && Casts is { Length: 4 }
        && Casts[slot-1] is >= 0 and <= ArtMastered ? Casts[slot-1] : 0;

    public int ArtRank(int slot) => ArtUses(slot) switch
    {
        ArtMastered => 2, >= ArtTrained => 1, _ => 0
    };

    // The caller confirms a live hit once per attack, or a ward cast in combat.
    public bool RecordArt(int slot)
    {
        if (IsDraftRehearsal || !Awakened || !Unlocked(slot) || ArtUses(slot) == ArtMastered) return false;
        if (Casts is not { Length: 4 }) Casts = new int[4];
        Casts[slot-1] = ArtUses(slot) + 1;
        return true;
    }

    // Each upgrade has exactly one effect. Keep the journal text and the
    // applied values together so tuning a perk also updates the preview.
    public readonly record struct ArtPerk(int Spirit = 0, int Heal = 0, float Ward = 0,
        int Slot = 0, float Seconds = 0, bool Step = false)
    {
        public string Describe(int route) =>
            Spirit > 0 ? $"Recover {Spirit} SP" :
            Heal > 0 ? $"Recover {Heal} extra HP" :
            Ward > 0 ? $"Gain a {Ward:0.#} s ward" :
            Step ? "Refresh your step" :
            Slot == 0 ? "" :
            Seconds == 0 ? $"Refresh {ArtName(route,Slot-1)}" :
            $"Cut {ArtName(route,Slot-1)} cooldown by {Seconds:0.#} s";
    }

    static readonly ArtPerk[] FirstPerk =
    [
        new(Spirit:2), new(Slot:2,Seconds:.5f), new(Heal:5), new(Spirit:8)
    ];
    static readonly ArtPerk[][] FinalPerk =
    [
        [],
        [new(Slot:2,Seconds:.5f), new(Slot:1), new(Step:true), new(Slot:2)],
        [new(Slot:1,Seconds:.2f), new(Ward:1), new(Slot:1), new(Step:true)],
        [new(Heal:3), new(Step:true), new(Slot:2), new(Heal:12)],
        [new(Ward:.6f), new(Slot:1), new(Slot:2), new(Ward:2)],
        [new(Slot:4,Seconds:.8f), new(Ward:1), new(Slot:4,Seconds:2), new(Slot:1)]
    ];

    public ArtPerk PreviewPerk(int slot, int rank) => Route == 0 || slot is < 1 or > 4 ? default :
        rank switch { 1 => FirstPerk[slot-1], 2 => FinalPerk[Route][slot-1], _ => default };
}

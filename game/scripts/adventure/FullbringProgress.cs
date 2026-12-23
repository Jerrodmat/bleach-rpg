using System;
using System.Text.Json.Serialization;

namespace Adventure;

public enum Keepsake { Bracelet, Watch, Wings }

public sealed partial class Journey
{
    public const int AttunementGoal = 5;
    [JsonInclude] private Keepsake Carried { get; set; }
    [JsonInclude] private int[] MemoriesOfHome { get; set; } = new int[3];

    bool Fullbringer => Awakened && Route == 4;
    public Keepsake Treasure => Fullbringer && Enum.IsDefined(Carried) ? Carried : Keepsake.Bracelet;

    public int Attunement(Keepsake item)
    {
        if (!Fullbringer || !Enum.IsDefined(item) || MemoriesOfHome is not { Length: 3 }) return 0;
        int value = MemoriesOfHome[(int)item];
        return value is >= 0 and <= AttunementGoal ? value : 0;
    }

    public bool EquipKeepsake(Keepsake item)
    {
        if (!Fullbringer || !Enum.IsDefined(item)) return false;
        Carried = item;
        return true;
    }

    public static string KeepsakeName(Keepsake item) => item switch
    {
        Keepsake.Bracelet => "Sister’s bracelet",
        Keepsake.Watch => "Station watch",
        Keepsake.Wings => "Winged shoelaces",
        _ => ""
    };

    public readonly record struct Resonance(float Ward, float Bind, float Rewind, int Spirit, bool Mastered);

    // Resolve once on the primary hit, including a killing blow. A crowd cannot
    // multiply rewards or instantly fill the bond with one cast.
    public Resonance TouchKeepsake(int slot, int step, bool airborne, bool linked)
    {
        if (!Fullbringer) return default;
        bool trigger = Treasure switch
        {
            Keepsake.Bracelet => slot == 2,
            Keepsake.Watch => slot == 0 && step == 3,
            Keepsake.Wings => slot == 0 && airborne && step == 1,
            _ => false
        };
        if (!trigger) return default;
        if (MemoriesOfHome is not { Length: 3 }) MemoriesOfHome = new int[3];
        int before = Attunement(Treasure);
        // The draft rehearses your actually earned attunement, not a
        // stronger keepsake that grows during repeated test swipes.
        int after = IsDraftRehearsal?before:Math.Min(before + 1, AttunementGoal);
        if(!IsDraftRehearsal)MemoriesOfHome[(int)Treasure] = after;
        bool complete = after == AttunementGoal;
        bool gained = complete && before != after;
        return Treasure switch
        {
            Keepsake.Bracelet => new((complete ? 2f : 1f) + (linked ? .5f : 0), complete ? 1.5f : 1f, 0, 0, gained),
            Keepsake.Watch => new(0, 0, complete ? 1.5f : .8f, 0, gained),
            Keepsake.Wings => new(0, 0, 0, complete ? 20 : 12, gained),
            _ => default
        };
    }
}

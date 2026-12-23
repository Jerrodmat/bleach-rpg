using System;
using System.Text.Json.Serialization;

namespace Adventure;

// Persisted identifiers. A newly awakened Quincy can always use Anchor.
public enum Schrift { None = 0, Anchor = 1, Horizon = 2, Tithe = 3, Echo = 4 }

public static class SchriftBook
{
    public const int Goal = 3;
    public static string Title(Schrift letter) => letter switch
    {
        Schrift.Anchor => "A  ·  The Anchor",
        Schrift.Horizon => "H  ·  The Horizon",
        Schrift.Tithe => "T  ·  The Tithe",
        Schrift.Echo => "E  ·  The Echo",
        _ => "Unwritten"
    };
    public static string Task(Schrift letter) => letter switch
    {
        Schrift.Horizon => "Hit with Star Arrow from 10 m or farther",
        Schrift.Tithe => "Hit enemies with Arrow Rain within 6 m",
        Schrift.Echo => "Land airborne basic attacks",
        _ => "Awaken as a Quincy"
    };
    public static string Description(Schrift letter) => letter switch
    {
        Schrift.Anchor => "Open a ground combo to interrupt and pin a foe for 1.2 s. Against guardians, the same shot grants a 1.2 s ward. Each target can trigger this once every 3 s.",
        Schrift.Horizon => "Star Arrow gains 20% damage at 10 m, rising to 60% at 20 m. Shots from at least 10 m restore their full spirit cost.",
        Schrift.Tithe => "Arrow Rain restores 10 HP per enemy hit and readies your step. Glide into the crowd, fire, then glide back out.",
        Schrift.Echo => "Finish a three-hit air combo to fire a second arrow for half the finisher's damage and ready Star Arrow.",
        _ => ""
    };
}

public sealed partial class Journey
{
    // Separate counters keep partial trials and the equipped letter independent.
    [JsonInclude] private int LongShots { get; set; }
    [JsonInclude] private int RainHits { get; set; }
    [JsonInclude] private int AirShots { get; set; }
    [JsonInclude] private Schrift Inscription { get; set; }

    public int SchriftCount(Schrift letter)
    {
        if (!Awakened || Route != 2) return 0;
        int count = letter switch
        {
            Schrift.Anchor => SchriftBook.Goal,
            Schrift.Horizon => LongShots,
            Schrift.Tithe => RainHits,
            Schrift.Echo => AirShots,
            _ => 0
        };
        return count is >= 0 and <= SchriftBook.Goal ? count : 0;
    }

    public Schrift CurrentSchrift => !Awakened || Route != 2 ? Schrift.None :
        SchriftCount(Inscription) == SchriftBook.Goal ? Inscription : Schrift.Anchor;

    public bool EquipSchrift(Schrift letter)
    {
        if (SchriftCount(letter) != SchriftBook.Goal) return false;
        Inscription = letter;
        return true;
    }

    // One credit per enemy struck. A piercing arrow can reach more than one.
    public Schrift RecordSchriftHit(int slot, bool airborne, float distance)
    {
        if (IsDraftRehearsal || !Awakened || Route != 2) return Schrift.None;
        var letter = slot switch
        {
            1 when distance >= 10 => Schrift.Horizon,
            2 => Schrift.Tithe,
            0 when airborne => Schrift.Echo,
            _ => Schrift.None
        };
        int before = SchriftCount(letter);
        if (before >= SchriftBook.Goal) return Schrift.None;
        switch (letter)
        {
            case Schrift.Horizon: LongShots = before + 1; break;
            case Schrift.Tithe: RainHits = before + 1; break;
            case Schrift.Echo: AirShots = before + 1; break;
        }
        return letter;
    }
}

// Each foe owns a separate pin timer. This state lasts only for the encounter.
internal struct SchriftTarget
{
    float nextPin;
    public readonly record struct Impact(Schrift Letter, int Damage);
    public Impact Hit(Schrift letter, int slot, int step, bool air, bool counter, float distance,
        float now, int power)
    {
        switch (letter)
        {
            case Schrift.Anchor when slot == 0 && !counter && !air && step == 1 && now >= nextPin:
                nextPin = now + 3;
                return new(letter, power);
            case Schrift.Horizon when slot == 1 && distance >= 10:
                int percent = 20 + (int)MathF.Round(Math.Min(10, distance - 10) * 4);
                return new(letter, power + (power * percent + 50) / 100);
            case Schrift.Tithe when slot == 2:
                return new(letter, power);
            case Schrift.Echo when slot == 0 && air && step == 3 && !counter:
                return new(letter, power + (power + 1) / 2);
            default:
                return new(Schrift.None, power);
        }
    }
}

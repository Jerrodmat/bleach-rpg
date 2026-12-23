using System.Text.Json.Serialization;

namespace Adventure;

internal enum PitchSeat { Left, Middle, Right }

internal static class OneMorePitch
{
    internal static string Hint(PitchSeat seat) => seat switch
    {
        PitchSeat.Left => "The seven slips past your right shoulder. Move one seat right.",
        PitchSeat.Right => "The seven slips past your left shoulder. Move one seat left.",
        _ => ""
    };

    // The worn stripes are also painted on the bench, left to right from the field.
    internal static string Stripes(PitchSeat seat) => seat switch
    {
        PitchSeat.Left => "Long, short, short",
        PitchSeat.Middle => "Short, short, long",
        PitchSeat.Right => "Short, long, short",
        _ => ""
    };
}

public sealed partial class Journey
{
    [JsonInclude] internal bool SevenLit { get; private set; }
    internal bool AtPitchRally => Route > 0 && Realm == 0 && !OpeningActive;
    internal bool CanCallFromStands => AtPitchRally && TownVisits == 3 && !SevenLit;

    internal bool CallFromStands(PitchSeat seat)
    {
        if (!CanCallFromStands || seat != PitchSeat.Middle) return false;
        SevenLit = true;
        return true;
    }
}

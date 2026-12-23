using System.Text.Json.Serialization;

namespace Adventure;

internal static class DuneMelody
{
    // Long, short, medium crystal. Reikaku and the instrument share the phrase.
    internal static int Note(int beat) => beat switch { 0 => 0, 1 => 2, 2 => 1, _ => -1 };
}

public sealed partial class Journey
{
    [JsonInclude] private int WatchLetter { get; set; }
    [JsonInclude] private int DuneSong { get; set; }

    // Save independent, ordered trails. Ignore unknown or damaged values
    // without discarding an otherwise valid character archive.
    internal int RealmVisitStep(int realm) => realm switch
    {
        1 when WatchLetter is >= 0 and <= 3 => WatchLetter,
        2 when DuneSong is >= 0 and <= 3 => DuneSong,
        _ => 0
    };

    // Only the first encounter in the frontier realm can be called by its
    // story. The saved trail stays complete after the win, even on a rematch.
    internal bool TrailAvailable => Awakened && !OpeningActive && Realm is 1 or 2 && Realm == Cleared;
    internal bool TrailComplete => TrailAvailable && RealmVisitStep(Realm) == 3;
    internal string TrailTitle => Realm == 1 ? "The unwritten return" : "Rain under bone";
    internal string TrailLead => Realm == 1 ? "Deliver the watch letter" : "Play the rain song";
    internal string TrailAnswer => Realm == 1
        ? "Three lamps flare at the north gate. Shino recognizes the seal. She is coming to meet you on the north road."
        : "The final drop rings out across the dunes. The Bone Choir answers from the north road.";

    internal string AdvanceVisit(int realm, int site)
    {
        if (realm is not (1 or 2) || realm != Realm || Route == 0 || !Awakened ||
            site is < 0 or > 2 || RealmVisitStep(realm) != site) return "";
        if (realm == 1) WatchLetter = site + 1;
        else DuneSong = site + 1;
        string name = realm == 1 ? "The unwritten return" : "Rain under bone";
        return site == 2 ? Reward(35, 15, name + "   ·   +15 coins") : $"{name}   ·   {site+1} / 3";
    }
}

using System.Text.Json.Serialization;

namespace Adventure;

internal enum PlatformStage { Blank, Found, Safe, Joke }
internal enum PlatformInput { StampOut, StampIn, LongShort, ShortShort, ShortLong }

public sealed partial class Journey
{
    // Version zero includes saves from before the street scene. Discovering the
    // platform on those characters never adds a condition to their next page.
    [JsonInclude] private int PlatformSchema { get; set; }
    [JsonInclude] private PlatformStage PlatformRecord { get; set; }

    internal bool PlatformStory => Route == 4 && PlatformSchema == 1;
    internal bool CanVisitPlatform => Fullbringer && !OpeningActive;
    internal PlatformStage Platform => CanVisitPlatform && Enum.IsDefined(PlatformRecord)
        ? PlatformRecord : PlatformStage.Blank;
    internal bool PlatformAnswered => Platform is PlatformStage.Safe or PlatformStage.Joke;
    internal bool PlatformLeadReady => CanVisitPlatform && StoryChapter >= 2 && ReleaseUnlocked &&
        (ChosePower ? StoryMastery : Errands[0] == 3);
    internal bool PlatformPending => PlatformStory && StoryChapter == 2 && PlatformLeadReady && !PlatformAnswered;
    internal bool HasStub => CanVisitPlatform && !ChosePower && StoryChapter >= 1 && Errands[0] == 3;

    internal const string RailSign = "[ KARAKURA   /   01 ]";
    internal const string Announcement = "“Now arriving at platform …”     ♪   Train chime   ·   two short pulses";
    internal const string AyaStub = "Aya unfolds the crane against a lamp. Two holes let the light through.\n\n" +
        "“Take the stub. Hold it up under the 01 sign. The holes should frame the zero.”";

    internal StoryGuide PlatformGuide => Realm != 0
        ? new("Neri’s train", "Return through the gate to Karakura to answer Neri", StoryTarget.Gate)
        : new("Neri’s train", Platform == PlatformStage.Found ? "Answer Neri under the east rail sign 01   ·   J to pin" :
            ChosePower ? "East rail sign 01   ·   Hold Q for two short pulses   ·   J to pin" :
                "Hold Aya’s stub under the east rail sign 01   ·   J to pin");

    internal string PlatformClue => Platform switch
    {
        PlatformStage.Found => "Three pulls. Neri is waiting for an answer at platform zero.",
        PlatformStage.Safe => "Two pulls. A paper lamp now guides passengers to the clinic stop.",
        PlatformStage.Joke => "Four pulls. Neri left a chalk mark by the sign and a memory of the school stairs.",
        _ when StoryChapter < 2 => "Read the next chapter to find out what belongs in the empty slot.",
        _ when !ReleaseUnlocked => "The panel needs a live chain. Finish the Last Link trial.",
        _ when ChosePower && !StoryMastery => "The receiver needs a familiar voice. Master any keepsake with M.",
        _ when ChosePower => Announcement,
        _ when !HasStub => "The slot takes a punched ticket. Ask Aya about the paper crane by the gate.",
        _ => AyaStub
    };

    internal bool UncoverPlatform(PlatformInput input)
    {
        if (Realm != 0 || !PlatformLeadReady || Platform != PlatformStage.Blank ||
            input != (ChosePower ? PlatformInput.ShortShort : PlatformInput.StampIn)) return false;
        PlatformRecord = PlatformStage.Found;
        return true;
    }

    internal bool AnswerPlatform(PlatformStage reply)
    {
        if (Realm != 0 || Platform != PlatformStage.Found ||
            reply is not (PlatformStage.Safe or PlatformStage.Joke)) return false;
        PlatformRecord = reply;
        return true;
    }
}

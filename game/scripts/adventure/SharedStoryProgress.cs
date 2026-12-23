using System;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum SharedDeed { Hunt, Guardian, Clue, Relic }

// Reliable deeds arrive in host order. Each member sees only those in range,
// so gaps are expected. Reset this cursor for a new connection, never on travel.
internal sealed class SharedStoryProgress
{
    public const int Radius = 32;
    public long LastDeed { get; private set; }

    public static bool Eligible(int route, float hp, float distance, bool source) =>
        route > 0 && hp > 0 && (source || distance is >= 0 and <= Radius);

    public string Receive(Journey j, long serial, int realm, SharedDeed deed, bool together, bool releasedKill)
    {
        if (serial <= LastDeed || !Enum.IsDefined(deed)) return "";
        LastDeed = serial;
        if (realm != j.Realm || j.Route == 0) return "";
        if (deed == SharedDeed.Clue) return j.NeedsClue ? j.Investigate() : "";
        if (deed == SharedDeed.Relic)
        {
            if (j.Errands[realm] != 1) return "";
            j.Errands[realm] = 2;
            return "Relic recovered   ·   Return to the courier";
        }

        bool guardian = deed == SharedDeed.Guardian;
        bool consumed = j.ConsumeHollow(releasedKill);
        bool bounty = !guardian && j.Jobs[realm] is >=0 and <3;
        if (bounty) j.Jobs[realm]++;
        string gain = guardian ? (j.BossReady ? j.Defeat(true) : "Guardian assist   ·   Finish your own hunt to open the gate")
            : j.Kills < j.Goal ? j.Defeat() : bounty ? $"Bounty   ·   {j.Jobs[realm]}/3" : "";
        if (consumed && j.CanEvolve) gain = $"M   ·   Evolve into {j.NextStage}";
        else if (consumed && gain.Length == 0) gain = j.HollowQuestHint;
        string memory = together ? j.RecordPartyHunt() : "";
        return memory.Length > 0 ? memory : gain;
    }
}

public sealed partial class Journey
{
    public const int PartyHuntGoal = 3;
    [JsonInclude] private int[] JointHunts { get; set; } = new int[3];
    public int PartyHunts => JointHunts is { Length: 3 } && JointHunts[Realm] is >=0 and <= PartyHuntGoal
        ? JointHunts[Realm] : 0;

    // Co-op rewards are per journey and realm, not per host or party.
    internal string RecordPartyHunt()
    {
        if (Route == 0 || PartyHunts >= PartyHuntGoal) return "";
        if (JointHunts is not { Length: 3 }) JointHunts = new int[3];
        JointHunts[Realm] = PartyHunts + 1;
        return PartyHunts == PartyHuntGoal ? Reward(15,5,"Party memory   ·   +5 coins") : "";
    }

    // Help the patrol branch even if this player never opened a personal rift.
    // Leave their active encounter, faction, learned counter and renown intact.
    public string SharedRiftWin()
    {
        if (!Awakened || RiftWins > 0) return "";
        Defenses = 1;
        return "Shared rift victory   ·   Patrol objective fulfilled";
    }

    public string PartyMemory => PartyHunts != PartyHuntGoal ? "" : (Route, Realm) switch
    {
        (1,0) => "Bellflower rings once for each of you. A child on the bridge claps along, always a beat late.",
        (1,1) => "Two swords crossed on the archive steps. In their shade the ink stops fading.",
        (1,2) => "The Choir tried to sing over your friends. You can still pick out every voice.",
        (2,0) => "Iori passes you the spool. Somebody on the opposite roof is already tying the far end.",
        (2,1) => "A silver line between two arrows points straight through a wall the survey calls solid.",
        (2,2) => "You hold the map to the moon. Your party’s footprints trace a new constellation.",
        (3,0) => "Maw brings you half a rice ball. The rest is divided in careful bites among the pack.",
        (3,1) => "Your companions whistle the cubs’ rhyme. From below the paving stones a tiny voice corrects the tune.",
        (3,2) => "A row of paw prints runs alongside your friends’ tracks. For once you let the scent go.",
        (4,0) => "You hear a second ticket punch beside your own. Neri always saved the window seat.",
        (4,1) => "Your bracelet snags a friend’s sleeve. For one stop, both of you can hear the train.",
        (4,2) => "The timetable in the sand says the last train will wait until everyone is aboard.",
        (5,0) => "Vela takes a rubbing of the bell. A friend spots a second signature under your thumb.",
        (5,1) => "You pass a shard of bone from hand to hand. By the time it comes back it’s warm.",
        (5,2) => "The last shard cuts a line across the dune. Your friends finish writing the name beside yours.",
        _ => ""
    };

    // Only a short objective code crosses the wire. Dialogue and choices stay local.
    internal PartyTask SharedTask => Route == 0 ? PartyTask.Choose : StoryReady ? PartyTask.Read :
        !Awakened ? (InTraining ? PartyTask.Drills : PartyTask.Awaken) :
        !ReleaseUnlocked ? PartyTask.Release :
        StoryChapter == 2 && !SecondAnswer(0) && Errands[0] != 3 ? PartyTask.Aya :
        StoryChapter == 3 && !SecondAnswer(2) && Errands[1] != 3 ? PartyTask.Ren :
        StoryChapter == 3 && SecondAnswer(2) && RiftWins == 0 ? PartyTask.Patrol :
        !StoryMastery && (StoryChapter == 4 || StoryChapter == 2 && SecondAnswer(0)) ? PartyTask.Master :
        PlatformPending ? PartyTask.Platform :
        StoryChapter == StoryLength ? PartyTask.Finished :
        Cleared > Realm ? PartyTask.Travel : NeedsClue ? PartyTask.Investigate :
        BossReady ? PartyTask.Guardian : PartyTask.Hunt;
}

internal enum PartyTask { Choose, Read, Drills, Awaken, Release, Aya, Ren, Patrol, Master, Finished, Travel, Investigate, Guardian, Hunt, Platform }

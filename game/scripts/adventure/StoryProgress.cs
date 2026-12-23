using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    public const int StoryLength = 5;
    [JsonInclude] private int Pages { get; set; }
    [JsonInclude] private bool ChosePower { get; set; }
    [JsonInclude] private bool ChosePatrol { get; set; }

    public int StoryChapter => Route > 0 && Pages is >= 0 and <= StoryLength ? Pages : 0;
    public bool StoryReady => Route > 0 && StoryChapter < StoryLength && StoryGoal.Length == 0;
    public string StoryHint => StoryReady ? $"J   ·   Story {StoryChapter+1} ready" : "";
    public string StoryLabel => StoryReady ? $"Story   /   {StoryChapter+1}   ·   {SceneAt(StoryChapter).Title}" :
        StoryChapter == StoryLength ? "Story   /   Read again" : $"Story   /   Next goal   ·   {StoryChapter}/{StoryLength}";

    // Reuse recorded milestones, so existing characters and players exploring out of order get credit.
    public bool StoryMastery => Route switch
    {
        1 => SpiritBond > 0,
        2 => SchriftCount(Schrift.Horizon) == SchriftBook.Goal || SchriftCount(Schrift.Tithe) == SchriftBook.Goal ||
            SchriftCount(Schrift.Echo) == SchriftBook.Goal,
        3 => HollowStage > 0,
        4 => Attunement(Keepsake.Bracelet) == AttunementGoal || Attunement(Keepsake.Watch) == AttunementGoal ||
            Attunement(Keepsake.Wings) == AttunementGoal,
        5 => Memories == (Memory.Sky | Memory.Sting | Memory.Horn),
        _ => false
    };
    public string StoryProof => Route switch
    {
        1 => "M   ·   Complete Bellflower’s first lesson in the Inner World.",
        2 => "M   ·   Unlock a second Schrift. Try three Star Arrows from 10 m or farther.",
        3 => "M   ·   Complete Maw’s hunts and form challenges to evolve into Menos Grande (Gillian).",
        4 => "M   ·   Master any keepsake. Try five Pulse Reels with the bracelet.",
        5 => "V   ·   Land Bala, Crescent and an air strike during releases. Check memories with M.",
        _ => ""
    };
    public string StoryGoal => StoryChapter switch
    {
        _ when OpeningActive && Opening != OpeningStep.Echo => OpeningGoal,
        _ when Route == 0 => "Choose a journey with Nao.",
        1 when !Awakened => $"{RouteName(Route)} awakening   /   Finish three drills ({Training}/3) and hunt Bell Thieves ({Kills}/3).",
        2 when !OriginComplete => $"J   ·   Complete {TrialName(Route)} against live foes.\n{OriginHint}",
        2 when !ReleaseUnlocked => ArrancarQuestHint,
        2 when !ChosePower && Errands[0] != 3 => CourierTask(0, "Aya", "paper crane"),
        2 when ChosePower && !StoryMastery => StoryProof,
        2 when PlatformPending => PlatformGuide.Instruction,
        2 when Cleared < 1 => GuardianTask(0),
        3 when !ChosePatrol && Errands[1] != 3 => CourierTask(1, "Ren", "temple seal"),
        3 when ChosePatrol && RiftWins == 0 && Invasion != RiftPhase.Quiet => $"East road   ·   Defend {RiftRealm} from {(Invasion == RiftPhase.Herald ? "the Herald" : RivalName)}. {RiftSeconds} s left.",
        3 when ChosePatrol && RiftWins == 0 => $"T   ·   Join a faction. Hunt three foes ({PatrolCount}/3) to open a rift, then defeat the Herald and Ena Vale.",
        3 when Cleared < 2 => GuardianTask(1),
        4 when !StoryMastery => StoryProof,
        4 when Cleared < 3 => GuardianTask(2),
        _ => ""
    };

    string GuardianTask(int realm) => Realm != realm ?
        $"Take the gate to {RealmLabel(realm)} and defeat {Hunts[realm].Boss}." :
        BossReady ? $"Defeat {BossName} on the north road." : $"{Objective} to draw out {BossName}.";

    string CourierTask(int realm, string name, string relic) => Realm != realm ?
        $"Take the gate to {RealmLabel(realm)} and speak with {name}." :
        Errands[realm] switch
        {
            1 => $"Follow the east road and recover the {relic} for {name}.",
            2 => $"Return the {relic} to {name} by the gate.",
            _ => $"Speak with {name} by the gate in {RealmLabel(realm)}. Accept the request for the {relic}."
        };

    public string StoryConsequence(int page, bool second) => (page, second) switch
    {
        (0,false) when OpeningActive && Route==1 => "Defeat the hunter, earn Shikai, then help Aya find the paper crane.",
        (0,true) when OpeningActive && Route==1 => "Defeat the sentry and face Bellflower. Your first lesson counts toward mastery.",
        (0,false) when OpeningActive && PlatformStory => "Fight a fast hunter. Return Aya’s paper crane to borrow a punched ticket.",
        (0,true) when OpeningActive && PlatformStory => "Face a sentry. Master any keepsake to hear the lost train’s signal.",
        (0,false) when OpeningActive => "Fight a fast hunter, then help Aya find the paper crane in Karakura.",
        (0,true) when OpeningActive => "Face a sentry, then prove your mastery in Karakura. " + StoryProof,
        (0,false) => "After awakening, help Aya recover the paper crane.",
        (0,true) => "After awakening, prove your mastery. " + StoryProof,
        (2,false) => "Recover the temple seal for Ren in Seireitei.",
        (2,true) => "Join a faction and win a rift invasion.",
        _ => ""
    };

    public readonly record struct StoryGift(int Xp, int Coins);
    public StoryGift GiftAt(int page) => page switch
    {
        0 => new(0, 10),
        1 => new(10, 5),
        2 => new(20, 10),
        3 => new(25, 15),
        4 => new(50, 25),
        _ => default
    };

    // Guard against delayed button presses and repeated claims when revisiting the journal.
    public string ReadStory(int page, bool second = false)
    {
        if (!StoryReady || page != StoryChapter || (second && page is not (0 or 2))) return "";
        if (Opening == OpeningStep.Echo)
        {
            Opening = OpeningStep.Ambush;
            Awakened = true;
        }
        if (page == 0) ChosePower = second;
        if (page == 2) ChosePatrol = second;
        Pages = page + 1;
        var gift = GiftAt(page);
        string text = $"Chapter {Pages}   ·   +{gift.Coins} coins";
        if (gift.Xp > 0) return Reward(gift.Xp, gift.Coins, text);
        Coins = (int)Math.Min(int.MaxValue, (long)Coins + gift.Coins);
        return text;
    }
}

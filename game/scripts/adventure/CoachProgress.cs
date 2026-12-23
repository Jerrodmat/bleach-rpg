namespace Adventure;

// Coaching is derived from the same saved counters as the drills, stories and
// abilities. A returning player can complete lessons in any order.
public sealed partial class Journey
{
    public Discipline? SuggestedDrill
    {
        get
        {
            if (!InTraining) return null;
            if (Count(Discipline.Zanjutsu) == 0) return Discipline.Zanjutsu;
            if (Count(Discipline.Arts) == 0) return Discipline.Arts;
            if (Count(Discipline.Hoho) == 0) return Discipline.Hoho;
            return Discipline.Hakuda;
        }
    }

    public string DrillAction => SuggestedDrill switch
    {
        Discipline.Zanjutsu => "LMB   ·   Strike on the ground",
        Discipline.Arts => $"{KeyForArt(1)}   ·   Land Palm Bolt",
        Discipline.Hoho => "Space then LMB   ·   Hit in midair",
        Discipline.Hakuda => "Hold RMB   ·   Block a hit",
        _ => ""
    };

    public string FieldLesson => Route == 0 || Awakened ? Objective :
        InTraining ? $"Drills {Training}/3   ·   Hunts {Kills}/3\n{DrillAction}\nE near Nao for practice" :
        $"Bell Thieves   ·   {Kills}/3 to awaken\n" + (Kills switch
        {
            0 => "Hold Q to find a red signal.\nMove with WASD. Tab locks on.",
            1 => "Hold LMB for a three-hit combo.",
            _ => "Shift to dodge as the ring closes."
        });

    public string UnlockLesson => Route switch
    {
        0 => "Choose a path to preview its first two arts.",
        _ when !Awakened => $"Awakening   /   {KeyForArt(1)}  {ArtName(Route,0)}   +   {KeyForArt(2)}  {ArtName(Route,1)}",
        _ when !Unlocked(3) => $"Level 4   /   {KeyForArt(3)}  {Skill(3)}   ·   {NextXp-Xp} XP to go",
        _ when !Unlocked(4) => $"Level 6   /   {KeyForArt(4)}  {Skill(4)}   ·   {NextXp-Xp} XP to level {Level+1}",
        _ => "All four arts unlocked"
    };

    public string NextLesson => Route switch
    {
        0 => "Choose a path. You can return to this screen with G at any time.",
        _ when InTraining => "Finish any three different drills and hunt three Bell Thieves to awaken.",
        _ when !Awakened => $"Hunt Bell Thieves to awaken as {RouteName(Route)} ({Kills}/3). Hold Q to locate them, face one and press Tab.",
        _ when StoryReady => $"{SceneAt(StoryChapter).Speaker} has a message for you. Open chapter {StoryChapter+1}.",
        _ when !OriginComplete => "Complete your field trial. " + OriginHint,
        5 when !ResurreccionUnlocked => ArrancarQuestHint,
        _ when StoryChapter < StoryLength => StoryGoal,
        _ when Invasion != RiftPhase.Quiet => $"Protect {RiftRealm}. Stop the invasion on the east road within {RiftSeconds} seconds.",
        _ when Allegiance == Banner.None => "Join a faction and hunt three enemies to draw your rival to the east road.",
        _ => $"Hunt foes for {FactionName} to open the next rift. Patrol   ·   {PatrolCount}/3."
    };

    // Prioritize the shortest route to a new effect, skipping locked or capped arts.
    public int SuggestedArt
    {
        get
        {
            if (!Awakened) return 0;
            int slot = 0, least = int.MaxValue;
            for (int n = 1; n <= 4; n++)
            {
                if (!Unlocked(n) || ArtRank(n) == 2) continue;
                int left = (ArtRank(n) == 0 ? ArtTrained : ArtMastered) - ArtUses(n);
                if (left >= least) continue;
                least = left;
                slot = n;
            }
            return slot;
        }
    }

    public string ArtLesson
    {
        get
        {
            if (!Awakened) return "Preview your four arts";
            int slot = SuggestedArt;
            if (slot == 0) return Unlocked(4) ? "All four arts mastered" : "Current arts mastered   /   Preview the next unlock";
            int rank = ArtRank(slot) + 1;
            string effect = PreviewPerk(slot,rank).Describe(Route);
            return $"{Skill(slot)}   ·   {ArtUses(slot)}/{(rank == 1 ? ArtTrained : ArtMastered)}   /   {effect}";
        }
    }

    public string FocusLesson
    {
        get
        {
            if (Awakened)
                return ReleaseBuildStages().Split?ReleaseBuildCaption(Stats):
                    $"{ReleaseStyleName}   /   Train {ReleaseStat}   ·   +{Stats.Bonus(ReleaseStat)}% in release";
            if (Available == 0) return "Review builds and discipline ranks";
            Discipline primary = Route switch
            {
                2 or 5 => Discipline.Arts, 3 => Discipline.Hoho, 4 => Discipline.Hakuda, _ => Discipline.Zanjutsu
            };
            if (ActiveBuild[primary] >= 2) return $"Spend {Available} focus on a second discipline";
            string perk = primary switch
            {
                Discipline.Arts => "linked arts recover faster",
                Discipline.Hoho => "perfect dodges reset dash",
                Discipline.Hakuda => "counters heal 12 HP",
                _ => $"finishers reset {Skill(1)}"
            };
            return $"{primary}   ·   {ActiveBuild[primary]}/2 focus   /   {perk}";
        }
    }
}

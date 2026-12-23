namespace Adventure;

internal enum StoryTarget { None, Mentor, Enemy, Courier, Relic, Gate, Clue, Guardian, Board, Invader, Opening, Platform }
internal readonly record struct StoryGuide(string Heading, string Instruction, StoryTarget Target = StoryTarget.None,
    int Done = 0, int Total = 1, int BindArt = 0)
{
    public string Title => Total > 1 ? $"{Heading}   {Done}/{Total}" : Heading;
}

public sealed partial class Journey
{
    internal StoryGuide HollowObjective()
    {
        if(CanEvolve)return new(HollowQuestName,HollowQuestHint);
        if(HollowNeedsTechnique)return RequireProofArt(new(HollowQuestName,HollowQuestHint,StoryTarget.Enemy),HollowProofArt);
        return new(HollowQuestName,HollowQuestHint,StoryTarget.Enemy,Math.Min(HollowHuntGoal,HollowKills),HollowHuntGoal);
    }

    internal StoryGuide ArrancarObjective() => new(ArrancarQuestTitle,ArrancarQuestHint,
        !ArrancarQuestStarted || ArrancarQuestReady || ArrancarNeedsAspect ? StoryTarget.None : StoryTarget.Enemy,
        ArrancarQuestCount,ArrancarQuestGoal);

    // Follow the same milestones that party members see. Nothing else needs saving
    // when a player completes an errand early, changes realms or rebinds a skill.
    internal StoryGuide GuideStep(bool guest = false)
    {
        if (OpeningActive)
        {
            if(AcademyExam) return new(OpeningTitle,OpeningGoal,ShowShikai ? StoryTarget.None : StoryTarget.Opening,
                OriginStep+(ShikaiUnlocked?1:0)+(ShikaiShown?1:0),6);
            if(Route==1) return new(OpeningTitle,OpeningGoal,StoryTarget.Opening,(int)Opening-1,4);
            // Count completed actions. The Hollow starts directly in the hunt.
            int start = Route == 3 ? (int)OpeningStep.Hunt : (int)OpeningStep.Briefing;
            return new(OpeningTitle,OpeningGoal,StoryTarget.Opening,(int)Opening-start,(int)OpeningStep.Crossing-start+1);
        }
        StoryGuide GateTo(string realm) => new("Realm gate", $"Take the gate to {realm}", StoryTarget.Gate);
        if (!guest && LocalRift)
            return new("The east rift", $"Defeat {(Invasion == RiftPhase.Herald ? "Rift Herald" : RivalName)}   ·   {RiftSeconds} s", StoryTarget.Invader);
        switch (SharedTask)
        {
            case PartyTask.Choose:
                return new(Title, "Speak with Nao at the crossing", StoryTarget.Mentor);
            case PartyTask.Read:
                return new($"Chapter {StoryChapter + 1}", $"J   ·   Read “{SceneAt(StoryChapter).Title}”", Done:StoryChapter,Total:StoryLength);
            case PartyTask.Drills:
                return new(Title, DrillAction, Kills == Goal ? StoryTarget.Mentor : StoryTarget.Enemy, Training, TrialGoal);
            case PartyTask.Awaken:
                return new(Title, $"Hunt {EnemyName} to awaken", StoryTarget.Enemy, Kills, Goal);
            case PartyTask.Release:
                if(Route==5 && OriginComplete)return ArrancarObjective();
                var technique = (Route, OriginStep) switch
                {
                    (1, 2) => "Hold LMB for a ground finisher or counter after a parry",
                    (5, 2) => "Space + LMB   ·   Hit in midair or counter after a parry",
                    _ => OriginHint
                };
                return RequireProofArt(new("Release trial", technique, StoryTarget.Enemy, OriginStep, Origins[Route].Length),OriginProofArt);
            case PartyTask.Aya:
            case PartyTask.Ren:
                int realm = StoryChapter == 2 ? 0 : 1;
                if (Realm != realm) return GateTo(RealmLabel(realm));
                string courier = realm == 0 ? "Aya" : "Ren";
                string item = realm == 0 ? "paper crane" : "temple seal";
                var request = Errands[realm] switch
                {
                    1 => $"Recover the {item}",
                    2 => $"Return the {item} to {courier}",
                    _ => $"Accept {courier}’s request"
                };
                return new("Lost in transit", request, Errands[realm]==1 ? StoryTarget.Relic : StoryTarget.Courier,Errands[realm],3);
            case PartyTask.Patrol:
                if (guest) return new("The east rift", "Help your leader hunt foes to open a rift", StoryTarget.Enemy);
                if (Invasion != RiftPhase.Quiet) return GateTo(RiftRealm);
                return Allegiance == Banner.None
                    ? new("The east rift", "T   ·   Join a faction to draw out Ena Vale")
                    : new("The east rift", "Hunt foes to open a rift", StoryTarget.Enemy,PatrolCount,PatrolGoal);
            case PartyTask.Master:
                return MasteryStep();
            case PartyTask.Platform:
                return PlatformGuide;
            case PartyTask.Travel:
                return GateTo(RealmLabel(Cleared));
            case PartyTask.Investigate:
                return new(Title, $"Examine the {Clue}", StoryTarget.Clue);
            case PartyTask.Guardian:
                return new(Title, $"Defeat {BossName}", StoryTarget.Guardian);
            case PartyTask.Finished:
                if (Jobs[Realm] == 3)
                    return new("Bounty complete", "Collect at the job board", StoryTarget.Board);
                if (Jobs[Realm] >= 0)
                    return PrecisionBounty(Realm)?new("Precision patrol","Perfect defense → same-foe LMB counter",StoryTarget.Enemy,Jobs[Realm],3):
                        new("Bounty", $"Hunt {EnemyName}", StoryTarget.Enemy,Jobs[Realm],3);
                if(ContractLadderComplete)
                    return new("Contract ladder complete",ContractChampionGoal,
                        Done:Contracts.Count,Total:Contracts.Count);
                var hunt=Contracts.Get(ContractTier);
                return new("The bells restored", $"F2   ·   {hunt.Name}   /   Lv {hunt.Tier}\n{hunt.Objective}");
            default:
                return new(Title, $"Hunt {EnemyName} to draw out {BossName}" +
                    (TrailAvailable ? $"\nor {TrailLead.ToLowerInvariant()}   ·   Z" :
                        KarakuraTrailQualified?$"\nor restore Route 7 ({(int)NextBusSite}/4)   ·   J":""), StoryTarget.Enemy,Kills,Goal);
        }
    }

    // A known proof art may have been deliberately removed from the hotbar.
    // Tracking it cannot conjure a key, grant a move or equip anything.
    internal StoryGuide RequireProofArt(StoryGuide step,int art) =>
        art>0 && LearnedSkill(art) && KeyForArt(art)=="Equip via F1" ?
            step with { Instruction=$"F1   ·   Bind {Skill(art)} before this proof",Target=StoryTarget.None,BindArt=art } : step;

    StoryGuide MasteryStep()
    {
        switch (Route)
        {
            case 1:
                return new("Inner World", "M   ·   Complete Bellflower’s first lesson out of combat");
            case 2:
                // Offer the closest inscription, including progress made during the trial.
                var letter = Schrift.Horizon;
                if (SchriftCount(Schrift.Tithe) > SchriftCount(letter)) letter = Schrift.Tithe;
                if (SchriftCount(Schrift.Echo) > SchriftCount(letter)) letter = Schrift.Echo;
                string shot = letter switch
                {
                    Schrift.Tithe => $"{KeyForArt(2)}   ·   Arrow Rain within 6 m",
                    Schrift.Echo => "Space + LMB   ·   Hit in midair",
                    _ => $"{KeyForArt(1)}   ·   Land Star Arrow from at least 10 m"
                };
                return RequireProofArt(new("Schrift", shot, StoryTarget.Enemy,SchriftCount(letter),SchriftBook.Goal),
                    letter==Schrift.Horizon?1:letter==Schrift.Tithe?2:0);
            case 3:
                return HollowObjective();
            case 4:
                string move = Treasure switch
                {
                    Keepsake.Watch => "Hold LMB to land a finisher",
                    Keepsake.Wings => "Space + LMB   ·   Start an air combo",
                    _ => $"{KeyForArt(2)}   ·   Land Pulse Reel"
                };
                return RequireProofArt(new("Fullbring", move, StoryTarget.Enemy,Attunement(Treasure),AttunementGoal),
                    Treasure==Keepsake.Bracelet?2:0);
            default:
                string memory = (Memories & Memory.Sting) == 0 ? $"{KeyForArt(1)}   ·   Land Bala" :
                    (Memories & Memory.Horn) == 0 ? $"{KeyForArt(2)}   ·   Land Crescent" : "Space + LMB   ·   Hit in midair";
                return new("Mask memories", memory + " during release", StoryTarget.Enemy,
                    System.Numerics.BitOperations.PopCount((uint)Memories),3);
        }
    }
}

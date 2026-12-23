using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Kills and guardian victories are lifetime milestones. Only the current
    // form can perform its quest actions. Each evolution starts a fresh set.
    [Flags]
    private enum PackMark { None=0, Fang=1, Claw=2, Rend=4, Sky=8, Signal=16, LastHunt=32 }
    private static readonly PackMark[] PackActions = Enum.GetValues<PackMark>();
    [JsonInclude] private PackMark PackMarks { get; set; }

    private PackMark PackChallenge => HollowEvolutionStage switch
    {
        1 => PackMark.Fang,
        2 => PackMark.Claw,
        3 => PackMark.Rend | PackMark.Sky,
        4 => PackMark.Signal | PackMark.LastHunt,
        _ => PackMark.None
    };

    private PackMark CurrentMarks => (PackMarks & ~PackChallenge)==0 &&
        ((PackMarks & PackMark.LastHunt)==0 || HuntedInRelease) ? PackMarks : PackMark.None;
    internal bool HollowNeedsTechnique => CurrentMarks != PackChallenge;
    internal int HollowHuntGoal => HollowEvolutionStage switch { 0=>1, 1=>2, 2=>3, 3=>7, _=>FinalHunt };

    private bool MarkHollowQuest(PackMark action)
    {
        if ((PackChallenge & action)==0 || (CurrentMarks & action)!=0) return false;
        PackMarks=CurrentMarks | action;
        return true;
    }

    internal bool RecordHollowHit(int slot, bool aerial, bool finisher, bool counter, bool released)
    {
        if (!IsHollow || OpeningActive) return false;
        bool instinct = released && OriginComplete;
        return MarkHollowQuest((HollowEvolutionStage,slot) switch
        {
            (1,1) => PackMark.Fang,
            (2,0) when finisher || counter => PackMark.Claw,
            (3,2) when instinct => PackMark.Rend,
            (3,0) when instinct && aerial => PackMark.Sky,
            (4,1) when instinct => PackMark.Signal,
            _ => PackMark.None
        });
    }

    internal string HollowQuestName => HollowEvolutionStage switch
    {
        0 => "A bite for Maw",
        1 => "The trail of teeth",
        2 => "The missing verse",
        3 => "One voice in a thousand",
        4 => "The last bowl",
        _ => "The pack returns"
    };

    private string PackAction(PackMark mark) => mark switch
    {
        PackMark.Fang => $"{KeyForArt(1)}   ·   Land Fang Shot",
        PackMark.Claw => "Hold LMB for a finisher or counter after a parry",
        PackMark.Rend => $"{KeyForArt(2)}   ·   Land Rend during release",
        PackMark.Sky => "Space + LMB   ·   Land air claws during release",
        PackMark.Signal => $"{KeyForArt(1)}   ·   Land Fang Shot during release",
        PackMark.LastHunt => "Defeat a foe during release as Adjuchas",
        _ => ""
    };

    // The same ordered mark supplies both the instruction and the explicit
    // bound-art affordance; no new proof condition is introduced.
    private PackMark NextPackAction
    {
        get
        {
            var missing=PackChallenge & ~CurrentMarks;
            foreach(var action in PackActions)if((missing & action)!=0)return action;
            return PackMark.None;
        }
    }
    internal int HollowProofArt=>!IsHollow||OpeningActive||CanEvolve||HollowEvolutionComplete?0:
        HollowEvolutionStage>=3&&!OriginComplete?OriginProofArt:
        NextPackAction switch {PackMark.Fang or PackMark.Signal=>1,PackMark.Rend=>2,_=>0};

    internal string HollowQuestHint
    {
        get
        {
            if (!IsHollow) return "";
            if (OpeningActive) return OpeningGoal;
            if (HollowEvolutionComplete) return "Vasto Lorde   ·   Evolution complete";
            if (CanEvolve) return $"M   ·   Evolve into {NextStage} out of combat";
            if (HollowEvolutionStage>=3 && !OriginComplete) return OriginHint;
            if(NextPackAction!=PackMark.None)return PackAction(NextPackAction);
            if (HollowKills<HollowHuntGoal) return $"Hunt live enemies to reach {NextStage}";
            return $"Defeat {Hunts[Cleared].Boss} in {RealmLabel(Cleared)}";
        }
    }

    public string HollowGoal
    {
        get
        {
            if (!IsHollow) return "";
            if (HollowEvolutionComplete) return "Vasto Lorde   ·   Evolution complete";
            string goal=$"Hunts   {Math.Min(HollowKills,HollowHuntGoal)}/{HollowHuntGoal}";
            if (HollowEvolutionStage==3)
                goal+=$"   ·   Tollkeeper   {Math.Min(1,Cleared)}/1   ·   Release trial   {(OriginComplete?1:0)}/1";
            if (HollowEvolutionStage==4) goal+=$"   ·   Realms   {Cleared}/3";
            foreach (var action in PackActions)
                if ((PackChallenge & action)!=0)
                    goal+="\n"+((CurrentMarks & action)!=0?"✓":"◇")+"   "+PackAction(action);
            return goal;
        }
    }
}

using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Keep the original Crossing checkpoint number. Older students can finish
    // missed strikes here, and old graduates keep the release they already earned.
    [JsonInclude] private bool ShikaiShown { get; set; }
    [JsonInclude] private bool BladeQuestStarted { get; set; }
    [JsonInclude] private int BladeProofs { get; set; }
    [JsonInclude] private bool BladePact { get; set; }

    internal bool AcademyExam => Route==1 && Opening==OpeningStep.Crossing;
    internal bool AcademySpar => AcademyExam && !TrialMovesComplete;
    internal bool AcademyLesson => AcademyExam && TrialMovesComplete && !ShikaiUnlocked;
    internal bool ShowShikai => AcademyExam && ShikaiUnlocked && !ShikaiShown;
    public bool ShikaiUnlocked => Route==1 && OriginComplete;
    internal bool DemonstrateShikai(ReleaseState release)
    {
        if (!ShowShikai || !release.Active || release.Bankai) return false;
        ShikaiShown=true;
        return true;
    }

    internal const string BankaiQuestName = "The unstruck bell";
    internal bool BankaiQuestStarted => ShikaiUnlocked && !OpeningActive && BladeQuestStarted;
    internal int BankaiProofCount => BankaiQuestStarted ? BitOperations.PopCount((uint)(BladeProofs & 7)) : 0;
    private bool ReadyForPact => BankaiProofCount==3 && SpiritBond>=2 && Cleared>=2;
    public bool BankaiUnlocked => BladePact && ReadyForPact && SpiritBond==3;
    internal bool BankaiTrialReady => ReadyForPact && !BankaiUnlocked;
    internal bool BeginBankaiQuest()
    {
        if (!ShikaiUnlocked || OpeningActive || BladeQuestStarted) return false;
        BladeQuestStarted=true;
        BladeProofs=0;
        BladePact=false;
        return true;
    }

    // A single confirmed action earns at most one proof even when a sweep hits a crowd.
    internal bool RecordShikaiHit(int slot,bool finisher,bool counter,ReleaseState release)
    {
        if (!BankaiQuestStarted || !release.Active || release.Bankai) return false;
        int mark=slot switch { 1=>1, 2=>2, 0 when finisher || counter=>4, _=>0 };
        if (mark==0 || (BladeProofs & mark)!=0) return false;
        BladeProofs|=mark;
        return true;
    }

    internal bool CompleteBankai(BellflowerTrial trial)
    {
        if (!BankaiTrialReady || trial.Rank!=3 || !trial.Won) return false;
        BellflowerRank=3;
        BladePact=true;
        return true;
    }

    internal string BankaiRequirements
    {
        get
        {
            string Mark(int bit) => (BladeProofs & bit)!=0 ? "✓" : "◇";
            return $"Shikai hits on live foes   {BankaiProofCount}/3   ·   Any order, across releases\n"+
                $"{Mark(1)}   {KeyForArt(1)}   Wind Cut     {Mark(2)}   {KeyForArt(2)}   Bell Sweep\n"+
                $"{Mark(4)}   Land a melee finisher or parry counter\n"+
                $"M   Bellflower bond   {Math.Min(2,SpiritBond)}/2      Warden Shino   {(Cleared>=2?1:0)}/1\n"+
                (BankaiTrialReady ? "M   ·   Face Bellflower and guard five strikes." :
                 BankaiQuestStarted ? "Then face Bellflower in the Inner World." : "Start the quest in J before attempting the hits.");
        }
    }

    internal string NextShikaiHit => (BladeProofs & 1)==0 ? $"{KeyForArt(1)}   ·   Land Wind Cut in Shikai" :
        (BladeProofs & 2)==0 ? $"{KeyForArt(2)}   ·   Land Bell Sweep in Shikai" :
        "Hold LMB for a finisher or counter in Shikai";
}

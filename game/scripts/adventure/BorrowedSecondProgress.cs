using System.Text.Json.Serialization;

namespace Adventure;

internal enum BorrowedSecondStage { Offered, Accepted, Proven, Recognized }

public sealed partial class Journey
{
    // Missing on old archives, which remain valid. No currency or combat
    // effect is attached to this optional story recognition.
    [JsonInclude] private BorrowedSecondStage BorrowedSecondRecord {get;set;}
    internal bool BorrowedSecondEligible=>!OpeningActive&&Awakened&&Route==4&&Cleared>=1&&
        ReleaseUnlocked&&!IsTestRun&&!IsDraftRehearsal;
    internal BorrowedSecondStage BorrowedSecond=>BorrowedSecondEligible&&Enum.IsDefined(BorrowedSecondRecord)?
        BorrowedSecondRecord:BorrowedSecondStage.Offered;
    internal bool BorrowedSecondWatchReady=>Treasure==Keepsake.Watch&&Attunement(Keepsake.Watch)==AttunementGoal;
    internal bool BeginBorrowedSecond()
    {
        if(!BorrowedSecondEligible||Realm!=1||BorrowedSecond!=BorrowedSecondStage.Offered||!BorrowedSecondWatchReady)return false;
        BorrowedSecondRecord=BorrowedSecondStage.Accepted;
        return true;
    }
    internal bool ProveBorrowedSecond(bool confirmedGroundFinisher,int slot,float rewind,int shortened)
    {
        if(!BorrowedSecondEligible||Realm!=1||BorrowedSecond!=BorrowedSecondStage.Accepted||!BorrowedSecondWatchReady||
            !confirmedGroundFinisher||slot!=0||rewind<1.49f||!float.IsFinite(rewind)||shortened<2)return false;
        BorrowedSecondRecord=BorrowedSecondStage.Proven;
        return true;
    }
    internal bool RecognizeBorrowedSecond()
    {
        if(!BorrowedSecondEligible||Realm!=1||BorrowedSecond!=BorrowedSecondStage.Proven)return false;
        BorrowedSecondRecord=BorrowedSecondStage.Recognized;
        return true;
    }
}

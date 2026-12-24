using System.Text.Json.Serialization;

namespace Adventure;

internal enum KilnStage { Invalid=-1, Offered, Impression, Foot, Read, Workshop, Beacon }

public sealed partial class Journey
{
    [JsonInclude,JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    private int KilnMark {get;set;}
    internal KilnStage Kiln=>KilnMark is >=0 and <=5?(KilnStage)KilnMark:KilnStage.Invalid;
    internal bool KilnAvailable=>Route==5&&Awakened&&!OpeningActive&&!IsTestRun&&!IsDraftRehearsal&&
        Realm==2&&CanTravel(2)&&ResurreccionUnlocked&&SegundaEtapa&&Settled(5)&&Kiln!=KilnStage.Invalid;

    // No new ledger, XP, supply, gauge change or grant. The field owner checks
    // the live keeper and both physical observation positions before committing.
    internal bool BeginKiln(ReleaseState release)
    {
        if(!KilnAvailable||Kiln!=KilnStage.Offered||!release.Active||!release.Segunda)return false;
        KilnMark=(int)KilnStage.Impression;return true;
    }
    internal bool PressKilnSeal()
    {
        if(!KilnAvailable||Kiln!=KilnStage.Impression)return false;
        KilnMark=(int)KilnStage.Foot;return true;
    }
    internal bool ReadKilnSeal(bool missingMiddleTooth)
    {
        if(!KilnAvailable||Kiln!=KilnStage.Foot||!missingMiddleTooth)return false;
        KilnMark=(int)KilnStage.Read;return true;
    }
    internal bool FireKiln(KilnStage choice)
    {
        if(!KilnAvailable||Kiln!=KilnStage.Read||choice is not (KilnStage.Workshop or KilnStage.Beacon))return false;
        KilnMark=(int)choice;return true;
    }
}

using System.Text.Json.Serialization;

namespace Adventure;

internal static class TrainingFolioBook
{
    // Balance audition only; authored IDs append to the existing enum and
    // never alias an old story, settlement or Indigo passive.
    internal static bool Enabled;
    internal const int FirstIndex=13,Cost=55,RequiredLevel=4;
    internal static readonly Talent[] Offers=[Talent.CounterBreath,Talent.FarRhythm,Talent.SkyCadence];
    internal static bool IsFolio(Talent perk)=>(int)perk>=FirstIndex&&(int)perk<FirstIndex+3;
    internal static int Bit(Talent perk)=>IsFolio(perk)?1<<((int)perk-FirstIndex):0;
}

public sealed partial class Journey
{
    // Three permanent purchase receipts, independent from old talent or
    // story-choice keys. A missing field on legacy saves is zero. Malformed
    // masks fail closed rather than issuing an unpaid perk or duplicate buy.
    [JsonInclude] private int TrainingFolioMask {get;set;}
    bool ValidTrainingFolios=>TrainingFolioMask is >=0 and <=7;
    internal int TrainingFolioCount=>ValidTrainingFolios?System.Numerics.BitOperations.PopCount((uint)TrainingFolioMask):0;
    internal bool OwnsTrainingFolio(Talent perk)=>TrainingFolioBook.IsFolio(perk)&&ValidTrainingFolios&&(TrainingFolioMask&TrainingFolioBook.Bit(perk))!=0;
    internal bool HasTrainingFolio(Talent perk)=>TrainingFolioBook.Enabled&&OwnsTrainingFolio(perk);
    internal bool CanBuyTrainingFolio(Talent perk)=>TrainingFolioBook.Enabled&&TrainingFolioBook.IsFolio(perk)&&ValidTrainingFolios&&
        Awakened&&!OpeningActive&&!IsDraftRehearsal&&!IsTestRun&&Level>=TrainingFolioBook.RequiredLevel&&
        !OwnsTrainingFolio(perk)&&Coins>=TrainingFolioBook.Cost;
    internal bool BuyTrainingFolio(Talent perk)
    {
        if(!CanBuyTrainingFolio(perk))return false;
        // One fixed debit and one ownership receipt, no automatic equip.
        Coins-=TrainingFolioBook.Cost;TrainingFolioMask|=TrainingFolioBook.Bit(perk);
        return true;
    }
}

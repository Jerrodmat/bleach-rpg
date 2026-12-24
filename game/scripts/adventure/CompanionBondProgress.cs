using System.Text.Json.Serialization;
namespace Adventure;

internal static class CompanionBondBook
{
    internal static bool Enabled;
    internal static string Name(int spirit)=>spirit switch{1=>"Swallow · Long wing",2=>"Butterfly · Silk refuge",3=>"Manta · Gentle tide",_=>"Classic Familiar"};
    internal static string Effect(int spirit)=>spirit switch
    {
        1=>"A confirmed damaging roost art at 8 m+ refreshes a cooling step.",
        2=>"A confirmed damaging roost art grants up to a 1 s ward.",
        3=>"A confirmed damaging roost art heals 2% of base HP, capped at max HP.",
        _=>"With a companion equipped, landing a roost technique restores 8 SP."
    };
    internal static Journey.ArtPerk Benefit(Journey j,int spirit,ReleaseHit hit,BondContact witness)
    {
        if(!witness.Confirmed||hit.Slot is not (7 or 8 or 10)||!float.IsFinite(hit.Range)||hit.Range<0)return default;
        return spirit switch{
            1 when hit.Range>=8&&witness.StepCooling=>new(Step:true),
            2 when witness.WardCanGrow=>new(Ward:1),
            3 when witness.Hurt=>new(Heal:(j.BaseHp*2+50)/100),
            _=>default
        };
    }
}

// Only the actual positive post-defense primary path owns this witness.
// The pre-contact legacy passive path cannot accidentally prove a bond.
internal readonly record struct BondContact(bool Confirmed,bool StepCooling=false,bool WardCanGrow=false,bool Hurt=false);

public sealed partial class Journey
{
    [JsonInclude] private int FamiliarBondMask {get;set;}
    int SafeBondMask=>FamiliarBondMask is >=0 and <=7?FamiliarBondMask:0;
    internal int CompanionRoosts(int spirit)=>spirit is >=1 and <=3?
        (FoundRoost((spirit-1)*2)?1:0)+(FoundRoost((spirit-1)*2+1)?1:0):0;
    internal bool CompanionBondKnown(int spirit)=>CompanionRoosts(spirit)==2;
    internal bool CompanionBondRemembered(int spirit)=>CompanionBondKnown(spirit)&&(SafeBondMask&(1<<(spirit-1)))!=0;
    internal int SelectedCompanionBond=>CompanionBondBook.Enabled&&CompanionBondRemembered(Companion)?Companion:0;
    internal int ActiveCompanionBond=>ActiveTalent==Talent.Companion?SelectedCompanionBond:0;
    internal bool ChooseCompanionBond(int spirit,bool bonded)
    {
        if(!CompanionBondBook.Enabled||!Awakened||OpeningActive||IsTestRun||spirit is <1 or >3||
            Realm!=spirit-1||Companion!=spirit||!CompanionBondKnown(spirit)||CompanionBondRemembered(spirit)==bonded)return false;
        int bit=1<<(spirit-1);FamiliarBondMask=bonded?SafeBondMask|bit:SafeBondMask&~bit;
        return true;
    }
}

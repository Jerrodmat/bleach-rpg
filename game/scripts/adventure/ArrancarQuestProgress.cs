using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    private enum Carving { Offered, PriceAccepted, Released, NamesAccepted, Fused }
    private const Memory AllBeasts = Memory.Sky|Memory.Sting|Memory.Horn;

    [JsonInclude] private int ArrancarSchema { get; set; }
    [JsonInclude] private Carving MaskCarving { get; set; }
    [JsonInclude] private int PriceStrokes { get; set; }
    [JsonInclude] private Memory Signatures { get; set; }

    // Old saves granted the first release on completing the trial and fused
    // all memories automatically. Snapshot only what was earned before migration.
    internal void MigrateArrancar()
    {
        if(Route!=5 || ArrancarSchema!=0)return;
        MaskCarving=!OriginComplete ? Carving.Offered :
            Cleared==3 && Remembered==AllBeasts ? Carving.Fused : Carving.Released;
        PriceStrokes=OriginComplete ? 2 : 0;
        Signatures=MaskCarving==Carving.Fused ? AllBeasts : Memory.None;
        ArrancarSchema=1;
    }

    public bool ResurreccionUnlocked => Route==5 && OriginComplete &&
        MaskCarving is Carving.Released or Carving.NamesAccepted or Carving.Fused;
    public bool SegundaEtapa => Cleared==3 && Memories==AllBeasts &&
        MaskCarving==Carving.Fused && Signatures==AllBeasts;
    internal string ArrancarQuestTitle => ResurreccionUnlocked ? "Two names in bone" : "The carver’s price";
    internal bool ArrancarQuestStarted => Route==5 && !OpeningActive && OriginComplete &&
        MaskCarving is Carving.PriceAccepted or Carving.NamesAccepted;
    internal int ArrancarQuestGoal => ResurreccionUnlocked ? 3 : 2;
    internal int ArrancarQuestCount => ResurreccionUnlocked ? BitOperations.PopCount((uint)(Signatures & AllBeasts)) : PriceStrokes;
    internal bool ArrancarNeedsGuardians => ArrancarQuestStarted && ResurreccionUnlocked &&
        Signatures==AllBeasts && Memories==AllBeasts && Cleared<3;
    internal bool ArrancarQuestReady => ArrancarQuestStarted && (ResurreccionUnlocked
        ? Signatures==AllBeasts && Memories==AllBeasts && Cleared==3 : PriceStrokes==2);

    internal bool BeginArrancarQuest()
    {
        if(Route!=5 || OpeningActive || !OriginComplete || ArrancarQuestStarted || SegundaEtapa)return false;
        MaskCarving=ResurreccionUnlocked ? Carving.NamesAccepted : Carving.PriceAccepted;
        return true;
    }

    internal bool ClaimArrancarQuest()
    {
        if(!ArrancarQuestReady)return false;
        MaskCarving=ResurreccionUnlocked ? Carving.Fused : Carving.Released;
        return true;
    }

    // The combat owner calls this once per confirmed strike, never per splash target.
    // Memories count for the campaign even before Vela's second commission.
    internal bool RecordArrancarHit(int slot,bool aerial,bool finisher,bool counter,float distance,ReleaseState release)
    {
        if(Route!=5 || OpeningActive || !OriginComplete || !float.IsFinite(distance) || distance<0)return false;
        if(!ResurreccionUnlocked)
        {
            if(!ArrancarQuestStarted || release.Active)return false;
            if(PriceStrokes==0 && slot==1 && distance>=8 ||
               PriceStrokes==1 && slot==0 && (counter || finisher && !aerial))
            {
                PriceStrokes++;
                return true;
            }
            return false;
        }
        if(!release.Active || release.Segunda)return false;
        bool air=aerial && !counter;
        bool remembered=RecallAspect(slot,air)!=Memory.None;
        if(!ArrancarQuestStarted)return remembered;
        Memory mark=Aspect switch
        {
            ArrancarAspect.Halcon when slot==0 && air => Memory.Sky,
            ArrancarAspect.Escorpion when slot==1 => Memory.Sting,
            ArrancarAspect.Toro when slot==2 => Memory.Horn,
            _ => Memory.None
        };
        if(mark==Memory.None || (Signatures&mark)!=0)return remembered;
        Signatures|=mark;
        return true;
    }

    private static Memory BeastMark(ArrancarAspect aspect) => aspect switch
    {
        ArrancarAspect.Halcon=>Memory.Sky,
        ArrancarAspect.Escorpion=>Memory.Sting,
        _=>Memory.Horn
    };
    // Read-only distinction between a recovered memory and Vela’s matched-aspect signature.
    internal bool HasArrancarSignature(ArrancarAspect aspect) => ResurreccionUnlocked &&
        System.Enum.IsDefined(aspect) && (Signatures & BeastMark(aspect))!=0;
    private ArrancarAspect NextAspect => (Signatures & BeastMark(Aspect))==0 ? Aspect :
        (Signatures & Memory.Sky)==0 ? ArrancarAspect.Halcon :
        (Signatures & Memory.Sting)==0 ? ArrancarAspect.Escorpion : ArrancarAspect.Toro;
    internal bool ArrancarNeedsAspect => ArrancarQuestStarted && ResurreccionUnlocked &&
        Signatures!=AllBeasts && NextAspect!=Aspect;

    internal string ArrancarQuestHint
    {
        get
        {
            if(OpeningActive)return OpeningGoal;
            if(!OriginComplete)return OriginHint;
            if(SegundaEtapa)return "V again during Resurrección   ·   Segunda Etapa";
            if(!ArrancarQuestStarted)return $"J   ·   Accept {ArrancarQuestTitle}";
            if(ArrancarQuestReady)return ResurreccionUnlocked ? "J   ·   Claim Segunda Etapa" : "J   ·   Claim Resurrección";
            if(!ResurreccionUnlocked)return PriceStrokes==0 ? $"{KeyForArt(1)}   ·   Land Bala from at least 8 m" :
                "Hold LMB for a ground finisher or counter after a parry";
            if(ArrancarNeedsGuardians)return "Defeat "+Hunts[Cleared].Boss+" in "+RealmLabel(Cleared);
            if(ArrancarNeedsAspect)return "M   ·   Equip "+AspectName(NextAspect)+" outside combat";
            return Aspect switch
            {
                ArrancarAspect.Halcon=>"Space + LMB   ·   Land an air strike in Resurrección",
                ArrancarAspect.Escorpion=>$"{KeyForArt(1)}   ·   Land Bala in Resurrección",
                _=>$"{KeyForArt(2)}   ·   Land Crescent in Resurrección"
            };
        }
    }

    internal string ArrancarRequirements
    {
        get
        {
            if(!OriginComplete)return $"Trial   {OriginStep}/3   ·   Land these moves in order.\n"+OriginChecklist();
            if(!ResurreccionUnlocked)
                return $"Live foes   {PriceStrokes}/2   ·   In order\n"+
                    $"{(PriceStrokes>=1?"✓":"◇")}   {KeyForArt(1)}   Bala from at least 8 m\n"+
                    $"{(PriceStrokes>=2?"✓":"◇")}   Ground finisher or parry counter\n"+ArrancarQuestHint;
            if(SegundaEtapa)return ArrancarQuestHint;
            string Mark(Memory m) => (Signatures&m)!=0 ? "✓" : "◇";
            return $"Resurrección   ·   Change aspects with M between fights\n"+
                $"{Mark(Memory.Sky)}   Halcón   /   Space + LMB   Air strike\n"+
                $"{Mark(Memory.Sting)}   Escorpión   /   {KeyForArt(1)}   Bala\n"+
                $"{Mark(Memory.Horn)}   Toro   /   {KeyForArt(2)}   Crescent\n"+
                $"Memories   {BitOperations.PopCount((uint)Memories)}/3      Guardians   {Cleared}/3\n"+ArrancarQuestHint;
        }
    }
}

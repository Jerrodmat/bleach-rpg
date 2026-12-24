using System;
using System.Text.Json.Serialization;

namespace Adventure;

// Explicit save values. Only one optional talent can be active beside the racial and V perks.
internal enum Talent { None=0, Resolve=1, Mercy=2, Edge=3, Archive=4, Patrol=5, Crane=6, Seal=7, Feather=8, Companion=9, Calling=10, StillThread=11, WindThread=12, CounterBreath=13, FarRhythm=14, SkyCadence=15, Vanguard=16, Lampkeeper=17 }
internal sealed record Passive(string Name,string Source,string Effect,Func<Journey,bool> Learned)
{
    internal static readonly Passive[] Book =
    [
        new("Unequipped","Available from the start","Use only your built-in perks.",_=>true),
        new("Resolve","Awaken","A ground finisher restores 6 SP.",j=>j.Awakened),
        new("Mercy","Story 1 · first answer","A counter heals 3% of base HP.",j=>j.StoryChapter>=1 && !j.SecondAnswer(0)),
        new("Edge","Story 1 · second answer","Link a core art to refresh your step.",j=>j.StoryChapter>=1 && j.SecondAnswer(0)),
        new("Archive","Story 3 · first answer","Your second core art grants a 1.5 s ward.",j=>j.StoryChapter>=3 && !j.SecondAnswer(2)),
        new("Patrol","Story 3 · second answer","An aerial finisher cuts 2 s from your ultimate cooldown.",j=>j.StoryChapter>=3 && j.SecondAnswer(2)),
        new("Paper crane","Return the paper crane to Aya","Land your awakened technique to cut 1 s from your second art.",j=>j.Errands[0]==3),
        new("Temple seal","Return the temple seal to Ren","Landing a release technique heals 4% of base HP.",j=>j.Errands[1]==3),
        new("Glass feather","Return the glass feather to Sora","Land an unwarded technique from 8 m or farther to refresh your step.",j=>j.Errands[2]==3),
        new("Familiar","Find a spirit roost","With a companion equipped, landing a roost technique restores 8 SP.",j=>j.HasCompanion(1)||j.HasCompanion(2)||j.HasCompanion(3)),
        new("Calling","Complete your race mastery goal in the story","A release technique restores 12 SP.",j=>j.StoryMastery),
        new("Still Thread","Suzu · Indigo forms","A confirmed counter grants a 1.5 s ward.",j=>j.IndigoThread(IndigoLesson.Still)),
        new("Wind Thread","Suzu · Indigo forms","An aerial combo finisher restores 6 SP.",j=>j.IndigoThread(IndigoLesson.Wind)),
        new("Counter Breath","Nao · Training folio · 55 coins","A confirmed basic counter restores 10 SP.",j=>j.HasTrainingFolio(Talent.CounterBreath)),
        new("Far Rhythm","Nao · Training folio · 55 coins","Land a damaging core art from at least 10 m to restore 10 SP.",j=>j.HasTrainingFolio(Talent.FarRhythm)),
        new("Sky Cadence","Nao · Training folio · 55 coins","A non-counter aerial basic finisher cuts 2 s from your first core art cooldown.",j=>j.HasTrainingFolio(Talent.SkyCadence)),
        new("Vanguard","Home oath · Master your second core art","Link your second core art to shorten your ultimate cooldown.",OathRole.Home.Available),
        new("Lampkeeper","Lantern oath · Master your first core art","Land a warded first art from 8 m or farther to shorten your ward cooldown.",OathRole.Lantern.Available)
    ];
}

// One existing memory quest in each realm. Routing is a projection of
// its saved Errands stage, not a second journal, reward, or quest flag.
internal enum CourierMemoryAction { None, Opening, Awaken, Sealed, RealmGate, Accept, Recover, Return }
internal sealed record CourierMemory(int Realm,string Person,string Relic,Talent Perk)
{
    internal static readonly CourierMemory[] All=[
        new(0,"Aya","paper crane",Talent.Crane),
        new(1,"Ren","temple seal",Talent.Seal),
        new(2,"Sora","glass feather",Talent.Feather)];
    internal static CourierMemory? For(Talent perk)=>perk switch {
        Talent.Crane=>All[0],Talent.Seal=>All[1],Talent.Feather=>All[2],_=>null};
    internal Passive Reward=>Passive.Book[(int)Perk];
    internal string TrackLabel(CourierMemoryAction action)=>action switch {
        CourierMemoryAction.Accept=>"Track "+Person,
        CourierMemoryAction.Recover=>"Track lost "+Relic,
        CourierMemoryAction.Return=>"Track "+Person+" · Return memory",
        CourierMemoryAction.RealmGate=>"Track realm gate",
        CourierMemoryAction.Sealed=>"Realm sealed",
        CourierMemoryAction.Opening=>"Finish opening",
        CourierMemoryAction.Awaken=>"Awaken to equip",
        _=>"Locked"};
    internal string Hint(CourierMemoryAction action)=>action switch {
        CourierMemoryAction.Accept=>"Speak with "+Person+" by the western crossing. E accepts the request.",
        CourierMemoryAction.Recover=>"Find the lost "+Relic+" on the east road; E recovers it.",
        CourierMemoryAction.Return=>"Return the "+Relic+" to "+Person+" with E to earn this passive.",
        CourierMemoryAction.RealmGate=>"Use E at the realm gate to enter "+Journey.RealmLabel(Realm)+", then track the memory here.",
        CourierMemoryAction.Sealed=>Journey.RealmLabel(Realm)+" is sealed. Defeat the preceding guardian to open the crossing.",
        CourierMemoryAction.Opening=>"Finish the opening before exploring realm memory quests.",
        CourierMemoryAction.Awaken=>"Memory returned. Awaken to use the passive you have already earned.",
        _=>"Memory returned. Choose this passive when you want its effect."};
    internal static bool CanTrack(CourierMemoryAction action)=>action is CourierMemoryAction.Accept or
        CourierMemoryAction.Recover or CourierMemoryAction.Return or CourierMemoryAction.RealmGate;
}

public sealed partial class Journey
{
    internal CourierMemoryAction CourierRoute(Talent perk)
    {
        if(Route==0||CourierMemory.For(perk) is not {} memory)return CourierMemoryAction.None;
        if(OpeningActive)return CourierMemoryAction.Opening;
        int stage=Errands[memory.Realm];
        if(stage==3)return Awakened?CourierMemoryAction.None:CourierMemoryAction.Awaken;
        if(!CanTravel(memory.Realm))return CourierMemoryAction.Sealed;
        if(Realm!=memory.Realm)return CourierMemoryAction.RealmGate;
        return stage switch {0=>CourierMemoryAction.Accept,1=>CourierMemoryAction.Recover,
            2=>CourierMemoryAction.Return,_=>CourierMemoryAction.None};
    }

    [JsonInclude] private Talent ChosenTalent { get; set; }
    internal Talent ActiveTalent => HasTalent(ChosenTalent) ? ChosenTalent : Talent.None;
    internal bool HasTalent(Talent id) => (uint)id<Passive.Book.Length && (id==Talent.None || Awakened && Passive.Book[(int)id].Learned(this));
    internal bool EquipTalent(Talent id)
    {
        if(!HasTalent(id))return false;
        ChosenTalent=id;
        return true;
    }
}

internal sealed class PassiveTracker
{
    internal const float Delay=5;
    float ready;
    internal Journey.ArtPerk Trigger(Journey j,float now,ReleaseHit hit,bool live,bool allowBond=false,BondContact bond=default,
        OathRoleContact? role=null)
    {
        if(!live || !float.IsFinite(now) || now<ready)return default;
        int activeBond=allowBond?j.ActiveCompanionBond:0;
        if(bond.Confirmed&&activeBond==0)return default; // never double-proc legacy
        var talent=j.ActiveTalent;
        if(role.HasValue&&(bond.Confirmed||OathRole.For(talent)==null))return default;
        Journey.ArtPerk perk=talent switch
        {
            Talent.Vanguard or Talent.Lampkeeper when role is {} contact=>OathRole.For(talent)!.Benefit(j,hit,contact),
            Talent.Resolve when hit.Ground && hit.Finish => new(Spirit:6),
            Talent.Mercy when hit.Basic && hit.Counter => new(Heal:(j.BaseHp*3+50)/100),
            Talent.Edge when hit.Linked && hit.Slot is 1 or 2 or 4 => new(Step:true),
            Talent.Archive when hit.Slot==2 => new(Ward:1.5f),
            Talent.Patrol when hit.Air && hit.Finish && j.Unlocked(4) => new(Slot:4,Seconds:2),
            Talent.Crane when hit.Slot==11 => new(Slot:2,Seconds:1),
            Talent.Seal when hit.Slot==12 => new(Heal:(j.BaseHp*4+50)/100),
            Talent.Feather when hit.Slot>=5 && !hit.Guarded && hit.Range>=8 => new(Step:true),
            Talent.Companion when activeBond!=0 => CompanionBondBook.Benefit(j,activeBond,hit,bond),
            Talent.Companion when hit.Slot is >=5 and <=10 && j.Companion!=0 => new(Spirit:8),
            Talent.Calling when hit.Slot==12 => new(Spirit:12),
            Talent.StillThread when hit.Basic && hit.Counter => new(Ward:1.5f),
            Talent.WindThread when hit.Air && hit.Finish && !hit.Counter => new(Spirit:6),
            Talent.CounterBreath when hit.Basic&&hit.Counter => new(Spirit:10),
            Talent.FarRhythm when (hit.Slot is 1 or 2 or 4) && float.IsFinite(hit.Range)&&hit.Range>=10 => new(Spirit:10),
            Talent.SkyCadence when hit.Air&&hit.Finish&&!hit.Counter => new(Slot:1,Seconds:2),
            _ => default
        };
        if(perk!=default)ready=now+Delay;
        return perk;
    }
}

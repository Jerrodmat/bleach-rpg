using System;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum Motif { Needle, Petal, Frost, Flame, Tide, Storm, Shadow, Fang, Star, Chain, Glass, Bell, Bone, Wing, Thorn, Rift }
internal enum Pattern { Sting, Pursuit, Duel, Barrage, Ambush, Riposte, Rampart, Devour, Weave, Trap, Blitz, Reap, Echo, Siphon, Rescue, Siege }

internal sealed record School(string Name, Discipline Stat, Pattern Pattern, Motif Motif, int Gate,
    Technique Starter, Technique Finale, string Source="")
{
    // Reserve the low variants for the original race-specific mastery paths.
    internal const int Offset = 100;
    internal string Title => ReleaseTitles.For(Name).Title;
    internal string? AdvancedTitle => ReleaseTitles.For(Name).Advanced;
    internal SchoolPlay Play => SchoolPlays.For(this);
    internal static School? Find(int route,int index) =>
        route is >=1 and <=5 && (uint)index<SchoolCatalog.Routes[route].Length ? SchoolCatalog.Routes[route][index] : null;

    internal string Requirement => Name=="Black Antlers" ? "Earn Segunda Etapa" :
        Name=="Broken Glove" ? "Earn Final Form and defeat the second guardian" : Gate switch
    {
        0 => "Earn your first release",
        1 => "Defeat the first guardian",
        2 => "Defeat the second guardian",
        _ => "Defeat all three guardians"
    };

    internal string Condition => Pattern switch
    {
        Pattern.Sting => "Same foe, unwarded, armor below 30",
        Pattern.Pursuit => "Cast from the air",
        Pattern.Duel => "Finish within 4 m",
        Pattern.Barrage => "Fire from 8 m or farther",
        Pattern.Ambush => "Change range by at least 4 m",
        Pattern.Riposte => "Land a counter in between",
        Pattern.Rampart => "Finish while warded",
        Pattern.Devour => "Finish below 80% HP",
        Pattern.Weave => "Hit with a core art in between",
        Pattern.Trap => "Same foe after at least 1.5 s",
        Pattern.Blitz => "Finish within 2 s",
        Pattern.Reap => "Hit a foe at half HP or less",
        Pattern.Echo => "Repeat on the same foe",
        Pattern.Siphon => "Spend down to 40 SP or less",
        Pattern.Rescue => "While warded or below 80% HP",
        _ => "Grounded at 6 m or farther"
    };

    // One core-hit perk per school. The normal release cooldown and stat scaling apply.
    internal ReleaseStyle Style { get; } = Pattern switch
    {
        Pattern.Sting => new(Name,Stat,"Close, unwarded strike",ReleaseBenefit.Spirit,h=>h.Basic && h.Range<=4 && !h.Guarded),
        Pattern.Pursuit => new(Name,Stat,"Air strike",ReleaseBenefit.Sweep,h=>h.Basic && h.Air),
        Pattern.Duel => new(Name,Stat,"Ground finisher",ReleaseBenefit.Ultimate,h=>h.Ground && h.Finish),
        Pattern.Barrage => new(Name,Stat,"First art at 8 m+",ReleaseBenefit.Sweep,h=>h.Slot==1 && h.Range>=8),
        Pattern.Ambush => new(Name,Stat,"Air finisher",ReleaseBenefit.Spirit,h=>h.Finish && h.Air),
        Pattern.Riposte => new(Name,Stat,"Land a counter",ReleaseBenefit.Ultimate,h=>h.Basic && h.Counter),
        Pattern.Rampart => new(Name,Stat,"Strike while warded",ReleaseBenefit.Defensive,h=>h.Basic && h.Guarded),
        Pattern.Devour => new(Name,Stat,"Close finisher",ReleaseBenefit.Heal,h=>h.Finish && h.Range<=4),
        Pattern.Weave => new(Name,Stat,"Link a core art",ReleaseBenefit.Spirit,h=>h.Linked && !h.Basic),
        Pattern.Trap => new(Name,Stat,"Land the second art",ReleaseBenefit.Ward,h=>h.Slot==2),
        Pattern.Blitz => new(Name,Stat,"Air opener",ReleaseBenefit.Ultimate,h=>h.Basic && h.Air && h.Step==1),
        Pattern.Reap => new(Name,Stat,"Land a finisher",ReleaseBenefit.Sweep,h=>h.Finish),
        Pattern.Echo => new(Name,Stat,"Ground second hit",ReleaseBenefit.Spirit,h=>h.Ground && h.Step==2),
        Pattern.Siphon => new(Name,Stat,"Land the fourth art",ReleaseBenefit.Spirit,h=>h.Slot==4),
        Pattern.Rescue => new(Name,Stat,"Land the second art",ReleaseBenefit.Heal,h=>h.Slot==2),
        _ => new(Name,Stat,"First art at 6 m+",ReleaseBenefit.Ultimate,h=>h.Slot==1 && h.Range>=6)
    };

    internal int Bonus => Pattern switch
    {
        Pattern.Riposte or Pattern.Ambush => 35,
        Pattern.Sting => 50,
        Pattern.Siege or Pattern.Trap or Pattern.Siphon => 30,
        Pattern.Echo or Pattern.Rescue or Pattern.Rampart => 20,
        _ => 25
    };

    internal Journey.ArtPerk Payoff => Pattern switch
    {
        Pattern.Pursuit or Pattern.Blitz => new(Step:true),
        Pattern.Rampart or Pattern.Rescue => new(Ward:2),
        Pattern.Devour or Pattern.Reap => new(Heal:10),
        Pattern.Weave or Pattern.Echo => new(Slot:1,Seconds:1),
        Pattern.Duel or Pattern.Trap => new(Slot:2,Seconds:1.5f),
        Pattern.Siphon or Pattern.Barrage => new(Spirit:12),
        _ => default
    };

    internal string Combo => $"{Condition}  ·  +{Bonus}% finale damage";
    internal bool SameTarget => Pattern is Pattern.Sting or Pattern.Echo or Pattern.Trap;
}

public sealed partial class Journey
{
    // Names remain stable if a future catalog version inserts or reorders entries.
    [JsonInclude] private string? SelectedSchool { get; set; }
    internal School[] Schools => SchoolCatalog.Routes[Route];
    internal bool CanStudy(School school) => ReleaseUnlocked && Cleared>=school.Gate &&
        (school.Name!="Black Antlers" || SegundaEtapa) &&
        (school.Name!="Broken Glove" || FinalFormUnlocked);
    int cachedIndex=-1;
    internal int SchoolIndex
    {
        get
        {
            if(SelectedSchool==null || !ReleaseUnlocked)return -1;
            if(School.Find(Route,cachedIndex)?.Name!=SelectedSchool)
                cachedIndex=Array.FindIndex(Schools,s=>s.Name==SelectedSchool);
            return cachedIndex>=0 && CanStudy(Schools[cachedIndex]) ? cachedIndex : -1;
        }
    }
    internal School? ActiveSchool => School.Find(Route,SchoolIndex);

    internal bool Study(int index)
    {
        if(index==-1) { SelectedSchool=null; return true; }
        if(School.Find(Route,index) is not {} school || !CanStudy(school))return false;
        SelectedSchool=school.Name;
        if(SchoolGoal==SelectedSchool)SchoolGoal=null;
        return true;
    }

    internal int TechniqueVariant(int id,bool segunda=true)
    {
        if(id==14)return DisciplineIndex+1;
        if(id is not (11 or 12))return 0;
        int index=SchoolIndex;
        return index>=0 ? School.Offset+index : id==12 ? ReleaseStyle.Index(this,segunda) : 0;
    }
}

// A school setup belongs to the caster, never the save. Only a confirmed primary
// hit can prepare it. Checking the exact target object avoids recycled world IDs.
internal readonly record struct SchoolCast(float Time, float Range, bool Air, bool Warded, float Health,
    float EnemyHealth, float Spirit, TrainingStats Stats)
{
    // Only chosen investments count. Permanent mastery can never spoil a build.
    internal int Armor => Math.Min(65,15*Stats.Points.Hakuda+2*Stats.Training.Hakuda);
    internal int StingScale => Math.Max(30,100-Armor-(Warded?35:0));
}

internal sealed class SchoolSequence
{
    internal const float Window=5;
    object? marked;
    School? prepared;
    float at, distance;
    bool counter, art;
    internal float Left(float now) => marked!=null && now>=at ? Math.Max(0,Window-(now-at)) : 0;
    internal string Cue(float now,SchoolCast current)
    {
        if(prepared==null || Left(now)<=0)return "";
        float elapsed=now-at;
        return prepared.Pattern switch
        {
            Pattern.Sting when current.Warded || current.Armor>=30 => $"Sting suppressed · {current.StingScale}% power",
            Pattern.Sting => "Hit marked foe again",
            Pattern.Blitz when elapsed>2 => "Too late",
            Pattern.Blitz => $"Finish now · {2-elapsed:0.0}s",
            Pattern.Riposte when counter => "Counter landed · Finish now",
            Pattern.Weave when art => "Art landed · Finish now",
            Pattern.Trap when elapsed<1.5f => $"Wait {1.5f-elapsed:0.0}s",
            Pattern.Trap or Pattern.Echo => "Hit the marked foe",
            Pattern.Ambush => $"Change range by 4 m from {distance:0.#} m",
            _ => prepared.Condition
        };
    }
    internal bool Marked(object target,float now) => marked==target && Left(now)>0;
    internal void Clear() { marked=null; prepared=null; counter=art=false; }

    internal void Contact(object target,bool isCounter,bool coreArt)
    {
        if(prepared?.Pattern==Pattern.Sting && target!=marked)Clear();
        counter|=isCounter;
        art|=coreArt;
    }

    // Pure preview of the exact existing bonus predicate. The actual cast
    // still owns clearing the setup, marking, damage and reward.
    internal bool Qualifies(School school,object target,SchoolCast hit)
    {
        bool same=target==marked;
        bool ready=prepared==school && Left(hit.Time)>0;
        return ready && school.Pattern switch
        {
            Pattern.Sting => same && !hit.Warded && hit.Armor<30,
            Pattern.Pursuit => hit.Air,
            Pattern.Duel => hit.Range<=4,
            Pattern.Barrage => hit.Range>=8,
            Pattern.Ambush => Math.Abs(hit.Range-distance)>=4,
            Pattern.Riposte => counter,
            Pattern.Rampart => hit.Warded,
            Pattern.Devour => hit.Health<.8f,
            Pattern.Weave => art,
            Pattern.Trap => same && hit.Time-at>=1.5f,
            Pattern.Blitz => hit.Time-at<=2,
            Pattern.Reap => hit.EnemyHealth<=.5f,
            Pattern.Echo => same,
            Pattern.Siphon => hit.Spirit<=40,
            Pattern.Rescue => hit.Warded || hit.Health<.8f,
            Pattern.Siege => !hit.Air && hit.Range>=6,
            _ => false
        };
    }

    internal string Missing(School school,object target,SchoolCast hit)
    {
        if(prepared!=school || Left(hit.Time)<=0)return "Setup expired";
        if(Qualifies(school,target,hit))return "";
        bool same=target==marked;
        float elapsed=hit.Time-at;
        return school.Pattern switch
        {
            Pattern.Sting when !same => "Target marked foe",
            Pattern.Sting when hit.Warded => "Ward blocks link",
            Pattern.Sting => "Armor blocks link",
            Pattern.Pursuit => "Get airborne",
            Pattern.Duel => $"Within 4 m · now {hit.Range:0.#}",
            Pattern.Barrage => $"At least 8 m · now {hit.Range:0.#}",
            Pattern.Ambush => $"Change range 4 m · Δ {Math.Abs(hit.Range-distance):0.#}",
            Pattern.Riposte => "Land a counter",
            Pattern.Rampart => "Gain a ward",
            Pattern.Devour => "Below 80% HP",
            Pattern.Weave => "Land a damaging core art",
            Pattern.Trap when !same => "Target marked foe",
            Pattern.Trap => $"Wait {Math.Max(.1,Math.Ceiling(Math.Max(0,1.5f-elapsed)*10-.0001)/10):0.0}s",
            Pattern.Blitz => "Link window missed",
            Pattern.Reap => "Foe at half HP or less",
            Pattern.Echo => "Target marked foe",
            Pattern.Siphon => "Reduce SP after cast to 40",
            Pattern.Rescue => "Ward or below 80% HP",
            Pattern.Siege when hit.Air => "Land on ground",
            Pattern.Siege => $"At least 6 m · now {hit.Range:0.#}",
            _ => school.Condition
        };
    }

    internal int Cast(School school,int id,object target,SchoolCast hit)
    {
        bool qualifies=Qualifies(school,target,hit);
        Clear();
        if(id==11)
        {
            if(qualifies && school.Pattern==Pattern.Sting)return 20;
            marked=target;
            prepared=school;
            distance=hit.Range;
            at=hit.Time;
            return 0;
        }
        return qualifies ? school.Bonus : 0;
    }

    internal static int Damage(School school,int id,int basis,SchoolCast hit,int bonus)
    {
        var move=id==11 ? school.Starter : school.Finale;
        int scale=school.Pattern==Pattern.Sting ? hit.StingScale : 100;
        return Math.Max(1,(int)(((long)move.Damage(basis)*scale*(100+bonus)+5000)/10000));
    }
}

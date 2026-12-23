using System;
using System.Text.Json.Serialization;

namespace Adventure;

// Explicit save values. Only one optional talent can be active beside the racial and V perks.
internal enum Talent { None=0, Resolve=1, Mercy=2, Edge=3, Archive=4, Patrol=5, Crane=6, Seal=7, Feather=8, Companion=9, Calling=10 }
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
        new("Calling","Complete your race mastery goal in the story","A release technique restores 12 SP.",j=>j.StoryMastery)
    ];
}

public sealed partial class Journey
{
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
    internal Journey.ArtPerk Trigger(Journey j,float now,ReleaseHit hit,bool live)
    {
        if(!live || !float.IsFinite(now) || now<ready)return default;
        Journey.ArtPerk perk=j.ActiveTalent switch
        {
            Talent.Resolve when hit.Ground && hit.Finish => new(Spirit:6),
            Talent.Mercy when hit.Basic && hit.Counter => new(Heal:(j.BaseHp*3+50)/100),
            Talent.Edge when hit.Linked && hit.Slot is 1 or 2 or 4 => new(Step:true),
            Talent.Archive when hit.Slot==2 => new(Ward:1.5f),
            Talent.Patrol when hit.Air && hit.Finish && j.Unlocked(4) => new(Slot:4,Seconds:2),
            Talent.Crane when hit.Slot==11 => new(Slot:2,Seconds:1),
            Talent.Seal when hit.Slot==12 => new(Heal:(j.BaseHp*4+50)/100),
            Talent.Feather when hit.Slot>=5 && !hit.Guarded && hit.Range>=8 => new(Step:true),
            Talent.Companion when hit.Slot is >=5 and <=10 && j.Companion!=0 => new(Spirit:8),
            Talent.Calling when hit.Slot==12 => new(Spirit:12),
            _ => default
        };
        if(perk!=default)ready=now+Delay;
        return perk;
    }
}

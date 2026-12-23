using System;

namespace Adventure;

internal enum ReleaseBenefit { Spirit, Heal, Ward, Sweep, Ultimate, Defensive }

internal readonly record struct ReleaseHit(int Slot,int Step,bool Air,bool Counter,bool Linked,
    float Range,bool Guarded)
{
    public bool Basic => Slot==0;
    public bool Finish => Basic && Step==3;
    public bool Ground => Basic && !Air;
}

// These triggers depend only on the player's confirmed primary hit. Boss
// immunity to displacement never prevents a chain or counter from qualifying.
internal sealed record ReleaseStyle(string Name, Discipline Stat, string Cue, ReleaseBenefit Benefit,
    Func<ReleaseHit,bool> Matches)
{
    static readonly ReleaseStyle[] Bellflower =
    [
        new("Bellflower · Draw",Discipline.Zanjutsu,"Ground combo opener",ReleaseBenefit.Spirit,
            h=>h.Ground && h.Step==1),
        new("Bellflower · Cadence",Discipline.Arts,"Link Wind Cut from a strike",ReleaseBenefit.Sweep,
            h=>h.Slot==1 && h.Linked),
        new("Bellflower · Guard",Discipline.Zanjutsu,"Ground finisher",ReleaseBenefit.Ward,
            h=>h.Ground && h.Finish),
        new("Bellflower · Riposte",Discipline.Hakuda,"Land a counter",ReleaseBenefit.Ultimate,
            h=>h.Basic && h.Counter)
    ];

    static readonly ReleaseStyle[] Storm =
    [
        new("Anchor",Discipline.Zanjutsu,"Ground combo opener",ReleaseBenefit.Sweep,
            h=>h.Ground && h.Step==1),
        new("Horizon",Discipline.Arts,"Star Arrow at 10 m+",ReleaseBenefit.Ultimate,
            h=>h.Slot==1 && h.Range>=10),
        new("Tithe",Discipline.Hakuda,"Arrow Rain within 6 m",ReleaseBenefit.Ward,
            h=>h.Slot==2 && h.Range<=6),
        new("Echo",Discipline.Hoho,"Air finisher",ReleaseBenefit.Spirit,
            h=>h.Air && h.Finish)
    ];

    static readonly ReleaseStyle[] Hunt =
    [
        new("Hollow · Claws",Discipline.Hakuda,"Claw hit within 3 m",ReleaseBenefit.Spirit,
            h=>h.Basic && h.Range<=3),
        new("Gillian · Hide",Discipline.Hakuda,"Land Rend",ReleaseBenefit.Ward,
            h=>h.Slot==2),
        new("Adjuchas · Pursuit",Discipline.Hoho,"Air claw hit",ReleaseBenefit.Sweep,
            h=>h.Basic && h.Air),
        new("Vasto Lorde · Ambush",Discipline.Arts,"Fang Shot from 6 m+",ReleaseBenefit.Ultimate,
            h=>h.Slot==1 && h.Range>=6)
    ];

    static readonly ReleaseStyle[] Link =
    [
        new("Bracelet",Discipline.Hakuda,"Punch during a ward",ReleaseBenefit.Heal,
            h=>h.Basic && h.Guarded),
        new("Watch",Discipline.Arts,"Link Pulse Reel from a punch",ReleaseBenefit.Ultimate,
            h=>h.Slot==2 && h.Linked),
        new("Wings",Discipline.Hoho,"Air combo opener",ReleaseBenefit.Sweep,
            h=>h.Basic && h.Air && h.Step==1)
    ];

    static readonly ReleaseStyle[] Mask =
    [
        new("Halcón",Discipline.Hoho,"Air sword hit",ReleaseBenefit.Spirit,
            h=>h.Basic && h.Air),
        new("Escorpión",Discipline.Arts,"Bala at 6 m+",ReleaseBenefit.Sweep,
            h=>h.Slot==1 && h.Range>=6),
        new("Toro",Discipline.Hakuda,"Sword hit during a ward",ReleaseBenefit.Defensive,
            h=>h.Basic && h.Guarded),
        new("Segunda · Halcón",Discipline.Hoho,"Air finisher",ReleaseBenefit.Ultimate,
            h=>h.Air && h.Finish),
        new("Segunda · Escorpión",Discipline.Arts,"Link Bala from a sword hit",ReleaseBenefit.Ultimate,
            h=>h.Slot==1 && h.Linked),
        new("Segunda · Toro",Discipline.Zanjutsu,"Ground finisher during a ward",ReleaseBenefit.Heal,
            h=>h.Ground && h.Finish && h.Guarded)
    ];

    internal static int Index(Journey j,bool segunda=true) => j.Route switch
    {
        1=>j.SpiritBond,
        2=>Math.Max(0,(int)j.CurrentSchrift-1),
        3=>j.HollowStage,
        4=>(int)j.Treasure,
        5=>(int)j.Aspect+(segunda && j.SegundaEtapa?3:0),
        _=>0
    };

    internal static ReleaseStyle For(Journey j,bool segunda=true) => j.ActiveSchool?.Style ?? At(j.Route,Index(j,segunda));
    internal static ReleaseStyle At(int route,int index) => route switch
    {
        1=>Bellflower[index],
        2=>Storm[index],
        3=>Hunt[index],
        4=>Link[index],
        5=>Mask[index],
        _=>Bellflower[0]
    };

    internal int Points(Journey j) => 8+2*j.ActiveBuild[Stat]+j.Rank(Stat);

    // A higher-slot cooldown perk always has a useful fallback before level 6.
    internal ReleaseReward Reward(Journey j)
    {
        int value=Points(j);
        int art=Benefit switch
        {
            ReleaseBenefit.Ultimate when j.Unlocked(4)=>4,
            ReleaseBenefit.Defensive when j.Unlocked(3)=>3,
            ReleaseBenefit.Sweep=>2,
            _=>0
        };
        if(art!=0)return new(Art:art,Seconds:value*.1f);
        return Benefit switch
        {
            ReleaseBenefit.Heal=>new(Heal:Math.Max(value/2,(value*j.BaseHp+500)/1000)),
            ReleaseBenefit.Ward=>new(Ward:value*.1f),
            _=>new(Spirit:value)
        };
    }
}

internal readonly record struct ReleaseReward(int Spirit=0,int Heal=0,float Ward=0,int Art=0,float Seconds=0)
{
    // Do not spend a proc on a ready art, a stronger ward or a full bar.
    internal bool CanGrant(float[] cooldowns, float lifeLost, float spiritSpent, float ward) =>
        Art!=0 ? cooldowns[Art-1]>0 : Heal!=0 ? lifeLost>0 : Ward>0 ? Ward>ward : Spirit>0 && spiritSpent>0;

    internal string Text(Journey j) => Art!=0?$"{j.Skill(Art)} −{Seconds:0.#} s":
        Heal!=0?$"+{Heal} HP":Ward>0?$"Ward {Ward:0.#} s":$"+{Spirit} SP";
}

internal sealed class ReleaseStyleProgress
{
    internal const float Delay=2.5f;
    float ready;
    internal ReleaseReward Apply(Journey j, bool released, float now, ReleaseHit hit,bool segunda=true)
    {
        if (!released || !j.ReleaseUnlocked || !float.IsFinite(now) || now<ready ||
            !float.IsFinite(hit.Range) || hit.Range<0) return default;
        var style=ReleaseStyle.For(j,segunda);
        if (!style.Matches(hit)) return default;
        ready=now+Delay;
        return style.Reward(j);
    }
}

public sealed partial class Journey
{
    internal string ReleasePreview(int index)
    {
        var variant=ReleaseStyle.At(Route,index);
        var skill=Technique.Get(12,Route,index);
        return $"V   /   {variant.Stat}   ·   {skill.Name}   ·   {variant.Cue}";
    }
    public Discipline AttackStat(Discipline ordinary,bool released,bool segunda=true) => released && ReleaseUnlocked ? ReleaseStyle.For(this,segunda).Stat : ordinary;
    public Discipline ReleaseStat => ReleaseStyle.For(this).Stat;

    // ReleaseStat remains the established default/final-stage API. These
    // presentation helpers explicitly distinguish the actual first and
    // second V paths, especially the Toro origin's different disciplines.
    internal (Discipline First,Discipline Second,bool Split) ReleaseBuildStages()
    {
        var first=ReleaseStyle.For(this,false).Stat;
        var second=ReleaseStyle.For(this,true).Stat;
        return (first,second,Route==5 && SegundaEtapa && first!=second);
    }

    internal string ReleaseBuildCaption(TrainingStats stats,TrainingStats? equipped=null)
    {
        var stages=ReleaseBuildStages();
        string Bonus(Discipline d)=>equipped is {} before
            ? $"{d} +{before.Bonus(d)}% → +{stats.Bonus(d)}%"
            : $"{d} +{stats.Bonus(d)}%";
        if(!ReleaseUnlocked)return "Release locked · "+Bonus(stages.First);
        return stages.Split
            ? "Resurrección "+Bonus(stages.First)+" · Segunda "+Bonus(stages.Second)
            : ReleaseStyleName+" / "+Bonus(stages.First);
    }

    public string ReleaseStyleName => Route==0?"":ActiveSchool?.Title??ReleaseStyle.For(this).Name;
    public string ReleaseStyleGuide
    {
        get
        {
            if(Route==0)return "";
            var style=ReleaseStyle.For(this);
            var reward=style.Reward(this);
            var stats=Stats;
            if(ReleaseBuildStages().Split)
            {
                string Phase(string name,ReleaseStyle form)=>
                    $"{name}: all attacks use {form.Stat} (+{stats.Bonus(form.Stat)}%). "+
                    $"{form.Cue} → {form.Reward(this).Text(this)} every {ReleaseStyleProgress.Delay} s. "+
                    $"Perk strength {form.Points(this)}.";
                return ArrancarTitle+"\n"+Phase("First V · Resurrección",ReleaseStyle.For(this,false))+
                    "\n"+Phase("Second V · Segunda Etapa",ReleaseStyle.For(this,true))+
                    "\nB · Focus adds 6% per point; live mastery adds 2% per rank. "+
                    "Training adds damage to its discipline. Perk strength: 8 base, +2 per focus, +1 per rank.";
            }
            string training=TrainingBudget==0?"":$" Your training plan adds +{stats.TrainingBonus(style.Stat)}% to damage.";
            string train=style.Stat switch
            {
                Discipline.Zanjutsu=>"land ground strikes",
                Discipline.Hoho=>"land air strikes or dodge perfectly",
                Discipline.Hakuda=>"block, parry or counter",
                _=>"hit with offensive arts"
            };
            return $"{ReleaseStyleName}   /   {style.Stat}   ·   {ActiveBuild[style.Stat]} focus, rank {Rank(style.Stat)}\n"+
                $"During release (V), all attacks use your {style.Stat} bonus (+{stats.Bonus(style.Stat)}%) in place of their usual discipline. "+
                $"Use B to assign focus (+6% each) or {train} against live foes (+2% per rank).{training}\n"+
                $"{style.Cue} → {reward.Text(this)} once every {ReleaseStyleProgress.Delay} s. "+
                $"Perk strength {style.Points(this)} (8 base, +2 per focus, +1 per rank). "+
                (reward.Art!=0?"Each point cuts 0.1 s of cooldown.":reward.Heal!=0?"Each point heals 0.1% of base HP, with a minimum of 1 HP per 2 points.":
                    reward.Ward>0?"Each point adds 0.1 s of ward.":"Each point restores 1 SP.");
        }
    }
}

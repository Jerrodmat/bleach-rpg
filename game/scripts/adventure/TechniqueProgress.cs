using System;

namespace Adventure;

// Shape is also the animation and hit reaction to use. A shot or wave never
// counts as a use of a core art, even when it shares that art's animation.
internal enum TechniqueShape { Self, Shot, Wave }

internal readonly record struct Technique(string Name, int Cost, float Cooldown, TechniqueShape Shape = default,
    int Range = 0, int Percent = 0, int Heal = 0, int Spirit = 0, float Ward = 0, bool Step = false, int LifeCost = 0)
{
    public bool Attack => Shape != TechniqueShape.Self;
    public int Damage(int basis) => (Percent*basis+50)/100;
    public bool Affordable(float hp,float sp) => hp>LifeCost && sp>=Cost && (LifeCost==0 || sp<100);
    public Technique AtHealth(int baseHp) => this with
    {
        Heal=Math.Max(Heal,(Heal*baseHp+150)/300),
        LifeCost=Math.Max(LifeCost,(LifeCost*baseHp+150)/300)
    };

    public string Guide
    {
        get
        {
            string effect = Shape switch
            {
                TechniqueShape.Wave => $"Hit all within {Range} m for {Percent}% power",
                TechniqueShape.Shot => $"Hit one within {Range} m for {Percent}% power",
                _ when Step => "Dodge now, even while step recharges",
                _ when LifeCost>0 => $"Spend {LifeCost} HP for {Spirit} SP",
                _ when Heal>0 && Ward==0 => "Mend",
                _ => "Brace"
            };
            if (Ward>0) effect+=$" · halve damage for {Ward:0.#} s";
            if (Heal>0) effect+=$" · heal {Heal} HP";
            if (Spirit>0 && LifeCost==0) effect+=$" · recover {Spirit} SP";
            if (Step && Attack) effect+=" · refresh step";
            return $"{Cost} SP · {Cooldown:0.#} s cooldown · {effect}";
        }
    }

    public string AreaGuide(Area area)
    {
        string effect=$"{SchoolPlay.Description(area)} · {Range} m · {Percent}% power";
        if(Ward>0)effect+=$" · {Ward:0.#} s ward";
        if(Heal>0)effect+=$" · +{Heal} HP";
        if(Spirit>0)effect+=$" · +{Spirit} SP";
        if(Step)effect+=" · refresh step";
        return $"{Cost} SP · {Cooldown:0.#} s cooldown · {effect}";
    }

    static Technique Shot(string name,int cost,float cooldown,int range,int percent) =>
        new(name,cost,cooldown,TechniqueShape.Shot,range,percent);
    static Technique Wave(string name,int cost,float cooldown,int radius,int percent) =>
        new(name,cost,cooldown,TechniqueShape.Wave,radius,percent);

    static readonly Technique[] Racial =
    [
        Wave("Crosscut",16,6,5,185) with { Step=true },
        Shot("Starfall",19,7,20,310),
        Shot("Gnaw",15,7,4,245) with { Heal=18 },
        Wave("Backbeat",18,8,6,160) with { Ward=2 },
        Shot("Spiral Fang",18,6,12,265) with { Step=true }
    ];

    // Ordered by the same release styles as the V passive.
    static readonly Technique[][] Releases =
    [
        [
            Shot("First Petal",18,4,7,300) with { Spirit=12 },
            Wave("Peal",22,5,6,285),
            Wave("Still Garden",22,6,4,245) with { Ward=3 },
            Shot("Last Word",20,5,5,400) with { Step=true }
        ],
        [
            Wave("Mooring",21,5,5,295) with { Ward=1 },
            Shot("Sunline",25,6,20,420),
            Wave("Silver Tax",24,6,6,230) with { Ward=2, Spirit=10 },
            Shot("Afterlight",20,4,16,280) with { Step=true, Spirit=8 }
        ],
        [
            Shot("Blood Scent",18,4,4,325) with { Heal=13 },
            Wave("Iron Maw",24,6,5,255) with { Ward=3 },
            Wave("Pack Rush",21,5,6,270) with { Step=true },
            Shot("Blindside",22,5,18,365) with { Heal=10 }
        ],
        [
            Wave("Heartstring",22,6,4,260) with { Heal=25 },
            Shot("Overtime",25,6,15,350) with { Ward=2 },
            Wave("Updraft",20,4,5,245) with { Step=true, Spirit=7 }
        ],
        [
            Shot("Sky Hook",17,4,13,305) with { Step=true },
            Shot("Venom Lance",20,5,20,340) with { Spirit=10 },
            Wave("Horn Guard",22,6,5,265) with { Ward=2 },
            Shot("Solar Dive",21,5,15,385) with { Step=true },
            Shot("Twin Stings",24,6,20,405) with { Spirit=12 },
            Wave("Stampede",24,6,6,285) with { Heal=20 }
        ]
    ];

    public static Technique Get(int id,int route,int style=0) => id switch
    {
        5 => new("Skip Step",8,5,Step:true),
        6 => new("Raincoat",14,10,Ward:3),
        7 => Shot("Ink Needle",14,5,18,235),
        8 => Wave("Temple Drum",19,7,6,195) with { Spirit=7 },
        9 => new("Blood Price",0,12,Spirit:40,LifeCost:16),
        10 => Wave("Dune Maw",23,8,4,245) with { Heal=15 },
        11 or 12 when style>=School.Offset => School.Find(route,style-School.Offset) is {} school
            ? id==11 ? school.Starter : school.Finale : default,
        11 when route is >=1 and <=5 => Racial[route-1],
        12 when route is >=1 and <=5 && (uint)style<Releases[route-1].Length => Releases[route-1][style],
        13 => Wave("Toll Reversal",26,12,6,230) with { Ward=2, Step=true },
        14 when style>0 => Journey.FindDiscipline(route,style-1)?.Move ?? default,
        _ => default
    };
}

public sealed partial class Journey
{
    internal Technique TechniqueFor(int id,bool segunda=true)
    {
        var art=Technique.Get(id,Route,TechniqueVariant(id,segunda)).AtHealth(BaseHp);
        if(Route==1 && SchoolSignatureTitles.Name(ActiveSchool?.Name,id,false) is {} title)
            return art with { Name=title };
        return art;
    }

    public string TechniqueName(int id) => TechniqueFor(id).Name ?? (id==14?"Discipline":id==12?"Release art":id==11?"Awakened art":"");

    public string TechniqueGuide(int id)
    {
        var art=TechniqueFor(id);
        if(id==14)return ActiveDiscipline is {} skill ? DisciplineGuide(skill) :
            "Select a race technique in Schools & perks. This slot keeps its key when you change techniques.";
        if(id is 11 or 12 && ActiveSchool is {} school)
            return (id==11 ? "" : "During release (V) · ")+school.Stat+" · "+art.AreaGuide(school.Play.AreaFor(id))+
                (id==11 ? "\n"+school.Play.Guide : "");
        if (art.Name==null) return id is 11 or 12 ? "Choose an origin to see this art." : "";
        if(id==12 && ReleaseBuildStages().Split)
        {
            var stages=ReleaseBuildStages();
            var first=TechniqueFor(12,false);
            return $"First V · {first.Name} ({stages.First}) · {first.Guide}\n"+
                $"Second V · {art.Name} ({stages.Second}) · {art.Guide}";
        }
        return id==12 ? $"During release (V) · {ReleaseStat} · {art.Guide}" : art.Guide;
    }
}

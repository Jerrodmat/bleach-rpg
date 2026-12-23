using System;

namespace Adventure;

// Move names are save keys. Indices are used by party strike reports.
internal sealed record DisciplineArt(string Name,string Source,Motif Motif,Technique Move,
    Func<Journey,bool> Learned,float Bind=0,int MinLevel=1,int MinCleared=0)
{
    readonly record struct Gate(string Cue,Func<Journey,bool> Test,int MinLevel=1,int MinCleared=0);
    static readonly Gate Start=new("Awaken",_=>true);
    static readonly Gate Trial=new("Origin trial",j=>j.OriginComplete);
    static Gate Rank(Discipline stat,int rank)=>new($"{stat} rank {rank}",j=>j.Rank(stat)>=rank);
    static Gate Level(int n)=>new($"Lv {n}",j=>j.Level>=n,MinLevel:n);
    static Gate Clear(int n)=>new(n switch { 1=>"Tollkeeper", 2=>"Warden", _=>"Bone Choir" },j=>j.Cleared>=n,MinCleared:n);
    static Gate Keeper(Keepsake k)=>new($"{k} bond 5",j=>j.Attunement(k)>=Journey.AttunementGoal);
    static Gate Letter(Schrift s)=>new($"Learn {s}",j=>j.SchriftCount(s)==SchriftBook.Goal);
    static Gate Memory(Journey.Memory m)=>new($"{m} memory",j=>(j.Memories&m)!=0);
    static Gate Hunt(int n)=>new(n switch { 1=>"Gillian",2=>"Adjuchas",_=>"Vasto Lorde" },j=>j.HollowStage>=n,
        MinCleared:n==3?3:n==2?1:0);
    static Gate Bond(int n)=>new($"Bellflower {n}",j=>j.SpiritBond>=n,MinCleared:n==3?2:0);
    static Gate Arts(int n)=>Rank(Discipline.Arts,n);
    static Gate Fist(int n)=>Rank(Discipline.Hakuda,n);
    static Gate Step(int n)=>Rank(Discipline.Hoho,n);
    static Gate Blade(int n)=>Rank(Discipline.Zanjutsu,n);

    static DisciplineArt Art(string source,Motif motif,Gate gate,Technique move,float bind=0) =>
        new(move.Name,$"{source} · {gate.Cue}",motif,move,gate.Test,bind,gate.MinLevel,gate.MinCleared);

    static DisciplineArt[] For(int route,params DisciplineArt[] arts) =>
        Array.ConvertAll(arts,a=>a with { Learned=j=>j.Route==route && j.Awakened && a.Learned(j) });

    static Technique Shot(string name,int sp,int cd,int range,int power,int heal=0,int spirit=0,
        float ward=0,bool step=false)=>new(name,sp,cd,TechniqueShape.Shot,range,power,heal,spirit,ward,step);
    static Technique Wave(string name,int sp,int cd,int range,int power,int heal=0,int spirit=0,
        float ward=0,bool step=false)=>new(name,sp,cd,TechniqueShape.Wave,range,power,heal,spirit,ward,step);
    static Technique Self(string name,int sp,int cd,int heal=0,float ward=0,bool step=false)=>
        new(name,sp,cd,Heal:heal,Ward:ward,Step:step);

    internal static readonly DisciplineArt[][] Routes =
    [
        [],
        For(1,
            Art("Hadō 1",Motif.Tide,Start,Shot("Air Palm",7,3,10,115)),
            Art("Hadō 4",Motif.Storm,Arts(1),Shot("Pale Spark",10,4,18,165)),
            Art("Hadō 11",Motif.Storm,Blade(2),Wave("Live Wire",12,5,4,145),.4f),
            Art("Hadō 31",Motif.Flame,Level(4),Shot("Red Orb",14,5,15,220)),
            Art("Hadō 32",Motif.Flame,Arts(2),Wave("Amber Halo",15,5,5,165)),
            Art("Hadō 33",Motif.Flame,Trial,Shot("Blue Ember",18,6,20,255)),
            Art("Hadō 54",Motif.Shadow,Arts(3),Shot("White Fire",22,7,12,295)),
            Art("Hadō 58",Motif.Wing,Step(3),Wave("Orchid Gale",19,7,6,170,step:true)),
            Art("Hadō 63",Motif.Storm,Clear(1),Shot("Tiger Roar",21,6,16,275)),
            Art("Hadō 73",Motif.Frost,Arts(4),Shot("Twin Aurora",25,8,20,315)),
            Art("Hadō 78",Motif.Shadow,Blade(4),Shot("Severing Arc",19,6,9,275,step:true)),
            Art("Hadō 88",Motif.Storm,Clear(2),Shot("Thunder Rail",29,9,20,365)),
            Art("Hadō 90",Motif.Shadow,Arts(5),Shot("Black Vault",31,10,14,315),1.1f),
            Art("Hadō 91",Motif.Needle,Bond(3),Shot("Spear Choir",30,9,15,375)),
            Art("Hadō 96",Motif.Flame,Level(16),Wave("Ash Offering",44,14,5,335)),
            Art("Hadō 99",Motif.Fang,Clear(3),Wave("Dragon Host",42,14,6,305),.4f),

            Art("Bakudō 1",Motif.Chain,Start,Shot("Wrist Knot",9,5,6,85),1.1f),
            Art("Bakudō 4",Motif.Chain,Arts(1),Shot("Sun Rope",11,5,15,105),.8f),
            Art("Bakudō 8",Motif.Glass,Fist(1),Self("Rebuff",10,7,ward:1.8f)),
            Art("Bakudō 9 · Geki",Motif.Flame,Trial,Shot("Red Still",13,6,12,120),1.3f),
            Art("Bakudō 9 · Hōrin",Motif.Tide,Level(5),Wave("Cinder Knot",15,7,4,130),.9f),
            Art("Bakudō 21",Motif.Shadow,Step(1),Self("Smoke Screen",9,6,step:true)),
            Art("Bakudō 26",Motif.Wing,Step(2),Self("Veil Step",15,9,ward:1.5f,step:true)),
            Art("Bakudō 30",Motif.Needle,Arts(2),Shot("Triple Pin",14,7,17,145),1.1f),
            Art("Bakudō 37",Motif.Glass,Bond(1),Self("Hanging Net",16,10,ward:3.3f)),
            Art("Bakudō 39",Motif.Star,Fist(2),Wave("Round Mirror",18,8,4,140,ward:1.8f)),
            Art("Bakudō 61",Motif.Star,Clear(1),Shot("Six Rays",18,8,14,155),1.7f),
            Art("Bakudō 62",Motif.Needle,Arts(3),Wave("Rod Garden",19,8,5,155),.9f),
            Art("Bakudō 63",Motif.Chain,Blade(3),Shot("Lock Chain",17,7,11,160),1.4f),
            Art("Bakudō 73",Motif.Glass,Bond(2),Wave("Prism Hold",21,9,4,150,ward:1.3f),1.1f),
            Art("Bakudō 75",Motif.Bone,Clear(2),Shot("Five Pillars",23,9,13,220),1.6f),
            Art("Bakudō 79",Motif.Thorn,Arts(4),Wave("Nine Nails",24,10,6,175),1.2f),
            Art("Bakudō 81",Motif.Rift,Fist(4),Self("Empty Wall",27,15,ward:5)),
            Art("Bakudō 99",Motif.Chain,Clear(3),Shot("Final Shroud",31,13,13,235),2),
            Art("Kaidō · self heal",Motif.Tide,Arts(2),Self("Clear Water",17,10,heal:22)),
            Art("Kaidō · heal",Motif.Petal,Level(8),Self("Spring Salve",29,15,heal:32,ward:2)),
            Art("Shunkō",Motif.Storm,Fist(3),Wave("Flash Mantle",21,7,4,210,step:true)),
            Art("Ikkotsu",Motif.Bone,Fist(2),Shot("One Knuckle",14,5,3,235)),
            Art("Sōkotsu",Motif.Bone,Fist(5),Shot("Twin Knuckle",24,8,3,360)),
            Art("Senka",Motif.Needle,Step(4),Shot("Cross Nerve",17,7,5,170,step:true),.8f),
            Art("Utsusemi",Motif.Petal,Step(5),Self("Shed Silk",18,10,ward:2,step:true)),
            Art("Kendo",Motif.Shadow,Blade(5),Wave("Two Hands",24,8,4,265)),
            Art("Kidō 12 · Fushibi",Motif.Flame,Arts(2),Wave("Fuse Net",16,7,4,165),.7f),
            Art("Hadō 57",Motif.Bone,Level(7),Wave("Stone Rain",20,7,6,190),.4f)),
        For(2,
            Art("Heilig Pfeil",Motif.Star,Start,Shot("Silver Dart",8,3,19,125)),
            Art("Hirenkyaku",Motif.Wing,Step(1),Self("Reishi Glide",9,6,step:true)),
            Art("Heilig Bogen",Motif.Needle,Arts(1),Shot("Drawn Bow",14,5,20,210)),
            Art("Blut Vene",Motif.Frost,Fist(2),Self("Blue Vein",21,12,ward:4)),
            Art("Blut Arterie",Motif.Flame,Blade(2),Shot("Scarlet Rush",17,5,4,260)),
            Art("Gintō · Heizen",Motif.Glass,Arts(2),Shot("Silver Shear",16,5,13,225)),
            Art("Gintō · Gritz",Motif.Chain,Trial,Shot("Vial Cage",15,7,12,135),1.4f),
            Art("Gintō · Wolke",Motif.Tide,Level(5),Self("Cloud Pad",16,9,ward:1.7f,step:true)),
            Art("Seele Schneider",Motif.Rift,Blade(3),Shot("Soul Saw",16,6,5,230,spirit:8)),
            Art("Licht Regen",Motif.Star,Letter(Schrift.Horizon),Wave("Silver Rain",21,7,6,205)),
            Art("Sprenger",Motif.Star,Clear(1),Wave("Five Corners",26,9,5,255),.6f),
            Art("Ransōtengai · heal",Motif.Chain,Letter(Schrift.Echo),Self("Thread Walker",20,12,heal:19,step:true)),
            Art("Sklaverei",Motif.Wing,Letter(Schrift.Tithe),Wave("Light Harvest",19,8,5,155,spirit:25)),
            Art("Schatten Bereich",Motif.Shadow,Step(4),Shot("Shade Gate",17,6,16,195,step:true)),
            Art("Medallion",Motif.Bell,Arts(4),Shot("Stolen Seal",22,9,16,180,spirit:12),1.2f),
            Art("Sankt Zwinger",Motif.Star,Clear(2),Wave("Choir Fence",28,11,5,195,ward:2),1),
            Art("Sankt Altar",Motif.Glass,Arts(5),Shot("Empty Altar",24,9,15,255,spirit:22)),
            Art("Vollständig",Motif.Wing,new("Earn wings and reach Lv 12",j=>j.VollstandigUnlocked && j.Level>=12,MinLevel:12,MinCleared:2),Shot("Wing Spear",25,8,19,285,step:true)),
            Art("Letzt Stil",Motif.Star,new("Final Form and Bone Choir",j=>j.FinalFormUnlocked && j.Cleared>=3,MinCleared:3),Shot("Last Glove",44,15,20,415)),
            Art("Auswählen · heal",Motif.Star,Level(18),Wave("Light Tithe",34,14,6,215,heal:21,spirit:10))),
        For(3,
            Art("Soul devour",Motif.Fang,Start,Shot("First Hunger",11,5,4,165,heal:9)),
            Art("Acid spit",Motif.Thorn,Arts(1),Shot("Bitter Spit",10,4,13,165)),
            Art("Tongue lash",Motif.Chain,Blade(1),Shot("Barbed Reach",12,5,8,130),.8f),
            Art("Lure",Motif.Shadow,Step(1),Shot("Bait Hook",13,6,12,125,step:true),.5f),
            Art("Sonic detonation",Motif.Bell,Trial,Wave("Brood Call",16,6,5,180)),
            Art("Parasitic seed",Motif.Thorn,Arts(2),Shot("Numbing Seed",15,7,14,145),1.2f),
            Art("Weapon break",Motif.Bone,Fist(2),Shot("Sword Snag",15,6,4,175,ward:1),.6f),
            Art("Regeneration · heal",Motif.Fang,Hunt(1),Self("Knit Flesh",22,12,heal:30)),
            Art("Gillian Cero",Motif.Rift,Hunt(1),Shot("Choir Ray",23,7,20,300)),
            Art("Menos stomp",Motif.Bone,Blade(3),Wave("Giant Step",20,7,5,185),.7f),
            Art("Negación",Motif.Star,Clear(1),Self("Gold Refuge",23,13,ward:4.3f)),
            Art("Garganta",Motif.Rift,Step(3),Self("Gap Slip",14,9,ward:1.4f,step:true)),
            Art("Sand body",Motif.Bone,Fist(3),Wave("Dust Feast",21,9,4,175,heal:16)),
            Art("Swarm",Motif.Fang,Clear(2),Wave("Brood Flood",24,8,6,235)),
            Art("Pursuit",Motif.Wing,Hunt(2),Shot("Pack Bound",17,6,7,225,step:true)),
            Art("Possession",Motif.Chain,Arts(4),Shot("Nerve Thief",20,8,10,175,spirit:13),1.3f),
            Art("Dual cleave",Motif.Shadow,Blade(5),Wave("Pale Scissor",26,9,4,280)),
            Art("Predation",Motif.Fang,Hunt(3),Shot("Heart Hunt",31,10,5,345,heal:19))),
        For(4,
            Art("Object pull",Motif.Chain,Start,Shot("Loose Thread",10,5,12,145),.6f),
            Art("Bringer Light",Motif.Wing,Step(1),Self("Light Foot",8,5,step:true)),
            Art("Water soul",Motif.Tide,Arts(1),Wave("Rising Pool",13,5,4,140,spirit:6)),
            Art("Ground soul",Motif.Thorn,Blade(2),Wave("Stone Grip",16,7,5,135),1),
            Art("Air soul",Motif.Wing,Step(2),Shot("Air Tread",15,6,8,185,step:true)),
            Art("El Directo",Motif.Storm,Fist(2),Shot("Heavy Line",16,5,10,230)),
            Art("Right arm",Motif.Bone,Keeper(Keepsake.Bracelet),Self("Giant Guard",20,11,ward:3.8f)),
            Art("La Muerte",Motif.Fang,Fist(4),Shot("Grave Fist",24,8,3,355)),
            Art("Santen Kesshun",Motif.Glass,Trial,Self("Three Leaves",16,10,ward:3.2f)),
            Art("Sōten Kisshun · heal",Motif.Petal,Arts(3),Self("Two Blooms",23,12,heal:31)),
            Art("Koten Zanshun",Motif.Needle,Blade(3),Shot("One Thorn",18,6,17,255)),
            Art("Shiten Kōshun",Motif.Petal,Clear(1),Wave("Four Leaves",22,9,4,185,ward:2.2f)),
            Art("Cross of Scaffold",Motif.Shadow,Blade(4),Shot("Cross Theft",20,7,5,255,spirit:14)),
            Art("Book of the End",Motif.Rift,Keeper(Keepsake.Watch),Shot("Margin Note",17,7,11,165),1.5f),
            Art("Love Gun",Motif.Petal,Arts(2),Shot("Heart Lock",16,7,16,140),1.3f),
            Art("Invaders Must Die",Motif.Glass,Clear(2),Wave("Pixel Cell",23,9,6,175),1.1f),
            Art("Time Tells No Lies",Motif.Bell,Level(10),Shot("Clock Bomb",25,8,15,320)),
            Art("Dirty Boots",Motif.Thorn,Keeper(Keepsake.Wings),Wave("Silt Kick",18,6,4,185,step:true)),
            Art("Jackpot Knuckle",Motif.Star,Fist(5),Shot("Lucky Seven",19,6,3,285)),
            Art("Badge armor",Motif.Rift,Clear(3),Shot("Badge Flare",30,11,16,300,ward:2))),
        For(5,
            Art("Bala",Motif.Storm,Start,Shot("Red Volley",9,3,14,135)),
            Art("Sonído",Motif.Wing,Step(1),Self("Sound Slip",9,6,step:true)),
            Art("Pesquisa",Motif.Bell,Arts(1),Wave("Echo Sweep",12,6,6,110,spirit:13)),
            Art("Hierro",Motif.Bone,Fist(2),Self("Bone Plating",19,11,ward:3.6f)),
            Art("Cero",Motif.Rift,Trial,Shot("Ruby Flash",20,6,18,270)),
            Art("Cero Doble",Motif.Glass,Memory(Journey.Memory.Horn),Shot("Mirror Ray",21,8,14,235,ward:1.7f)),
            Art("Cero Metralleta",Motif.Storm,Memory(Journey.Memory.Sting),Shot("Rapid Fire",17,5,16,230)),
            Art("Gemelos Sonído",Motif.Shadow,Memory(Journey.Memory.Sky),Shot("Double Blur",15,6,6,195,step:true)),
            Art("Garganta",Motif.Rift,Step(3),Self("Rift Step",15,9,ward:1.6f,step:true)),
            Art("Caja Negación",Motif.Glass,Clear(1),Shot("Box of Night",20,9,13,170),1.8f),
            Art("High-speed heal",Motif.Tide,Fist(3),Self("Pale Stitch",24,12,heal:32)),
            Art("Gonzui",Motif.Fang,Arts(3),Wave("Soul Inhale",20,8,5,160,heal:13,spirit:10)),
            Art("Descorrer",Motif.Shadow,Blade(3),Wave("Split Veil",19,7,5,190,step:true)),
            Art("Cero Sincrético",Motif.Tide,Clear(2),Wave("Union Blast",27,10,6,260)),
            Art("Desgarrón",Motif.Fang,Blade(5),Wave("Ten Talons",23,8,4,255)),
            Art("Lanza del Relámpago",Motif.Storm,Arts(5),Shot("Volt Spear",32,10,20,380)),
            Art("Gran Rey Cero",Motif.Flame,Clear(3),Shot("Royal Lance",39,13,19,400)),
            Art("Cero Oscuras",Motif.Shadow,new("Segunda Etapa",j=>j.SegundaEtapa,MinCleared:3),Shot("Black Sun",43,14,17,420)))
    ];
}

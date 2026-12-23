using System.Text.Json.Serialization;

namespace Adventure;

// Zone geometry is shared by the local simulation, host target selection and map.
internal readonly record struct FieldSite(string Name,float X,float Z,float Radius)
{
    internal bool Contains(float x,float y,float z) =>
        MathF.Abs(y)<=8 && (x-X)*(x-X)+(z-Z)*(z-Z)<=Radius*Radius;
}

internal sealed record DistrictLife(FieldSite Haven,FieldSite Station,FieldSite Danger,
    string Keeper,string Worker,string Hunter,string Flanker,string Story,
    string Request,string Work,string Action,string Recovery,string Epilogue)
{
    internal static readonly DistrictLife[] All=[
        new(new("Iris tea garden",-92,92,6),new("Hilltop radio station",92,-164,5),new("East freight yard",348,-36,12),
            "Mio","Daichi","Wire Eater","Rail Hound","The last transmission",
            "Every night my radio picks up a boy calling for his father. The freight crew heard him too. Daichi can filter the static up on the hill.",
            "The emergency band is carrying two voices on the same frequency. One is a boy. The other sounds like a train braking, but the line is empty.",
            "Tune out the freight signal","Answer the boy on the radio",
            "His father came by before sunrise. I poured two cups and left them on the veranda. Both were empty when I came back."),
        new(new("Fourth Division Spring",-95,33,6),new("Rukongai Dye Wharf",35,-221,5),new("Iron Bell Dojo",95,33,12),
            "Suzu","Kinu","Bell Keeper","Blade Echo","A sleeve of indigo",
            "A recruit left one sleeve of his uniform here. Every time the iron bell rings the cloth tightens. The dyer beyond the north gate knows the stitch.",
            "Those stitches hold a memory. I can weave you a binding that softens the bell’s blow. Hold this end taut while I work.",
            "Weave the indigo binding","Free the recruit’s echo",
            "He came back with a torn sleeve and the worst excuse I’ve heard in fifty years. Tomorrow he starts his rounds again."),
        new(new("Moonwell",90,38,6),new("Broken Orrery",-38,166,5),new("Maw Basin",-90,38,12),
            "Nima","Vela","Maw Hunter","Bone Jackal","The missing moon",
            "The well reflects two moons. One sank into the mouth of the beast with our scout. Vela still keeps the old instrument turning south of here.",
            "The brass sight is full of grit. Turn the inner ring until the broken star meets the horizon. Its shadow will shelter you from the hungry sand.",
            "Align the broken star","Lift the scout’s moon shard",
            "One reflection again. Last night our scout came in from the dunes with sand in her hair and a song she’d forgotten she knew.")
    ];
    internal const int FirstGuard=14,LastGuard=15,CalmSeconds=75;
    internal static bool IsGuard(int id)=>id is FirstGuard or LastGuard;
    internal static bool IsContract(int id)=>id is >=11 and <=13;
}

internal readonly record struct FieldEffect(float Regen=1,float Incoming=1,float Healing=0,float Drain=0)
{
    internal static FieldEffect At(int realm,bool haven,bool danger,bool warded)
    {
        if(haven)return new(Regen:2,Healing:8);
        if(!danger)return new(Regen:1);
        return realm switch {
            0=>new(Regen:warded?.7f:.4f),
            1=>new(Incoming:warded?1.15f:1.3f),
            _=>new(Drain:warded?2:4)
        };
    }
    internal float Health(float hp,float maximum,float dt)
    {
        // Sand can leave a traveler wounded, but only a blow can knock them out.
        if(Drain>0)return MathF.Max(MathF.Min(hp,maximum*.25f),hp-Drain*dt);
        return MathF.Min(maximum,hp+Healing*dt);
    }
}

public sealed partial class Journey
{
    // Three independent bits per realm. The worker and rescue may happen in either order.
    [JsonInclude] private int DistrictDeeds { get; set; }
    internal bool HasDeed(int step)=>step is >=0 and <3 && (DistrictDeeds & (1<<(Realm*3+step)))!=0;
    internal int NextDeed=>!HasDeed(0)?0:!HasDeed(1)?1:!HasDeed(2)?2:3;
    internal string RecordDeed(int realm,int step,bool peaceful)
    {
        if(Route==0||Realm!=realm||step is <0 or >2||HasDeed(step)||
            step==1&&!peaceful||step==2&&NextDeed!=2)return "";
        DistrictDeeds|=1<<(realm*3+step);
        if(step==2)return Reward(60,25,DistrictLife.All[realm].Story+"   ·   +25 coins");
        return step==0?"Protection gained   ·   Local hazard halved":"Rescue complete";
    }
}

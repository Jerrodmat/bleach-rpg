using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

// Each post has a permanent origin ID. Moving a stall to another road or
// reordering the list does not change existing repairs.
internal sealed record Settlement(int Origin, int Realm, string Road, int X, int Z,
    string Name, string Keeper, string Tint, string Puzzle, string[] Answers,
    int Correct, string Hint, string After)
{
    public static readonly Settlement[] All =
    [
        new(2,0,"East",48,-4,"Silver Loom","Yura","80dbff",
            "The shelter’s silver screen tore. I copied the last row before the thread vanished. Short, short, long. Short, short, long. Short, short… What comes next?",
            ["A short stitch","A long stitch","Tie off the thread"],1,
            "Every third stitch reaches across both rods.",
            "See the moths resting on the screen? Last night the wind would have torn their wings."),
        new(4,0,"West",-52,4,"Sidecar Market","Kota","ffb45f",
            "Our tram waits for its driver. All he left was a ticket punched twice and a bell that answers a matching rhythm. Can you wake it?",
            ["Ring once","Hold the bell still","Ring twice"],2,
            "One ring for each hole in the ticket.",
            "That little bell woke up the whole street. Somebody’s even selling hot chestnuts again."),
        new(1,1,"West",-52,4,"Reed Court","Chiyo","ff9986",
            "The memorial lanterns guide wandering souls. The first should greet the sunrise. The second faces the setting sun. Which way do we turn them?",
            ["East, then west","West, then east","Both north"],0,
            "The sun rises in the east.",
            "For the first time in years the names on these slips are fading. They made it home."),
        new(3,2,"North",-4,-51,"Bone Hollow","Pip","bdf096",
            "Three cubs are hiding in the dunes. Our call is one knock. The pack always answers with one knock for each missing cub. Will you answer?",
            ["Knock once","Knock three times","Knock four times"],1,
            "Count only the missing cubs.",
            "All three crawled back into the den. I promised I’d save the softest spot for you."),
        new(5,2,"East",48,-4,"Pale Cistern","Tavi","e4b4ff",
            "The cistern has two pipes. The upper one collects dew and the lower one empties into the sand. How do we fill it before the moon sets?",
            ["Close both pipes","Open only the lower pipe","Open only the upper pipe"],2,
            "Let the dew in. Keep the drain shut.",
            "The first cup went to a traveler without a name. After a sip she remembered her sister’s.")
    ];
}

internal readonly record struct FieldSupply(string Name, int Heal, string Effect, int Ward=0,
    int Spirit=0, bool RefreshArts=false, bool RefreshStep=false)
{
    public static FieldSupply For(int route) => route switch
    {
        1 => new("Reed charm",25,"4 s ward",Ward:4),
        2 => new("Silver spool",25,"+45 SP",Spirit:45),
        3 => new("Pack ration",45,""),
        4 => new("Brass token",25,"Refresh arts 1 and 2",RefreshArts:true),
        5 => new("Moon flask",25,"Refresh Sonído and gain a 2 s ward",Ward:2,RefreshStep:true),
        _ => default
    };

    public string Description => $"{Name}   ·   +{Heal} HP"+(string.IsNullOrEmpty(Effect)?"":"   ·   "+Effect);
}

public sealed partial class Journey
{
    [JsonInclude] private int RepairedPosts { get; set; }
    [JsonInclude] private bool Provisioned { get; set; }
    // Zero is the legacy native-origin recipe. Unknown or unearned values
    // resolve to that safe fallback; older saves keep their one charge.
    [JsonInclude] private int ProvisionOrigin { get; set; }
    public int SettlementCount => BitOperations.PopCount((uint)RepairedPosts & 31);
    public bool Settled(int origin) => origin is >=1 and <=5 && (RepairedPosts & (1 << (origin-1))) != 0;
    public bool SupplyPacked => Awakened && Provisioned && SettlementCount>0;
    internal bool SupplyRecipe(int origin)=>Awakened&&origin is >=1 and <=5&&(origin==Route||Settled(origin));
    internal int SupplyOrigin=>SupplyPacked&&SupplyRecipe(ProvisionOrigin)?ProvisionOrigin:Route;
    internal FieldSupply PackedSupply=>FieldSupply.For(SupplyOrigin);

    internal bool RestorePost(Settlement post,int choice)
    {
        if (!Awakened || post.Realm!=Realm || Settled(post.Origin) || choice!=post.Correct) return false;
        bool alreadyPacked=SupplyPacked;
        RepairedPosts |= 1 << (post.Origin-1);
        if(!alreadyPacked)ProvisionOrigin=0;
        Provisioned=true;
        return true;
    }

    internal bool PackSupply(Settlement post)
    {
        if (!Awakened || post.Realm!=Realm || !Settled(post.Origin) || SupplyPacked) return false;
        ProvisionOrigin=0;
        Provisioned=true;
        return true;
    }

    // Explicit choice at an already-restored keeper; the field controller
    // owns physical proximity and the existing combat/activity lock.
    // Replacement changes the same single packed item, never its count.
    internal bool ChooseSupply(Settlement post,int origin)
    {
        if(!Awakened||post.Realm!=Realm||!Settled(post.Origin)||!SupplyRecipe(origin)||
            (SupplyPacked&&SupplyOrigin==origin))return false;
        ProvisionOrigin=origin==Route?0:origin;
        Provisioned=true;
        return true;
    }

    internal bool UseSupply(float hp)
    {
        if (!SupplyPacked || !(hp>0 && hp<=MaxHp*.5f)) return false;
        Provisioned=false;
        ProvisionOrigin=0;
        return true;
    }
}

using System;
using System.Linq;

namespace Adventure;

// No claimable reward or new save field. The existing oath receipt and
// mastered move are the proof. Switching banners keeps both histories.
internal sealed record OathRole(Talent Id,Banner Side,int Art,int Target)
{
    internal static bool Enabled;
    internal static readonly OathRole Home=new(Talent.Vanguard,Banner.Home,2,4);
    internal static readonly OathRole Lantern=new(Talent.Lampkeeper,Banner.Lantern,1,3);
    internal static OathRole? For(Talent talent)=>talent switch
    {
        Talent.Vanguard=>Home,Talent.Lampkeeper=>Lantern,_=>null
    };

    // Only grid positions compact. Save IDs and button identities never do.
    internal static int[] VisiblePassives()=>Enumerable.Range(0,Passive.Book.Length)
        .Where(i=>(Enabled||For((Talent)i)==null) &&
            (TrainingFolioBook.Enabled||!TrainingFolioBook.IsFolio((Talent)i))).ToArray();

    bool Proven(Journey j)=>j.OathCleared(Side,0)||j.OathCleared(Side,1)||j.OathCleared(Side,2);
    internal bool Earned(Journey j)=>j.Awakened&&!j.OpeningActive&&j.Unlocked(Target)&&
        j.ArtRank(Art)==2&&Proven(j);
    internal bool Available(Journey j)=>Enabled&&Earned(j);
    float Reduction(Journey j)=>2f+.5f*(j.Reputation(Side)/2);

    internal string Progress(Journey j)
    {
        string banner=Side==Banner.Home?j.HomeFaction:"Lantern Pact";
        string proof=Proven(j)?"oath kept":"oath needed";
        return $"{banner} · {proof}\n{j.Skill(Art)}  {j.ArtUses(Art)}/{Journey.ArtMastered}   ·   Renown {j.Reputation(Side)}/6";
    }

    internal string Effect(Journey j)
    {
        string action=Side==Banner.Home
            ? $"Link {j.Skill(Art)} from a basic hit"
            : $"Land {j.Skill(Art)} from 8 m or farther while warded";
        return $"{action} to cut up to {Reduction(j):0.#} s from {j.Skill(Target)}’s cooldown.";
    }

    internal string KitGuide(Journey j,int[] bar)
    {
        if(!bar.Contains(Art)||!bar.Contains(Target))
            return $"Bind {j.Skill(Target)} and {j.Skill(Art)} to use this role.";
        return "Solo · "+Effect(j);
    }

    internal string Guide(Journey j)
    {
        if(!j.Awakened||j.OpeningActive)return "Finish your opening and awaken first.";
        if(!Proven(j))return j.Cleared==0?"Defeat the first guardian, then open T → Faction oaths.":
            $"T → Faction oaths · Complete {FactionOathRun.Name(Side,j.Route)} in any cleared realm.";
        if(j.ArtRank(Art)<2)return j.KeyForArt(Art)=="Equip via F1"?
            $"Bind {j.Skill(Art)} on the hotbar, then land it against live foes.":
            $"Land {j.Skill(Art)} against live foes to master it. L shows your art ranks.";
        if(!j.Unlocked(Target))return $"Reach level {(Target==4?6:4)} to learn {j.Skill(Target)}.";
        string first=j.KeyForArt(Target),second=j.KeyForArt(Art);
        if(first=="Equip via F1"||second=="Equip via F1")
            return $"Bind {j.Skill(Target)} and {j.Skill(Art)} on the hotbar to use this sequence.";
        return Side==Banner.Home
            ? $"Press {first}, then land a basic attack. Press {second} during its recovery to link."
            : $"At 8 m or farther, press {first} then {second} before the ward fades.";
    }

    internal Journey.ArtPerk Benefit(Journey j,ReleaseHit hit,OathRoleContact contact)
    {
        if(j.IsTestRun||j.IsDraftRehearsal||hit.Slot!=Art||contact.Dealt<=0||
            !float.IsFinite(hit.Range)||hit.Range<0||
            !float.IsFinite(contact.Remaining)||contact.Remaining<=0)return default;
        bool matched=Side==Banner.Home ? hit.Linked : hit.Guarded&&hit.Range>=8;
        if(!matched)return default;
        return new(Slot:Target,Seconds:Math.Min(Reduction(j),contact.Remaining));
    }
}

// Present only on the admitted, post-defense primary path. The older
// pre-defense AbilityContact path cannot spend the role's shared timer.
internal readonly record struct OathRoleContact(int Dealt,float Remaining);

using System;
using System.Text.Json.Serialization;

namespace Adventure;

// A voluntary trial overlays the real normal Bell Eater encounter. Its two
// proofs are transient: a fresh fight starts at zero, never a saved partial.
internal sealed class FactionOathRun(Banner side,int route,int realm)
{
    internal Banner Side { get; }=side;
    internal int Route { get; }=route;
    internal int Realm { get; }=realm;
    int safeHalf=-1,proofs;
    internal bool First=>(proofs&1)!=0;
    internal bool Second=>(proofs&2)!=0;
    internal bool Complete=>proofs==3;
    internal int Count=>(First?1:0)+(Second?1:0);
    internal bool Ready(bool second)=>safeHalf==(second?1:0);

    internal static string Name(Banner side,int route)=>side==Banner.Lantern?"The unbroken lantern":route switch
    {
        1=>"The steady blade",2=>"The far arrow",3=>"The hungry claw",
        4=>"The guarded keepsake",5=>"The falling fang",_=>"Unwritten oath"
    };
    internal static bool NeedsWard(Banner side,int route)=>side==Banner.Lantern||side==Banner.Home&&route==4;
    internal static string Action(Banner side,Journey j)=>side==Banner.Lantern?
        $"Cast {j.KeyForArt(3)} ({j.Skill(3)}), then land an offensive core art while warded":
        j.Route switch
        {
            1=>"Land a grounded basic strike (LMB)",
            2=>"Land a basic arrow (LMB) at least 8 m away",
            3=>"Land a basic claw hit (LMB) within 4 m",
            4=>$"Cast {j.KeyForArt(3)} ({j.Skill(3)}), then land a basic hit (LMB) while warded",
            5=>"Jump or fly, then land an airborne basic strike (LMB)",
            _=>"Awaken first"
        };

    // A real Retreat/Gather resolves into exposure. The caller measures HP
    // immediately before/after the wave: correct positioning, dodge and
    // perfect parry all count. An unsafe wave can be retried on the next cycle.
    internal void ResolveWave(bool second,bool avoided)=>safeHalf=avoided?(second?1:0):-1;

    // This is called before RaidHit changes half or finishes the encounter,
    // after the real damage gate. Misses, shielded hits, secondary targets,
    // zero damage, extra techniques, and the wrong kind never prove an oath.
    internal bool Contact(bool second,int slot,bool extra,bool aerial,bool counter,
        float distance,bool warded,int dealt)
    {
        int half=second?1:0,bit=1<<half;
        if(extra||dealt<=0||safeHalf!=half||(proofs&bit)!=0||
            !float.IsFinite(distance)||distance<0)return false;
        bool matches=Side==Banner.Lantern?(slot is 1 or 2 or 4)&&warded:
            Side==Banner.Home&&slot==0&&(Route switch
            {
                1=>!aerial,
                2=>distance>=8,
                3=>distance<=4,
                4=>warded,
                5=>aerial&&!counter,
                _=>false
            });
        if(!matches)return false;
        proofs|=bit;
        return true;
    }

    internal string Hint(bool second,Journey j)
    {
        string mark=$"Oath   ·   {(First?"✓":"◇")} First   {(Second?"✓":"◇")} Second";
        string action=Complete?"Both proofs · finish the raid":
            second&&!First?"First proof missed · finish normally or retry":
            (second?Second:First)?"Proof recorded · continue":
            Ready(second)?Action(Side,j):"Avoid the next wave to earn a safe opening";
        return mark+"\n"+action;
    }
}

public sealed partial class Journey
{
    // Six optional first clears (Home/Lantern x three realms), no new
    // currency, no transient raid state. Existing renown/bonus cap stays 6.
    [JsonInclude] private int FactionOathReceipts { get; set; }
    int OathMask
    {
        get
        {
            int realms=(1<<Math.Clamp(Cleared,0,3))-1;
            return FactionOathReceipts is >=0 and <=63?FactionOathReceipts&(realms|realms<<3):0;
        }
    }
    static int OathBit(Banner side,int realm)=>1<<(realm+(side==Banner.Lantern?3:0));
    internal bool OathCleared(Banner side,int realm)=>(side is Banner.Home or Banner.Lantern) &&
        realm is >=0 and <3&&Cleared>realm&&(OathMask&OathBit(side,realm))!=0;

    internal bool CanStartFactionOath(Banner side)=>Awakened&&!OpeningActive&&!IsTestRun&&
        (side is Banner.Home or Banner.Lantern)&&Allegiance==side&&Cleared>Realm&&!OathCleared(side,Realm)&&
        (!FactionOathRun.NeedsWard(side,Route)||Unlocked(3));

    // Invoked only after an ordinary credited raid win; idempotent receipt,
    // preserves previous raid/trophy reward and doesn't exceed renown cap.
    internal string ClaimFactionOath(FactionOathRun run)
    {
        if(!run.Complete||run.Route!=Route||run.Realm!=Realm||!RaidCleared||
            !CanStartFactionOath(run.Side))return "";
        FactionOathReceipts=OathMask|OathBit(run.Side,Realm);
        int before=Reputation(run.Side);
        ChangeRenown(1);
        return $"{FactionOathRun.Name(run.Side,Route)} fulfilled · "+
            (Reputation(run.Side)>before?$"+1 renown ({Reputation(run.Side)}/6)":"renown maxed · proof recorded");
    }
}

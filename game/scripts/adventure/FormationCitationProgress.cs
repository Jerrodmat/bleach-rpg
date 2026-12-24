using System.Text.Json.Serialization;

namespace Adventure;

internal static class FormationCitationBook
{
    // Optional balance/content audition; pure domain defaults off. Actual
    // Expedition startup reads the user argument before any saved journey.
    internal static bool Enabled;
    internal const int RenownGate=4,Xp=30,Coins=12;
    internal const float Duration=90;
}

internal enum FormationStage { AwaitRally, AwaitDefense, AwaitFinale, AwaitDefeat, Complete }

// One transient formation on the current character; actual native ally and
// opponent objects are kept together, never interchangeable recycled IDs.
internal sealed class FormationCitationRun(Banner side,int route,int realm,string school,float started)
{
    internal Banner Side {get;}=side;
    internal int Route {get;}=route;
    internal int Realm {get;}=realm;
    internal string School {get;}=school;
    internal float Started {get;}=started;
    internal object? Ally {get;private set;}
    internal object? Rival {get;private set;}
    internal FormationStage Stage {get;private set;}=FormationStage.AwaitRally;
    internal bool Complete=>Stage==FormationStage.Complete;
    internal bool Live(float now)=>float.IsFinite(now)&&float.IsFinite(Started)&&
        now>=Started&&now-Started<FormationCitationBook.Duration&&!Complete;
    internal int Seconds(float now)=>Live(now)?Math.Max(0,(int)MathF.Ceiling(FormationCitationBook.Duration-(now-Started))):0;
    internal bool Rally(object ally,object rival,float now,bool actual)
    {
        if(!actual||!Live(now)||Stage!=FormationStage.AwaitRally||ReferenceEquals(ally,rival))return false;
        Ally=ally;Rival=rival;Stage=FormationStage.AwaitDefense;return true;
    }
    internal bool Same(object? ally,object? rival)=>Ally!=null&&Rival!=null&&
        ReferenceEquals(Ally,ally)&&ReferenceEquals(Rival,rival);
    internal void LoseFormation()
    {
        if(Complete)return;
        Ally=Rival=null;Stage=FormationStage.AwaitRally;
    }
    internal bool Defend(object ally,object rival,float now,bool protectedPosition,bool actualPrecision)
    {
        if(!Live(now)||Stage!=FormationStage.AwaitDefense||!Same(ally,rival)||!protectedPosition||!actualPrecision)return false;
        Stage=FormationStage.AwaitFinale;return true;
    }
    internal bool Finale(object ally,object rival,string school,float now,bool protectedPosition,bool released,int techniqueId,int dealt,bool primary)
    {
        if(!Live(now)||Stage!=FormationStage.AwaitFinale||!Same(ally,rival)||!protectedPosition||
            !released||!primary||school!=School||techniqueId!=12||dealt<=0)return false;
        Stage=FormationStage.AwaitDefeat;return true;
    }
    internal bool Defeat(object ally,object rival,float now,bool protectedPosition,bool actualLethal)
    {
        if(!Live(now)||Stage!=FormationStage.AwaitDefeat||!Same(ally,rival)||!protectedPosition||!actualLethal)return false;
        Stage=FormationStage.Complete;return true;
    }
}

public sealed partial class Journey
{
    // Two stable optional school-name receipts, independent of old story,
    // faction oaths, rank/currency and chosen school. Legacy saves lack them.
    [JsonInclude] private string? HomeFormationSchool {get;set;}
    [JsonInclude] private string? LanternFormationSchool {get;set;}

    internal School? FormationCitation(Banner side)
    {
        string? key=side switch{Banner.Home=>HomeFormationSchool,Banner.Lantern=>LanternFormationSchool,_=>null};
        if(!Awakened||Route<=0||key==null)return null;
        return Array.Find(Schools,s=>s.Name==key&&CanStudy(s)&&Proven(s));
    }
    internal int FormationCitationCount=>(FormationCitation(Banner.Home)!=null?1:0)+(FormationCitation(Banner.Lantern)!=null?1:0);
    internal bool CanStartFormationCitation(Banner side)=>FormationCitationBook.Enabled&&Awakened&&!OpeningActive&&
        !IsTestRun&&!IsDraftRehearsal&&(side is Banner.Home or Banner.Lantern)&&Allegiance==side&&
        WestOwner==side&&Reputation(side)>=FormationCitationBook.RenownGate&&Invasion==RiftPhase.Quiet&&
        FormationCitation(side)==null&&ActiveSchool is {} school&&Proven(school);

    internal string ClaimFormationCitation(FormationCitationRun run)
    {
        if(!run.Complete||run.Route!=Route||run.Realm!=Realm||!CanStartFormationCitation(run.Side)||
            ActiveSchool is not {} school||school.Name!=run.School)return "";
        if(run.Side==Banner.Home)HomeFormationSchool=school.Name;
        else LanternFormationSchool=school.Name;
        int before=Reputation(run.Side),coins=Coins;ChangeRenown(1);
        return WithFightCoins(coins,Reward(FormationCitationBook.Xp,FormationCitationBook.Coins,
            $"Formation citation · {FactionName} · {school.Title} · "+
            (Reputation(run.Side)>before?$"+1 renown ({Reputation(run.Side)}/6)":"renown maxed · proof recorded")));
    }
}

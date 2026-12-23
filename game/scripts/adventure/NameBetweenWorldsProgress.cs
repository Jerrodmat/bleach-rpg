using System.Text.Json.Serialization;
namespace Adventure;

internal enum NameTrailStage { Offered, Letter, Archive, AwaitEcho, HeardEcho, Chosen, Recorded, Complete }
internal enum NameTrailDecision { None, LinkNames, ChosenName }

public sealed partial class Journey
{
    [JsonInclude] private NameTrailStage NameTrailRecord {get;set;}
    [JsonInclude] private NameTrailDecision NameTrailAnswer {get;set;}
    internal bool NameTrailAvailable=>Route>0&&Awakened&&!OpeningActive&&Cleared>=1;
    internal NameTrailDecision NameTrailChoice=>NameTrailAnswer is NameTrailDecision.LinkNames or NameTrailDecision.ChosenName?
        NameTrailAnswer:NameTrailDecision.None;
    internal NameTrailStage NameTrail=>!Enum.IsDefined(NameTrailRecord)?NameTrailStage.Offered:
        (int)NameTrailRecord>=(int)NameTrailStage.Chosen&&NameTrailChoice==NameTrailDecision.None?
        NameTrailStage.HeardEcho:NameTrailRecord;
    internal int NameTrailRealm=>NameTrail switch{
        NameTrailStage.Offered or NameTrailStage.Recorded or NameTrailStage.Complete=>0,
        NameTrailStage.Letter or NameTrailStage.Chosen=>1,_=>2};

    bool NameAdvance(NameTrailStage expected,NameTrailStage next,int realm)
    {
        if(!NameTrailAvailable||Realm!=realm||NameTrail!=expected)return false;
        NameTrailRecord=next;return true;
    }
    internal bool BeginNameTrail()=>NameAdvance(NameTrailStage.Offered,NameTrailStage.Letter,0);
    internal bool ReadNameArchive()=>NameAdvance(NameTrailStage.Letter,NameTrailStage.Archive,1);
    internal bool AcceptNameEcho()=>NameAdvance(NameTrailStage.Archive,NameTrailStage.AwaitEcho,2);

    // Only the existing native Perfect() hook calls this in production.
    // No kill, damage, faction or main quest credit is made here.
    internal bool HearNameEcho(int worldId,string timing)=>
        (worldId is 1 or 4)&&(timing is "Perfect parry" or "Perfect dodge")&&
        NameAdvance(NameTrailStage.AwaitEcho,NameTrailStage.HeardEcho,2);

    internal bool ChooseNameTrail(NameTrailDecision answer)
    {
        if(answer is not (NameTrailDecision.LinkNames or NameTrailDecision.ChosenName)||
            !NameAdvance(NameTrailStage.HeardEcho,NameTrailStage.Chosen,2))return false;
        NameTrailAnswer=answer;return true;
    }
    internal bool ReturnNameArchive()=>NameTrailChoice!=NameTrailDecision.None&&
        NameAdvance(NameTrailStage.Chosen,NameTrailStage.Recorded,1);
    internal string FinishNameTrail()=>NameTrailChoice!=NameTrailDecision.None&&
        NameAdvance(NameTrailStage.Recorded,NameTrailStage.Complete,0)?
        Reward(95,45,"A Name Between Worlds · +45 coins"):"";

    internal string NameTrailObjective=>NameTrail switch{
        NameTrailStage.Offered=>"Hana · South road, Karakura",
        NameTrailStage.Letter=>"Suzu · East road, Seireitei",
        NameTrailStage.Archive=>"Oren · East road, Hueco Mundo",
        NameTrailStage.AwaitEcho=>"Hueco Mundo · Perfect dodge or parry against a living Hunter. No killing blow required.",
        NameTrailStage.HeardEcho=>"Haru · North of Moonwell, Hueco Mundo",
        NameTrailStage.Chosen=>"Suzu · Record Haru's decision, Seireitei",
        NameTrailStage.Recorded=>"Hana · Return the letter, Karakura",
        _=>"Completed · A letter returned across the three worlds."};

    internal string NameTrailEnding=>NameTrailChoice switch{
        NameTrailDecision.LinkNames=>"Haru and Koharu share a single entry. A golden line links the two names instead of crossing either out.",
        NameTrailDecision.ChosenName=>"Haru's page stands on its own. Koharu's old page stays sealed, waiting for her to open it if she ever wishes.",
        _=>""};
}

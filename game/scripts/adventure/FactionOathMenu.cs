using Godot;

namespace Adventure;

public partial class Expedition
{
    FactionOathRun? factionOath;
    string? FactionOathLock()
    {
        if(duel||inDojo||Online||OnlineBusy||PartyMembers.Count>1)
            return "Faction oaths are solo field challenges.";
        if(RaidActive)return "Finish or end the active raid first.";
        if(RaidLock is {} raidReason)return raidReason;
        if(PathBusy()||HasFieldActivity||Participating)return "Leave combat and finish the current activity first.";
        if(!j.CanStartFactionOath(j.Allegiance))return j.Allegiance==Banner.None?"Join a faction with T first.":
            j.OathCleared(j.Allegiance,j.Realm)?"This realm's oath is already recorded.":
            !j.Unlocked(3)?"Learn your core ward at level 4 first.":"Finish your opening journey.";
        return null;
    }

    void OpenFactionOaths()
    {
        if(duel)return;
        string count=$"{new[]{Banner.Home,Banner.Lantern}.Sum(side=>Enumerable.Range(0,3).Count(realm=>j.OathCleared(side,realm)))}/6";
        var list=Menu("Faction oaths   /   "+count,
            "After the local story guardian, challenge the Bell Eater alone with a voluntary combat oath. Touch both seals, then avoid a real Retreat or Gather wave by positioning, dodging or parrying. During that safe opening land your faction's required attack. Do it again after the half-health seals turn. If hit, wait for the next wave; don't push past half health before the first proof.\n\n"+
            "Each first oath earns +1 existing faction renown (up to 6) alongside the normal raid reward. Your normal raid victory still counts if the oath is missed. Choose your allegiance with T; travel to each realm's south road.");
        panel!.Name="FactionOaths";
        foreach(var side in new[]{Banner.Home,Banner.Lantern})
        {
            string title=side==Banner.Home?j.HomeFaction:"Lantern Pact";
            list.AddChild(new Label{Text=title+"   /   "+FactionOathRun.Name(side,j.Route),
                Modulate=new Color("f4c574"),AutowrapMode=TextServer.AutowrapMode.WordSmart});
            list.AddChild(new Label{Text=FactionOathRun.Action(side,j),Modulate=new Color("d8e4ee"),
                AutowrapMode=TextServer.AutowrapMode.WordSmart});
            for(int realm=0;realm<3;realm++)
            {
                string city=Journey.RealmLabel(realm);
                string state=j.OathCleared(side,realm)?"Recorded":j.Cleared<=realm?"Defeat "+Journey.GuardianAt(realm):
                    j.Allegiance!=side?"Join this faction first":j.Realm!=realm?"Travel to "+city:
                    FactionOathLock()??"Ready";
                if(state=="Ready")
                    Button(list,"Begin "+FactionOathRun.Name(side,j.Route)+"   /   "+city,()=>StartRaid(false,true));
                else list.AddChild(new Label{Text=$"{city}   ·   {state}",Modulate=new Color("b8cbd9"),
                    AutowrapMode=TextServer.AutowrapMode.WordSmart});
            }
        }
        if(factionOath is {} current)
            list.AddChild(new Label{Text=current.Hint(raid.Second,j),Modulate=new Color("89dfd4"),
                AutowrapMode=TextServer.AutowrapMode.WordSmart});
        Button(list,"South raid",OpenRaid);
        Button(list,"Back to factions   /   T",OpenFactions);
        Button(list,"Return to field",Close);
    }

    void OathContact(Foe victim,int dealt,int slot,bool extra,bool warded)
    {
        if(factionOath is not {} run||victim!=raidBoss||raid.Dread||Online||Guest)return;
        if(run.Contact(raid.Second,slot,extra,flow.Aerial,flow.Countering,
                body.Position.DistanceTo(victim.A.Pos),warded,dealt))
            Notify($"Oath proof {run.Count}/2   ·   "+(run.Complete?"Finish the Bell Eater":"Continue to the turned seals"));
    }
}

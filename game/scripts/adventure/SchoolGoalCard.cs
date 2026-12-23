using Godot;

namespace Adventure;

public partial class Expedition
{
    void AddPinnedSchoolCard(VBoxContainer column)
    {
        if(j.PinnedSchool is not {} school)return;
        var goal=j.GoalPlan(school);
        var card=LedgerCard(column,"PINNED SCHOOL","89dfd4",school.Motif,"PinnedSchoolCard");
        LedgerText(card,school.Title,22,"fff4df");
        LedgerText(card,$"{school.Stat}   ·   "+(goal.Ready?"Ready to equip":$"{goal.Done}/{goal.Gates.Length} requirements"),15,"89dfd4");
        LedgerProgress(card,"PinnedSchoolProgress",goal.Done,goal.Gates.Length,new Color("89dfd4"));
        for(int i=0;i<goal.Gates.Length;i++)
        {
            var gate=goal.Gates[i];
            var row=LedgerText(card,(gate.Complete?"✓   ":"◇   ")+gate.Caption,15,gate.Complete?"89dfd4":"b9c9dc");
            row.Name=$"PinnedSchoolGate{i}";row.SetMeta("complete",gate.Complete);
        }
        LedgerText(card,"NEXT STEP",13,"f4c574");
        var action=LedgerText(card,goal.Next,16,"fff4df");action.Name="PinnedSchoolNext";
        // These are the actual existing quest/menu actions. Nothing is
        // auto-accepted, claimed, equipped, or tracked by displaying the card.
        switch(goal.Action)
        {
            case SchoolGoalAction.Opening:
                Button(card,"Opening mission & checkpoint",OpeningJournal);
                break;
            case SchoolGoalAction.Awaken:
                Button(card,"Drills and awakening   /   Coach",OpenCoach);
                break;
            case SchoolGoalAction.Trial:
                Button(card,"Release trial details",()=>OriginJournal(JourneyOverview));
                break;
            case SchoolGoalAction.Quincy:
                Button(card,j.SurveyActive?"Iori’s survey details":"Iori’s survey   /   Accept first",QuincyQuest);
                break;
            case SchoolGoalAction.Arrancar:
                Button(card,j.ArrancarQuestStarted?"Vela’s commission details":"Vela’s commission   /   Accept first",ArrancarQuest);
                break;
            case SchoolGoalAction.Guardian:
                if(!j.StoryReady)Button(card,"Realm route map   /   Z",OpenTownMap);
                break;
        }
        // The existing G browser enforces combat lock and the real CanStudy
        // authority. Going there selects the exact pinned school, not a search.
        Button(card,goal.Ready?"View & equip pinned school   /   G":"View pinned school   /   G",()=>OpenPath(j.PinIndex));
    }
}

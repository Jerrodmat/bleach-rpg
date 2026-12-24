using Godot;
using Pair=Adventure.Journey.InstinctPair;

namespace Adventure;

public partial class Expedition
{
    static readonly bool LastInstinctRequested=OS.GetCmdlineUserArgs().Contains("--last-instinct");
    Pair? instinctPair;
    bool InstinctSolo=>LastInstinctRequested&&Form==3&&!duel&&!Online&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&!inDojo&&dojo==null&&life>0&&practice==null&&bladeShadow==null&&
        j.CanCompareInstincts;
    bool InstinctSafe=>InstinctSolo&&BattleSetLock()==null&&!HollowMasteryBusy()&&
        !InFlight&&!Traveling&&!WallRunning&&TownActivityLock().Length==0;

    void NoteInstinct(Foe foe,int slot)
    {
        if(instinctPair is not {} plan||!InstinctSolo||Friendly(foe)||foe.IsRaid||foe==practice||foe==bladeShadow)return;
        if(!plan.Contact(j,slot,flow.Step,flow.Aerial,flow.Countering))return;
        Notify(plan.Step==1?"Last Instinct   ·   "+Pair.Move(plan.Take):
            "Last Instinct   ·   Both moves witnessed. M → Mutations in safety.");
    }

    void InstinctRow(VBoxContainer list)
    {
        if(!InstinctSolo)return;
        if(instinctPair?.Current(j)!=true)instinctPair=null;
        string action=instinctPair==null?"Field test the fourth mutation":
            instinctPair.Step==2?"Review the exchange":"Last Instinct   /   "+instinctPair.Step+" of 2";
        Button(list,action,OpenInstinct);
    }

    void OpenInstinct()
    {
        if(!InstinctSolo)return;
        if(instinctPair is {} plan&&plan.Current(j)){InspectInstinct(plan);return;}
        var list=Menu("Last Instinct   /   Vasto Lorde",
            "Maw   ·   “You have room for three instincts. Before you shed one, show me the hunt you'd lose. Then show me the one you want.”\n\n"+
            "Choose a trait to compare with the fourth. Your current three stay equipped for both moves. No loaned powers or extra rewards.");
        foreach(var give in Enum.GetValues<HollowMutation>())
            if(Pair.Plan(j,give) is {} offer)
                Button(list,$"Compare {give} → {offer.Take}",()=>{
                    if(InstinctSolo&&instinctPair==null&&offer.Current(j))InspectInstinct(offer);
                });
        Button(list,"Back to mutations",OpenHollowMutations);
    }

    void InspectInstinct(Pair plan)
    {
        if(!InstinctSolo||!plan.Current(j))return;
        bool active=plan==instinctPair,done=plan.Step==2;
        var list=Menu("Last Instinct   /   "+plan.Give+" → "+plan.Take,
            "EQUIPPED\n"+plan.Was+"\n\nIF EXCHANGED\n"+plan.WouldBe+
            "\nHollow modifiers alone. The school, your stats and enemy defenses still matter.");
        LedgerText(list,(plan.Step>0?"✓":"1")+"   "+Pair.Move(plan.Give)+"\n"+
            (done?"✓":"2")+"   "+Pair.Move(plan.Take),18,"b0e6da");
        LedgerText(list,done?"Maw   ·   “I know both rhythms now. Which one shall we keep?”":
            "In order, on hostile main targets in solo play. Separate enemies are fine. No practice, raids, splash damage or clashes. Check M → Mutations. Refitting mutations, rebuilding the realm or reloading ends the test.",16,"d8e4ee");
        if(!active||done)
        {
            if(!InstinctSafe)LedgerText(list,"Land and unlock your target. Finish other activities, leave combat and let your release end.",16,"f4c574");
            Button(list,done?"Exchange "+plan.Give+" for "+plan.Take:"Begin field test",()=>{
                if(!InstinctSafe||!plan.Current(j))return;
                if(done)
                {
                    if(instinctPair!=plan||!plan.Exchange(j))return;
                    ApplyHollowForm();SaveJourney();OpenHollowMutations();
                }
                else if(instinctPair==null)
                {
                    instinctPair=plan;Close();Notify("Last Instinct   ·   "+Pair.Move(plan.Give));
                }
            });
            list.GetChild<Button>(-1).Disabled=!InstinctSafe;
        }
        if(active)Button(list,"Keep my build and end the test",()=>{
            if(instinctPair!=plan||!InstinctSolo||!plan.Current(j))return;
            instinctPair=null;OpenHollowMutations();
        });
        Button(list,"Back to mutations",OpenHollowMutations);
        Button(list,"Return to the hunt",Close);
    }
}

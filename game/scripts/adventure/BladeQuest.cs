namespace Adventure;

public partial class Expedition
{
    void BankaiQuest()
    {
        if(!j.ShikaiUnlocked || j.OpeningActive || j.BankaiUnlocked)return;
        string scene=!j.BankaiQuestStarted
            ? "Bellflower   /   A second voice\n\n“Do you remember the seventh name? Shino took the clapper from our school bell so the lost children couldn’t call home. Take my blade into the streets. Let them hear the wind, the sweep, and the last stroke. Then come find me at the lake.”"
            : j.BankaiTrialReady
            ? "Bellflower   /   The last echo\n\n“Shino has fallen. Close your eyes. For the first time since that morning, seven voices will answer roll call.”"
            : "Bellflower   /   Three echoes\n\n“When I ring, cut through the wind. Sweep a circle wide enough to shelter a child. End the fight with one stroke. I will remember each sound, however many times you call me.”";
        var list=Menu(Journey.BankaiQuestName,scene+"\n\n"+j.BankaiRequirements+
            "\n\nDefeat the Tollkeeper in Karakura to open Seireitei. Investigate the clue there and finish the hunt to face Warden Shino.");
        if(!j.BankaiQuestStarted)
            Button(list,"Accept   ·   I’ll bring them home",()=>{
                if(!j.BeginBankaiQuest())return;
                Close();
                Progress("The unstruck bell   ·   Land three different strikes in Shikai");
            });
        else if(j.BankaiTrialReady || j.SpiritBond<2)
            Button(list,j.BankaiTrialReady?"Face Bellflower   ·   M":"Deepen your bond   ·   M",OpenInnerWorld);
        Button(list,"Back to Journey",JourneyOverview);
    }

    StoryGuide BladeObjective(StoryGuide story)
    {
        if(!j.BankaiQuestStarted || j.BankaiUnlocked || j.StoryReady || story.Target==StoryTarget.Invader)return story;
        if(j.BankaiTrialReady)
        {
            if(Released)return new(Journey.BankaiQuestName,"Let Shikai end before meditating");
            return foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f))
                ? new(Journey.BankaiQuestName,"Return to Nao to meditate safely",StoryTarget.Mentor)
                : new(Journey.BankaiQuestName,"M   ·   Guard Bellflower’s five strikes to earn Bankai");
        }
        if(Released && j.BankaiProofCount<3)
            return new(Journey.BankaiQuestName,j.NextShikaiHit,StoryTarget.Enemy,j.BankaiProofCount,3);
        if(j.Cleared<2)return story;
        if(j.BankaiProofCount<3)
            return release.Charge>=100 ? new(Journey.BankaiQuestName,"V   ·   Call Shikai against live foes",StoryTarget.Enemy,j.BankaiProofCount,3)
                : new(Journey.BankaiQuestName,"Charge Shikai with live hits",StoryTarget.Enemy,release.Charge,100);
        return new(Journey.BankaiQuestName,"M   ·   Reach bond 2 outside combat",Done:j.SpiritBond,Total:2);
    }
}

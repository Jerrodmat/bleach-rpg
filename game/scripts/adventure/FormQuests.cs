namespace Adventure;

public partial class Expedition
{
    // Called once per damaging core action, regardless of the number of splash targets.
    void CreditFormQuest(int slot,float distance,ref string reward)
    {
        if(j.IsDraftRehearsal)
        {
            // Keep the real spent/earned combat perks, not new quest proof.
            if(Form==2&&release.Vollstandig)energy=Math.Min(100,energy+5);
            return;
        }
        bool air=slot==0 && flow.Aerial && !flow.Countering;
        string text="";
        switch(Form)
        {
            case 1:
                if(j.RecordShikaiHit(slot,flow.Step==3,flow.Countering,release))
                    text=$"Bankai quest   ·   Shikai hits {j.BankaiProofCount}/3";
                break;
            case 2:
                if(release.Vollstandig)energy=Math.Min(100,energy+5);
                if(FoldedSkyEnabled)FoldedSkyCredit(slot,distance,ref reward);
                if(j.RecordSurveyHit(slot,air,distance,release))
                    text=$"{j.SurveyTitle}   ·   {j.SurveyCount}/2"+(j.SurveyReady?"   /   J to chart the stars":"");
                break;
            case 3:
                hunted |= j.RecordHollowHit(slot,air,flow.Step==3,flow.Countering,Released);
                break;
            case 5:
                int before=j.ArrancarQuestCount;
                if(j.RecordArrancarHit(slot,air,flow.Step==3,flow.Countering,distance,release))
                {
                    RefreshSkills();
                    text=j.ArrancarQuestCount==before ? "Memory restored   ·   M to inspect" :
                        $"{j.ArrancarQuestTitle}   ·   {j.ArrancarQuestCount}/{j.ArrancarQuestGoal}"+(j.ArrancarQuestReady?"   /   Claim in J":"");
                }
                break;
        }
        if(text.Length>0)reward+=(reward.Length>0?" · ":"")+text;
    }

    StoryGuide FormObjective(StoryGuide story)
    {
        if(Form==1)return BladeObjective(story);
        if(j.StoryReady || story.Target==StoryTarget.Invader)return story;
        StoryGuide Safe(StoryGuide step)
        {
            if(Released)return new(step.Heading,"Let your release end outside combat");
            return foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f))
                ? new(step.Heading,"Return to Nao for safety",StoryTarget.Mentor) : step;
        }
        StoryGuide Power(StoryGuide step) => step.BindArt>0 || Released ? step : release.Charge>=100
            ? new(step.Heading,"V   ·   Activate "+j.ReleaseTitle,StoryTarget.Enemy)
            : new(step.Heading,"Charge release with live hits",StoryTarget.Enemy,release.Charge,100);

        if(Form==2)
        {
            var survey=j.SurveyObjective(story,release);
            return j.SurveyReady ? Safe(survey) : survey;
        }
        if(Form==5 && j.OriginComplete && !j.SegundaEtapa && !j.ArrancarNeedsGuardians)
        {
            if(!j.ArrancarQuestStarted && j.ResurreccionUnlocked)return story;
            var mask=j.ArrancarObjective();
            if(j.ArrancarQuestReady || j.ArrancarNeedsAspect)return Safe(mask);
            return j.ResurreccionUnlocked ? Power(mask) : mask;
        }
        if(Form==3 && !j.HollowEvolutionComplete)
        {
            // Before the basic release is earned, evolution is an optional
            // parallel path. Respect an explicit story-first selection.
            if(j.StoryFirst&&j.SharedTask==PartyTask.Release&&!j.OriginComplete)return story;
            if(j.CanEvolve)return Safe(j.HollowObjective());
            if(j.HollowNeedsTechnique && (j.HollowEvolutionStage<3 || j.OriginComplete))
                return j.HollowEvolutionStage<3 ? j.HollowObjective() : Power(j.HollowObjective());
        }
        return story;
    }
}

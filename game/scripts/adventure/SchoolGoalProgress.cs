namespace Adventure;

internal enum SchoolGoalAction { Opening, Awaken, Trial, Arrancar, Quincy, Guardian, Equip }
internal readonly record struct SchoolGoalGate(string Caption,bool Complete);
internal readonly record struct SchoolGoalPlan(SchoolGoalGate[] Gates,string Compact,string Next,SchoolGoalAction Action)
{
    internal bool Ready=>Gates.All(x=>x.Complete);
    internal int Done=>Gates.Count(x=>x.Complete);
}

public sealed partial class Journey
{
    // Presentation-only projection of the actual CanStudy gates plus the
    // Arsenal's existing field-entry restriction. The selected school is
    // still unlocked/equipped exclusively by the original progression code.
    internal SchoolGoalPlan GoalPlan(School school)
    {
        bool specialQuincy=school.Name=="Broken Glove";
        bool specialArrancar=school.Name=="Black Antlers";
        var gates=new List<SchoolGoalGate>{
            new("Enter the field from the opening",!OpeningActive),
            new("Earn "+FirstRelease,ReleaseUnlocked)
        };
        if(school.Gate>0)gates.Add(new($"{GuardianAt(school.Gate-1)}   ·   {Math.Min(Cleared,school.Gate)}/{school.Gate} guardians",Cleared>=school.Gate));
        if(specialQuincy)gates.Add(new("Iori’s Final Form",FinalFormUnlocked));
        if(specialArrancar)gates.Add(new("Vela’s Segunda Etapa",SegundaEtapa));

        SchoolGoalPlan With(string compact,string next,SchoolGoalAction action)=>
            new(gates.ToArray(),compact,next,action);

        if(OpeningActive)
            return With("Finish the opening",OpeningGoal,SchoolGoalAction.Opening);
        if(!Awakened)
            return With("Awaken first",$"Nao’s drills {Training}/{TrialGoal} · Hunt {Kills}/{Goal}. "+Objective,SchoolGoalAction.Awaken);
        if(!ReleaseUnlocked)
        {
            if(Route==5&&OriginComplete)
                return With("Vela · Resurrección",ArrancarQuestHint,SchoolGoalAction.Arrancar);
            return With($"{FirstRelease} · {OriginStep}/3 trial",
                $"{OriginStep}/3 live trial moves. "+OriginHint,SchoolGoalAction.Trial);
        }
        // These commissions can be accepted before the final guardian gate.
        // Do not send a player to the last boss first and lose live-hit credit.
        if(specialQuincy&&!FinalFormUnlocked)
        {
            string next=!SurveyActive?"Accept Iori’s survey before landing its live hits.":
                SurveyReady?"Chart the stars with Iori outside combat, with release off.":
                SurveyCount<2?$"During Reishi Storm (V) · {SurveyShot((SurveyMarks&1)==0?1:2)}   ·   {SurveyCount}/2 proofs.":
                SurveyLetters<SurveyGate?$"M · Earn a Schrift beyond Anchor   ·   {SurveyLetters}/{SurveyGate}.":
                $"Defeat {GuardianAt(SurveyGate-1)} to complete this survey.";
            return With(!SurveyActive?"Final Form · accept Iori first":SurveyReady?"Final Form · chart the stars":$"Final Form · {SurveyCount}/2 live hits",next,SchoolGoalAction.Quincy);
        }
        if(specialArrancar&&!SegundaEtapa)
            return With(!ArrancarQuestStarted?"Segunda Etapa · accept Vela first":ArrancarQuestReady?"Segunda Etapa · claim from Vela":$"Segunda Etapa · {ArrancarQuestCount}/3 proofs",ArrancarQuestHint,SchoolGoalAction.Arrancar);
        if(Cleared<school.Gate)
        {
            string next=StoryReady?$"Read the ready chapter, then advance to {GuardianAt(Cleared)}.":
                Realm!=Cleared?$"Take the realm gate to {RealmLabel(Cleared)}.":
                NeedsClue?$"E · Examine the {Clue} on the west road.":
                BossReady?$"Defeat {BossName} on the north road.":
                $"{Objective}. Draw out {BossName}.";
            return With($"{GuardianAt(Cleared)} · {Cleared}/{school.Gate} guardians",next,SchoolGoalAction.Guardian);
        }
        return With("Ready to equip","Open this school in G and equip outside combat with release off.",SchoolGoalAction.Equip);
    }
}

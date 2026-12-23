using Godot;

namespace Adventure;

public partial class Expedition
{
    string PracticeCue(Foe partner)
    {
        float gap = Flat(partner.A.Pos - body.Position).Length();
        if (partner.Windup > 0)
            return gap > Radius(partner) ? "Step into the red ring.\nHold RMB to block." :
                guard ? "Keep holding RMB until impact." : "Hold RMB as the ring closes.";
        if (gap > 3 && j.SuggestedDrill != Discipline.Arts)
            return "Move within 3 m with WASD.\n" + j.DrillAction;
        if (InFlight && j.Count(Discipline.Hoho) == 0)
            return "LMB now   ·   Land an air strike";
        if (j.SuggestedDrill == Discipline.Arts)
        {
            if (focus != partner) return "Face the Hollow. Tab locks on.\n" + j.DrillAction;
            if (energy < 10) return "Release guard to recover 10 SP.\n" + j.DrillAction;
            if (cooldown[0] > 0) return $"Palm Bolt ready in {Mathf.CeilToInt(cooldown[0])} s.\n" + j.DrillAction;
        }
        if (guard && j.SuggestedDrill != Discipline.Hakuda) return "Release RMB to attack.\n" + j.DrillAction;
        if (j.Count(Discipline.Hakuda) == 0 && j.Training == 2)
            return j.DrillAction + "\nOr press F then hold RMB to block.";
        return j.DrillAction + "\nAny three different drills count.";
    }

    void RefreshCoach()
    {
        if (duel) return;
        if (practice != null && j.InTraining)
        {
            hud.Objective = PracticeCue(practice);
            if (practice.Windup > 0) hud.CombatHint = "RMB   ·   Guard";
        }
        if (hud.TrainingHint.Length > 0 || hud.Tracked!=null) return;
        hud.TrainingHint = j.Route == 0 ? "G   Choose a path" :
            j.InTraining ? "G   Remaining drills" :
            !j.Awakened ? "G   " + Journey.RouteName(j.Route) + " awakening" :
            !j.ReleaseUnlocked ? "J   Unlock your release" :
            j.LocalRift ? "G   Defend the east road" :
            "G   Goals and upgrades";
    }

    void OpenCoach()
    {
        if (duel) return;
        if (j.Route == 0) { OpenJourneys(); return; }
        string path = Journey.RouteName(j.Route);
        string context = j.InTraining ? j.DrillHints(practice != null) :
            !j.Awakened && j.Jobs[0] < 0 && j.Kills == 0 ? "Take the bounty from the board east of Nao before hunting for extra XP." :
            !j.Awakened ? "Return to Nao if hurt. Standing nearby restores health." :
            !j.OriginComplete && j.StoryReady ? "Release trial   /   " + j.OriginHint :
            j.SharedTask == PartyTask.Master ? j.GuideStep(Guest).Instruction : "";
        var list = Menu(path + "   /   Next steps",j.NextLesson +
            (context.Length == 0 ? "" : "\n\n" + context));

        if (j.InTraining && practice == null && Near(mentorPos))
            Button(list,"Resume drills with Nao",Practice);
        if (j.LocalRift || j.StoryChapter == Journey.StoryLength ||
            (j.StoryChapter == 3 && j.SecondAnswer(2) && j.RiftWins == 0))
            Button(list,"Factions   /   T",OpenFactions);
        Button(list,j.StoryLabel,OpenStory);
        if (j.Awakened && !j.OriginComplete)
            Button(list,$"Release trial   /   {j.OriginStep} of 3",() => OriginJournal(OpenCoach));
        if (j.Awakened) Button(list,MasteryName + "   /   M",OpenMastery);

        var next = new Label { Text = j.UnlockLesson, Modulate = new Color("ffda84"),
            HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        list.AddChild(next);
        Button(list,j.ArtLesson,OpenArts);
        Button(list,"Skills & hotbar   /   F1",OpenSkills);
        Button(list,j.FocusLesson,OpenTraining);
        Button(list,practice == null ? "Return to the field" : "Return to practice",Close);
    }
}

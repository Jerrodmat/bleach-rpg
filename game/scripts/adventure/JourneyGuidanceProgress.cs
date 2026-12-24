namespace Adventure;

internal readonly record struct JourneyUnlock(string Title, string Requirement, bool Complete=false);

public sealed partial class Journey
{
    // Pages counts answers, not the chapter being played. Echo is still
    // chapter one until the player actually crosses into Karakura.
    internal int CurrentChapter => OpeningActive ? 1 :
        StoryReady ? StoryChapter+1 : Math.Max(1,StoryChapter);

    internal string ChapterHeading => Route == 0 ? "Choose an origin" :
        $"Chapter {CurrentChapter} of {StoryLength}    /    {SceneAt(CurrentChapter-1).Title}";

    internal string ReleasePath => Route switch
    {
        1 when BankaiUnlocked => "V   Shikai   /   V again during Shikai   ·   Bankai",
        1 when OpeningActive && !ShikaiUnlocked => "Guard three strikes in the Inner World, then show Nao your Shikai with V.",
        2 when VollstandigUnlocked => "V   Reishi Storm   /   V   Final Form   /   V   Vollständig",
        2 when FinalFormUnlocked => "Press V again during Reishi Storm for Final Form.",
        2 when Awakened && !CanSurvey => "Finish the opening and release trial to take Iori’s surveys.",
        5 when SegundaEtapa => "Press V again during Resurrección for Segunda Etapa.",
        _ => ""
    };

    // Solo twin Shikai rejects ordinary Bankai. Respect the live form first:
    // joining a party retains a saved twin preference but starts the original.
    internal string FieldReleasePath(ReleaseState clock,bool solo)
    {
        if(!solo || !TwinZangetsuSelected)return ReleasePath;
        if(clock.ReforgedBankai)return "Reforged Bankai active · Tensa Zangetsu";
        if(clock.Active && !clock.TrueTwin)return ReleasePath;
        if(!(clock.Active ? clock.DemiPath : DemiHollowSelected))
            return "Twin Shikai has no second V. After combat and release, use G → Zanpakutō → Zangetsu. Switch to Demi, then to Original for ordinary Bankai.";
        if(clock.CanInvokeReforgedBankai(this))return "V · Invoke Reforged Bankai before Shikai ends.";
        if(clock.DemiPrimed && !clock.DemiActive)return "V · Awaken Demi-Hollow now. The Shikai timer keeps running.";
        string opener=KeyForArt(11),finale=KeyForArt(12);
        string? core=null;
        foreach(int id in new[]{1,2,4})
            if(LearnedSkill(id) && KeyForArt(id)!="Equip via F1"){core=KeyForArt(id);break;}
        if(opener=="Equip via F1" || finale=="Equip via F1" || core==null)
        {
            string missing=opener=="Equip via F1"?"the opener":finale=="Equip via F1"?"the finale":"a damaging core art";
            return $"After combat and release, bind {missing} in F1 before trying the Demi pair.";
        }
        if(!clock.DemiActive)
            return (clock.Active?"":clock.Charge>=100?"V · Start Shikai. ":"Charge with live hits, then V. ")+"Perfect parry or dodge, then LMB counter the same foe. Press V for Demi-Hollow.";
        return $"Land {opener} opener → {core} core art → {finale} finale on live foes in under 5 s. Press V for Reforged Bankai before Shikai ends.";
    }

    // Presentation only: show the next commission when accepting it is possible.
    // No claim, quest start, credit or save is performed here.
    internal string PendingReleaseQuest => OpeningActive ? "" : Route switch
    {
        1 when ShikaiUnlocked && !BankaiUnlocked && !BankaiQuestStarted => "Bankai",
        2 when CanSurvey && !VollstandigUnlocked && !SurveyActive => SurveyForm,
        5 when OriginComplete && !SegundaEtapa && !ArrancarQuestStarted =>
            ResurreccionUnlocked ? "Segunda Etapa" : "Resurrección",
        _ => ""
    };

    internal JourneyUnlock NextUnlock()
    {
        if (Route == 0) return new("Origin", "Talk to Nao to choose your path.");
        if (!Awakened)
        {
            string requirement = Opening switch
            {
                OpeningStep.None => $"Complete drills ({Training}/{TrialGoal}) and hunt Bell Thieves ({Kills}/{Goal}).",
                OpeningStep.Echo => $"Examine the {OpeningRelic} and choose a reply.",
                _ => $"Defeat the {OpeningEnemy}, then examine the {OpeningRelic}."
            };
            return new(RouteName(Route)+" awakening", requirement);
        }
        if (Route == 3 && !HollowEvolutionComplete)
        {
            string when = OpeningActive ? "Cross into Karakura first. Then use M outside combat." :
                CanEvolve ? "Requirements met. Press M outside combat with release off." : "Use M outside combat once these requirements are met.";
            return new(NextStage, HollowQuestName+"\n"+HollowGoal+"\n"+when);
        }
        if(CanSurvey && !VollstandigUnlocked) return new(SurveyForm+"   /   "+SurveyTitle,SurveyRequirements);
        if(Route==5 && !SegundaEtapa)
            return new((ResurreccionUnlocked?"Segunda Etapa":"Resurrección")+"   /   "+ArrancarQuestTitle,ArrancarRequirements);
        if(AcademyExam && ShikaiUnlocked)
            return new("Graduation",ShowShikai?"Press V to demonstrate Shikai to Nao.":"Enter the crossing for your first field assignment.");
        if(ShikaiUnlocked && !BankaiUnlocked)
            return new("Bankai   /   "+BankaiQuestName,BankaiRequirements);
        if (!OriginComplete)
        {
            string title = Route == 1 ? "Shikai" : ReleaseTitle;
            return new(title, $"Release trial   {OriginStep}/{Origins[Route].Length}   ·   Land these moves in order on live enemies.\n"+OriginChecklist());
        }
        if (!Unlocked(3)) return new(Skill(3), $"Reach level 4. You need {NextXp-Xp} XP for the next level.");
        if (!Unlocked(4)) return new(Skill(4), $"Reach level 6. You need {NextXp-Xp} XP for the next level.");
        if (Cleared < Hunts.Length)
        {
            var region = Hunts[Cleared];
            return new(Cleared+1 < Hunts.Length ? RealmLabel(Cleared+1) : "Hunt contracts",
                $"Defeat {region.Boss} in {RealmLabel(Cleared)}.\nClue   {(Examined[Cleared]?1:0)}/1      Hunts   {Progress[Cleared]}/{Goal}" +
                (Cleared is 1 or 2 ? $"   or   {(Cleared==1?"Letter":"Song")}   {RealmVisitStep(Cleared)}/3" :
                    KarakuraTrailQualified?$"   or   Route 7   {(int)NextBusSite}/4":""));
        }
        if(ContractLadderComplete)
            return new("Contract ladder complete",$"{Contracts.Count}/{Contracts.Count} first clears.\n"+ContractChampionGoal,Complete:true);
        var contract=Contracts.Get(ContractTier);
        return new("All realms open",$"F2   ·   {contract.Name}   /   Lv {contract.Tier}\n{contract.Objective}",Complete:true);
    }
}

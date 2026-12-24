using Godot;

namespace Adventure;

public partial class Expedition
{
    void JourneyOverview()
    {
        var list=LedgerShell("JourneyOverview","Journey   /   Soul ledger",j.ChapterHeading,out var surface);
        var info=new HBoxContainer();
        info.AddThemeConstantOverride("separation",12);
        list.AddChild(info);
        var face=new SoulIcon();
        info.AddChild(face);
        var portrait=SoulIcon.Badge(face.Render(Form,CurrentLook),58,SpiritTone);
        portrait.CustomMinimumSize=portrait.Size;
        portrait.SizeFlagsVertical=Control.SizeFlags.ShrinkCenter;
        info.AddChild(portrait);
        var identity=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        info.AddChild(identity);
        Copy(identity,wardrobe.Name+"   /   Lv "+j.Level,19,"fff0d2");
        string path=Form==3 ? j.HollowTitle : Journey.RouteName(j.Route);
        Copy(identity,$"{path}    ·    {(j.OpeningActive?j.OpeningPlace:j.RealmName)}    ·    {j.Coins} coins",15,"becfe0");

        static void Copy(VBoxContainer box,string text,int size,string color)
        {
            var label=new Label{Text=text,Modulate=new Color(color),AutowrapMode=TextServer.AutowrapMode.WordSmart};
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeConstantOverride("line_spacing",3);
            box.AddChild(label);
        }
        var grid=LedgerColumns(list,surface);
        var main=LedgerColumn(grid,"JourneyMain");
        var kit=LedgerColumn(grid,"JourneyKit");
        VBoxContainer Section(VBoxContainer column,string caption,string title,string body,string color,Motif motif,string name)
        {
            var section=LedgerCard(column,caption,color,motif,name);
            Copy(section,title,20,"fff4df");
            Copy(section,body,16,"d8e4ee");
            return section;
        }

        // Activities replace the story objective on the HUD. Use exactly that
        // resolved objective, including co-op targets and current key bindings.
        var step=hud.Tracked;
        string counter=step is {} task ? $"     {task.Done} / {task.Total}" : "";
        var current=Section(main,"ACTIVE OBJECTIVE"+counter,hud.QuestTitle,hud.Objective,"f4c574",Motif.Bell,"CurrentObjective");
        if(step is {} progress)LedgerProgress(current,"ObjectiveProgress",progress.Done,progress.Total,new Color("f4c574"));
        if(hud.Bearing.Length>0)Copy(current,hud.Bearing,16,"9de9da");

        // A ready main chapter is the next campaign action, especially
        // between realm clears. Keep the optional commissions immediately
        // below it, rather than taking the player away from the story.
        bool chapterReady=!j.OpeningActive && j.StoryReady;
        if(courseGate!=null)Button(current,"Course map   /   Z",OpenTownMap);
        else if(chapterReady)Button(current,$"Read chapter {j.StoryChapter+1}   ·   {j.SceneAt(j.StoryChapter).Title}",OpenStory);
        else if(j.OpeningActive)Button(current,"Face the objective",()=>{Close();FaceOpeningTarget();});
        else if(!HasFieldActivity && step is { BindArt:>0 } proof &&
            j.KeyForArt(proof.BindArt)=="Equip via F1")
        {
            Button(current,(SkillEditLocked()?"View ":"Bind ")+j.Skill(proof.BindArt)+"   /   F1",
                ()=>OpenSkills(false,proof.BindArt));
            current.GetChild<Button>(-1).Name="JourneyBindRequiredArt";
        }
        else if(!HasFieldActivity&&hud.Bearing.Length>0)Button(current,"Map & current route   /   Z",OpenTownMap);
        if(GuardianPatternKnown && j.BossReady && !HasFieldActivity)
            OfferPatternGuide(current,JourneyOverview);
        string offer=j.PendingReleaseQuest;
        if(offer.Length>0)
        {
            Copy(current,"NEXT RELEASE QUEST",13,"89dfd4");
            Copy(current,"Accept the quest before attempting its required hits.",15,"d8e4ee");
            if(j.Route==1)Button(current,"Begin Bankai quest   /   "+Journey.BankaiQuestName,BankaiQuest);
            else if(j.Route==2)Button(current,offer+"   /   "+j.SurveyTitle,QuincyQuest);
            else if(j.Route==5)Button(current,offer+"   /   "+j.ArrancarQuestTitle,ArrancarQuest);
        }
        AddPinnedSchoolCard(main);
        var unlock=j.NextUnlock();
        var next=Section(main,unlock.Complete ? "ADVENTURE" : "NEXT UNLOCK",
            unlock.Title,unlock.Requirement,"89dfd4",j.ActiveSchool?.Motif??Motif.Star,"NextUnlockCard");
        if(j.ReleaseUnlocked)
            Copy(next,$"V   {(Released?(release.ReforgedBankai?"Reforged Bankai · Tensa Zangetsu":
                release.DemiActive?"Demi-Hollowfied Zangetsu · Shikai":
                release.DemiPath?"Twin · Demi-Hollow path":
                release.TrueTwin?"Zangetsu · reforged twin Shikai":release.LegacyZabimaru?"Hihiō Zabimaru · solo recall":
                release.RimeComplete?"Daiguren · Complete Bankai":
                release.RimeCompletionPath?$"Daiguren · {release.RimeFlowers} flowers":ReleaseVisual.Label(CurrentVisual.At(ReleaseAge))):j.ReleaseTitle)}    ·    "+(Released ? "Active" : release.Charge>=100 ? "Ready" :
                $"Charge with live hits   {release.Charge}%"),15,"9de9da");
        var releasePath=j.FieldReleasePath(release,!Online&&!OnlineBusy&&!inDojo&&!duel);
        if(releasePath.Length>0)Copy(next,releasePath,15,"f4d49f");

        if(j.OpeningActive)
        {
            Button(main,"Mission details & checkpoint",OpeningJournal);
        }
        else
        {
            if(j.StoryChapter<Journey.StoryLength)
                Button(main,j.StoryFirst?"Show optional form goals on HUD":"Prioritize the story over optional form goals",()=>{
                    j.ToggleStoryFirst();
                    SaveJourney();
                    Close();
                });
            if(offer.Length==0 && j.ShikaiUnlocked && !j.BankaiUnlocked)
                Button(main,(j.BankaiQuestStarted?"Bankai quest":"Begin Bankai quest")+"   /   "+Journey.BankaiQuestName,BankaiQuest);
            if(offer.Length==0 && j.CanSurvey && !j.VollstandigUnlocked)
                Button(main,j.SurveyForm+"   /   "+j.SurveyTitle,QuincyQuest);
            if(offer.Length==0 && Form==5 && !j.SegundaEtapa)
                Button(main,(j.ResurreccionUnlocked?"Segunda Etapa":"Resurrección")+"   /   "+j.ArrancarQuestTitle,ArrancarQuest);
            if(Form==3 && !j.HollowEvolutionComplete)Button(main,"Evolution   ·   M   /   "+j.HollowQuestName,OpenMastery);
            AddPlatformJournal(main);
            AddEchoJournal(main);
            AddBorrowedSecondJournal(main);
            if(!chapterReady)Button(main,"Story & chapter history",OpenStory);
            AddLocalStory(main);
            if(j.Cleared==3)Button(main,$"Contracts   ·   Lv {j.ContractTier}   /   F2",OpenContracts);
            Button(main,"Map, skills & activities",JournalTools);
        }
        var combat=LedgerCard(kit,"COMBAT KIT","89dfd4",j.ActiveSchool?.Motif??Motif.Star,"CombatKitCard");
        Copy(combat,j.ActiveSchool?.Title??j.ReleaseTitle,20,"fff4df");
        if(!j.OpeningActive)
        {
            Copy(combat,$"Build {(j.UsingB?"B":"A")}   ·   {j.ActivePlan.Signature}   ·   {j.ActiveDiscipline?.Name??"No race technique"}",15,"d8e4ee");
            LedgerHotbar(combat,j.EquippedSkills(),"JourneyHotbar");
            if(j.ReleaseUnlocked && j.ActiveSchool==null)
            {
                Button(combat,"Choose your first school",FirstSchool);
                combat.GetChild<Button>(-1).Name="JourneyFirstSchool";
            }
            Button(combat,"Skills & hotbar   /   F1",OpenSkills);
            Button(combat,"Training & builds   /   B",OpenTraining);
            if(CompanionBondBook.Enabled&&j.Companion!=0)
            {
                Button(combat,$"Track companion bond · {j.CompanionRoosts(j.Companion)}/2 roosts",TrackCompanionBond);
                combat.GetChild<Button>(-1).Name="JourneyCompanionBond";
            }
            if(TrainingFolioBook.Enabled&&j.Awakened)Button(combat,$"Training folios   ·   {j.TrainingFolioCount}/3 learned",TrackTrainingFolios);
        }
        Button(combat,"My path   ·   "+Journey.ArsenalTitle(j.Route)+" & focus   /   G",()=>OpenPath());
        AddMasterReleaseCard(kit);

        if(FormationCitationBook.Enabled&&j.Awakened&&!j.OpeningActive)Button(combat,$"Formation citations   ·   {j.FormationCitationCount}/2 earned",OpenFormationCitations);
        if(j.CanManageBattleSets)Button(combat,$"Battle sets   ·   {Enumerable.Range(0,Journey.BattleSetCount).Count(j.BattleSetAvailable)}/{Journey.BattleSetCount} recorded",OpenBattleSets);
        // A guardian's trophy is earned but not auto-equipped. Keep the
        // loadout choice reachable here after the short victory notice ends.
        var owned=j.OwnedTrophies();
        if(!j.OpeningActive && owned.Length>0)
        {
            var active=j.Trophy;
            string title=active.Id==0?"No trophy equipped":active.Name+" · Rank "+active.Rank+"/5";
            string detail=string.Join("\n",owned.Select(item=>
                (item.Id==active.Id?"Equipped: ":"Available: ")+item.Name+" · "+item.Effect));
            var trophy=Section(kit,"BOSS TROPHIES",title,detail+"\nGuardians, raid bosses and contract elites only.","f4c574",Motif.Fang,"TrophyCard");
            Button(trophy,active.Id==0?"Equip a boss trophy":"Change or remove boss trophy",()=>OpenTrophies(true));
        }

        if(!j.OpeningActive)
        {
            var exploration=LedgerCard(kit,"THREE REALMS","f4c574",Motif.Wing,"RealmProgressCard");
            Copy(exploration,$"Story guardians   {j.Cleared}/3",18,"fff4df");
            LedgerRealmTrail(exploration);
            ReturnRoutesJournal(exploration);
            if(j.ChronicleOpen)
            {
                Copy(exploration,$"Spirit Chronicle   ·   {j.ChronicleTotal}/9   /   {j.ChronicleCount(j.Realm)}/3 here",15,"d8e4ee");
                LedgerProgress(exploration,"ChronicleProgress",j.ChronicleTotal,9,new Color("89dfd4"));
                Button(exploration,"Outer atlas   /   Spirit Chronicle",OpenChronicle);
            }
            // Only an accepted, unfinished optional story gets a ledger shortcut.
            // Keep the main chapter and release unlock cards unchanged.
            if(NameTrailLive&&j.NameTrail is not (NameTrailStage.Offered or NameTrailStage.Complete))
                Button(exploration,"Optional story   /   "+NameTrailTitle,OpenNameTrail);
            if(TransmissionLocal)
            {
                Button(exploration,"Last transmission · "+(j.LastTransmission==TransmissionStage.Offered?"Mio":LastTransmissionBook.Open(j.LastTransmission)?"Supply cache":"Track next step"),TrackTransmission);
                exploration.GetChild<Button>(-1).Name="JourneyLastTransmission";
            }
            if(MawChoiceLocal)
            {
                Button(exploration,"Scout's two fears · "+(j.MawRemembrance!=MawChoice.None?"Remember at Moonwell":"Track next step"),TrackMawChoice);
                exploration.GetChild<Button>(-1).Name="JourneyMawChoice";
            }
            WatchLanternJournal(exploration);
            Button(exploration,"Realm map   /   Z",OpenTownMap);
        }
        Button(list,"Resume   ·   J",Close);
    }
}

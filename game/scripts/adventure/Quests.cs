using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    readonly Vector3 boardPos=new(10,0,-8.65f);
    readonly Vector3 courierPos=new(-7,0,4);
    readonly Vector3 memoryPos=new(38,0,0);
    Node3D memory=null!;
    Node3D clue=null!;
    Vector3 CluePos=>new(-34-j.Realm*7,0,0);
    CourierMemory LocalMemory=>CourierMemory.All[j.Realm];
    string Courier=>LocalMemory.Person;
    string Relic=>LocalMemory.Relic;
    bool TrackCourierMemory(Talent perk)
    {
        if(duel||CourierMemory.For(perk) is not {} quest)return false;
        switch(j.CourierRoute(perk))
        {
            case CourierMemoryAction.Accept:SetTownPin("Courier · "+quest.Person,courierPos);return true;
            case CourierMemoryAction.Recover:SetTownPin("Lost "+quest.Relic,memoryPos);return true;
            case CourierMemoryAction.Return:SetTownPin("Return to "+quest.Person,courierPos);return true;
            case CourierMemoryAction.RealmGate:SetTownPin("Realm gate · "+Journey.RealmLabel(quest.Realm),gatePos);return true;
            default:return false;
        }
    }
    string Story=>j.Realm switch{
        0=>"The crossing bell used to lead lost souls home. Last night it rang backwards. Now the Hollows wear pieces of it like teeth.",
        1=>"The bell points to a walled city in Soul Society. Its guards stole the clapper to silence the cries coming from the sand.",
        _=>"The missing voices are here, trapped in a choir of bone. Break the choir and the bell will lead them home."};
    void AddQuestSites(){
        var npc=new Actor(worldActors,1,"!   "+Courier+"   /   Courier"){Pos=courierPos};
        npc.Root.RotationDegrees=new(0,180,0);
        void Plank(Vector3 offset,Vector3 size,string color){
            worldActors.AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=size},Position=boardPos+offset,
                MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(color)}});
        }
        foreach(int s in new[]{-1,1})Plank(new(s*.83f,1,0),new(.15f,2,.15f),"50332a");
        Plank(new(0,1.42f,0),new(2,1.22f,.14f),"754130");
        Plank(new(0,2.08f,0),new(2.3f,.16f,.55f),"252133");
        for(int i=-1;i<=1;i++)Plank(new(i*.54f,1.44f,.081f),new(.45f,.73f,.02f),"ffebbf");
        Actor.Label(worldActors,"!   Job board",2.5f,new Color("ffda84")).Position+=boardPos;
        memory=new Node3D{Position=memoryPos,Visible=j.Errands[j.Realm]==1};worldActors.AddChild(memory);
        memory.AddChild(new MeshInstance3D{Mesh=new PrismMesh{Size=new(.8f,1.4f,.8f)},Position=Vector3.Up,MaterialOverride=Glow(cyan)});
        Actor.Label(memory,"◆   Lost "+Relic,2,cyan);
        clue=new Node3D{Position=CluePos,Visible=j.NeedsClue};worldActors.AddChild(clue);
        clue.AddChild(new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=.25f,BottomRadius=.65f,Height=1.2f},Position=Vector3.Up*.6f,MaterialOverride=Glow(new Color("f9a43a"))});
        Actor.Label(clue,"◆   "+j.Clue,2,Colors.Gold).VisibilityRangeEnd=65;
    }
    bool Near(Vector3 p)=>body.Position.DistanceTo(p)<3.6f;
    string Prompt(){
        if(WritDutyPrompt() is {Length:>0} writ)return writ;
        if(ScoutEscortPrompt() is {Length:>0} escort)return escort;
        if(PitchCatchPrompt() is {Length:>0} catchPrompt)return catchPrompt;
        if(j.NeedsClue&&Near(CluePos))return "E Examine the "+j.Clue;
        if(Near(mentorPos))return practice!=null?"E End practice":j.InTraining?"E Resume training with Nao":"E Speak with Nao";
        if(Near(gatePos))return PassagePromptSuffix("E Cross the realm gate");
        if(Near(boardPos))return "E Read the job board";
        if(Near(courierPos))return "E Speak with "+Courier;
        if(memory.Visible&&Near(memoryPos))return "E Recover the "+Relic;
        if(AtPlatform)return PlatformPrompt;
        if(ArrowInteraction)return ArrowPrompt();
        if(NearOriginEcho)return CanReadHere ? "E "+j.PersonalEcho!.Title : "E Clear the nearby threat first";
        string light=EventPrompt();
        if(light.Length>0)return light;
        if(RoostPrompt() is {Length:>0} roost)return roost;
        string settlement=SettlementPrompt();
        if(settlement.Length>0)return settlement;
        if(NearbyChime() is >=0 and var site)return ChimePrompt(site);
        if(NearbyStamp() is >=0 and var stamp)return "E "+StampActions[stamp];
        if(NearPitchBench())return PitchBenchPrompt();
        if(j.Realm!=0&&RealmVisitPrompt() is {Length:>0} trip)return PassagePromptSuffix(trip);
        if(SkylineRelayPrompt() is {Length:>0} relay)return relay;
        if(OrreryCalibrationPrompt() is {Length:>0} orrery)return orrery;
        if(TransmissionPrompt() is {Length:>0} transmission)return transmission;
        if(WatchLanternPrompt() is {Length:>0} watch)return watch;
        if(NearFieldSite() is int fieldSite)return FieldPrompt(fieldSite);
        string chronicle=ChroniclePrompt();
        if(chronicle.Length>0)return chronicle;
        if(WindwardSurveyPrompt() is {Length:>0} survey)return survey;
        string quietRoad=QuietRoadPrompt();
        if(quietRoad.Length>0)return quietRoad;
        string namePrompt=NameGuestPrompt();
        if(namePrompt.Length>0)return namePrompt;
        string local=ResidentPrompt();
        if(local.Length>0)return local;
        string traveler=SpiritTravelerPrompt();
        return traveler.Length>0?traveler:TownLifePrompt();
    }
    void Interact(){
        if(TryWritDutyGate())return;
        if(TryScoutEscortInteract())return;
        if(TryPitchCatchInteract())return;
        int r=j.Realm;
        if(j.NeedsClue&&Near(CluePos)){
            Progress(j.Investigate());
            if(PartyJoined)ShareDiscovery(false);
            ShowGuardianClue();
        }else if(Near(mentorPos)){
            if(practice!=null)EndPractice();
            else Guide();
        }else if(Near(gatePos)){
            if(RaidActive||ContractActive){BattleInProgress();return;}
            var list=Menu("Realm gate","Follow the bell through the veil. Defeat each realm’s guardian to open the next crossing.");
            for(int i=0;i<3;i++){
                int dest=i;
                var name=new[]{"Human World  /  Karakura","Soul Society  /  Seireitei","Hueco Mundo"}[i];
                Button(list,name+(i==r?"    ·    Here":!j.CanTravel(i)?"    ·    Sealed":""),()=>{
                    if(Online){TravelTogether(dest);return;}
                    Close();if(dest==r)return;
                    string msg=j.Travel(dest);
                    if(j.Realm==dest)
                    {
                        Build();Progress(msg);audio.PlayRealmGate(r==2||dest==2);Guide();ReturnRoutesAfterCrossing();
                    }
                    else Notify(msg);
                });
            }
            OfferPassage(list);
            OfferReturnRoutesGate(list);
            OfferChroniclePaths(list,-1);
            Button(list,"Leave",Close);
        }else if(Near(boardPos)){
            int n=j.Jobs[r];
            bool precisionJob=j.PrecisionBounty(r);
            var list=Menu("Job board  /  "+j.RealmName,precisionJob?
                "Precision patrol · Prove three DIFFERENT hostile road patrols. Dodge or parry just before a real attack, then land LMB counter on that same foe. A miss, ordinary hit or repeat on the same patrol does not count. Solo only. Return for the same 36 XP and 18 coins.":
                "Clear the roads of three "+j.EnemyName+" Hollows. Return here for 36 XP and 18 coins. This posting repeats.");
            if(n<0)
            {
                Button(list,"Accept bounty",()=>{if(j.Realm!=r||!j.BeginBounty(false))return;Close();Progress("Bounty accepted");});
                if(j.Awakened&&!Online&&!OnlineBusy&&!duel)
                {
                    LedgerText(list,"ALTERNATIVE ASSIGNMENT · Precision patrol",18,"f4c574");
                    LedgerText(list,"Choose instead to prove your timing against three different hostile patrols: perfect defense, then land the counter on the same foe. Kills are not required. Same reward, one active bounty.",16,"d8e4ee");
                    Button(list,"Accept precision patrol",()=>{
                        if(j.Realm!=r||Online||OnlineBusy||!j.BeginBounty(true))return;
                        ResetPrecisionBountyWitness();Close();Progress("Precision patrol accepted · 0/3");
                    });
                }
            }
            else if(n==3)Button(list,"Collect reward",()=>{Close();Progress(j.Collect(true));});
            else
            {
                Button(list,$"In progress   ·   {n} / 3",Close);
                if(precisionJob)Button(list,"Abandon precision patrol",()=>{
                    if(j.Realm!=r||!j.AbandonPrecisionBounty())return;
                    ResetPrecisionBountyWitness();Close();Progress("Precision patrol abandoned · No reward");
                });
            }
            Button(list,"Hunt contracts   ·   F2",OpenContracts);
            Button(list,"Leave",Close);
        }else if(Near(courierPos)){
            int step=j.Errands[r];
            var quest=LocalMemory;var perk=quest.Reward;
            var list=Menu(Courier+"  /  Lost in transit",step==3?"I delivered it just in time. Thank you.":
                $"I dropped a {Relic} on the east road. It’s the only thing a wandering soul remembers from home. Can you find it?   ·   50 XP  /  25 coins");
            if(quietImprintEnabled)OfferQuietImprint(list,step);
            var reward=LedgerText(list,(step==3?"MEMORY RETURNED":"OPTIONAL PASSIVE REWARD")+"   /   "+perk.Name,18,"f4c574");
            reward.Name="CourierPassiveReward";
            LedgerText(list,perk.Effect+"\n"+(j.Awakened?"One passive slot · Equip explicitly in F1 Schools & perks / Passives.":
                "Earn this memory now; its passive becomes usable after awakening."),16,"d8e4ee").Name="CourierPassiveEffect";
            if(step==0)Button(list,"Accept request",()=>{Close();memory.Show();j.Errands[r]=1;Progress("Follow the east road past the board.");});
            if(step==1)Button(list,"Track lost "+Relic,()=>TrackCourierMemory(quest.Perk));
            if(step==2)Button(list,"Return the "+Relic,ReturnRelic);
            if(step==3&&j.HasTalent(quest.Perk))
                Button(list,"View "+perk.Name+" in Passives",()=>OpenSkills(false,selectedPassive:quest.Perk));
            if(r==0&&j.HasStub)Button(list,"Ask about the punched stub",PlatformJournal);
            Button(list,"Leave",Close);
        }else if(memory.Visible&&Near(memoryPos)){memory.Hide();j.Errands[r]=2;Progress("Return to "+Courier);if(PartyJoined)ShareDiscovery(true);}
        else if(AtPlatform)OpenPlatform();
        else if(ArrowInteraction)InspectArrow();
        else if(NearOriginEcho)InspectOriginEcho();
        else if(EventPrompt().Length>0)InteractEvent();
        else if(InteractRoost())return;
        else if(SettlementPrompt().Length>0)TalkSettlement();
        else if(NearbyChime() is >=0 and var site)AtChime(site);
        else if(NearbyStamp() is >=0 and var stamp)VisitStamp(stamp);
        else if(NearPitchBench())InspectPitchBench();
        else if(j.Realm!=0&&RealmVisitPrompt().Length>0)InteractRealmVisit();
        else if(InteractSkylineRelay())return;
        else if(InteractOrreryCalibration())return;
        else if(InteractTransmission())return;
        else if(InteractWatchLantern())return;
        else if(NearFieldSite() is int fieldSite)FieldConversation(fieldSite);
        else if(ChroniclePrompt().Length>0)InteractChronicle();
        else if(InteractWindwardSurvey())return;
        else if(InteractQuietRoad())return;
        else if(NameGuestPrompt().Length>0)OpenNameGuest();
        else if(ResidentPrompt().Length>0)TalkResident();
        else if(SpiritTravelerPrompt().Length>0)TalkSpiritTraveler();
        else InteractTownLife();
    }
    Foe? practice;
    void Practice(){
        if(ContractActive){OpenContracts();return;}
        Close();
        if(practice!=null){EndPractice();return;}
        ResetFlow();
        dodge=recovery=0;
        // Keep the sparring lane clear of Nao, the board and the courier.
        body.Position=mentorPos+Vector3.Back*3;
        body.Velocity=Vector3.Zero;
        body.ResetPhysicsInterpolation();
        yaw=Mathf.Pi*.5f;
        player.Root.Rotation=Vector3.Up*yaw;
        var start=body.Position+Vector3.Left*2.88f;
        var target=new Actor(worldActors,3,"Training Hollow",true){Pos=start};
        target.Root.Rotation=Vector3.Up*(-Mathf.Pi*.5f);
        practice=new Foe(target,start,1000,false);
        foes.Add(practice);
        ToggleFocus();focus=practice;
        Notify(j.InTraining?"Complete the remaining drills here or in the field.":"Close in, hold LMB and tap Space on impact.");
    }
    void EndPractice(){
        if(practice==null)return;
        if(focus==practice)ToggleFocus();
        if(pending?.Target==practice)CancelBasic();
        if(lastHit==practice)lastHit=null;
        if(counterTarget==practice)counterTarget=null;
        ClearWarning(practice);
        foes.Remove(practice);practice.A.Root.QueueFree();practice=null;
    }
    void FinishLessons(){
        finishDrills=false;
        EndPractice();
        if(j.Awakened||j.Route==0||panel!=null)return;
        var mark=Closest(150);
        if(mark!=null){
            yaw=Facing(Flat(mark.A.Pos-body.Position));
            player.Root.Rotation=Vector3.Up*yaw;
            ClearCamera();
        }
        string path=Journey.RouteName(j.Route);
        var list=Menu("Nao   /   Your first hunt",
            "“You’ve learned to hit a target. Now watch what it does before it hits back.”\n\n"+
            $"Hunt Bell Thieves   ·   {j.Kills}/3     /     Awaken as {path}\n"+
            $"You’ll learn {Journey.ArtName(j.Route,0)} and {Journey.ArtName(j.Route,1)}.\n\n"+
            "Follow the diamond. Use WASD to close in and Tab to lock on. Hold LMB to chain three strikes. Dodge with Shift as the red ring closes. Return here to heal.");
        if(j.Jobs[0]<0)Button(list,"Take Nao’s bounty and hunt   ·   36 XP + 18 coins",()=>{
            if(!j.BeginBounty(false))return;
            Close();Progress("Defeat three Bell Thieves, then collect at the job board.");
        });
        Button(list,"Head out",Close);
        Button(list,"Spend focus   ·   B",OpenTraining);
        Button(list,"Preview "+path+" arts   ·   L",OpenArts);
    }
    void Guide(){
        var advice=j.Route==0
            ?"Choose a journey. Start as a human, then awaken by completing three different drills and hunting three Bell Thieves in any order."
            :j.Awakened?j.Objective:Journey.OriginText(j.Route)+$"\n\nDrills {j.Training}/3   ·   Bell Thieves {j.Kills}/3   ·   Complete both to awaken.";
        var list=Menu("Nao  /  "+j.Title,Story+"\n\n"+advice);
        if(j.Route!=0)Button(list,j.StoryLabel,OpenStory);
        if(j.Route!=0)Button(list,"Next steps   ·   G",OpenCoach);
        if(j.Awakened&&!j.NeedsClue)Button(list,"Recall the "+j.Clue,ShowGuardianClue);
        if(j.InTraining)Button(list,"Resume drills   ·   "+j.Training+" / 3",practice==null?Practice:Close);
        if(j.Awakened)Button(list,Journey.TrialName(j.Route)+"   ·   "+(j.ReleaseUnlocked?"Release":"Field trial"),()=>OriginJournal(Guide));
        if(j.Awakened)Button(list,MasteryName+"   ·   M",OpenMastery);
        if(j.Awakened)Button(list,"District   ·   I",OpenDistrict);
        if(TrainingFolioBook.Enabled&&j.Awakened&&!j.OpeningActive)Button(list,"Training folios · Learn a combat passive",OpenTrainingFolios);
        if(!j.IsTestRun)Button(list,j.Route==0?"Choose your journey":"Switch journeys",OpenJourneys);
        if(!j.InTraining)Button(list,practice==null?"Practice combos   ·   Summon a training Hollow":"End combo practice",Practice);
        if(j.Coins>=10&&!duel)Button(list,"Restore health and spirit   ·   10 coins",()=>{Close();j.Rest();life=MaxLife;energy=100;Progress("Refreshed");});
        Button(list,"Leave",Close);
    }
    string Extras(){
        int n=j.Jobs[j.Realm];
        string job=n<0?"":n==3?"\nClaim your bounty   "+BearingTo(boardPos):j.PrecisionBounty(j.Realm)?$"\nBoard · Precision patrol {n}/3":$"\nBoard · Hollows {n}/3";
        string errand=j.Errands[j.Realm] switch{
            1=>"\nRecover the "+Relic+"   "+BearingTo(memoryPos),
            2=>"\nReturn to "+Courier+"   "+BearingTo(courierPos),_=>""};
        return job+errand+(j.Allegiance!=Banner.None?FactionHint():"")+EventHint();
    }
    void Journal(){
        if(!duel && j.Route!=0){JourneyOverview();return;}
        JournalTools();
    }
    void JournalTools(){
        var list=Menu("Journal  /  "+j.Coins+" coins",duel?hud.QuestTitle+"\n"+hud.Objective:
            Story+Extras()+"\n\nNorth · Guardian     East · Job board     West · Gate & courier");
        if(!duel&&j.Route!=0)Button(list,j.StoryLabel,OpenStory);
        if(!duel&&j.Route!=0)Button(list,"My path   ·   G",()=>OpenPath());
        if(!duel&&j.Route!=0)Button(list,"Skills & hotbar   ·   F1",OpenSkills);
        if(!duel)Button(list,j.RealmName+" map   ·   Z",OpenTownMap);
        if(!duel&&j.Route!=0)Button(list,"Combat style   ·   "+Journey.RouteName(j.Route),OpenIdentity);
        if(!duel&&j.Route!=0)Button(list,"Arts & unlocks   ·   L",OpenArts);
        if(!duel&&j.Route!=0)Button(list,Journey.RouteName(j.Route)+"   /   "+Journey.TrialName(j.Route),()=>OriginJournal(Journal));
        if(!duel&&j.Awakened)Button(list,MasteryName+"   ·   M",OpenMastery);
        if(!duel&&j.Awakened)Button(list,"District   ·   I    /    Raid, factions and settlements",OpenDistrict);
        if(!duel)Button(list,$"Street stories   ·   {j.LocalVoices}/3",OpenStreetStories);
        if(!duel&&j.Awakened)Button(list,"Waylights   ·   H",OpenEvents);
        if(PartyJoined)Button(list,"Party story",OpenSharedStory);
        Button(list,"Combat controls",CombatJournal);
        if(!duel&&j.Awakened)Button(list,"Spiritual pressure and clashes",AdvancedCombatJournal);
        if(!duel&&!j.Awakened&&Near(mentorPos))Button(list,"Discuss a race quest with Nao",Guide);
        Button(list,"Back",Close);
    }
    void OriginJournal(Action back){
        string trial=!j.Awakened
            ?"Complete three different drills and defeat three Bell Thieves in either order. After awakening, fight in the field to earn your release."
            :j.OriginComplete && !j.ReleaseUnlocked?j.OriginEnding+"\n\n"+j.ArrancarQuestTitle+"\n"+j.ArrancarQuestHint
            :j.ReleaseUnlocked?j.OriginEnding+"\n\nV   /   "+j.ReleaseDescription+
                $"\n\nLand hits on live foes to fill the gauge. Press V when full for {ReleaseState.Duration} seconds of power."
            :$"Release trial   ·   {j.OriginStep} / 3 complete\n{j.OriginChecklist()}\n\nLand these moves in order on live enemies. You can switch targets between steps. Earn 35 XP and 15 coins."+
                (j.Route==5?" Then accept Vela’s commission in J.":"");
        if(j.Route is 2 or 5 && j.ReleasePath.Length>0)trial+="\n\n"+j.ReleasePath;
        if(j.ShikaiUnlocked)trial+="\n\n"+(j.BankaiUnlocked?
            "Press V again during Shikai to invoke Bankai. Gain a fresh release window, +25% damage and an 8 m finisher.":
            "Bankai   /   "+Journey.BankaiQuestName+"\n"+j.BankaiRequirements);
        string skills=$"{j.KeyForArt(1)}   {Journey.ArtName(j.Route,0)}      {j.KeyForArt(2)}   {Journey.ArtName(j.Route,1)}   ·   Awakening\n"+
            $"{j.KeyForArt(3)}   {Journey.ArtName(j.Route,2)}   ·   Lv 4      {j.KeyForArt(4)}   {Journey.ArtName(j.Route,3)}   ·   Lv 6";
        var list=Menu(Journey.TrialName(j.Route),Journey.OriginText(j.Route)+"\n\n"+trial+"\n\n"+skills);
        Button(list,j.ReleaseBuildStages().Split?"V   /   Resurrección & Segunda · build stats":
            $"V   /   {j.TechniqueName(12)}   ·   {j.ReleaseStat}",OpenIdentity);
        Button(list,"Skills & hotbar   ·   F1",OpenSkills);
        Button(list,"Back",back);
    }
    void CombatJournal(){
        var list=Menu("Combat controls","WASD move   /   Space jump   /   Mouse wheel zoom\nTab toggles target lock. Hold LMB to chain hits. In the field, tap Space on impact to launch, then keep attacking in the air. Cancel into guard, dodge or an unlocked skill.\n\nTap RMB just before impact, then strike to counter. In the field, a perfect dodge with Shift also opens a counter. Stay inside the clear center of ring attacks.\n\nHunters close fast. Flankers circle and break away after striking. Sentries wind up for a wider swing.\n\n"+
            (j.Awakened?$"{j.KeyForArt(1)}   {j.Skill(1)}      {j.KeyForArt(2)}   {j.Skill(2)}\n{j.KeyForArt(3)}   {j.Skill(3)}   ·   Lv 4      {j.KeyForArt(4)}   {j.Skill(4)}   ·   Lv 6":$"{j.KeyForArt(1)}   Palm Bolt   ·   Awaken to learn your path’s techniques."));
        Button(list,"Back",Journal);
    }
    void AdvancedCombatJournal(){
        var list=Menu("Spiritual pressure and clashes",
            "Q   /   Hold to sense enemies and objectives.\n\n"+
            "R   /   Suppress your pressure for 10 SP. Strike an unaware enemy for an ambush, or press R again for a 15 SP burst. The burst staggers nearby ordinary foes and draws others toward you.\n\n"+
            $"X   /   Challenge a direct strike inside its warning or face a locked foe at 4–18 m with {j.Skill(1)} ready and 15 SP. Stay grounded. Intercept a charging beam with {j.Skill(1)}{(Form==5?" or Cero":"")}.\n\n"+
            "Stats and technique determine impact. The weaker attack must reach 80% of the stronger to clash. Otherwise the stronger attack deals the remaining fraction. A Bala with half the impact of Gran Rey Cero blocks half its damage.\n\n"+
            "Tap X as the marker enters each gold band. Shift + X strengthens a melee beat. Hold Shift to feed spirit into a beam. Esc concedes the clash. Wait seven seconds before challenging again.");
        Button(list,"Back",Journal);
    }
    // Same stored preference and same existing toggle, reachable before the
    // opening has granted other menus. Legacy rollback retains old placement.
    void AddCameraMovementOption(VBoxContainer list){
        Button(list,cinematic?"Camera movement    /    Cinematic":"Camera movement    /    Reduced",()=>{
            cinematic=!cinematic;ClearCamera();SavePreferences();MainMenu();
        });
    }
    void MainMenu(){
        var list=Menu(wardrobe.Name,(j.OpeningActive?j.OpeningPlace:j.RealmName)+"   /   "+j.Race+"   /   Level "+j.Level);
        Button(list,"Resume",Close);
        if(GraphicsQualityMenuAvailable())
            Button(list,"Graphics quality   ·   "+(graphicsQuality?.Selection??GameGraphicsQuality.Tier.Quality),OpenGraphicsQuality);
        if(j.OpeningActive){
            Button(list,"My path   ·   G",()=>OpenPath());
            Button(list,"Current objective",OpeningJournal);
            Button(list,"Return to checkpoint",RetryOpening);
        }
        if(j.IsTestRun){
            Button(list,"Admin   ·   F10",OpenAdmin);
            Button(list,"Discard test and return to characters",EndTest);
        }
        else if(!duel){
            Button(list,"Save character",()=>{
                Close();
                if(SaveCharacter()){saveAt=0;Notify(wardrobe.Name+"   ·   Progress saved");}
                else {saveAt=time+5;Notify("Save failed. Check disk access.");}
            });
            if(!Online)Button(list,"Load or create character",OpenJourneys);
            Button(list,"Save and quit",SaveAndQuit);
        }
        if(j.OpeningActive){
            if(!OS.GetCmdlineUserArgs().Contains("--legacy-opening-camera-menu"))AddCameraMovementOption(list);
            return;
        }
        Button(list,"Journal",Journal);
        if(!duel)Button(list,j.RealmName+" map   ·   Z",OpenTownMap);
        if(!duel&&!j.IsTestRun)Button(list,Online?"Party   ·   O":"Online co-op   ·   O",OpenOnline);
        if(!Online&&!j.IsTestRun)Button(list,"Duel a friend   ·   P",NetworkMenu);
        if(!duel){
            if(j.Route!=0)Button(list,"My path   ·   G",()=>OpenPath());
            if(j.Route!=0)Button(list,"Skills & hotbar   ·   F1",OpenSkills);
            if(j.Route!=0)Button(list,"Arts & unlocks   ·   L",OpenArts);
            if(j.Awakened)Button(list,MasteryName+"   ·   M",OpenMastery);
            if(j.Awakened)Button(list,"District   ·   I    /    Raid, factions and settlements",OpenDistrict);
            if(j.Cleared==3)Button(list,"Hunt contracts   ·   F2",OpenContracts);
            Button(list,"Training & builds   ·   B",OpenTraining);
            Button(list,"Movement   ·   N",OpenMovement);
            Button(list,"Kendo   ·   K    /    "+Kendo.Styles[swordStyle].Name,OpenKendo);
            Button(list,"Character creation   ·   C",OpenStudio);
        }
        AddCameraMovementOption(list);
        if(duel)Button(list,"Quit game",()=>GetTree().Quit());
    }
    void Close(){
        // Opening/closing a menu should not replay a buffered technique.
        flow.DropTechnique();
        panel?.QueueFree();panel=null;Input.MouseMode=Input.MouseModeEnum.Captured;
    }
    readonly Font menuHeading=new SystemFont{FontNames=["Georgia","Times New Roman"],FontWeight=700};
    VBoxContainer Menu(string title,string subtitle){
        Close();Input.MouseMode=Input.MouseModeEnum.Visible;
        var shade=new ColorRect{Color=new Color("080e19cd")};menus.AddChild(shade);panel=shade;
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // The longer trial and pause menus must stay accessible on short windows.
        var scroll=new ScrollContainer{FollowFocus=true};shade.AddChild(scroll);
        scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var center=new CenterContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        scroll.AddChild(center);
        var card=new PanelContainer();center.AddChild(card);
        card.AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=new Color("101926fc"),BorderWidthTop=3,BorderColor=SpiritTone.Lightened(.28f),
            ShadowColor=new Color("03061080"),ShadowSize=14,
            ContentMarginLeft=30,ContentMarginRight=30,ContentMarginTop=24,ContentMarginBottom=24});
        var list=new VBoxContainer();card.AddChild(list);list.AddThemeConstantOverride("separation",9);
        void FitMenu()=>list.CustomMinimumSize=new(Mathf.Clamp(shade.Size.X-98,270,570),0);
        shade.Resized+=FitMenu;FitMenu();
        var h=new Label{Text=title,Modulate=new Color("ffe8bd"),AutowrapMode=TextServer.AutowrapMode.WordSmart};
        h.AddThemeFontOverride("font",menuHeading);
        h.AddThemeFontSizeOverride("font_size",27);list.AddChild(h);
        var copy=new Label{Text=subtitle,AutowrapMode=TextServer.AutowrapMode.WordSmart,Modulate=new Color("d3dfed")};
        copy.AddThemeConstantOverride("line_spacing",3);
        list.AddChild(copy);
        return list;
    }
    void Button(VBoxContainer list,string label,Action action){
        var b=new Godot.Button{Text=label,CustomMinimumSize=new(0,42),
            MouseDefaultCursorShape=Control.CursorShape.PointingHand,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        static StyleBoxFlat Row(string fill,Color rule)=>new(){BgColor=new Color(fill),BorderColor=rule,
            BorderWidthLeft=3,ContentMarginLeft=12,ContentMarginRight=12,ContentMarginTop=7,ContentMarginBottom=7};
        b.AddThemeStyleboxOverride("normal",Row("1e2b3d",new Color("41546c")));
        b.AddThemeStyleboxOverride("hover",Row("31455d",SpiritTone.Lightened(.5f)));
        b.AddThemeStyleboxOverride("pressed",Row("0d131e",new Color("f1c883")));
        b.AddThemeColorOverride("font_color",new Color("f6f2e9"));
        b.AddThemeColorOverride("font_disabled_color",new Color("a5b3c7"));
        b.AddThemeColorOverride("font_hover_color",new Color("ffe5ad"));
        b.Pressed+=action;list.AddChild(b);
    }
}

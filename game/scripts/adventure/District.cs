using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    bool InsideRaid(Vector3 position) => RaidActive && InRaid(position);

    void BattleInProgress()
    {
        if(ContractActive){OpenContracts();return;}
        var list=Menu(RaidActive?RaidName:"West watch",
            "End this battle before switching modes. You can start again whenever you like.");
        Button(list,RaidActive?"Raid":"West watch",RaidActive?OpenRaid:OpenWar);
        Button(list,"Keep playing",Close);
    }

    void OpenDistrict()
    {
        if(duel)return;
        if(!j.Awakened){
            var intro=Menu("Around the district","Finish Nao’s drills and your first hunt to unlock settlements and faction battles. Raids open after you defeat the local guardian.");
            if(j.Route!=0)Button(intro,"Next steps   ·   G",OpenCoach);
            Button(intro,"Back",Close);
            return;
        }
        string raidStatus=RaidActive?"In progress":j.RaidCleared?"Cleared":j.Cleared>j.Realm?"Open":"Sealed";
        string watchStatus=WarActive?"Contested":j.WestBanner;
        var list=Menu("District   /   "+j.RealmName,j.DistrictReport);
        var accent=new Color("9ce8dc");
        var local=Settlement.All.Where(p=>p.Realm==j.Realm);
        string roads=string.Join("\n",local.Select(p=>$"{p.Road}   ·   {p.Name}    /    {(j.Settled(p.Origin)?"Restored":"Needs help")}"));
        list.AddChild(new Label{Text=roads,Modulate=accent,AutowrapMode=TextServer.AutowrapMode.WordSmart});
        string supply=j.SupplyPacked?j.PackedSupply.Name+" packed":"No supply packed";
        string play=Guest?"The leader starts battles. Each ally keeps their own rewards.":
            "Play alone or with friends. These activities are optional.";
        list.AddChild(new Label{Text=play,AutowrapMode=TextServer.AutowrapMode.WordSmart,Modulate=new Color("d3dfed")});
        Button(list,$"Settlements   ·   {j.SettlementCount}/5     /     {supply}",OpenSettlements);
        Button(list,$"Spirit Chronicle   ·   {j.ChronicleCount(j.Realm)}/3    /    Outer atlas",OpenChronicle);
        if(WindwardSurveyReady)Button(list,WindwardSurveyMenuCaption(),TrackWindwardSurvey);
        if(j.NameTrailAvailable)Button(list,"Optional story   ·   "+NameTrailTitle,OpenNameTrail);
        Button(list,"Hunt contracts   ·   F2    /    "+(j.Cleared==3?"Lv "+j.ContractTier:"Sealed"),OpenContracts);
        Button(list,"West watch    /    "+watchStatus,OpenWar);
        Button(list,"South raid    /    "+RaidName+"   ·   "+raidStatus,OpenRaid);
        Button(list,"Boss trophies   /   "+j.Trophy.Name,OpenTrophies);
        Button(list,"Factions   ·   T    /    "+j.FactionName,OpenFactions);
        if(j.RaidCleared)Button(list,"Ring the bell   ·   Return to Nao",RingHome);
        Button(list,"Return to field",Close);
    }

    void OpenTrophies()=>OpenTrophies(false);

    bool TrophyEditLocked=>RaidActive||ContractActive||MovementCombat;

    void OpenTrophies(bool fromJourney)
    {
        bool locked=TrophyEditLocked;
        var list=Menu("Boss trophies",
            "Equip one trophy against guardians, raid bosses and contract elites. The local guardian grants rank 1. The Bell Eater grants rank 2. Each Dread victory adds a rank up to 5.\n\n"+
            (locked?"Leave combat and finish the hunt or raid to switch.":"Choose a trophy to equip it. Select it again to remove it."));
        for(int realm=0;realm<3;realm++){
            int rank=j.TrophyRank(realm);
            var item=new BossTrophy(realm+1,Math.Max(1,rank));
            string status=rank==0?"Locked":(j.Trophy==item?"Equipped   ·   ":"")+$"Rank {rank}/5";
            string label=$"{item.Name}   /   {item.Effect}\n{Journey.RealmLabel(realm)}   ·   {status}";
            if(locked||rank==0)list.AddChild(new Label{Text=label,Modulate=new Color("bfcddd"),AutowrapMode=TextServer.AutowrapMode.WordSmart});
            else Button(list,label,()=>{
                if(!TrophyEditLocked&&j.EquipTrophy(j.Trophy==item?0:item.Id))SaveJourney();
                OpenTrophies(fromJourney);
            });
        }
        Button(list,"South raid",OpenRaid);
        Button(list,fromJourney?"Back to Journey":"District",fromJourney?JourneyOverview:OpenDistrict);
        Button(list,"Return to field",Close);
    }

    void RingHome()
    {
        Close();
        if(!j.RaidCleared||duel)return;
        if(RaidActive||WarActive||practice!=null||courseGate!=null||MovementCombat||
            foes.Exists(f=>f.Hp>0&&Engaged(f))){
            Notify("Finish the activity or leave combat to ring the bell.");
            return;
        }
        ResetFlow();
        PlacePartyPlayer(PartyJoined?PartySpawn(LocalId):new Vector3(0,0,8));
        yaw=0;
        Pulse(body.Position,1.4f,cyan);
        audio.Play(AnimeSfxKind.KidoChime);
        Notify("The crossing bell called you home.");
    }

    void DistrictHud()
    {
        if(practice!=null||courseGate!=null)return;
        if(RaidActive){
            hud.QuestTitle=RaidName;
            hud.Objective=InRaid(body.Position)?
                (raidView.Second?"Second seal   ·   North and south":"First seal   ·   East and west")+
                (raid.Dread&&raidView.Round>0?$"\nOpening {raidView.Round} / {RaidProgress.MaxRounds}   ·   {(raidView.Second?"Finish":"Reach 50%")}":
                "\nStay inside for credit"): "Enter the gold circle\n"+BearingTo(RaidSite)+"   South road";
            if(factionOath is {} oath)hud.Objective+="\n"+oath.Hint(raid.Second,j);
            if(petalRead!=null)hud.Objective+="\n"+PetalCue(petalRead);
            hud.Objective+="\nI   Raid details";
        }else if(WarActive){
            hud.QuestTitle="West watch";
            hud.Objective=WarHint().TrimStart()+"\nI   Battle details";
        }else if(SettlementHint() is {Length:>0} directions){
            hud.QuestTitle="Settlements";
            hud.Objective=directions.TrimStart()+"\nI   District";
        }
    }

    // The restored bell stands on the edge of the plaza. It is personal to
    // this journey, including when another player hosts the shared fight.
    Node3D? crossingBell;
    void RefreshCrossing()
    {
        if(duel||!j.RaidCleared||crossingBell!=null)return;
        crossingBell=new Node3D{Position=new(-5,0,8)};
        worldActors.AddChild(crossingBell);
        var wood=new StandardMaterial3D{AlbedoColor=new Color("6c3430")};
        var ink=new StandardMaterial3D{AlbedoColor=new Color("21324b")};
        var bronze=new StandardMaterial3D{AlbedoColor=new Color("c79642"),Metallic=.46f,Roughness=.32f};
        var light=Glow(new Color("ffc971"));
        void Part(Mesh mesh,Vector3 at,Material pigment)=>crossingBell.AddChild(
            new MeshInstance3D{Position=at,Mesh=mesh,MaterialOverride=pigment});
        void BeamPart(Vector3 size,Vector3 at,Material pigment)=>Part(new BoxMesh{Size=size},at,pigment);
        foreach(int side in new[]{-1,1}){
            float x=side*1.24f;
            BeamPart(new(.2f,3.1f,.22f),new(x,1.55f,0),wood);
            BeamPart(new(.45f,.28f,.48f),new(x,.14f,0),ink);
            BeamPart(new(.23f,.11f,.25f),new(x,2.45f,0),bronze);
            Part(new CylinderMesh{Height=.52f,BottomRadius=.14f,TopRadius=.14f},new(x*.76f,2.32f,0),light);
        }
        BeamPart(new(3.3f,.22f,.28f),new(0,2.75f,0),wood);
        BeamPart(new(3.6f,.15f,1.4f),new(0,3.02f,0),ink);
        Part(new PrismMesh{Size=new(1.39f,.45f,3.58f)},new(0,3.32f,0),ink);
        crossingBell.GetChild<Node3D>(-1).RotationDegrees=new(0,90,0);
        Part(new CylinderMesh{Height=1.15f,TopRadius=.32f,BottomRadius=.58f},new(0,2,0),bronze);
        foreach(float y in new[]{1.44f,1.6f,2.42f}){
            float r=.6f-(y-1.44f)*.23f;
            Part(new TorusMesh{InnerRadius=r-.05f,OuterRadius=r+.015f},new(0,y,0),light);
        }
        BeamPart(new(.05f,.95f,.05f),new(0,1.02f,0),wood);
        Part(new SphereMesh{Radius=.13f,Height=.26f},new(0,.65f,0),bronze);
    }
}

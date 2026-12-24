using Godot;

namespace Adventure;

public partial class Expedition
{
    string? ContractLock(int tier)
    {
        if(Guest)return "The party leader chooses the contract.";
        if(!j.ContractUnlocked(tier))return j.Cleared<3?"Defeat all three story guardians to unlock contracts.":
            $"Finish the level {tier-2} contract to unlock this hunt.";
        if(ContractActive)return "Leave the current hunt first.";
        if(RaidActive||WarActive||practice!=null||courseGate!=null)return "Finish the current activity first.";
        if(j.LocalRift||j.Invasion!=RiftPhase.Quiet&&j.RiftRealm==Journey.RealmLabel(Contracts.Get(tier).Realm))
            return "Close the rift in the departure or destination realm first.";
        if(MovementCombat||foes.Exists(f=>f.Hp>0&&Engaged(f)))return "Leave combat to deploy.";
        if(PartyMembers.Values.Any(m=>m.Cleared<3))return "Everyone needs all three story guardians.";
        if(PartyMembers.Count>1&&!PartyReady)return "Everyone must ready up in O.";
        return null;
    }

    void OpenContracts() => ContractPage(ContractActive?contractTier:j.ContractTier);

    void ContractPage(int tier,bool detour=false)
    {
        if(duel||!Contracts.Valid(tier))return;
        if(ContractActive&&contractChoicePending){OpenDeferredContractRoute();return;}
        if(ContractActive){tier=contractTier;detour=contractDetour;}
        var hunt=Contracts.Get(tier);
        int step=ContractActive?contractStep:j.ContractStep(tier);
        int remaining=j.ContractRemainingXp(tier,step);
        string city=Journey.RealmLabel(hunt.Realm);
        string state=ContractActive?"In the field":j.ContractCleared(tier)?"Rematch":j.ContractUnlocked(tier)?"First clear":"Locked";
        if(tier==Contracts.Last&&j.ContractLadderComplete)
            state+=$"   ·   Ladder complete ({Contracts.Count}/{Contracts.Count})";
        string prize=remaining>0?$"{remaining} XP remaining   ·   ":"";
        string waves=string.Join("\n",Enumerable.Range(0,3).Select(i=>
            (i<step?"✓":i==step?"◆":"◇")+"   "+(i+1)+"     "+string.Join("   +   ",hunt.Pack(i,PartyMembers.Count,detour).Select(kind=>Contracts.Enemy(tier,kind).Name))));
        string? reason=ContractActive?null:ContractLock(tier);
        string note=reason??(Online?"Only matching checkpoints within 32 m earn credit. The party travels together.":
            "Your checkpoint and XP are saved after each wave.");
        if(tier==100){
            note+="\nChampion recovery time drops by 30% below half HP. Start at wave one solo for a timed run.";
            if(j.ChampionBestMs>0)note+=$"   Best   {j.ChampionBestMs/1000f:0.00} s";
        }
        if(tier==WritDutyProgress.Tier)
            note+="\nSolo courtyard duty: clear the outer watch, protect the three-seal archive warrant, then break the Empty Standard. Same checkpoint receipts and token.";
        if(writDuty!=null)note+="\n"+WritDutyStatus();
        if(tier==ScoutEscortProgress.Tier&&step<=1)
            note+="\nOptional solo scout escort on the Pale Regent detour: guide a scout through a chosen shelter lane. Keep close on the ground, use the Crown's real broken-spire gap or lure it away. Same saved checkpoint and existing detour bounty.";
        if(scoutEscort!=null)note+="\n"+ScoutEscortStatus();
        if(detour&&step<=1)note+="\nWave 2   ·   "+hunt.DetourName+(tier>=60&&!j.BountyPaid(tier)?"   ·   Bounty +1 token":"");
        var list=Menu($"Lv {tier}   /   {hunt.Name}",
            $"{city}   ·   {state}     /     Your level   {j.Level}\n{hunt.Objective}\n\n{waves}\n\n"+
            $"{prize}1 regional token"+(tier==8&&!j.ContractCleared(8)?"   ·   Crossing bell":"")+"\n"+note);

        if(ContractActive){
            Button(list,"Return to the hunt",Close);
            if(ContractWaveGuideTarget()!=null)Button(list,"Show current wave on map",()=>{
                if(ContractWaveGuideTarget()!=null)OpenTownMap();
            });
            if(!Guest)Button(list,"Leave hunt   ·   Keep cleared waves",()=>{
                Close();
                if(!ContractActive||Guest)return;
                bool checkpoint=j.ContractStep(contractTier)>0;
                SetContractWave(0,0,false);
                Notify(checkpoint?"Checkpoint kept   ·   F2   Saved checkpoints":
                    "Hunt left   ·   No new wave saved");
            });
        }else if(reason==null){
            string action=step==0
                ? tier==Contracts.Last&&!Online&&j.ContractLadderComplete?"Start solo time trial":"Deploy"
                : "Resume at wave "+(step+1);
            Button(list,action+"   /   "+city,()=>StartContract(tier,detour));
            if(step==0&&hunt.HasDetour&&ContractSoloChoice)
                Button(list,"Deploy · Choose route after wave 1",()=>StartContract(tier,chooseAtCheckpoint:true));
            if(tier==ScoutEscortProgress.Tier&&step<=1&&!Online&&!OnlineBusy&&!PartyJoined)
                Button(list,(step==0?"Deploy":"Resume")+" scout escort   /   Pale Regent",()=>StartContract(tier,true,false,true));
            if(tier==WritDutyProgress.Tier&&!Online&&!OnlineBusy)
                Button(list,(step==0?"Enter":"Resume")+" courtyard duty · A flag without wind",()=>StartContract(tier,false,true));
        }
        if(!ContractActive&&hunt.HasDetour&&step<=1&&!Guest)
            Button(list,detour?"Take the direct route":"Take the detour   /   "+hunt.DetourName,()=>ContractPage(tier,!detour));
        if(!ContractActive&&!Guest)
        {
            int saved=j.SavedContractCheckpoints().Length;
            if(saved>0)
            {
                Button(list,$"Saved checkpoints   ·   {saved}",()=>OpenContractCheckpoints(tier,detour));
                list.GetChild<Button>(-1).Name="ContractSavedCheckpoints";
            }
        }
        Button(list,"Enemy stats and tactics",()=>ContractDossier(tier,detour));
        if(!ContractActive&&j.Cleared==3){
            string sync=syncContracts?"On":"Off";
            int budget=Math.Min(j.TrainingBudget,tier/2-3);
            Button(list,$"Level sync   /   {sync}    ·    Lv {Math.Min(j.Level,tier)} and up to {budget} training if synced",()=>{
                if(!ContractActive)syncContracts=!syncContracts;
                ContractPage(tier,detour);
            });
        }
        if(!ContractActive)Button(list,"Browse contracts   ·   Levels 8–100",()=>ContractIndex(tier));
        Button(list,"Hunt rewards   /   "+j.ContractTokens(hunt.Realm)+" tokens here",()=>ContractRewards(tier,detour));
        if(!ContractActive)Button(list,"Back to the field",Close);
    }

    void OpenDeferredContractRoute()
    {
        if(!ContractActive||!contractChoicePending||!ContractSoloChoice)return;
        var hunt=Contracts.Get(contractTier);
        string Pack(bool detour)=>string.Join(" + ",hunt.Pack(1,1,detour)
            .Select(kind=>Contracts.Enemy(contractTier,kind).Name));
        string Distance(bool detour)=>$"{Mathf.CeilToInt(body.Position.DistanceTo(ContractSite(contractTier,1,detour)))} m";
        var list=Menu($"Lv {contractTier}   /   Route decision",
            "Wave 1 is paid and saved. Choose the next encounter; no health, spirit or position reset. "+
            "You can also leave now and resume this checkpoint from the board. Once chosen, the next wave begins.");
        panel!.Name="DeferredContractRoute";
        LedgerText(list,"DIRECT ROUTE   /   "+Distance(false),18,"f4c574");
        LedgerText(list,Pack(false),16,"d8e4ee");
        Button(list,"Take the direct route",()=>ChooseDeferredContractRoute(false));
        LedgerText(list,"DETOUR   /   "+Distance(true),18,"89dfd4");
        LedgerText(list,hunt.DetourName+" · "+Pack(true)+
            (contractTier>=60&&!j.BountyPaid(contractTier)?"\nFirst successful detour: +1 existing bounty token":""),16,"d8e4ee");
        Button(list,"Take the detour   /   "+hunt.DetourName,()=>ChooseDeferredContractRoute(true));
        Button(list,"Leave hunt   ·   Keep cleared waves",()=>{
            Close();
            if(!ContractActive||!contractChoicePending||Guest)return;
            SetContractWave(0,0,false);
            Notify("Checkpoint kept   ·   F2   Saved checkpoints");
        });
        Button(list,"Return to field",Close);
    }

    void OpenContractCheckpoints(int fromTier,bool fromDetour)
    {
        if(duel||Guest||ContractActive)return;
        var list=LedgerShell("ContractCheckpoints","Saved checkpoints","F2   /   Resume after your last clear",out var surface);
        LedgerText(list,"Your cleared waves stay earned. Select a hunt to review and deploy at its next wave. Unfinished enemy HP, route choices and the champion timer are not saved.",16,"d8e4ee");
        var grid=LedgerColumns(list,surface);
        grid.Name="ContractCheckpointGrid";
        var saved=j.SavedContractCheckpoints();
        if(saved.Length==0)LedgerText(list,"No partial hunts. Finish a wave to save a checkpoint.",16,"b9c9dc");
        foreach(int tier in saved)
        {
            var hunt=Contracts.Get(tier);
            int step=j.ContractStep(tier), remaining=j.ContractRemainingXp(tier,step);
            bool first=!j.ContractCleared(tier);
            string color=first?"f4c574":"89dfd4";
            var card=LedgerCard(grid,$"LV {tier}   /   {(first?"FIRST CLEAR":"REMATCH")}",
                color,hunt.Realm switch{0=>Motif.Bell,1=>Motif.Petal,_=>Motif.Bone},"Checkpoint"+tier);
            LedgerText(card,hunt.Name,21,"fff4df").Name="CheckpointName"+tier;
            LedgerText(card,$"{Journey.RealmLabel(hunt.Realm)}   ·   Wave {step+1} of 3",16,"d8e4ee").Name="CheckpointWave"+tier;
            LedgerProgress(card,"CheckpointProgress"+tier,step,3,new Color(color));
            LedgerText(card,$"{remaining} XP remaining at current level   ·   1 token on finish",15,"d8e4ee").Name="CheckpointReward"+tier;
            if(tier==WritDutyProgress.Tier)LedgerText(card,"Choose the direct route or courtyard duty again before deploying.",14,"b9c9dc");
            if(hunt.HasDetour&&step==1)LedgerText(card,"Wave 2: direct route or detour available on the hunt page.",14,"b9c9dc");
            if(tier==Contracts.Last)LedgerText(card,"Resuming a partial champion hunt is not a timed run.",14,"b9c9dc");
            string? reason=ContractLock(tier);
            if(reason!=null)LedgerText(card,reason,14,"f4c574").Name="CheckpointLock"+tier;
            Button(card,reason==null?$"Review & resume wave {step+1}":"Review requirements",()=>ContractPage(tier));
            card.GetChild<Button>(-1).Name="CheckpointReview"+tier;
        }
        Button(list,"Back to contract",()=>ContractPage(fromTier,fromDetour));
    }

    void ContractIndex(int selected)
    {
        int page=(selected-8)/16, first=8+page*16;
        var list=Menu($"Contracts   /   {page+1} of 6","Defeat the three guardians, then clear each contract to open the next. Rematches award 40% XP and a full token.");
        for(int t=first;t<=Math.Min(first+14,100);t+=2){
            int tier=t;
            var hunt=Contracts.Get(tier);
            string status=j.ContractCleared(tier)?"✓":j.ContractUnlocked(tier)?"◆":"◇";
            Button(list,$"{status}    {tier}    {hunt.Name}   /   {Journey.RealmLabel(hunt.Realm)}",()=>ContractPage(tier));
        }
        if(first>8)Button(list,"Earlier contracts",()=>ContractIndex(first-2));
        if(first+16<=100)Button(list,"Later contracts",()=>ContractIndex(first+16));
        Button(list,"Current contract",OpenContracts);
    }

    void ContractDossier(int tier,bool detour=false)
    {
        var hunt=Contracts.Get(tier);
        string Describe(int kind){
            var e=Contracts.Enemy(tier,kind);
            int hp=ContractHealth(e,Math.Max(1,PartyMembers.Count));
            return $"{e.Name}   /   {e.Role}\n{hp} HP   ·   {e.Damage} damage   ·   {e.Warning:0.00} s warning\n{e.Cue}";
        }
        string text=string.Join("\n\n",Enumerable.Range(0,3).SelectMany(i=>hunt.Pack(i,PartyMembers.Count,detour)).Distinct().Select(Describe));
        var list=Menu(hunt.Name,text);
        Button(list,"Back to contract",()=>ContractPage(tier,detour));
    }

    void ContractRewards(int tier,bool detour)
    {
        var list=Menu("Hunt rewards",string.Join("     /     ",Enumerable.Range(0,3).Select(i=>
            Journey.RealmLabel(i)+"   "+j.ContractTokens(i)))+
            "\n\nWear a bell at your shoulder. Each finish gives one regional token. Finish a guardian wave without taking damage to earn the Untouched title."+
            (j.ContractTitle.Length>0?"\nTitle earned   ·   "+j.ContractTitle:""));
        for(int i=0;i<=7;i++){
            int id=i;
            string label=j.ContractBadge==id?"Equipped":j.OwnsBadge(id)?"Equip":
                id==1?"Clear level 8":"Unlock   ·   3 "+Journey.RealmLabel((id-2)/2)+" tokens";
            Button(list,Contracts.BadgeName(id)+"    /    "+label,()=>{
                if(j.EquipBadge(id)){
                    FitContractBadge();
                    SaveJourney();
                    ContractRewards(tier,detour);
                }
            });
            var button=list.GetChild<Godot.Button>(-1);
            button.Disabled=j.ContractBadge==id||!j.OwnsBadge(id)&&(id==1||j.ContractTokens((id-2)/2)<3);
            button.AddThemeColorOverride("font_color",new Color(Contracts.BadgeColor(id)).Lightened(.2f));
        }
        Button(list,"Back to contract",()=>ContractPage(tier,detour));
    }

    Node3D? contractBadge;
    void FitContractBadge()
    {
        if(IsInstanceValid(contractBadge))contractBadge!.QueueFree();
        contractBadge=null;
        if(duel||j.ContractBadge==0)return;
        var tint=new Color(Contracts.BadgeColor(j.ContractBadge));
        var metal=new StandardMaterial3D{AlbedoColor=tint,Metallic=.45f,Roughness=.3f,
            EmissionEnabled=true,Emission=tint,EmissionEnergyMultiplier=.45f};
        contractBadge=new Node3D{Position=new(.46f,1.49f,.13f)};
        player.Root.AddChild(contractBadge);
        void Piece(Mesh mesh,float y)=>contractBadge.AddChild(new MeshInstance3D{
            Mesh=mesh,Position=Vector3.Up*y,MaterialOverride=metal});
        Piece(new TorusMesh{InnerRadius=.022f,OuterRadius=.04f},.078f);
        Piece(new CylinderMesh{TopRadius=.04f,BottomRadius=.092f,Height=.13f},0);
        Piece(new TorusMesh{InnerRadius=.075f,OuterRadius=.1f},-.06f);
        Piece(new SphereMesh{Radius=.036f,Height=.072f},-.087f);
    }
}

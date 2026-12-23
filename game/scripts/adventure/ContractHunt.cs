using BleachRpg.Core.Progression;
using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public int ContractKind = -1, ContractTier;
        public bool ContractElite, ContractGuardian;
        public string ContractName = "";
    }

    // Only checkpoint receipts persist. Re-entering the field reconstructs the
    // unfinished pack at full life, without changing any story hunt or raid ID.
    int contractTier, contractStep, contractSerial, contractPartySize;
    bool contractClean, contractRetry, syncContracts;
    bool contractDetour;
    float championStart=-1;
    Vector3 contractLastKill;
    bool ContractActive => contractTier != 0;
    const int ContractRange = SharedStoryProgress.Radius;

    // Road intersections have flat ground and clear approaches in all three realms.
    Vector3 ContractSite(int tier,int step)
    {
        int block = WorldLayout.BlockSize;
        int side = ((tier-8)/6)%2 == 0 ? -1 : 1;
        int row = 1 + ((tier-8)/12)%3;
        if(contractDetour&&step==1)return new(side*block,0,(row+2)*block);
        return step switch {
            0 => new(side*block,0,row*block),
            1 => new(0,0,row*block),
            _ => new(0,0,(row+1)*block)
        };
    }

    void ResetContract(int nextTier=0)
    {
        if(ContractActive||nextTier!=0){
            int previous=j.MaxHp;
            j.SyncContract(syncContracts?nextTier:0);
            if(previous!=j.MaxHp)life=Mathf.Min(j.MaxHp,life*j.MaxHp/previous);
        }
        foreach(var f in foes.Where(f=>f.ContractKind>=0).ToArray()){
            ForgetFoe(f);
            if(pursuitTarget==f)pursuitTarget=null;
            foes.Remove(f);
            f.A.Root.QueueFree();
        }
        contractTier=contractStep=0;
        contractRetry=false;
        syncWorldAt=0;
    }

    void StartContract(int tier,bool detour=false)
    {
        if(ContractLock(tier) is {} reason){Notify(reason);return;}
        Close();
        int realm=Contracts.Get(tier).Realm;
        if(j.Realm!=realm){
            if(Online&&PartyMembers.Count>1)TravelTogether(realm);
            else {j.Travel(realm);Build();SaveJourney();}
        }
        if(!j.CanPlayContract(tier))return;
        contractDetour=detour&&Contracts.Get(tier).HasDetour&&j.ContractStep(tier)<2;
        championStart=tier==100&&!Online&&j.ContractStep(tier)==0?time:-1;
        SetContractWave(tier,j.ContractStep(tier),true);
        Notify($"Lv {tier}   ·   {Contracts.Get(tier).Name}   /   F2   Details");
    }

    // Ordered messages carry changes of pack and award eligibility. Motion is
    // unreliable, so older damage reports and telegraphs also carry a wave serial.
    void SetContractWave(int tier,int step,bool deploy,bool award=false)
    {
        int serial=++contractSerial;
        if(OnlineHost)foreach(var (id,m) in PartyMembers){
            if(id==1)continue;
            bool credit=award&&m.Hp>0&&m.Position.DistanceTo(contractLastKill)<=ContractRange;
            RpcId(id,nameof(ReceiveContractWave),j.Realm,serial,tier,step,deploy,award,credit,contractDetour);
        }
        if(award)AwardCheckpoint();
        LoadContractWave(tier,step,deploy);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReceiveContractWave(int realm,int serial,int tier,int step,bool deploy,bool award,bool credit,bool detour)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm||
            serial<=contractSerial||step is <0 or >2||
            tier!=0&&(!Contracts.Valid(tier)||Contracts.Get(tier).Realm!=realm))return;
        contractSerial=serial;
        if(ContractActive&&award){
            if(credit&&j.CanPlayContract(contractTier)&&j.ContractStep(contractTier)==contractStep)AwardCheckpoint();
            else Notify(credit?"Contract assist   ·   Your checkpoint is different":"Contract assist   ·   Outside 32 m");
        }
        contractDetour=detour;
        championStart=-1;
        LoadContractWave(tier,step,deploy);
    }

    void AwardCheckpoint()
    {
        int elapsed=championStart>=0?Mathf.RoundToInt((time-championStart)*1000):0;
        string reward=j.CreditContract(contractTier,contractStep,contractClean,contractDetour,elapsed);
        if(reward.Length==0)return;
        Progress(reward);
        if(contractStep==2)FitContractBadge();
    }

    void LoadContractWave(int tier,int step,bool deploy)
    {
        ResetContract(tier);
        if(tier==0)return;
        contractTier=tier;
        contractStep=step;
        contractClean=true;
        contractPartySize=Math.Max(1,PartyMembers.Count);
        var site=ContractSite(tier,step);
        var hunt=Contracts.Get(tier);
        int[] wave=hunt.Pack(step,contractPartySize,contractDetour);
        for(int i=0;i<wave.Length;i++){
            var stats=Contracts.Enemy(tier,wave[i]);
            int hp=ContractHealth(stats,contractPartySize);
            var home=site+Vector3.Right*((i-(wave.Length-1)*.5f)*5);
            var actor=new Actor(worldActors,3,stats.Name,true,stats.Guardian){Pos=home};
            var f=new Foe(actor,home,hp,false){
                WorldId=11+i,ContractKind=stats.Kind,ContractTier=tier,
                ContractElite=stats.Elite,ContractGuardian=stats.Guardian,
                ContractName=$"Lv {tier}  {(contractDetour&&step==1&&tier>=60?hunt.DetourName:stats.Name)}"
            };
            foes.Add(f);
            StyleContractFoe(f);
        }
        if(deploy){
            Close();
            EndPractice();
            ResetFlow();
            DeployContract();
        }
    }

    void DeployContract()
    {
        var site=ContractSite(contractTier,contractStep);
        var start=site+Vector3.Back*12;
        if(PartyJoined)start+=Vector3.Right*((seats.Number(LocalId)-1.5f)*1.4f);
        world.Stream(start,Vector3.Zero);
        PlacePartyPlayer(start);
        yaw=0;
        player.Root.Rotation=Vector3.Zero;
        partySendAt=0;
    }

    static int ContractHealth(ContractEnemy stats,int count) => stats.Elite||stats.Guardian
        ? Mathf.RoundToInt(stats.Hp*CoopScalingCalculator.GetProfile(count).HpMultiplier) : stats.Hp;

    void DefeatContractFoe(Foe f)
    {
        ForgetFoe(f);
        f.Hp=0;
        contractLastKill=f.A.Pos;
        f.A.Root.Hide();
        syncWorldAt=0;
    }

    void TickContracts()
    {
        if(!ContractActive)return;
        if(contractRetry){
            contractRetry=false;
            if(!Online)LoadContractWave(contractTier,contractStep,true);
            else DeployContract();
            Notify("Back at the checkpoint   ·   Earned XP kept");
            return;
        }
        if(Guest)return;
        int count=Math.Max(1,PartyMembers.Count);
        if(count!=contractPartySize){
            foreach(var f in foes){
                if(f.ContractKind<0||f.Hp<=0)continue;
                int maximum=ContractHealth(Contracts.Enemy(contractTier,f.ContractKind),count);
                f.Hp=Math.Max(1,Mathf.RoundToInt((float)f.Hp/f.Max*maximum));
                f.Max=maximum;
            }
            contractPartySize=count;
        }
        if(foes.Exists(f=>f.ContractKind>=0&&f.Hp>0)||body.Position.DistanceTo(contractLastKill)>ContractRange)return;
        // Defer advancing until the complete sweep / guest report has resolved.
        bool last=contractStep==2;
        SetContractWave(last?0:contractTier,last?0:contractStep+1,false,true);
    }

    void ContractHud()
    {
        if(!ContractActive)return;
        var hunt=Contracts.Get(contractTier);
        var target=foes.Find(f=>f.ContractKind>=0&&f.Hp>0);
        hud.QuestTitle=$"{(j.CombatLevel<j.Level?"Sync":"Lv")} {contractTier}   ·   {hunt.Name}";
        bool eligible=j.CanPlayContract(contractTier)&&j.ContractStep(contractTier)==contractStep;
        string progress=eligible?"F2   Contract":"Assist only   ·   Different checkpoint";
        string mark=target==null?Guest?"Waiting for leader":"Collect   "+BearingTo(contractLastKill):
            FoeName(target)+"   "+BearingTo(target.A.Pos);
        hud.Objective=$"Wave {contractStep+1} / 3   ·   {progress}\n{mark}";
        if(Online)hud.Objective+="\nStay within 32 m for credit";
        if(championStart>=0)hud.Objective+=$"\nSolo   ·   {time-championStart:0.0} s";
    }
}

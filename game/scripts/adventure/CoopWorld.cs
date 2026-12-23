using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public int WorldId;
        public Vector3 Destination;
        public float Heading;
        public bool Mirrored;
    }
    float worldOffset;
    float WorldTime=>time+worldOffset;
    bool Guest=>Online&&!OnlineHost;
    float syncWorldAt;
    int hostRiftTime;
    readonly Dictionary<long,CoopStrikeProgress> cadences=new();

    void ResetCoop()
    {
        contractSerial=0;
        cadences.Clear();
        syncWorldAt=0;
        ResetRaid();
        ResetWar();
        EndPractice();
        BuildEvents();
        ResetFlow();
        foreach(var f in foes) { ClearWarning(f);f.ClearArt(); }
        hud.Controls[2]="O Party";
    }
    void EndCoop()
    {
        cadences.Clear();
        worldOffset=0;
        hud.Controls[2]="O Co-op";
        SaveJourney();
        Build();
    }
    void CoopDisconnect(long id){
        raidContributors.Remove(id);
        cadences.Remove(id);
        foreach(var f in foes)f.Duty.Forget(id);
    }
    void OnMemberReady(long id)
    {
        cadences[id]=new();
        syncWorldAt=0;
    }

    void TravelTogether(int realm)
    {
        if(ContractActive){OpenContracts();return;}
        Close();
        if(!OnlineHost){Notify("The party leader opens the gate.");return;}
        if(realm==j.Realm)return;
        if(!j.CanTravel(realm)||PartyMembers.Values.Any(m=>m.Cleared<realm)){
            Notify("Every member needs to unlock that gate first.");return;
        }
        if(!PartyReady){Notify("Everyone must ready up in O to cross together.");return;}
        foreach(long id in PartyMembers.Keys)if(id!=1)RpcId(id,nameof(CrossTogether),realm);
        EnterPartyRealm(realm);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void CrossTogether(int realm)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1)return;
        if(!j.CanTravel(realm)){LeaveOnline("Gate still locked.");return;}
        EnterPartyRealm(realm);
    }
    void EnterPartyRealm(int realm)
    {
        Close();
        j.Travel(realm);
        SaveJourney();
        Build();
        RefreshPartyRealm();
        syncWorldAt=0;
        Notify("Party arrived   ·   "+j.RealmName);
    }

    // A full, self-healing snapshot of the small encounter. Never replicate a
    // local sparring dummy. IDs 1–6 are permanent, 7–9 are guardian and rift.
    // Contract foes use 11–13 and reuse the guardian echo fields for their telegraphs.
    const int EnemyFields=21;
    void TickCoop(float dt)
    {
        if(!OnlineHost||!PartyJoined||time<syncWorldAt)return;
        syncWorldAt=time+.075f;
        if(PartyNeedsBoss&&Guardian==null)Spawn(new(0,0,-24),true);
        if(PartyMembers.Count<2)return;
        var rows=new List<float>(9*EnemyFields);
        foreach(var f in foes){
            if(f==practice||f.WorldId==0||f.IsRaid)continue;
            var p=f.A.Pos;
            bool hunt=f.ContractKind>=0;
            var center=hunt?f.ContractCenter:f.Echo?.Position??default;
            rows.AddRange([f.WorldId,f.Hp,f.Max,p.X,p.Y,p.Z,f.A.Root.Rotation.Y,f.Windup,f.Duration,f.Ring?1:0,
                f.Stun,f.SealedSlot,Mathf.Max(0,f.SealUntil-time),f.Echo==null?0:Mathf.Max(0,f.EchoEnd-time),
                center.X,center.Z,hunt?f.ContractHeading:f.EchoRadius,hunt?ContractFlags(f):f.EchoDuration,f.A.Swing,center.Y,
                f.FieldGuard?f.Respawn:f.SignatureUntil]);
        }
        var data=rows.ToArray();
        foreach(long id in PartyMembers.Keys){
            if(id==1)continue;
            int grudges=0,escorts=0;
            foreach(var f in foes){
                if(!OnWatch(f)||f.Hp<=0)continue;
                if(f.Duty.Angry(id,time))grudges|=1<<f.WorldId;
                if(f.Duty.Escort==id)escorts|=1<<f.WorldId;
            }
            RpcId(id,nameof(ReceiveWorld),j.Realm,j.RiftSeconds,WorldTime,data,contractSerial,grudges,escorts);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.UnreliableOrdered,TransferChannel=2)]
    void ReceiveWorld(int realm,int seconds,float clock,float[] data,int serial,int grudges,int escorts)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm||
            data.Length>14*EnemyFields||data.Length%EnemyFields!=0||data.Any(n=>!float.IsFinite(n)))return;
        if(!float.IsFinite(clock)||clock<0)return;
        worldOffset=clock-time;
        hostRiftTime=seconds;
        int present=0;
        for(int i=0;i<data.Length;i+=EnemyFields){
            int id=(int)data[i];
            if(id is <1 or 10 or >DistrictLife.LastGuard||DistrictLife.IsContract(id)&&serial!=contractSerial)continue;
            present|=1<<id;
            var f=foes.Find(x=>x.WorldId==id);
            if(f==null){
                if(id>=11)continue; // Reliable contract messages create the wave first.
                if(id==7)Spawn(new(0,0,-24),true);
                else if(id>=8){
                    if(invader!=null)RemoveInvader(invader);
                    SpawnInvasion(id==8?RiftPhase.Herald:RiftPhase.Rival);
                }else continue;
                f=foes[^1];
            }
            var a=f.A;
            bool angry=(grudges&(1<<id))!=0,guarding=(escorts&(1<<id))!=0;
            if(angry&&!f.LocalGrudge){
                if(allyFocus==f)allyFocus=null;
                Notify("Patrol provoked   ·   Hold fire for 25 seconds");
            }
            if(guarding&&!f.LocalEscort)Notify("Allied patrol responding");
            f.LocalGrudge=angry;f.LocalEscort=guarding;
            int old=f.Hp;
            f.Hp=(int)data[i+1];f.Max=(int)data[i+2];
            f.Destination=new(data[i+3],data[i+4],data[i+5]);f.Heading=data[i+6];
            if(f.Boss)MirrorSignature(f,data[i+20]);
            if(f.FieldGuard)f.Respawn=data[i+20];
            if(exchange?.Enemy!=f && (!f.Mirrored||old<=0||a.Pos.DistanceTo(f.Destination)>5)){
                a.Pos=f.Destination;a.Root.ResetPhysicsInterpolation();
            }
            if(f.Mirrored&&f.Hp<old){
                a.React(1,old-f.Hp>=30);
                DamageNumber(f,old-Math.Max(f.Hp,0),false);
            }
            f.Mirrored=true;
            a.Root.Visible=f.Hp>0;
            if(f.Hp<=0){ForgetFoe(f);continue;}
            if(f.ContractKind>=0){
                MirrorContractWarning(f,new Vector3(data[i+14],data[i+19],data[i+15]),data[i+16],data[i+7],data[i+8],(int)data[i+17]);
                f.Stun=data[i+10];
                if(data[i+18]>0)a.Swing=data[i+18];
                continue;
            }
            if(data[i+7]>0&&!Friendly(f)){
                bool ring=data[i+9]!=0;
                if(f.Warning==null||ring!=f.Ring){ClearWarning(f);f.Ring=!ring;Warn(f);}
                f.Warning!.Position=f.Destination+Vector3.Up*.055f;
                f.Windup=data[i+7];f.Duration=data[i+8];
            }else if(f.Warning!=null)ClearWarning(f);
            f.Stun=data[i+10];f.SealedSlot=(int)data[i+11];f.SealUntil=time+data[i+12];
            if(data[i+13]>0){
                var center=new Vector3(data[i+14],data[i+19]-.085f,data[i+15]);
                if(f.Echo==null)MarkGround(f,"Party   ·   Echo",data[i+16],data[i+17],0,center);
                f.Echo!.Position=center+Vector3.Up*.085f;
                f.EchoEnd=time+data[i+13];
            }else if(f.Echo!=null){f.Echo.QueueFree();f.Echo=null;}
            if(data[i+18]>0)a.Swing=data[i+18];
        }
        if(Guardian is {} boss&&(present&(1<<7))==0){
            ForgetFoe(boss);foes.Remove(boss);boss.A.Root.QueueFree();
        }
        if(invader!=null&&(present&(1<<invader.WorldId))==0)RemoveInvader(invader);
        if(invader==null&&breach!=null){breach.QueueFree();breach=null;}
    }

    void TickReplica(Foe f,float dt)
    {
        if(!f.Mirrored||f.Hp<=0)return;
        var a=f.A;
        var delta=f.Destination-a.Pos;
        var start=a.Pos;
        a.Pos=a.Pos.Lerp(f.Destination,1-Mathf.Exp(-dt*20));
        a.Root.Rotation=Vector3.Up*Mathf.LerpAngle(a.Root.Rotation.Y,f.Heading,1-Mathf.Exp(-dt*22));
        a.InAir=a.Pos.Y>.05f;
        if(f.Heavyweight)BossMotion(f,(a.Pos-start)/dt);
        a.Tag.Text=f.SignatureLocked?"SHIELDED":f.SignatureUntil<0?"STAGGERED":f.Windup>0?(f.Ring?"CLOSE IN":"DODGE"):f.Boss?j.BossName:FoeName(f);
        if(f.ContractKind>=0)TickContractReplica(f);
        else if(f.Warning!=null)((ShaderMaterial)f.Warning.MaterialOverride).SetShaderParameter("progress",1-f.Windup/f.Duration);
        if(f.Echo!=null)((ShaderMaterial)f.Echo.MaterialOverride).SetShaderParameter("progress",1-Mathf.Max(0,f.EchoEnd-time)/f.EchoDuration);
        if(f.Sting!=null&&(!Released||time>=f.StingUntil))f.ClearSting();
        a.Pose(time,dt,Flat(delta).LengthSquared()>.004f);
    }
}

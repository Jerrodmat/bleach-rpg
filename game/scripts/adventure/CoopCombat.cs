using Godot;

namespace Adventure;

public partial class Expedition
{
    Vector3 HuntTarget(Foe f, Vector3 closest, ref bool aggro)
    {
        if(aggro&&!ClearTownPath(f.A.Pos,closest))aggro=false;
        float best=aggro?j.PatrolIdentity.ThreatScore(f.WorldId,closest.DistanceSquaredTo(f.A.Pos)):float.MaxValue;
        foreach(var (id,m) in PartyMembers){
            if(id==1||m.Hp<=0||m.Position.DistanceTo(mentorPos)<=4||InsideRaid(m.Position)||Friendly(f,id,m.Standing))continue;
            float gap=m.Position.DistanceSquaredTo(f.A.Pos);
            float radius=f.Heavyweight?16:m.Hidden&&f.InvasionRole!=RiftPhase.Rival?2.5f:OnWatch(f)?m.Standing.Radius(f.WorldId,9):9;
            if(f.FieldGuard?!InDanger(m.Position):!InHuntRange(f,m.Position,radius))continue;
            float score=m.Standing.ThreatScore(f.WorldId,gap);
            if(score>=best||!ClearTownPath(f.A.Pos,m.Position))continue;
            best=score;closest=m.Position;aggro=true;
        }
        return closest;
    }

    void PartyBlast(Foe f,Vector3 center,float radius,bool ring,int damage,bool launcher=false)
    {
        if(InsideBlast(body.Position,center,radius,ring)&&body.Position.DistanceTo(mentorPos)>4&&ClearTownPath(body.Position,center))
            LauncherHit(f,damage,launcher);
        long protectedAlly=ShelterAlly(f);
        foreach(var (id,m) in PartyMembers){
            if(id==1||id==protectedAlly)continue;
            Vector3 p=m.Position;
            if(!InsideBlast(p,center,radius,ring)||p.DistanceTo(mentorPos)<=4||!ClearTownPath(p,center))continue;
            HitPartyMember(id,m,f,damage,launcher);
        }
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void ReceivePartyHit(int realm,int actor,float damage,bool launcher)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||j.Realm!=realm||!float.IsFinite(damage)||damage<=0)return;
        var source=foes.Find(f=>f.WorldId==actor);
        if(damage>(source is {IsRaid:true} && raid.Dread ? raid.Impact(RaidPhase.Echo) :
            source is {ContractKind:>=0}?400:100))return;
        if(launcher && source!=null)LauncherHit(source,damage,true);
        else Hurt(damage,source);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestPartyStrike(int realm,int slot,int primary,int step,bool air,bool counter,bool released,int[] report,bool linked,int serial)
    {
        long id=Multiplayer.GetRemoteSenderId();
        if(!OnlineHost||realm!=j.Realm||!cadences.TryGetValue(id,out var rhythm)||
            !PartyMembers.TryGetValue(id,out var m)||m.Hp<=0||
            report.Length is <2 or >30||report.Length%2!=0||primary is <1 or >DistrictLife.LastGuard)return;
        var target=foes.Find(f=>f.WorldId==primary&&f.Hp>0);
        if(target==null||!CanFightHere(target,m.Position)||target.ContractKind>=0&&serial!=contractSerial)return;
        var origin=m.Position;
        var center=target.A.Pos;
        bool extra=slot>=5;
        int original=slot;
        var discipline=slot==14 && step>0 ? Journey.FindDiscipline(m.Form,step-1) : null;
        School? school=extra && step>=School.Offset ? School.Find(m.Form,step-School.Offset) : null;
        Technique art=default;
        if(extra){
            if(!rhythm.AcceptTechnique(time,slot,step,m.Form,m.Level,m.Cleared,released,
                origin.DistanceTo(center),out art))return;
            slot=(int)art.Shape;
        }else if(step is <0 or >3 || !rhythm.Accept(time,slot,m.Form,m.Level,origin.DistanceTo(center),
            air&&!counter&&m.TrainingSignature==TrainingSignature.Pursuit))return;
        var aim=(center-origin).Normalized();
        var splash=school==null ? null : SchoolSplash(school.Play.AreaFor(original),origin,target,art.Range,.55f,id);
        int seen=0;
        bool pierce=m.Form==5&&(slot==4||released&&slot==1)||m.Form==2&&released&&slot<=1;
        for(int i=0;i<report.Length;i+=2){
            int key=report[i];
            if(key is <1 or >DistrictLife.LastGuard||(seen&(1<<key))!=0||DistrictLife.IsContract(key)&&serial!=contractSerial)continue;
            seen|=1<<key;
            var f=foes.Find(enemy=>enemy.WorldId==key&&enemy.Hp>0);
            if(f==null||!CanFightHere(f,origin)||Friendly(f,id,m.Standing)&&f!=target)continue;
            if(f!=target){
                var offset=f.A.Pos-origin;
                bool allowed=splash!=null ? splash.Contains(f):extra?slot==2&&offset.Length()<=art.Range+1.75f:
                    pierce?offset.Length()<=32&&offset.Dot(aim)>0&&offset.Cross(aim).Length()<3:
                    slot is 2 or 4?offset.Length()<=(slot==2?8:11):
                    slot==0&&released&&(m.Form==4||m.Form==1&&step==3)&&f.A.Pos.DistanceTo(center)<=8;
                if(!allowed)continue;
            }
            if(!ClearTownPath(origin,f.A.Pos))continue;
            int bonus=slot!=0?m.ArtBonus:counter?m.CounterBonus:air?m.AirBonus:m.BasicBonus;
            int dealt=extra?CoopStrikeProgress.LimitTechnique(art,report[i+1],m.Level,bonus,released,f==target,school,splash?.Count??0):
                CoopStrikeProgress.Limit(report[i+1],m.Level,m.Form,slot,bonus,step,counter);
            if(f.Heavyweight||f.ContractElite)dealt=m.Trophy.Damage(dealt,slot,step,counter);
            if(f.ContractKind>=0&&dealt>0)dealt=ContractDamage(f,dealt,origin);
            if(f.IsRaid)dealt=RaidDamage(dealt,origin,id);
            if(f.Boss)dealt=GuardianDamage(f,dealt);
            if(dealt==0)continue;
            if(f==target)rhythm.SchoolContact(original,school,target,time);
            if(OnWatch(f)&&m.Standing.Attitude(f.WorldId)<0)Provoke(f,id);
            f.Hp-=dealt;
            if(f==target && !extra && slot==0 && f.Heavyweight && Staggered(f))
                OfferPartyLaunch(f,id,true);
            bool heavy=slot is 2 or 4||slot==0&&step==3;
            f.A.React(1,heavy,false,f.Heavyweight);
            DamageNumber(f,dealt,heavy);
            if(slot==1||slot==4&&m.Form==5)Beam(origin,f.A.Pos,m.Look.AuraColor,slot==4?.5f:.13f);
            if(f.IsRaid){RaidHit(f);continue;}
            if(f.ContractKind>=0){
                ContractHit(f,slot,heavy,origin);
                if(f.Hp<=0){DefeatContractFoe(f);continue;}
            }
            if(f.Hp<=0){CoopDefeat(f,id,slot);continue;}
            if(f.Boss){OnGuardianHit(f,slot,origin,step,extra?art.Name:null);continue;}
            if(f.ContractGuardian||f.ContractElite&&f.Windup>0){
                if(!extra)PartyTrainingReaction(id,m,f,slot,step,air,counter,f==target,linked);
                continue;
            }
            var toward=Flat(origin-f.A.Pos);
            if(!extra&&m.Form==4&&slot is 1 or 2){
                ClearWarning(f);f.Stun=.39f;
                f.Shove=toward.Normalized()*Mathf.Clamp((toward.Length()-1.8f)*8.8f,0,70);
            }else if(air&&slot==0&&!heavy)Lift(f,4.17f);
            else if(heavy){ClearWarning(f);f.Stun=.28f;f.Shove=-toward.Normalized()*8;}
            else if(f.Windup<=0&&f.Brace<=0){f.Stun=.095f;f.Brace=.41f;}
            BindOrdinary(f,discipline);
            if(original==11 && school!=null)ControlFoe(f,school.Play.Footing,origin);
            if(!extra)PartyTrainingReaction(id,m,f,slot,step,air,counter,f==target,linked);
        }
        syncWorldAt=0;
    }

    void ForgetFoe(Foe f)
    {
        if(exchange?.Enemy==f)EndExchange(true);
        if(focus==f){focus=null;reticle?.Hide();}
        if(pending?.Target==f)CancelBasic();
        if(lastHit==f)lastHit=null;
        if(counterTarget==f)counterTarget=null;
        ClearWarning(f);f.ClearArt();f.ClearSting();f.A.Tag.Hide();
    }
    void CoopDefeat(Foe f,long killer,int slot)
    {
        ForgetFoe(f);
        f.Hp=0;f.Respawn=17;
        if(f.FieldGuard)CheckCalm();
        if(f.InvasionRole!=RiftPhase.Quiet){
            if(f.InvasionRole==RiftPhase.Rival)
                foreach(var (id,m) in PartyMembers)
                    if(id!=1&&m.Position.DistanceTo(f.A.Pos)<=32)RpcId(id,nameof(RiftAssist),j.Realm);
            string reward="";
            FactionKill(f,slot,ref reward);
            Progress(reward);
            return;
        }
        if(f.Boss){foes.Remove(f);f.A.Root.QueueFree();}
        else f.A.Root.Hide();
        SharePartyKill(f,killer,slot);
        syncWorldAt=0;
    }
    [Rpc(MultiplayerApi.RpcMode.Authority,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RiftAssist(int realm)
    {
        if(!Guest||!PartyJoined||Multiplayer.GetRemoteSenderId()!=1||realm!=j.Realm)return;
        string credit=j.SharedRiftWin();
        if(credit.Length>0)Progress(credit);
    }
}

using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Vector3 playOrigin,playMotion,playAim;
    float motionTime,evadeUntil;
    bool playSpent;

    SchoolPlay? CurrentPlay => !duel && !playSpent && schoolTarget!=null &&
        sequence.Marked(schoolTarget,time) && j.ActiveSchool is {} school ? school.Play : null;

    void Drive(Vector3 offset)
    {
        playMotion=Flat(offset);
        motionTime=.16f;
    }

    // Feed motion into the existing controller. Even a recall has to travel
    // through open space and cannot pass through a building or gain altitude.
    bool ApplySchoolMotion(ref Vector3 velocity,float dt)
    {
        if(motionTime<=0 || dt<=0)return false;
        if(dodge>0 || duel || life<=0){motionTime=0;return false;}
        float frame=Mathf.Min(motionTime,dt);
        var travel=playMotion*(frame/motionTime);
        playMotion-=travel;
        motionTime-=frame;
        velocity=new(travel.X/dt,velocity.Y,travel.Z/dt);
        return true;
    }

    void SchoolJump()
    {
        if(AirWalking || WallRunning)return;
        body.Velocity=new(body.Velocity.X,7.4f,body.Velocity.Z);
    }

    void OpenPlay(SchoolPlay play,Foe target)
    {
        playSpent=false;
        playOrigin=body.Position;
        var toward=Flat(target.A.Pos-body.Position);
        playAim=toward.LengthSquared()>.01f?toward.Normalized():Forward;
        switch(play.Footing)
        {
            case Footing.Close: Drive(playAim*Mathf.Clamp(toward.Length()-1.5f,0,3));break;
            case Footing.Recoil: Drive(-playAim*2.8f);break;
            case Footing.Orbit:
                float sign=MovementInput().X<0?-1:1;
                Drive(toward-toward.Rotated(Vector3.Up,sign*Mathf.Min(1.2f,2.4f/Mathf.Max(.1f,toward.Length()))));
                break;
            case Footing.Vault: SchoolJump();break;
        }
    }

    void ControlFoe(Foe f,Footing action,Vector3 origin)
    {
        if(f.Hp<=0 || f.Heavyweight || f.ContractElite || f==practice)return;
        if(action==Footing.Launch){Lift(f,6.6f);return;}
        if(action is not (Footing.Pull or Footing.Hold or Footing.Scatter))return;
        ClearWarning(f);
        f.A.CancelStrike();
        var toward=Flat(origin-f.A.Pos);
        f.Stun=action==Footing.Hold?.85f:.36f;
        f.Shove=action switch
        {
            Footing.Pull=>toward.Normalized()*Mathf.Clamp((toward.Length()-1.65f)*9,0,55),
            Footing.Scatter=>-toward.Normalized()*32,
            _=>Vector3.Zero
        };
        if(action==Footing.Pull)Chain(origin,f.A.Pos);
        if(action==Footing.Hold)Pulse(f.A.Pos,.62f,new Color("9ccfff"),.44f);
    }

    void PlayReward(SchoolPlay play)
    {
        playSpent=true;
        hud.TrainingHint=play.Extra;
        trainingHintUntil=time+1.35f;
    }

    void PlayContact(int id,ReleaseHit hit)
    {
        if(CurrentPlay is not {} play)return;
        switch(play.Trick)
        {
            case Adventure.Trick.Quickdraw when id==0 && extraCooldowns[11]>0:
                extraCooldowns[11]=Mathf.Max(0,extraCooldowns[11]-1);break;
            case Adventure.Trick.Chase when id==0 && dash>0:
            case Adventure.Trick.Reversal when id is 1 or 2 or 4 && dash>0:
                dash=0;break;
            case Adventure.Trick.Anchor when hit.Ground && hit.Finish && ward<2:
                ward=2;break;
            default:return;
        }
        PlayReward(play);
    }

    bool TryPlayAgain()
    {
        if(CurrentPlay is not {Recast:true} play || schoolTarget is not {} target)return false;
        var dir=target.Hp>0 ? Flat(target.A.Pos-body.Position) : Vector3.Zero;
        var aim=dir.LengthSquared()>.01f ? dir.Normalized() : playAim;
        if(play.Trick is Adventure.Trick.Snare or Adventure.Trick.Advance && (target.Hp<=0 || Friendly(target) ||
            Shielded(target) || target.A.Pos.DistanceTo(body.Position)>12 || !ClearTownPath(body.Position,target.A.Pos)))
        {
            Notify("Keep the marked foe in sight within 12 m");return true;
        }
        bool mistShield=false,mirrorRecall=false;
        int returnedWound=0;
        switch(play.Trick)
        {
            case Adventure.Trick.Recall:
                var offset=Flat(playOrigin-body.Position).LimitLength(6);
                mirrorRecall=BeginKyokaRecall(target,offset);
                returnedWound=ArmAntithesis(target);
                Drive(offset);break;
            case Adventure.Trick.Feint:
                Drive(aim.Cross(Vector3.Up)*(MovementInput().X<0?-3:3));
                evadeUntil=time+.16f;break;
            case Adventure.Trick.Snare:
                if(target.Heavyweight || target.ContractElite){Notify("This foe resists binding");return true;}
                if(Guest)RpcId(1,nameof(RequestSchoolBind),j.Realm,target.WorldId,contractSerial);
                else ControlFoe(target,Footing.Hold,body.Position);
                break;
            case Adventure.Trick.Guard:
                if(energy<10){Notify("Need 10 SP");return true;}
                energy-=10;ward=Mathf.Max(ward,2);
                mistShield=BeginBenihimeWard(2);
                break;
            case Adventure.Trick.Catapult:
                if(AirWalking || WallRunning){Notify("Leave the foothold to spring upward");return true;}
                SchoolJump();break;
            case Adventure.Trick.Sacrifice:
                int cost=Mathf.CeilToInt(j.BaseHp*.06f);
                if(life<=cost || energy>=100){Notify($"Trade needs over {cost} HP and missing spirit");return true;}
                life-=cost;energy=Mathf.Min(100,energy+20);break;
            case Adventure.Trick.Advance:Drive(aim*Mathf.Clamp(dir.Length()-1.5f,0,5));break;
            case Adventure.Trick.Retreat:Drive(-aim*3.6f);break;
            default:return false;
        }
        if(flow.Attacking)CancelBasic();
        recovery=.18f;
        PlayReward(play);
        if(mistShield)
        {
            hud.TrainingHint="Blood Mist Shield · 2 s ward";
            audio.Play(AnimeSfxKind.KidoChime,.85f,-10);
        }
        else
        {
            Pulse(body.Position,.95f,SpiritTone,.19f);
            audio.Play(AnimeSfxKind.ShunpoZip,1.15f,-12);
            if(mirrorRecall)hud.TrainingHint="Hypnosis Recall · leaving a false image";
            if(returnedWound>0)hud.TrainingHint=$"Antithesis armed · return up to {returnedWound} HP to that foe";
        }
        return true;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    void RequestSchoolBind(int realm,int key,int serial)
    {
        long peer=Multiplayer.GetRemoteSenderId();
        if(!OnlineHost || realm!=j.Realm || !cadences.TryGetValue(peer,out var rhythm) ||
            !PartyMembers.TryGetValue(peer,out var member) || member.Hp<=0)return;
        var victim=foes.Find(f=>f.WorldId==key && f.Hp>0);
        if(victim==null || victim.Heavyweight || victim.ContractElite || Friendly(victim,peer,member.Standing) ||
            !CanFightHere(victim,member.Position) || victim.ContractKind>=0 && serial!=contractSerial ||
            member.Position.DistanceTo(victim.A.Pos)>13.75f || !ClearTownPath(member.Position,victim.A.Pos) ||
            !rhythm.SpendBind(victim,time))return;
        ControlFoe(victim,Footing.Hold,member.Position);
    }

    static System.Numerics.Vector3 Offset(Vector3 v)=>new(v.X,v.Y,v.Z);

    // Snapshot before any damage to avoid retargeting when the first victim dies.
    HashSet<Foe> SchoolSplash(Area area,Vector3 origin,Foe primary,float range,float slack=0,long peer=0)
    {
        var result=new HashSet<Foe>();
        if(area==Area.Point)return result;
        var center=primary.A.Pos;
        foreach(var f in foes)
        {
            if(f==primary || f==practice || f.Hp<=0 || !CanFightHere(f,origin) ||
               (peer==0 ? Friendly(f) : Friendly(f,peer,PartyMembers[peer].Standing)) ||
               (f.Boss && f.SignatureLocked) || f.IsRaid && !RaidVulnerable(origin))continue;
            if(!SchoolPlay.Contains(area,Offset(center-origin),Offset(f.A.Pos-origin),range,slack)
                || !ClearTownPath(origin,f.A.Pos))continue;
            if(area is Area.Fork or Area.Burst && !ClearTownPath(center,f.A.Pos))continue;
            result.Add(f);
        }
        int cap=area==Area.Fork?2:4;
        if(result.Count>cap)
            return result.OrderBy(f=>f.A.Pos.DistanceSquaredTo(center)).ThenBy(f=>f.WorldId).Take(cap).ToHashSet();
        return result;
    }
}

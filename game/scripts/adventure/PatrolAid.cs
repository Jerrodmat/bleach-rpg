using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public readonly PatrolDuty Duty=new();
        public bool LocalGrudge,LocalEscort;
        public int Assailant;
    }

    // Slot six becomes the independent Dusk patrol during the capture event.
    bool OnWatch(Foe f)=>!inDojo&&PatrolStanding.Grade(f.WorldId)>=0&&!(WarActive&&f.WorldId==6);
    bool Friendly(Foe f,long id,PatrolStanding standing)=>OnWatch(f)&&standing.Attitude(f.WorldId)<0&&
        !(Guest?f.LocalGrudge:f.Duty.Angry(id,time));
    bool Friendly(Foe f)=>Friendly(f,1,j.PatrolIdentity);

    string PatrolLabel(Foe f)
    {
        if(!OnWatch(f))return EnemyName(f);
        if(!Friendly(f))return EnemyName(f)+(j.PatrolIdentity.Attitude(f.WorldId) switch{
            -1=>" · Provoked",1=>" · Rival",_=>""});
        string grade=PatrolStanding.Grade(f.WorldId) switch{0=>"Recruit",1=>"Scout",_=>"Sentinel"};
        if(!(Guest?f.LocalEscort:f.Duty.Escort==1))return grade+" · Ally";
        return f.A.Pos.DistanceSquaredTo(body.Position)>16?grade+" · Responding":
            grade+" · Guarding you "+j.PatrolIdentity.CoverPercent(f.WorldId)+"%";
    }

    void Provoke(Foe f,long player)
    {
        bool first=!f.Duty.Angry(player,time);
        f.Duty.Provoke(player,time);
        if(player==1&&first){allyFocus=null;Notify("Patrol provoked   ·   Hold fire for 25 seconds");}
        syncWorldAt=0;
    }

    // A player may call the selected allied patrol before the first hit.
    // The actual escort, grade, cover and renewal rules below stay authoritative.
    string? PatrolRallyLock(Foe ally,out Foe? threat)
    {
        threat=null;
        var pos=body.Position;
        if(duel||Online||OnlineBusy||PartyJoined||j.OpeningActive||practice!=null||inDojo||
            Participating||WarActive||RaidActive||ContractActive||j.Invasion!=RiftPhase.Quiet||
            courseGate!=null||InDanger(pos)||InsideRaid(pos)||foes.Exists(f=>f.Hp>0&&f.Heavyweight&&Engaged(f)))
            return "Rally in solo ordinary hunts";
        if(!body.IsOnFloor()||Flying||AirWalking||body.Velocity.Y>0)
            return "Land to rally";
        var standing=j.PatrolIdentity;
        if(ally.Hp<=0||!Friendly(ally)||!OnWatch(ally)||!ally.Duty.Available(1,standing.Rank,time))
            return "Patrol unavailable";
        if(foes.Exists(f=>f.Duty.Escort==1&&f.Duty.Until>time))
            return "An allied patrol is already responding";
        int range=standing.CallRange(ally.WorldId);
        if(range<=0||ally.Stun>0||Mathf.Abs(ally.A.Pos.Y-pos.Y)>1.2f||
            ally.A.Pos.DistanceSquaredTo(pos)>range*range||!ClearTownPath(ally.A.Pos,pos))
            return "Approach an available allied patrol";
        // Only existing opposing ordinary patrols may trigger a prepared escort.
        // Neither provoked friends nor a guardian, even one outside its arena,
        // is a valid reason to begin this optional field support.
        float best=float.MaxValue;
        foreach(var f in foes)
        {
            if(f.Hp<=0||f.Heavyweight||f.FieldGuard||!OnWatch(f)||
                standing.Attitude(f.WorldId)<=0||!Engaged(f)||!ClearTownPath(f.A.Pos,pos))continue;
            float gap=f.A.Pos.DistanceSquaredTo(pos);
            if(gap>=best)continue;
            threat=f;best=gap;
        }
        return threat==null?"Engage a rival patrol first":null;
    }

    string PatrolRallyHint()
    {
        if(focus is not {} ally||ally!=allyFocus||!Friendly(ally))return "";
        return PatrolRallyLock(ally,out _)??
            $"Ctrl+E Rally · {j.PatrolIdentity.CoverPercent(ally.WorldId)}% cover within 4 m";
    }

    void RallySelectedPatrol()
    {
        if(focus is not {} ally||ally!=allyFocus||!Friendly(ally))return;
        if(PatrolRallyLock(ally,out var threat) is {} reason){Notify(reason);return;}
        if(threat==null)return;
        ClearWarning(ally);
        ally.Duty.Assign(1,j.PatrolIdentity.Rank,time);
        ally.Assailant=threat.WorldId;
        FormationRally(ally,threat);
        // Return immediately to enemy attack selection. Tab still explicitly
        // locks a target; neither this command nor a passive ally fires an art.
        focus=allyFocus=null;reticle?.Hide();
        Pulse(ally.A.Pos+Vector3.Up,1.1f,cyan,.35f);
        Notify($"Allied patrol rallying · {j.PatrolIdentity.CoverPercent(ally.WorldId)}% cover within 4 m");
    }

    // The host decides both who responds and how much of a blow is intercepted.
    // Guests get the reduced damage in the usual hit RPC. Never modify the
    // attacker's HP here, so aid can't skip a boss phase or award a free kill.
    float PatrolCover(Foe source,long player,Vector3 pos,PatrolStanding friend)
    {
        if(friend.Side==Banner.None||source==practice||source.IsRaid||source.FieldGuard||
            OnWatch(source)&&friend.Attitude(source.WorldId)<0||
            InsideRaid(pos)||InDanger(pos)||duel)return 1;
        Foe? chosen=null;
        float best=float.MaxValue;
        foreach(var patrol in foes){
            if(patrol==source||patrol.Hp<=0||!Friendly(patrol,player,friend)||
                !patrol.Duty.Available(player,friend.Rank,time))continue;
            int radius=friend.CallRange(patrol.WorldId);
            float gap=patrol.A.Pos.DistanceSquaredTo(pos);
            if(gap>radius*radius||!ClearTownPath(patrol.A.Pos,pos))continue;
            // Keep an existing escort on duty. Otherwise prefer free patrols.
            float cost=patrol.Duty.Escort==player?-1:gap+(patrol.Duty.Until>time?1500:0);
            if(cost>=best)continue;
            chosen=patrol;best=cost;
        }
        if(chosen==null)return 1;
        if(chosen.Duty.Escort!=player){
            ClearWarning(chosen);
            if(player==1)Notify("Allied patrol responding");
        }
        chosen.Duty.Assign(player,friend.Rank,time);
        chosen.Assailant=source.WorldId;
        if(chosen.Stun>0||chosen.A.Pos.DistanceSquaredTo(pos)>16)return 1;
        chosen.A.Swing=.34f;
        Pulse(pos+Vector3.Up,1.35f,cyan,.36f);
        if(OnWatch(source)&&source.A.Pos.DistanceSquaredTo(chosen.A.Pos)<=25&&
            ClearTownPath(chosen.A.Pos,source.A.Pos)){
            source.Stun=Mathf.Max(source.Stun,.65f);
            source.A.React(1,true);
            source.Shove=Flat(source.A.Pos-chosen.A.Pos).Normalized()*7;
        }
        return 1-friend.CoverPercent(chosen.WorldId)*.01f;
    }

    bool TickEscort(Foe f,float dt)
    {
        var duty=f.Duty;
        if(duty.Escort==0)return false;
        Vector3 pos=body.Position;
        PatrolStanding friend=j.PatrolIdentity;
        if(duty.Escort!=1){
            if(!OnlineHost||!PartyMembers.TryGetValue(duty.Escort,out var member)||member.Hp<=0){
                duty.Dismiss();return false;
            }
            pos=member.Position;friend=member.Standing;
        }
        var actor=f.A;
        if(time>=duty.Until||!Friendly(f,duty.Escort,friend)||InDanger(pos)||InsideRaid(pos)||
            actor.Pos.DistanceSquaredTo(pos)>48*48||!ClearTownPath(actor.Pos,pos)){
            duty.Dismiss();return false;
        }
        // Stand off the attack line, close enough to knock a melee attacker
        // back without obscuring the player's view of their target.
        var toward=Vector3.Zero;
        foreach(var foe in foes){
            if(foe.WorldId!=f.Assailant||foe.Hp<=0)continue;
            toward=Flat(foe.A.Pos-pos).Normalized();
            break;
        }
        var station=pos+toward*.9f+toward.Cross(Vector3.Up)*1.5f;
        bool flank=toward!=Vector3.Zero&&ClearTownPath(pos,station)&&ClearTownPath(actor.Pos,station);
        var delta=Flat((flank?station:pos)-actor.Pos);
        bool moving=delta.LengthSquared()>(flank?.12f:2.2f*2.2f);
        float speed=friend.SeniorTo(f.WorldId)?7.5f:5.5f;
        if(moving)actor.Pos+=delta.Normalized()*speed*dt;
        var face=moving?delta:flank?toward:-delta;
        if(face.LengthSquared()>.01f)actor.Root.Rotation=Vector3.Up*Facing(face);
        actor.LocalMotion=moving?Vector3.Forward*speed:Vector3.Zero;
        actor.Tag.Text=FoeName(f);
        actor.Pose(time,dt,moving);
        return true;
    }

    void HitPartyMember(long id,PartyMember member,Foe source,int damage,bool launcher=false)
    {
        if(member.Hp<=0||Friendly(source,id,member.Standing))return;
        float scale=PatrolCover(source,id,member.Position,member.Standing);
        if(launcher)OfferPartyLaunch(source,id,false);
        RpcId(id,nameof(ReceivePartyHit),j.Realm,source.WorldId,damage*scale,launcher);
    }
}

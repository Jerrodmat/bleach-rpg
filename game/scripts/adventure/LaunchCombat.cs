using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public float LaunchReady, NextPunish, ParriedUntil;
    }

    sealed class Exchange(Foe enemy,long participant,bool attacking,float start,Vector3 striker,
        Vector3 victim,Vector3 finish,LaunchProgress path)
    {
        public readonly Foe Enemy=enemy;
        public readonly long Participant=participant;
        public readonly bool PlayerAttacks=attacking;
        public readonly float Start=start;
        public readonly Vector3 Striker=striker, Victim=victim, Finish=finish;
        public readonly LaunchProgress Path=path;
        public int Windups, Contacts;
        public bool Stepped, Landed;
    }

    Exchange? exchange;
    bool Participating => exchange is {} e && (!Online || e.Participant==LocalId);
    bool FlashChase => Participating && exchange!.PlayerAttacks && time-exchange.Start is
        >=LaunchProgress.StepStart and <LaunchProgress.StepEnd;
    bool Staggered(Foe f) => f.SignatureUntil<0 && WorldTime < -f.SignatureUntil ||
        f.ParriedUntil>time || f.ContractGuardian && f.Exposed ||
        f.IsRaid && raidView.Phase==RaidPhase.Exposed;
    bool Launchable(Foe f,Vector3 origin,bool attacking) =>
        exchange==null && !duel && f.Hp>0 && (attacking?f.NextPunish:f.LaunchReady)<=time && f.Windup<=0 &&
        LaunchProgress.CanLaunch(f.Heavyweight,f.SignatureLocked,Staggered(f),attacking,
            origin.DistanceTo(f.A.Pos),Mathf.Max(origin.Y,f.A.Pos.Y)) && ClearFlightPath(origin,f.A.Pos);

    string? LaunchHint(Foe? target)
    {
        if(Participating)
        {
            var e=exchange!;
            float t=time-e.Start;
            if(t>=LaunchProgress.Smash)return "Ground smash";
            if(!e.PlayerAttacks)return t<LaunchProgress.StepStart ? "Launched" :
                AirReverseAvailable(e)?"Shift Escape   /   Time RMB · Counter opportunity":
                "Shift  Escape   /   RMB  Guard";
            return t<LaunchProgress.StepStart ? "Launch" : t<LaunchProgress.First ?
                "Flash step" : $"Air combo   ·   {e.Contacts} / 3";
        }
        if(target is not { Heavyweight:true } || Form==0)return null;
        if(Staggered(target) && Launchable(target,body.Position,true))
            return flow.Confirmed && recovery>0 && lastHit==target ?
                "Space   ·   Launch and pursue" : "LMB then Space   ·   Launch combo";
        return null;
    }

    // Only a confirmed hit may launch. Space can be buffered during the swing.
    bool LaunchBoss(Foe f)
    {
        if(Form==0 || !Launchable(f,body.Position,true))return false;
        if(Guest)RequestLaunch(f,true);
        else if(!StartExchange(f,1,body.Position,true))return false;
        CancelBasic();
        return true;
    }

    void LauncherHit(Foe f,float damage,bool launcher)
    {
        float before=life;
        Hurt(damage,f);
        if(!launcher || guard || life>=before || exchange!=null)return;
        if(Guest)RequestLaunch(f,false);
        else StartExchange(f,1,body.Position,false);
    }

    float SurfaceBelow(Vector3 pos)
    {
        using var ray=PhysicsRayQueryParameters3D.Create(pos+Vector3.Up*.1f,pos+Vector3.Down*120,1,[body.GetRid()]);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count==0 ? 0 : Mathf.Max(0,hit["position"].AsVector3().Y);
    }

    bool StartExchange(Foe f,long participant,Vector3 origin,bool attacking)
    {
        if(!Launchable(f,origin,attacking))return false;
        Vector3 striker=attacking?origin:f.A.Pos, victim=attacking?f.A.Pos:origin;
        var toward=Flat(victim-striker).Normalized();
        if(toward.IsZeroApprox())toward=Vector3.Forward;
        float top=Mathf.Min(TraversalCeiling,Mathf.Max(striker.Y,victim.Y)+7.5f);
        var peak=Flat(victim)+Vector3.Up*top;
        var path=new LaunchProgress(top,SurfaceBelow(peak));
        var intercept=f.IsRaid&&!attacking ? Flat(striker)+Vector3.Up*top : peak-toward*1.65f;
        if(!ClearFlightPath(victim,peak)||!ClearFlightPath(striker,intercept)||
            !ClearTownPath(victim+Vector3.Up,peak+Vector3.Up*(1+path.Bounce))||
            !ClearTownPath(striker+Vector3.Up,intercept+Vector3.Up))
            return false;
        var finish=Flat(intercept)+Vector3.Up*SurfaceBelow(intercept);
        if(path.Landing>victim.Y+.25f || finish.Y>striker.Y+.25f)return false;
        BeginExchange(new(f,participant,attacking,time,striker,victim,finish,path));
        if(OnlineHost)ShareExchange(exchange!);
        return true;
    }

    void BeginExchange(Exchange e)
    {
        exchange=e;
        var f=e.Enemy;
        // A confirmed launch interrupts the queued shot even if the air
        // exchange subsequently ends early against a wall.
        if(f.Mind.Toll==TollOutcome.Hit)f.Mind.Toll=TollOutcome.Interrupted;
        if(e.PlayerAttacks)f.NextPunish=time+5;
        else f.LaunchReady=time+6;
        f.Repositioning=false;
        f.A.CancelStrike();
        f.A.Dashing=false;
        if(e.PlayerAttacks)f.A.React(1,true,true);
        if(Participating)
        {
            CancelBasic();
            if(Flying)EndFlight();
            traversal.Interrupt();
            if(e.PlayerAttacks)flow.StartLaunch();
            else { player.React(1,true,true); dash=0; }
            body.Velocity=Vector3.Zero;
            combatUntil=time+e.Path.Finish+1;
            kick=.075f;
        }
        Pulse(e.Victim,.9f,GuardianAccent,.18f);
        audio.Play(AnimeSfxKind.HitImpact,.84f,-6);
    }

    void EndExchange(bool interrupted=false,bool announce=true)
    {
        if(exchange is not {} e)return;
        bool local=Participating;
        exchange=null;
        var f=e.Enemy;
        if(interrupted && announce && Online)ShareInterrupt(e);
        if(local)
        {
            body.Velocity=Vector3.Zero;
            player.Dashing=false;
            if(e.PlayerAttacks)CancelBasic();
        }
        if(!foes.Contains(f)||f.Hp<=0)return;
        f.A.Dashing=false;
        f.A.VerticalSpeed=0;
        f.Delay=Mathf.Max(f.Delay,.65f);
        f.NextArt=Mathf.Max(f.NextArt,time+.65f);
        if(!interrupted && e.PlayerAttacks)
        {
            f.OpenUntil=f.ParriedUntil=f.ExposedUntil=0;
            if(f.SignatureUntil<0)f.ClearSignature();
        }
        syncWorldAt=0;
    }

    // Use MoveAndSlide for the player and segment queries for the boss. Neither
    // fighter is teleported through an obstacle to meet the next contact.
    void MoveExchange(float dt,ref Vector3 motion)
    {
        if(exchange is not {} e)return;
        if(Participating)motion=Vector3.Zero;
        var f=e.Enemy;
        if(f.Hp<=0 || !foes.Contains(f) || f.SignatureLocked ||
            Online&&!PartyMembers.ContainsKey(e.Participant))
        {
            EndExchange(true);
            return;
        }
        float t=time-e.Start;
        var victim=Flat(e.Victim)+Vector3.Up*e.Path.VictimHeight(e.Victim.Y,t);
        var striker=Flat(e.Striker.Lerp(e.Finish,LaunchProgress.Step(t)))+
            Vector3.Up*e.Path.AttackerHeight(e.Striker.Y,e.Finish.Y,t);
        var a=f.A;
        var toBoss=e.PlayerAttacks?victim-striker:striker-victim;
        var next=e.PlayerAttacks?victim:striker;
        if(!ClearFlightPath(a.Pos,next)){EndExchange(true);return;}
        var velocity=(next-a.Pos)/dt;
        a.Pos=next;
        if(Flat(toBoss).LengthSquared()>.01f)a.Root.Rotation=Vector3.Up*Facing(-Flat(toBoss));
        BossMotion(f,velocity);
        a.Flying=a.FastTravel=false;
        a.Dashing=!e.PlayerAttacks && t is >=LaunchProgress.StepStart and <LaunchProgress.StepEnd;
        if(Participating)
        {
            var goal=e.PlayerAttacks?striker:victim;
            motion=(goal-body.Position)/dt;
            if(t>=(e.PlayerAttacks?e.Path.Impact+.16f:e.Path.Impact))motion.Y-=1;
            if(Flat(toBoss).LengthSquared()>.01f)
            {
                yaw=Mathf.LerpAngle(yaw,Facing(Flat(toBoss)),1-Mathf.Exp(-dt*22));
                player.Root.Rotation=Vector3.Up*Facing(Flat(toBoss));
            }
        }
        if(!e.Stepped && t>=LaunchProgress.StepStart)
        {
            e.Stepped=true;
            Pulse(e.Striker,.78f,GuardianAccent,.17f);
            // One accepted cinematic pursuit. Only the local attacking
            // player owns this identity; hostile/spectator cues stay fixed.
            if(e.PlayerAttacks&&Participating)audio.PlayTraversalAccent(Form,1.26f,-5);
            else audio.Play(AnimeSfxKind.ShunpoZip,1.26f,-5);
        }
        int windup=t>=.88f?3:t>=.62f?2:t>=.35f?1:0;
        if(windup>e.Windups)
        {
            e.Windups=windup;
            if(!e.PlayerAttacks)a.BeginStrike(windup,true);
            else if(Participating)
            {
                flow.Strike(time,Form,true,swordStyle);
                player.BeginStrike(windup,true);
            }
            if(e.PlayerAttacks&&Participating)
                audio.PlayAirExchangeWindup(Form,windup,PanteraBasicClaw);
            else audio.Play(AnimeSfxKind.SwordSlash,windup==3?.78f:1.2f,-8);
        }
        a.Tag.Text=e.PlayerAttacks ? "LAUNCHED" : t<LaunchProgress.StepEnd ? "FLASH STEP" : "AIR COMBO";
        a.Pose(time,dt,false);
    }

    void ResolveExchange()
    {
        if(exchange is not {} e)return;
        float t=time-e.Start;
        var f=e.Enemy;
        if(Participating)
        {
            float expected=e.PlayerAttacks ? e.Path.AttackerHeight(e.Striker.Y,e.Finish.Y,t) :
                e.Path.VictimHeight(e.Victim.Y,t);
            if(Mathf.Abs(expected-body.Position.Y)>.45f || body.IsOnCeiling())
            {
                EndExchange(true);
                return;
            }
        }
        int beat=t>=LaunchProgress.Smash?3:t>=LaunchProgress.Second?2:t>=LaunchProgress.First?1:0;
        if(beat>e.Contacts)
        {
            e.Contacts=beat;
            if(Participating)
            {
                if(body.Position.DistanceTo(f.A.Pos)>LaunchProgress.Range || !ClearTownPath(body.Position,f.A.Pos))
                {
                    EndExchange(true);
                    return;
                }
                if(e.PlayerAttacks)
                {
                    flow.Confirm();
                    int power=Balance.Basic(j.Power,Form,flow,beat==3?155:72);
                    // The cinematic exchange bypasses the ordinary LMB
                    // PendingHit owner. A real local primary HP loss is
                    // the only accepted owner of its matching physical
                    // weapon contact; never a windup, collider reject or
                    // secondary target. Capture the visible weapon before
                    // any damage/progression callback can refit it.
                    bool audible=!Guest&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
                        !duel&&!inDojo&&!j.OpeningActive&&f!=practice&&f!=bladeShadow;
                    int priorHp=f.Hp,origin=Form;
                    bool claw=audible&&PanteraBasicClaw;
                    ApplyDamage(0,f,power,LaunchProgress.Range);
                    if(audible&&f.Hp<priorHp)
                        audio.PlayAcceptedBasicContact(origin,beat,claw,false);
                    if(exchange!=e)return;
                    if(f.Hp<=0 || f.SignatureLocked){EndExchange(true);return;}
                }
                else
                {
                    float before=life,priorPerfect=perfectUntil;
                    Hurt((beat==3?10:5)+j.Realm,f);
                    if(exchange!=e)return;
                    if(guard || life>=before)
                    {
                        // The actual new precision-parry timestamp and same
                        // attacker are required. Early guard, dodge and old
                        // immunity only end the exchange as before.
                        bool reverse=AirReverseAvailable(e)&&guard&&dodge<=0&&life>=before&&
                            counterTarget==f&&precision=="Perfect parry"&&perfectUntil>priorPerfect&&
                            flow.CounterUntil>time;
                        EndExchange(true);
                        if(reverse&&f.Hp>0&&foes.Contains(f))
                        {
                            f.ParriedUntil=Mathf.Max(f.ParriedUntil,perfectUntil);
                            Notify("Aerial parry · Counter, then Space to reverse");
                        }
                        return;
                    }
                    player.React(beat==2?-1:1,beat==3);
                }
            }
            HitSparks(Flat(e.Victim)+Vector3.Up*(e.Path.Top+1),
                Flat(e.Victim-e.Striker).Normalized(),beat==3);
        }
        if(!e.Landed && t>=e.Path.Impact)
        {
            e.Landed=true;
            var site=Flat(e.Victim)+Vector3.Up*e.Path.Landing;
            if(e.PlayerAttacks)f.A.Slam();
            else if(Participating)player.Slam();
            Pulse(site,3.2f,GuardianAccent,.32f);
            HitSparks(site+Vector3.Up*.24f,Vector3.Up,true);
            audio.Play(AnimeSfxKind.HitImpact,.58f,-3);
            if(Participating)kick=.15f;
        }
        if(t>=e.Path.Finish)EndExchange();
    }
}

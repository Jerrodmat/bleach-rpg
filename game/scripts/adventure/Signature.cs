using Godot;
using static Adventure.SignatureProgress;

namespace Adventure;

public partial class Expedition
{
    static readonly bool classicToll=OS.GetCmdlineUserArgs().Contains("--classic-toll");
    static readonly bool footprintOnly=OS.GetCmdlineUserArgs().Contains("--toll-footprint");
    static readonly bool traceToll=OS.GetCmdlineUserArgs().Contains("--trace-toll");
    TollPattern Toll => SelectPattern(j.Realm,Online,classicToll,footprintOnly);
    bool ReturningToll => Toll!=TollPattern.Classic;
    bool TracingToll => traceToll && !Online && j.Realm==0;

    sealed partial class Foe
    {
        // One signed deadline in the usual world snapshot. Positive is the
        // phrase, negative is the stagger, zero is ordinary guardian AI.
        public float SignatureUntil;
        public bool SignatureLocked => SignatureUntil>0;
        public int SignatureBeat;
        public MeshInstance3D? Sigil;

        public void ClearSignature()
        {
            Sigil?.QueueFree();
            Sigil=null;
            SignatureUntil=0;
            SignatureBeat=0;
            Mind.Toll=default;
        }
    }

    static int SignatureDamage(Foe f,int incoming) =>
        SignatureProgress.Damage(f.Hp,f.Max,incoming,f.SignatureLocked,f.SignatureUntil<0);

    bool SignatureHit(Foe f)
    {
        if(f.SignatureUntil!=0)return true;
        // A single hit cannot skip the gate. Once the guardian is below it,
        // regular attacks resume without a separate saved flag or cooldown.
        if(f.Hp!=Gate(f.Max))return false;
        ClearWarning(f);
        f.ClearArt();
        f.SignatureUntil=time+Remaining(j.Realm,0);
        f.NextArt=f.SignatureUntil+Recovery+1;
        f.Delay=.7f;
        if(TracingToll)
            GD.Print($"[toll {time:F2}] {Toll} origin={Journey.RouteName(j.Route)} level={j.Level} " +
                $"build={j.CombatPlan} skills={string.Join(",",j.EquippedSkills())} hp={life:F1} boss={f.Hp}");
        syncWorldAt=0;
        PaintSignature(f,true);
        return true;
    }

    bool SignatureThreat(Vector3 p,Vector3 center,int beat)
    {
        var delta=p-center;
        return Hits(j.Realm,beat,delta.X,delta.Y,delta.Z,Toll) && p.DistanceTo(mentorPos)>4 &&
            !InsideRaid(p) && ClearTownPath(p,center);
    }

    string? SignatureHint(Foe f)
    {
        if(f.SignatureUntil==0)return null;
        var center=Guest?f.Destination:f.A.Pos;
        if(center.DistanceSquaredTo(body.Position)>32*32)return null;
        float left=Mathf.Abs(f.SignatureUntil)-WorldTime;
        if(!f.SignatureLocked)return $"{OpeningCue(f.Mind.Toll)}   ·   +25% damage   /   {Mathf.Max(0,left):0.0} s";
        int beat=f.SignatureBeat;
        string action=SignatureThreat(body.Position,center,beat)?Cue(j.Realm,beat,Toll):"Safe";
        float next=Mathf.Max(0,left-Remaining(j.Realm,beat+1));
        return $"{Title(j.Realm)}   {beat+1}/{Count(j.Realm)}   ·   {action}   /   {next:0.0} s";
    }

    bool TickSignature(Foe f,float dt)
    {
        if(f.SignatureUntil==0)return false;
        if(!f.SignatureLocked){
            if(f.Mind.Toll==TollOutcome.Hit)
                f.Mind.KeepVolley(Engaged(f),ClearTownPath(f.A.Pos,body.Position));
            if(time>=-f.SignatureUntil){
                if(f.Mind.Toll!=TollOutcome.Hit){f.ClearSignature();return false;}
                // The sigil was freed at impact. Drop the bonus but keep the
                // reply in the encounter until it resolves or loses its target.
                f.SignatureUntil=0;
                var delta=Flat(body.Position-f.A.Pos);
                var forward=delta.IsZeroApprox()?-f.A.Root.Basis.Z.Normalized():delta.Normalized();
                f.A.Root.Rotation=Vector3.Up*Facing(forward);
                CommitGuardianStrike(f,forward,delta.Length(),false);
                return true;
            }
            f.A.Tag.Text="STAGGERED";
        }else{
            int beat=f.SignatureBeat;
            if(f.SignatureUntil-time<=Remaining(j.Realm,beat+1)){
                var outcome=StrikeSignature(f,beat);
                // A knockout can reset this entire encounter in Hurt().
                if(!f.SignatureLocked)return true;
                if(beat+1==Count(j.Realm)){
                    f.ClearSignature();
                    f.Mind.Toll=outcome;
                    f.SignatureUntil=-(time+Stagger(outcome));
                    if(TracingToll)GD.Print($"[toll {time:F2}] {outcome} stagger={Stagger(outcome):F2}");
                    f.A.Slam();
                }else{
                    f.SignatureBeat++;
                    PaintSignature(f,true);
                }
                syncWorldAt=0;
            }else PaintSignature(f,false);
            f.A.Tag.Text=f.SignatureLocked?"SHIELDED":"STAGGERED";
        }
        f.A.Pose(time,dt,false);
        return true;
    }

    TollOutcome StrikeSignature(Foe f,int beat)
    {
        SignatureImpact(f,beat);
        int amount=j.Realm switch {0=>21,1=>26,_=>30};
        if(OnlineHost)
            foreach(var (id,m) in PartyMembers)
                if(id!=1 && m.Hp>0 && SignatureThreat(m.Position,f.A.Pos,beat))
                    HitPartyMember(id,m,f,amount);
        var offset=body.Position-f.A.Pos;
        float before=life;
        bool threatened=SignatureThreat(body.Position,f.A.Pos,beat);
        bool blocking=guard && threatened;
        if(threatened)Hurt(amount,f);
        if(TracingToll){
            float lost=f.SignatureLocked?before-life:before;
            GD.Print($"[toll {time:F2}] beat={beat+1} offset={offset} danger={threatened} " +
                $"guard={blocking} evade={dodge>0 || time<evadeUntil} ward={ward>0} damage={lost:F1} ko={!f.SignatureLocked}");
        }
        return ResolveToll(Toll,life<before,blocking);
    }

    void MirrorSignature(Foe f,float until)
    {
        if(until==0){if(f.SignatureUntil!=0)f.ClearSignature();return;}
        int beat=Beat(j.Realm,until-WorldTime);
        bool changed=!f.SignatureLocked || beat!=f.SignatureBeat;
        if(f.SignatureLocked && (changed||until<0))SignatureImpact(f,f.SignatureBeat);
        if(until<0 && f.SignatureUntil>=0){
            f.ClearSignature();
            f.A.Slam();
        }
        f.SignatureUntil=until;
        if(until<0)return;
        f.SignatureBeat=beat;
        PaintSignature(f,changed);
    }
}

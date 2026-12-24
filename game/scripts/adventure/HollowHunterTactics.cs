using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool HunterLunge,OpeningRushSpent;
        public Vector3 HunterTakeoff,HunterLanding;
        public float HunterRestUntil;
    }

    bool HuecoHunter(Foe f)=>j.Realm==2 && j.Awakened && !Online && !duel &&
        !inDojo && !j.OpeningActive && !f.Boss && !f.FieldGuard && f!=practice &&
        f.ContractKind<0 && OnWatch(f) && f.InvasionRole==RiftPhase.Quiet &&
        (f.WorldId is 1 or 4);

    // The Paper-eater branch already promises a rush followed by relic
    // protection. Teach one genuine committed lunge before its original
    // drain at two thirds HP; never force a player out to midrange.
    bool OpeningPaperHunter(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!ContractActive&&!RaidActive&&!WarActive&&!Participating&&
        j.Opening==OpeningStep.Ambush&&j.Awakened&&!j.SecondAnswer(0)&&
        drain is {Stage:DrainStage.Waiting}&&f.WorldId==4&&!f.Boss&&!f.FieldGuard&&f.ContractKind<0&&f.Hp>0&&life>0;

    // The existing opening impact deliberately uses slot 0 regardless of
    // the assigned enemy role. Keep its damage/recovery in the tutorial.
    (int Damage,float Recovery) HunterStrike(Foe f)=>EnemyProgress.Strike(j.OpeningActive?0:f.WorldId,j.Realm);

    static void CancelHunterLunge(Foe f)
    {
        if(!f.HunterLunge)return;
        f.HunterLunge=false;
        f.A.Dashing=false;
        f.A.LocalMotion=Vector3.Zero;
    }

    bool TryHunterLunge(Foe f,Vector3 sensed,float gap,float height,Vector3 forward,float dt)
    {
        if(gap is <3.25f or >4.65f || Mathf.Abs(height)>.45f)return false;
        var origin=f.A.Pos;
        var landing=Flat(sensed)+Vector3.Up*origin.Y;
        // The low committed rush is physical movement, not just aim. A
        // chest-clear lane can still run into a dune or a low collider.
        if(!ClearPhysicalMovementSegment(origin,landing))return false;
        foreach(var other in foes)
        {
            if(other==f || other.Hp<=0 || other.Windup<=0)continue;
            var mark=other.HunterLunge?other.HunterLanding:
                other.ContractKind>=0?other.ContractCenter:
                other.Boss && !Online?other.Mark:other.A.Pos;
            float radius=other.ContractKind>=0?
                Mathf.Max(other.Pattern.Width,other.Pattern.Depth):
                other.Boss && !Online?Mathf.Max(other.AttackPlan.Width,other.AttackPlan.Depth):Radius(other);
            var offset=landing-mark;
            if(EnemyProgress.Overlap(EnemyRadius(f),radius,Flat(offset).LengthSquared(),offset.Y))return false;
        }
        f.HunterLunge=true;
        f.HunterTakeoff=origin;
        f.HunterLanding=landing;
        f.A.Root.Rotation=Vector3.Up*Facing(forward);
        Warn(f,announceOrdinary:true); // same old duration/footprint
        f.Warning!.Position=landing+Vector3.Up*.055f;
        f.A.Tag.Text="LUNGE · STEP OUT";
        f.A.Pose(time,dt,false,true);
        return true;
    }

    void TickHunterLunge(Foe f,bool aggro,float dt)
    {
        var a=f.A;
        var (damage,rest)=HunterStrike(f);
        if(!aggro || !ClearTownPath(a.Pos,f.HunterLanding))
        {
            ClearWarning(f);f.Delay=rest;
            a.Tag.Text=FoeName(f);
            a.Pose(time,dt,false);return;
        }
        f.Windup=Mathf.Max(0,f.Windup-dt);
        ((ShaderMaterial)f.Warning!.MaterialOverride).SetShaderParameter("progress",1-f.Windup/f.Duration);
        // The committed disc remains fixed throughout the low dash.
        float t=Mathf.Clamp(1-f.Windup/.28f,0,1);
        var next=f.HunterTakeoff.Lerp(f.HunterLanding,Mathf.SmoothStep(0,1,t));
        // Check the actual swept displacement even on the final fractional
        // segments. Keep the original sight/attack predicates above.
        if(!ClearPhysicalMovementSegment(a.Pos,next))
        {
            ClearWarning(f);f.Delay=rest;return;
        }
        var velocity=(next-a.Pos)/dt;
        a.Pos=next;
        a.Dashing=velocity.LengthSquared()>.01f;
        a.LocalMotion=velocity.Rotated(Vector3.Up,-a.Root.Rotation.Y);
        if(f.Windup>0)
        {
            a.Tag.Text=InsideAttack(f)?"LUNGE · STEP OUT":"LUNGE · SAFE";
            a.Pose(time,dt,a.Dashing,!a.Dashing);
            return;
        }
        bool hit=InsideAttack(f);
        ClearWarning(f);
        a.Swing=.34f;
        Pulse(a.Pos,EnemyRadius(f),ember,.20f);
        float before=life;
        if(hit)Hurt(damage,f);
        f.Delay=rest;
        if(life>=before && Engaged(f))f.HunterRestUntil=time+rest;
        a.Tag.Text=f.HunterRestUntil>time?"OPEN · STEP IN":FoeName(f);
        a.Pose(time,dt,false);
    }

    bool TickHunterRest(Foe f,bool active,float dt)
    {
        if(!active || f.HunterRestUntil<=time)
        {
            f.HunterRestUntil=0;
            return false;
        }
        f.Delay=f.HunterRestUntil-time;
        f.A.Tag.Text="OPEN · STEP IN";
        f.A.Kneel(time,dt,HunterStrike(f).Recovery-f.Delay);
        return true;
    }
}

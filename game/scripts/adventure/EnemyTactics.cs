using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Hold the low point of the existing impact pose. The same planted-foot
    // IK bends the knees, and the normal pose clock lifts the actor back up.
    public void Kneel(float time, float dt, float elapsed)
    {
        slamAge=Mathf.Min(.065f,elapsed*.35f)-dt;
        Pose(time,dt,false);
    }
}

public partial class Expedition
{
    sealed partial class Foe
    {
        public SentryRecovery SentryRest;
        public float SentryUntil;
    }

    string EnemyName(Foe foe) => EnemyProgress.Role(foe.WorldId) switch
    {
        EnemyRole.Hunter => j.EnemyName+" · Hunter",
        EnemyRole.Flanker => j.EnemyName+" · Flank",
        EnemyRole.Sentry => j.EnemyName+" · Sentry",
        _ => j.EnemyName
    };

    // A veteran leading a party can still bring a new friend on the first hunt.
    // Only nearby beginners affect an encounter. Guests receive the host's timer.
    bool VeteranHunt(Foe foe)
    {
        if(!j.Awakened && (!OnlineHost || body.Position.DistanceSquaredTo(foe.A.Pos)<100))return false;
        if(OnlineHost)
            foreach(var (id,m) in PartyMembers)
                if(id!=1 && m.Form==0 && m.Hp>0 && m.Position.DistanceSquaredTo(foe.A.Pos)<100)
                    return false;
        return true;
    }

    static float EnemyRadius(Foe foe) => EnemyProgress.Radius(foe.WorldId);

    float EnemyDuration(Foe foe) => EnemyProgress.Role(foe.WorldId)==EnemyRole.None
        ? Balance.Warning(foe.Boss,j.Awakened,foe==practice)
        : EnemyProgress.Warning(foe.WorldId,VeteranHunt(foe));

    static string SentryCue(SentryRecovery rest, bool moving) => rest switch
    {
        SentryRecovery.Kneel => "OPEN · STEP IN",
        SentryRecovery.Withdraw => moving ? "STEPPING BACK" : "RECOVERING",
        _ => "SWEEP · STEP OUT"
    };

    // Warn, hit-stun, clashes and knockouts all use the usual warning node.
    // Clearing it before contact interrupts the sweep without inventing a miss.
    void TickSentrySweep(Foe foe, bool aggro, float dt)
    {
        var actor=foe.A;
        foe.Windup=Mathf.Max(0,foe.Windup-dt);
        ((ShaderMaterial)foe.Warning!.MaterialOverride).SetShaderParameter("progress",1-foe.Windup/foe.Duration);
        bool threatened=aggro && InsideAttack(foe);
        if(foe.Windup>0)
        {
            actor.Tag.Text=threatened ? SentryCue(default,false) : "SWEEP · STAY CLEAR";
            actor.Pose(time,dt,false,true);
            return;
        }
        ClearWarning(foe);
        actor.Swing=.34f;
        float before=life;
        if(threatened)Hurt(9,foe);
        // Parry and dodge avoid the blow. A knockout returns the player to
        // Nao and disengages the sentry before it can queue a retreat.
        foe.SentryRest=EnemyProgress.AfterSweep(Engaged(foe),life<before);
        foe.Delay=EnemyProgress.SentryRest;
        foe.SentryUntil=time+foe.Delay;
        actor.Tag.Text=foe.SentryRest==SentryRecovery.None ? FoeName(foe) : SentryCue(foe.SentryRest,true);
        actor.Pose(time,dt,false);
    }

    // Called after target selection, interrupts and altitude tracking.
    bool TickEnemy(Foe foe, Vector3 sensed, bool aggro, float dt, bool retreat)
    {
        if(EnemyProgress.Role(foe.WorldId)==EnemyRole.None)return false;
        var actor=foe.A;
        actor.LocalMotion=Vector3.Zero;
        bool openingHunter=!retreat&&OpeningPaperHunter(foe);
        bool lunger=!retreat&&(HuecoHunter(foe)||openingHunter);
        if(lunger && foe.HunterLunge && foe.Windup>0){
            TickHunterLunge(foe,aggro,dt);
            return true;
        }
        if(TickHunterRest(foe,lunger && aggro,dt))return true;
        bool lesson=!retreat && (EnemyProgress.TeachesToll(foe.WorldId,j.Realm,j.OpeningActive,Online,duel)||
            MasteredSentry(foe));
        if(lesson && foe.Windup>0){
            TickSentrySweep(foe,aggro,dt);
            return true;
        }
        if(!lesson || time>=foe.SentryUntil || !aggro && !Engaged(foe))foe.SentryRest=default;
        bool recovering=foe.SentryRest!=SentryRecovery.None;
        if(!aggro && !recovering || foe.Windup>0)return false;

        var delta=sensed-actor.Pos;
        float gap=Flat(delta).Length();
        var forward=gap>.01f ? Flat(delta)/gap : Vector3.Forward.Rotated(Vector3.Up,foe.WorldId);
        if(recovering)forward=-actor.Root.Basis.Z.Normalized();
        var side=forward.Cross(Vector3.Up);
        bool giveSpace=MawPairReserved(foe);
        bool pack=!retreat&&DunePackMember(foe),circling=false;
        float separate=0;
        foreach(var other in foes)
        {
            if(other==foe || other.Hp<=0 || other==practice)continue;
            if(pack&&(other.HunterLunge||other.HunterRestUntil>time)&&DunePackMember(other)&&DuneHunterSpace(other))
                circling=giveSpace=true;
            var offset=actor.Pos-other.A.Pos;
            var warningOffset=actor.Pos-(other.HunterLunge?other.HunterLanding:other.A.Pos);
            if(other.Windup>0 && EnemyProgress.Overlap(EnemyRadius(foe),Radius(other),
                Flat(warningOffset).LengthSquared(),warningOffset.Y))giveSpace=true;
            if(other.Echo!=null && other.Echo.Position.DistanceTo(sensed)<other.EchoRadius+1)giveSpace=true;
            if(other.CastUntil>time && sensed.DistanceSquaredTo(body.Position)<25)giveSpace=true;
            // Slide apart without reversing the approach. Break exact ties by
            // spawn slot, so a pile of enemies can split in both directions.
            if(offset.LengthSquared()>=4)continue;
            float across=offset.Dot(side);
            float sign=Mathf.Abs(across)>.05f ? Mathf.Sign(across) : foe.WorldId<other.WorldId ? -1 : 1;
            separate+=sign*(2-offset.Length());
        }

        foe.Delay=recovering ? foe.SentryUntil-time : foe.Delay-dt;
        bool veteran=VeteranHunt(foe);
        if(lunger && aggro && !giveSpace && foe.Delay<=0 &&
            (!openingHunter||!foe.OpeningRushSpent)&&
            TryHunterLunge(foe,sensed,gap,delta.Y,forward,dt))
        {
            if(openingHunter)foe.OpeningRushSpent=true;
            return true;
        }
        var order=retreat ? new EnemyOrder(gap<13?-2.9f:0,0) :
            EnemyProgress.Decide(foe.WorldId,gap,delta.Y,foe.Delay,giveSpace,veteran,foe.SentryRest);
        if(order.Strike)Warn(foe,announceOrdinary:true);
        var motion=Vector3.Zero;
        if(!order.Strike){
            motion=forward*order.Forward+side*(order.Side+(recovering?0:Mathf.Clamp(separate,-1.6f,1.6f)));
            motion=motion.LimitLength(veteran?3.65f:2.6f);
            if(!giveSpace&&!retreat&&!j.OpeningActive)
                motion*=EnemyProgress.Pursuit(foe.WorldId,j.Realm,gap,veteran);
            if(motion.LengthSquared()>.01f){
                // A flanking arc may cross a wall even when the target is in sight.
                var origin=actor.Pos+Vector3.Up;
                using var ray=PhysicsRayQueryParameters3D.Create(origin,origin+motion.Normalized()*.65f,1,[body.GetRid()]);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                if(hit.Count!=0){
                    var normal=Flat((Vector3)hit["normal"]).Normalized();
                    motion=recovering || normal==Vector3.Zero ? Vector3.Zero : motion.Slide(normal);
                }
                var p=actor.Pos+motion*dt;
                actor.Pos=new(Mathf.Clamp(p.X,-WorldArt.Limit,WorldArt.Limit),p.Y,
                    Mathf.Clamp(p.Z,-WorldArt.Limit,WorldArt.Limit));
            }
        }
        actor.Root.Rotation=Vector3.Up*Facing(forward);
        actor.LocalMotion=motion.Rotated(Vector3.Up,-actor.Root.Rotation.Y);
        bool moving=motion.LengthSquared()>.01f;
        actor.Tag.Text=lesson && (order.Strike || recovering) ? SentryCue(foe.SentryRest,moving) :
            order.Strike?"DODGE":circling&&gap<4.2f?"CIRCLING":FoeName(foe);
        if(foe.SentryRest==SentryRecovery.Kneel)
            actor.Kneel(time,dt,EnemyProgress.SentryRest-foe.Delay);
        else actor.Pose(time,dt,moving,lesson && order.Strike);
        return true;
    }
}

using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public float CastUntil, NextCast;
        public bool OrdinaryCastAudioOwned; // presentation-only commitment, cleared with the existing cast
        public MeshInstance3D? HadoWarning;
        public Vector3 HadoOrigin,HadoAxis;
        public float HadoReach;
    }

    // Stable field slots only; named discipline does not change clash tiers.
    bool HadoSentry(Foe f)=>!f.Boss && f!=practice && f.ContractKind<0 && OnWatch(f) && f.InvasionRole==RiftPhase.Quiet &&
        EnemyProgress.TeachesHado(f.WorldId,j.Realm,j.OpeningActive,Online,duel,j.Awakened);
    static void ClearEnemyCast(Foe f)
    {
        f.CastUntil=0;
        f.RivalGroundCastAuthorized=false;
        f.OrdinaryCastAudioOwned=false;
        if (f.Crossfire != CrossfireBeat.None) f.ForgetCrossfire();
        f.HadoWarning?.QueueFree();
        f.HadoWarning=null;
    }
    void MarkHado(Foe f,Vector3 delta)
    {
        f.HadoOrigin=f.A.Pos;
        f.HadoAxis=Flat(delta).Normalized();
        if(f.HadoAxis.IsZeroApprox())f.HadoAxis=Vector3.Forward;
        f.HadoReach=EnemyProgress.HadoLength(Flat(delta).Length());
        bool rival=RiftRivalFight(f);
        float width=rival?RiftRivalProgress.HalfWidth:EnemyProgress.HadoHalfWidth;
        var paint=new ShaderMaterial{Shader=guardianWarning};
        paint.SetShaderParameter("shape",(int)GuardianShape.Lane);
        paint.SetShaderParameter("width",width);
        paint.SetShaderParameter("depth",f.HadoReach*.5f);
        paint.SetShaderParameter("spacing",GuardianAttack.Spacing);
        paint.SetShaderParameter("accent",rival?new Color("ff97ad"):new Color("b8e4f8"));
        paint.SetShaderParameter("progress",0f);
        var lane=new MeshInstance3D{Name=rival?"RiftGranReyLane":"HadoLane",Mesh=new PlaneMesh{
            Size=new Vector2(width*2,f.HadoReach)},
            Position=f.HadoOrigin+f.HadoAxis*f.HadoReach*.5f+Vector3.Up*.075f,
            Rotation=Vector3.Up*Facing(f.HadoAxis),MaterialOverride=paint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        worldActors.AddChild(lane);
        f.HadoWarning=lane;
    }
    bool InHado(Foe f,Vector3 p)
    {
        var offset=p-f.HadoOrigin;
        float side=offset.Dot(f.HadoAxis.Cross(Vector3.Up)),forward=offset.Dot(f.HadoAxis);
        return RiftRivalFight(f)?RiftRivalProgress.Hits(side,forward,offset.Y,f.HadoReach):
            EnemyProgress.HadoHits(side,forward,offset.Y,f.HadoReach);
    }

    bool GranRey => Form==5 && Released && (int)j.Memories==7;
    int ArtPower(int slot)=>j.Power*(slot switch
    {
        1=>Form==2||Released&&Form==5?3:2,
        2=>2, 4=>GranRey?6:5, _=>1
    });

    AttackTier EnemyTier(Foe foe) => foe.InvasionRole==RiftPhase.Rival || foe.Boss&&j.Realm==2
        ? AttackTier.GranRey : foe.Boss||foe.InvasionRole==RiftPhase.Herald ? AttackTier.Cero : AttackTier.Bala;
    string IncomingName(Foe foe)=>HadoSentry(foe)?"Hadō":!Online && foe.Boss && j.Realm<2
        ? (j.Realm==0 ? "Heilig Pfeil" : "Hadō")
        : EnemyTier(foe) switch
    {
        AttackTier.GranRey=>"Gran Rey Cero", AttackTier.Cero=>"Cero", _=>"Bala"
    };
    int IncomingDamage(Foe foe)=>(EnemyTier(foe) switch
    {
        AttackTier.GranRey=>48, AttackTier.Cero=>31, _=>13
    })+4*j.Realm;

    AttackContest ContestAgainst(Foe foe,int slot)
    {
        var tier=slot switch
        {
            0=>AttackTier.Blade,
            4=>GranRey?AttackTier.GranRey:AttackTier.Cero,
            _=>Form==5?AttackTier.Bala:AttackTier.Bolt
        };
        int strength=j.Stats.Damage(j.Power,j.AttackStat(slot==0?Discipline.Zanjutsu:Discipline.Arts,Released,release.Segunda));
        strength=j.MutatedDamage(strength,slot);
        strength=j.FactionStrike(slot,strength,foe.InvasionRole==RiftPhase.Rival);
        if(slot==0&&Form==1)strength=strength*Kendo.Styles[swordStyle].Damage/100;
        if(Released)strength=strength*11/10;
        int enemy=foe.ContractKind>=0?Contracts.Enemy(foe.ContractTier,foe.ContractKind).Strength:
            21+7*j.Realm+(foe.Boss?6:foe.InvasionRole==RiftPhase.Rival?3:0);
        return AttackContest.Compare(AttackContest.Rating(strength,tier),
            AttackContest.Rating(enemy,slot==0?AttackTier.Blade:EnemyTier(foe)));
    }

    // The solo field pack already yields its melee turns to a live cast in
    // TickEnemy. The caster path runs first, however, so changing focus can
    // otherwise commit a second overlapping ranged tell. Keep the existing
    // cast, and reserve merely its start window: no cooldown is spent by
    // the waiting enemy, and no cast is cancelled by a lock change.
    bool FieldCastActor(Foe f)=>!Online&&!duel&&!inDojo&&!j.OpeningActive&&
        !f.Boss&&!f.FieldGuard&&f!=practice&&f.ContractKind<0&&
        OnWatch(f)&&f.InvasionRole==RiftPhase.Quiet&&
        EnemyProgress.Role(f.WorldId)!=EnemyRole.None;

    // An already committed ordinary cast survives removing Tab focus.
    // Its actual live danger still owns immediate combat Shift, just as
    // ordinary melee warnings do. Reuse the cast's existing cancellation
    // and hit tests; safe fixed lanes and disengaged/covered casts do not
    // turn harmless travel into combat. This grants no precision reward.
    bool OrdinaryCommittedCastThreat(Foe f)
    {
        if(!FieldCastActor(f)||OnlineBusy||PartyJoined||PartyMembers.Count>1||
            WarActive||RaidActive||ContractActive||Participating||f.Hp<=0||
            f.CastUntil<=time||f.Stun>0||f.Vertical!=0||!Engaged(f))return false;
        var guardian=Guardian;
        if(guardian!=null&&f.A.Pos.DistanceSquaredTo(guardian.A.Pos)<16*16&&
            (guardian.SignatureUntil!=0||guardian.Mind.Turns>0))return false;
        var sensed=TrainingTarget(f);
        if(f.A.Pos.DistanceTo(sensed)>21||!ClearTownPath(f.A.Pos,sensed))return false;
        return f.HadoWarning==null||InHado(f,body.Position)&&ClearTownPath(f.HadoOrigin,body.Position);
    }

    bool FieldCastAudioEligible(Foe foe)=>FieldCastActor(foe)&&!OnlineBusy&&
        !WarActive&&!RaidActive&&!ContractActive&&!Participating&&foe.Hp>0&&
        foe.A.MovementAudioForm==3&&!Friendly(foe)&&Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position);

    bool FieldCastReserved(Foe foe)
    {
        if(!FieldCastActor(foe)&&!RiftRivalFight(foe))return false;
        bool pack=DunePackMember(foe);
        foreach(var other in foes)
        {
            if(pack&&other!=foe&&DuneCastWait(other))return true;
            if(other!=foe&&other.Hp>0&&other.CastUntil>time&&(FieldCastActor(other)||RiftRivalFight(other))&&
                Engaged(other)&&other.A.Pos.DistanceTo(body.Position)<=21&&
                ClearTownPath(other.A.Pos,body.Position))return true;
        }
        return false;
    }

    // Only locked enemy starts the cast; leaving lock cannot uncommit it.
    // A Seireitei sentry shows its fixed lane. Others retain their existing
    // tracking cast and original dodge/guard/intercept semantics.
    bool TickCast(Foe foe,bool aggro,float distance,float dt)
    {
        if(foe.CastUntil==0)
        {
            if(!aggro||foe!=focus&&!RiftRivalEmpowered(foe)||!j.Awakened||time<clashReady||foe.NextCast>time||
                foe.Delay>0||foe.Windup>0||distance is <5 or >18||practice!=null)return false;
            if(FieldCastReserved(foe)||MawPairReserved(foe))return false;
            if(FreightRelayEnabled && foe.FieldGuard && FreightCastOccupied(foe))return false;
            bool hado=HadoSentry(foe)||RiftRivalFight(foe);
            var delta=body.Position-foe.A.Pos;
            if(hado && Mathf.Abs(delta.Y)>EnemyProgress.HadoHeight)return false;
            foe.CastUntil=time+1.55f;
            foe.NextCast=time+9;
            foe.RivalGroundCastAuthorized=hado&&RivalGroundOwner(foe);
            Pulse(foe.A.Pos,1.3f,ember,.45f);
            if(hado)MarkHado(foe,delta);
            foe.OrdinaryCastAudioOwned=FieldCastAudioEligible(foe);
            if(foe.OrdinaryCastAudioOwned)audio.PlayOrdinaryCast(hado,false);
        }
        if(!aggro||distance>21){ClearEnemyCast(foe);return false;}
        bool lane=foe.HadoWarning!=null;
        foe.A.Root.Rotation=Vector3.Up*Facing(lane?foe.HadoAxis:Flat(body.Position-foe.A.Pos));
        foe.A.Pose(time,dt,false);
        if(lane)
        {
            ((ShaderMaterial)foe.HadoWarning!.MaterialOverride).SetShaderParameter("progress",
                Mathf.Clamp(1-(foe.CastUntil-time)/1.55f,0,1));
            foe.A.Tag.Text=$"{IncomingName(foe)}   {Mathf.Max(0,foe.CastUntil-time):0.0} · {(InHado(foe,body.Position)?"SIDESTEP":"SAFE")}";
            ObserveQuincyCrossfire(foe);
        }
        else foe.A.Tag.Text=$"{IncomingName(foe)}   {Mathf.Max(0,foe.CastUntil-time):0.0}";
        if(time<foe.CastUntil)return true;
        // Capture aim before unified cancellation frees the warning.
        var start=lane?foe.HadoOrigin:foe.A.Pos;
        var end=lane?foe.HadoOrigin+foe.HadoAxis*foe.HadoReach:body.Position;
        bool hit=!lane || InHado(foe,body.Position)&&ClearTownPath(start,body.Position);
        bool ordinaryCastAudio=foe.OrdinaryCastAudioOwned&&FieldCastAudioEligible(foe);
        bool groundAdvance=foe.RivalGroundCastAuthorized;
        ClearEnemyCast(foe);
        foe.A.Swing=.34f;
        foe.Delay=1.3f;
        bool rival=RiftRivalFight(foe)&&lane;
        if(rival)RiftCeroImpact(start,end,hit);
        else Beam(start,end,lane?new Color("b8e4f8"):ember,foe.Boss?.56f:.25f);
        // Actual visual discharge, including a valid sidestep miss. The
        // separate real Hurt below still owns any accepted body contact.
        if(ordinaryCastAudio)audio.PlayOrdinaryCast(lane,true);
        float before=life;var playerBefore=body.Position;
        if(hit)Hurt(IncomingDamage(foe),foe);
        if(rival)
        {
            RiftRivalMiss(foe,before,playerBefore);
            if(groundAdvance)ArmRivalGroundAdvance(foe);
        }
        return true;
    }

    void BreakThrough(Foe foe,int slot,AttackContest impact)
    {
        // Settle this exchange once, without opening a timing session.
        clashReady=time+ClashProgress.Recovery;
        foe.Delay=clashFoeRecovery;
        recovery=.32f;
        var center=clashFrom.Lerp(clashTo,impact.FirstWins?.73f:.27f);
        Pulse(center,1.35f,impact.FirstWins?SpiritTone:ember);
        audio.Play(slot==0?AnimeSfxKind.SwordClash:AnimeSfxKind.BeamRoar);
        if(slot!=0)
        {
            Beam(body.Position,impact.FirstWins?foe.A.Pos:center-Vector3.Up,SpiritTone,slot==4?.6f:.28f);
            Beam(foe.A.Pos,impact.FirstWins?center-Vector3.Up:body.Position,ember,.38f);
        }
        else HitSparks(center,Flat(clashTo-clashFrom).Normalized(),true);
        string label=slot==0?"Strike":impact.FirstWins?(slot==4&&GranRey?"Gran Rey Cero":j.Skill(slot)):(clashChoirCero?"Choir Cero":IncomingName(foe));
        if(impact.FirstWins)
        {
            if(slot==0){flow.Strike(time,Form,false,swordStyle);player.BeginStrike(1);}
            else{player.Skill=slot;player.Swing=.34f;}
            int power=slot==0?j.Power*2:ArtPower(slot);
            ApplyDamage(slot,foe,power,slot==0?6:challenged?18:30,remaining:impact.Remaining);
        }
        else Hurt(clashDamage*impact.Remaining,foe);
        hud.TrainingHint=$"{(impact.FirstWins?"Your":"Enemy")} {label}   ·   {impact.BlockedPercent}% blocked";
        trainingHintUntil=time+3;
        ResolveBannerClash(foe,impact.FirstWins);
    }
}

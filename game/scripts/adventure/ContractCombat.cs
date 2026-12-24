using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public ContractEnemy ContractStats;
        public ContractAttack Pattern;
        public Vector3 ContractCenter, LastCaster;
        public float ContractHeading, ResistLaunchUntil, LastCastAt, TetherUntil, ExposedUntil, LastImpact;
        public bool Broken, SecondBeat, TetherMuted, Exposed;
        public float BruteRestUntil, CrownRestUntil, BurrowRestUntil;
        public MeshInstance3D? Tether, TetherRange;
        public Node3D? Banner;
        public MeshInstance3D? CrownSpire;
        public Node3D? CrownFracture;
        public Label3D? SignalText;
        public StandardMaterial3D? SignalPaint;
        public Vector3 Signal => Home + new Vector3(3, 0, 3);
    }

    static bool ContractThreat(Foe f, Vector3 point)
    {
        var d = (point - f.ContractCenter).Rotated(Vector3.Up, -f.ContractHeading);
        return f.Pattern.Contains(f.ContractKind, d.X, -d.Z, d.Y, f.Broken);
    }

    bool CrownCounterSafe(Foe f,Vector3 point)
    {
        if(Online || OnlineBusy || f.ContractKind!=11 || !f.Broken || life<=0 ||
            f.ContractCenter.Y>f.Home.Y+.8f || point.DistanceSquaredTo(mentorPos)<=16 || InsideRaid(point) ||
            !ClearTownPath(f.A.Pos,point))return false;
        var d=(point-f.ContractCenter).Rotated(Vector3.Up,-f.ContractHeading);
        return f.Pattern.CrownGap(d.X,-d.Z,d.Y,true);
    }

    // The first train can be grounded only by its actual locked lane.
    // The signal marker uses the same predicate as StrikeContract.
    bool SignalCanCatch(Foe f,Vector3 from)=>
        f.ContractKind==3 && !f.SecondBeat && from.DistanceSquaredTo(f.Signal)>4 &&
        ContractThreat(f,f.Signal) && ClearTownPath(from,f.Signal);

    string? ContractThreatHint()
    {
        Foe? next = null;
        foreach (var f in foes)
            if (f.ContractKind >= 0 && f.Hp > 0 && f.Windup > 0 &&
                (next == null || f.Windup < next.Windup) && InsideAttack(f)) next = f;
        var ward=foes.Find(WritWardInWarning);
        if(LancerCrossHint(next) is {} crossed)return crossed;
        if((next==null||next.ContractKind==6)&&MagistrateWritHint() is {} writ)return writ;
        if (next == null)
        {
            if(ward!=null)return $"Warrant threatened · Bait the seal away or interrupt · {ward.Windup:0.0}s";
            if(!Online && !OnlineBusy)
            {
                var brute=foes.Find(f=>f.ContractKind==2&&f.Hp>0&&f.Windup>0&&
                    f.A.Pos.DistanceSquaredTo(body.Position)<=16*16&&ClearTownPath(f.A.Pos,body.Position));
                if(brute!=null)
                    return $"Crossing Brute · {(BruteRearReady(brute)?"Rear hinge · Ground finisher":"Circle behind · Ground finisher")} · {brute.Windup:0.0}s";
                if(ChimeSupportHint() is {} support)return support;
                if(CantorRetreatHint() is {} retreat)return retreat;
                // The burrower's entire circle is hazardous. The twin
                // ridges visualize convergence, not two separate hit boxes.
                var burrow=foes.Find(f=>f.ContractKind==10 && f.Hp>0 &&
                    f.A.Pos.DistanceSquaredTo(body.Position)<=16*16 && ClearTownPath(f.A.Pos,body.Position));
                if(burrow!=null)
                {
                    if(burrow.Windup>0 && !ContractThreat(burrow,body.Position))
                        return $"Glass Burrower · Clear of breach · {burrow.Windup:0.0}s";
                    if(burrow.Exposed && time<burrow.ExposedUntil)
                        return $"Glass Burrower · Exposed flank · Attack now · {burrow.ExposedUntil-time:0.0}s";
                    if(time<burrow.BurrowRestUntil)
                        return $"Glass Burrower · Recovering · {burrow.BurrowRestUntil-time:0.0}s";
                }
                var crown=foes.Find(f=>f.ContractKind==11 && f.Hp>0 &&
                    f.A.Pos.DistanceSquaredTo(body.Position)<=16*16 && ClearTownPath(f.A.Pos,body.Position));
                if(crown!=null)
                {
                    if(crown.Windup>0 && CrownCounterSafe(crown,body.Position))
                        return $"The Salt Crown · Safe gap · Stay low for an opening · {crown.Windup:0.0}s";
                    if(time<crown.CrownRestUntil)
                        return $"The Salt Crown · Fractured · Attack now · {crown.CrownRestUntil-time:0.0}s";
                }
            }
            return null;
        }
        var behind = camera.IsPositionBehind(next.A.Pos + Vector3.Up) ? "Behind you   ·   " : "";
        string call=BruteHingeSolo(next)?"FLANK · GROUND FINISHER":ContractCall(next);
        return $"{behind}{next.ContractStats.Name}   /   {call}   {next.Windup:0.0} s"+
            (ward!=null?" · Warrant threatened":"");
    }

    static string ContractCall(Foe f) => f.ContractKind switch
    {
        7 when f.SecondBeat && f.StandardEcho is {} turn => turn,
        7 when !f.SecondBeat && !f.Broken && f.StandardPhase==2 => "BREAK BANNER · LEAD",
        7 when !f.SecondBeat && !f.Broken && f.StandardPhase==3 => "BREAK BANNER · CUTBACK",
        3 or 7 when f.SecondBeat => "DODGE THE ECHO",
        7 when f.Broken => "BANNER DOWN",
        11 when f.Broken => "ENTER THE GAP",
        11 => "BREAK SPIRE OR JUMP",
        8 when f.SaltChargeActive => "CHARGE · SIDESTEP OR LAUNCH",
        _ => f.Pattern.Call
    };

    Foe? TetherTarget(Foe moth)
    {
        if (moth.Hp <= 0 || moth.TetherMuted) return null;
        if(ChimeSolo(moth))
            return moth.LinkedAlly is {} linked && ChimeAvailable(moth,linked) &&
                ChimeConnected(moth,linked)?linked:null;
        return FindChimeAlly(moth);
    }

    int ContractDamage(Foe f, int dealt, Vector3 origin)
    {
        if (f.Exposed) dealt = (dealt * 5 + 2) / 4;
        if (f.ContractKind == 2 && f.Windup > 0 && time >= f.GuardBrokenUntil &&
            Flat(origin - f.A.Pos).Dot(Vector3.Forward.Rotated(Vector3.Up, f.ContractHeading)) > 0)
            dealt = (dealt + 1) / 2;
        foreach (var moth in foes)
        {
            if(moth.ContractKind!=1)continue;
            // Resolve the same real geometry at damage, even if the ally's
            // movement crossed the boundary after the moth's last AI tick.
            RefreshChimeLink(moth);
            if(TetherTarget(moth)==f)return (dealt*3+2)/4;
        }
        return dealt;
    }

    void ContractHit(Foe f, int slot, bool heavy, Vector3 origin,bool actualGroundLight=false,bool actualPaidCore=false)
    {
        if (Guest || f.Hp <= 0) return;
        switch (f.ContractKind)
        {
            case 1:
                f.TetherUntil = time + ChimeLinkProgress.Mute;
                f.TetherMuted = true;
                f.TetherSnapped=false;
                f.LinkedAlly=null;
                break;
            case 4 or 9 when f.Windup > 0:
                ClearWarning(f);
                f.Delay = .95f;
                if(actualGroundLight&&!heavy&&slot==0)BeginCantorRetreat(f,origin);
                break;
            case 6:
                if (slot > 0) { f.LastCastAt = time; f.LastCaster = origin; }
                if(actualPaidCore)MagistrateWritPaid(f,origin);
                if (f.Windup > 0 && slot == 0 && heavy)
                {
                    f.ClearMagistrateWrit(); // true old finisher retains exact existing exposure
                    ClearWarning(f);
                    ExposeContractFoe(f, 1.5f);
                }
                break;
            case 7 or 11 when heavy && f.Windup > 0 && !f.SecondBeat && !f.Broken:
                f.Broken = true;
                if (f.ContractKind == 11)
                {
                    f.ContractHeading = Facing(Flat(origin - f.ContractCenter));
                    UpdateContractPaint(f);
                    UpdateSaltCrownSpire(f);
                }
                Pulse(f.A.Pos, 2.3f, cyan);
                syncWorldAt = 0;
                break;
        }
    }

    void ExposeContractFoe(Foe f, float duration)
    {
        f.Exposed = true;
        f.ExposedUntil = time + duration;
        f.Delay = duration;
        f.A.Slam();
        Pulse(f.A.Pos, 2.75f, cyan);
    }

    bool CanPaintContract(Foe f)
    {
        foreach (var other in foes)
        {
            if (other == f || other.ContractKind < 0) continue;
            if (other.Windup <= 0 && other.LastImpact <= 0) continue;
            float next = other.Windup > 0 ? other.Windup : other.LastImpact - time;
            if (!ContractAttack.CanOverlap(Mathf.Abs(next - f.ContractStats.Warning),
                f.ContractStats.Damage, other.ContractStats.Damage, f.ContractTier)) return false;
        }
        return true;
    }

    void StartContractAttack(Foe f, Vector3 target, bool second)
    {
        var p = f.A.Pos;
        var dir = Flat(target - p).Normalized();
        if (dir.IsZeroApprox()) dir = Vector3.Forward.Rotated(Vector3.Up, f.A.Root.Rotation.Y);
        f.ContractHeading = Facing(dir);
        f.A.Root.Rotation = Vector3.Up * f.ContractHeading;
        f.Broken = false;
        UpdateSaltCrownSpire(f);
        f.BruteRestUntil = f.CrownRestUntil = f.BurrowRestUntil = 0;
        f.SecondBeat = second;
        // Start the line slightly behind the attacker so close counters still work.
        if (f.Pattern.Lane) f.ContractCenter = p + dir * (f.Pattern.Depth - .5f);
        else if (f.ContractKind is 6 or 9 or 10)
        {
            if (f.ContractKind == 6 && f.LastCastAt > 0 && time - f.LastCastAt <= 3 &&
                p.DistanceSquaredTo(f.LastCaster) <= 169) target = f.LastCaster;
            f.ContractCenter = Flat(target) + Vector3.Up * p.Y;
        }
        else f.ContractCenter = p;
        f.Windup = f.Duration = second ? .92f : f.ContractStats.Warning;
        f.Delay = .7f; // Recovery if cancelled by a launch, finisher, or clash.
        f.Ring = false;
        BeginSaltJackalCharge(f,second);
        PaintContract(f);
        MagistrateWritCommitted(f);
        WitnessLancerCommitment(f);
        if(f.ContractKind==7)ReadStandardBeat(f,second);
        syncWorldAt = 0;
    }

    void StrikeContract(Foe f, Vector3 target)
    {
        // Snapshot the first tell before the follow-up acquires a new target.
        bool sweptJackal=f.SaltChargeActive;
        bool acted=ContractChampionActingEligible(f);
        // An actual pair of opposed live locked lanes can bind only after
        // the player physically leaves both. Snapshot before clearing the
        // first warning; no damage authority is delegated to the geometry.
        var boundLancer=LancerCrossPartner(f,true);
        bool crossedExit=boundLancer!=null&&LancerPhysicalExit(f,boundLancer);
        var from = SaltJackalWarningOrigin(f);
        var center = f.ContractCenter;
        var heading = f.ContractHeading;
        bool broken = f.Broken;
        bool Hits(Vector3 point) {
            var d = (point - center).Rotated(Vector3.Up, -heading);
            return f.Pattern.Contains(f.ContractKind, d.X, -d.Z, d.Y, broken) && ClearTownPath(from, point) &&
            point.DistanceSquaredTo(mentorPos) > 16 && !InsideRaid(point);
        }
        int damage = ContractAttack.Damage(f.ContractKind, f.ContractStats.Damage, f.SecondBeat);
        bool signal=SignalCanCatch(f,from);
        bool crownCounter=CrownCounterSafe(f,body.Position);
        bool soloBurrow=f.ContractKind==10&&!Online&&!OnlineBusy;
        // Only a real escape from the committed geometry in a valid local
        // encounter (or the actual source's precision defense after Hurt)
        // earns the existing exposed flank. No bonus for merely tanking it.
        bool burrowEscape=soloBurrow&&!ContractThreat(f,body.Position)&&life>0&&
            f.Home.DistanceTo(body.Position)<=ContractRange&&
            body.Position.DistanceSquaredTo(mentorPos)>16&&!InsideRaid(body.Position)&&
            ClearTownPath(from,body.Position);
        f.LastImpact = time;
        ClearWarning(f,preserveChampionPose:acted);
        // The local authored owner already posed its real terminal frame.
        // Do not start the old delayed generic swipe over the next tell.
        f.A.Swing = acted ? 0 : .34f;
        if (f.Pattern.Lane)
        {
            var dir = Vector3.Forward.Rotated(Vector3.Up, f.ContractHeading);
            var end = f.ContractCenter + dir * f.Pattern.Depth;
            Beam(from, end, ember, .15f);
            if (!sweptJackal && (f.ContractKind is 0 or 3 or 8))
            {
                var destination = signal ? f.Signal : end - dir * .5f;
                if (Mathf.Abs(destination.X) < WorldArt.Limit && Mathf.Abs(destination.Z) < WorldArt.Limit &&
                    ClearTownPath(f.A.Pos, destination)) f.A.Pos = destination;
            }
        }
        else
        {
            if (f.ContractKind==11)
                SaltCrownImpactArt.Draw(worldActors,center,heading,f.Pattern.Width,broken);
            else Pulse(f.ContractCenter, f.Pattern.Width, ember);
            if (f.ContractKind == 10 && ClearTownPath(f.A.Pos, f.ContractCenter)) f.A.Pos = f.ContractCenter;
        }
        f.Delay = f.Pattern.Recovery;
        if (f.ContractTier == 100 && f.Hp*2 <= f.Max) f.Delay *= .7f;
        if (!Online && f.ContractKind == 2) f.BruteRestUntil = time + f.Delay;
        // No extra vulnerability or extension. The deliberate fractured gap
        // anchors the Crown during the same authored recovery as a jump/miss.
        if(crownCounter)f.CrownRestUntil=time+f.Delay;
        bool follow = f.ContractKind is 3 or 7 && !f.SecondBeat && !f.Broken && !signal;
        if (signal || f.Broken && f.ContractKind == 7 || f.ContractKind == 10 && !soloBurrow)
            ExposeContractFoe(f, signal ? 3 : f.Pattern.Recovery);
        if (follow) StartContractAttack(f, StandardEchoAim(f,target), true);
        else UpdateConductorSignal(f);
        if(!follow && f.ContractKind==7)EndStandardBeat(f);

        // Apply a knockout last. Hurt may reset or remove this entire wave.
        bool launcher=f.ContractGuardian && !follow && !f.Exposed && !broken;
        // A stationary objective uses precisely the already captured attack
        // geometry, height and LOS; never a second or retargeted attack.
        if(writDuty is {Defending:true}&&f.ContractKind==6&&Hits(WritWardSite))DamageWritWard();
        // The moving scout uses the same captured strike geometry, including
        // the spire's real safe gap. No retargeting, added cast or player damage.
        if(ScoutEscortEnemy(f)&&scoutEscort is {CanBeHit:true}&&escortActor!=null&&Hits(escortActor.Pos))
            DamageScoutEscort();
        bool struck=Hits(body.Position);
        float hpBefore=life;
        if (struck) LauncherHit(f,damage,launcher);
        MagistrateWritResolved(f,from,struck,hpBefore);
        if(crossedExit&&!struck&&boundLancer!=null&&life>=hpBefore)
            ResolveLancerBind(f,boundLancer);
        if(soloBurrow && !contractRetry && f.Hp>0 && foes.Contains(f))
        {
            bool timedDefense=struck&&life>=hpBefore&&counterTarget==f&&time<perfectUntil&&
                precision is "Perfect parry" or "Perfect dodge";
            if(burrowEscape||timedDefense)ExposeContractFoe(f,f.Pattern.Recovery);
            else
            {
                // Keep the old full recovery, including the old late Lv100
                // override. The ordinary flank is still attackable, just
                // without the successful counter's pre-existing +25%.
                f.Delay=f.Pattern.Recovery;
                f.BurrowRestUntil=time+f.Delay;
            }
        }
        if (!OnlineHost) return;
        long protectedAlly = ShelterAlly(f);
        foreach (var (id, member) in PartyMembers)
            if (id != 1 && id != protectedAlly && member.Hp > 0 && Hits(member.Position))
                HitPartyMember(id,member,f,damage,launcher);
    }

    void TickContractFoe(Foe f, float dt)
    {
        if (f.Hp <= 0) return;
        TickMagistrateWrit(f);
        f.TetherMuted = time < f.TetherUntil;
        if(f.ContractKind==1)RefreshChimeLink(f);
        f.Exposed = time < f.ExposedUntil;
        UpdateContractStyle(f);
        // Bind and pull effects should cancel paint rather than freeze a hit
        // and let it resolve simultaneously with a partner's scheduled swing.
        if (f.Windup > 0 && f.Stun > 0) ClearWarning(f);
        if (TickReaction(f, dt)) return;
        var a = f.A;
        a.LocalMotion = Vector3.Zero;
        var sensed = TrainingTarget(f);
        bool aggro = Engaged(f);
        if (OnlineHost) sensed = HuntTarget(f, sensed, ref aggro);
        if (aggro && !ClearTownPath(a.Pos, sensed)) aggro = false;
        if (f.Windup > 0)
        {
            f.Windup -= dt;
            TickSaltJackalCharge(f,dt);
            bool acting=ContractChampionActingEligible(f);
            if(acting)a.CueContractChampionActing(f.ContractKind,f.SecondBeat,f.Broken,f.Duration,Mathf.Max(0,f.Windup));
            if (f.Windup <= 0)
            {
                // One real contact pose on the same native resolve tick,
                // before the existing geometry, movement and damage code.
                if(acting)a.Pose(time,dt,false);
                StrikeContract(f, sensed);return;
            }
            UpdateContractPaint(f);
            a.Pose(time, dt, f.SaltChargeActive&&a.Dashing);
            return;
        }
        // A successful grounded gap remains a real opening even if the
        // breaker backs away or jumps after impact. Do not pursue in air
        // until the original recovery deadline. No bonus damage.
        if(!Online && f.ContractKind==11 && time<f.CrownRestUntil)
        {
            f.Delay-=dt;
            BossMotion(f,Vector3.Zero);
            a.Dashing=false;
            a.Tag.Text=$"FRACTURED · OPEN {f.CrownRestUntil-time:0.0}s";
            a.Kneel(time,dt,Mathf.Max(0,f.Pattern.Recovery-(f.CrownRestUntil-time)));
            return;
        }
        if(!Online && !OnlineBusy && f.ContractKind==10 && time<f.BurrowRestUntil)
        {
            f.Delay-=dt;
            a.Dashing=false;
            a.Tag.Text=$"RECOVERING · {f.BurrowRestUntil-time:0.0}s";
            a.Pose(time,dt,false);
            return;
        }
        if(TickMagistrateWritRest(f,dt))return;
        if(TickCantorRetreat(f,aggro,dt))return;
        bool narrowHover=CrownHoverTarget(f,sensed,aggro);
        if (f.ContractGuardian && !f.Exposed && PursueInAir(f,sensed,aggro,dt,3,
            narrowHover?ContractAttack.Height(f.ContractKind):0)) return;
        f.Delay -= dt;
        if (f.Exposed) { a.Pose(time, dt, false); return; }
        // The shield brute plants after its committed slam. Hold the existing
        // recovery, not an extra damage vulnerability or longer cooldown.
        if (!Online && f.ContractKind == 2 && time < f.BruteRestUntil)
        {
            a.Tag.Text = $"OPEN · {f.BruteRestUntil-time:0.0} s";
            a.Kneel(time,dt,Mathf.Max(0,f.Pattern.Recovery-(f.BruteRestUntil-time)));
            return;
        }
        var delta = Flat((aggro ? sensed : f.Home) - a.Pos);
        var gap = delta.Length();
        var forward = delta.Normalized();
        if (gap > .05f) a.Root.Rotation = Vector3.Up * Facing(forward);
        float dz=Mathf.Abs(sensed.Y-a.Pos.Y);
        bool heightReady=narrowHover?dz<=ContractAttack.Height(f.ContractKind):dz<2.25f;
        if (aggro && gap <= f.Pattern.Reach && heightReady && f.Delay <= 0)
        {
            if(CanPaintContract(f))
            {
                StartContractAttack(f, sensed, false);
                a.Pose(time, dt, false);
                return;
            }
            if(TickSkitterFlank(f,sensed,gap,forward,dt))return;
        }
        float stride = f.ContractKind is 0 or 8 ? 4.7f : 3.4f;
        // Once wounded, a champion can run down a backpedalling marksman.
        // Return to the usual approach before a telegraph can begin.
        if(aggro && f.Hp<f.Max && gap>f.Pattern.Reach+2 && (f.ContractGuardian||f.ContractElite))
            stride=f.ContractGuardian?7.8f:6.2f;
        var motion = gap > (aggro ? f.Pattern.Reach * .8f : .2f) ? forward * stride : Vector3.Zero;
        // Let the waiting jackal flank instead of stacking on its partner.
        if (aggro && f.ContractKind == 8 && gap < 6 && f.Delay <= 0)
            motion = forward.Cross(Vector3.Up) * (f.WorldId % 2 == 0 ? 3 : -3);
        if (motion != Vector3.Zero && ClearTownPath(a.Pos, a.Pos + motion.Normalized() * .6f))
        {
            var p = a.Pos + motion * dt;
            a.Pos = new(Mathf.Clamp(p.X, -WorldArt.Limit, WorldArt.Limit), p.Y,
                Mathf.Clamp(p.Z, -WorldArt.Limit, WorldArt.Limit));
            a.LocalMotion = motion.Rotated(Vector3.Up, -a.Root.Rotation.Y);
        }
        a.Pose(time, dt, a.LocalMotion.LengthSquared() > .01f);
    }
}

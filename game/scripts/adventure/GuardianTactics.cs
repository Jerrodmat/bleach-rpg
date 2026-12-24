using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public GuardianMind Mind;
        public GuardianAttack AttackPlan;
        public Vector3 Takeoff, Aim, Mark, StrikeAxis;
        public float OpenUntil, MeleeClashRestUntil;
        public bool Repositioning;
        public Vector3? CoverFlankGoal;
        public bool CoverFlankAttempted;

        public void ResetTactics()
        {
            MeleeClashRestUntil=0;
            CoverFlankGoal=null;CoverFlankAttempted=false;
            TollReangleSign=0;TollReangleGoal=null;
            ClearFourGates(reset:true);
            Tracking = false;
            ParriedUntil=0;
            BurstUntil = NextBurst = 0;
            if (CountercurrentSpent) EndCountercurrent(reset: true);
            if (!Mind.Reset()) return;
            A.VerticalSpeed = 0;
            A.FastTravel = false;
            ClearWarning(this);
            A.Dashing = Repositioning = false;
            OpenUntil = Delay = 0;
            A.LocalMotion = Vector3.Zero;
            A.ShotTarget = null;
        }
    }

    Actor CreateGuardian()
    {
        // Keep the original shared-world rig and snapshot protocol.
        if (Online || j.Realm == 2) return new Actor(worldActors,3,j.BossName,true,true);
        int form = j.Realm == 0 ? 2 : 1;
        var actor = new Actor(worldActors,form,j.BossName,look:Look.Portrait(form,false).Style);
        actor.Root.Scale *= 1.28f;
        actor.Tag.Position = Vector3.Up * 2.95f;
        return actor;
    }

    static bool GuardianThreat(Foe f, Vector3 point)
    {
        var offset = point - f.Mark;
        return f.AttackPlan.Hits(offset.Dot(f.StrikeAxis.Cross(Vector3.Up)),offset.Dot(f.StrikeAxis),offset.Y);
    }

    string? GuardianTacticsHint(Foe f)
    {
        if (f.Windup > 0)
        {
            var attack = f.AttackPlan;
            string hint = attack.CounterplayCue(GuardianThreat(f,body.Position),f.LaunchReady<=time);
            string name=f.Mind.ChoirGroundAnswer?"Bone tremor · Ground answer":
                f.Mind.TollCloseAnswer?"Heilig Pfeil · Close answer":attack.Name;
            return $"{FourGatesLivePrefix(f)}{name}   /   {f.Windup:0.0} s   ·   {hint}";
        }
        if (f.ParriedUntil>time) return $"Staggered   ·   {f.ParriedUntil-time:0.0} s";
        if (f.ChoirBreathUntil>time) return $"Chorus broken · Attack now · {f.ChoirBreathUntil-time:0.0} s";
        if (f.MeleeClashRestUntil>time) return $"Clash recoil · Attack now · {f.MeleeClashRestUntil-time:0.0} s";
        if (f.OpenUntil > time) return $"Exposed   ·   +20% damage   /   {f.OpenUntil-time:0.0} s";
        if(f.FourGates==WardenGateStage.Opened&&f.FourGatesRest>time)return "Four gates read · Warden recovering";
        if(f.TollReangleGoal!=null) return "Re-angling · Close in before next tell";
        if (f.Tracking && f.A.FastTravel) return focus==f ? "Aerial pursuit" : "Aerial pursuit   ·   Tab  Lock on";
        if (f.Repositioning) return "Follow-up   ·   Watch the next mark";
        return null;
    }

    // Online guardians retain the replicated attacks. Solo uses the same
    // windup, perfect dodge, parry, X clash, knockout and 55% shield lifecycle.
    bool TickGuardianTactics(Foe f, float dt)
    {
        if (!Engaged(f)){ClearTollVolleyReangle(f);f.ClearFourGates();return false;}
        var actor = f.A;
        f.Mind.Observe(guard,Released,dt);
        CancelInvalidTollVolleyReangle(f);
        CancelInvalidFourGates(f);
        if (f.Windup > 0)
        {
            if (f.Mind.Toll == TollOutcome.Hit && !f.Mind.KeepVolley(true,ClearTownPath(actor.Pos,body.Position)))
            {
                ClearWarning(f);
                actor.CancelStrike();
                actor.ShotTarget = null;
                actor.Tag.Text = j.BossName;
                f.Delay = .7f;
                return true;
            }
            TickGuardianStrike(f,dt);
            return true;
        }
        CheckCountercurrent(f);
        actor.Dashing = false;
        if(f.ChoirBreathUntil>time&&ChoirReturnOwner(f))
        {
            f.Delay=Mathf.Max(0,f.Delay-dt);
            BossMotion(f,Vector3.Zero);
            actor.Tag.Text="CHORUS BROKEN";
            actor.Pose(time,dt,false);
            return true;
        }
        if (!ClearTownPath(actor.Pos,body.Position)) return TickGuardianCoverFlank(f,dt);
        f.CoverFlankGoal=null;f.CoverFlankAttempted=false;
        if(f.MeleeClashRestUntil>time&&GuardianMeleeRecoilOwner(f))
        {
            f.Delay=Mathf.Max(0,f.Delay-dt);
            actor.LocalMotion=Vector3.Zero;
            actor.Dashing=false;
            actor.Tag.Text="CLASH RECOIL";
            actor.Pose(time,dt,false);
            return true;
        }
        if(TickFourGatesRest(f,dt))return true;
        // A genuine airborne precision parry may grant only the ordinary
        // stagger lease (no OpenUntil damage bonus). Keep that same lease
        // still and attackable as the established ground parry.
        bool exposed = time < f.OpenUntil || time < f.ParriedUntil;
        bool marking = f.Echo != null || f.Notes > 0;
        float drop = actor.Pos.Y-body.Position.Y;
        bool canDive = !exposed && !marking && !f.Repositioning && f.Delay<=dt &&
            f.Mind.Last!=GuardianMove.Skyfall && f.Mind.Blocking<.45f && (!Released || f.Mind.Answered) &&
            Flat(body.Position-actor.Pos).Length()<=14 && (drop is >=4 and <=14 ||
                f.Mind.Turns%3==2 && Mathf.Abs(drop)<1.4f && actor.Pos.Y<=TraversalCeiling-6);
        if (!exposed && !canDive && (!f.Repositioning || f.Delay<=0) &&
            PursueInAir(f,body.Position,true,dt,j.Realm==0 ? 8 : 2.4f))return true;
        var delta = Flat(body.Position-actor.Pos);
        float gap = delta.Length();
        var forward = gap > .01f ? delta/gap : -actor.Root.Basis.Z.Normalized();
        actor.Root.Rotation = Vector3.Up*Facing(forward);
        f.Delay -= dt;
        if(TickTollVolleyReangle(f,dt,exposed,marking))return true;
        // Back away in view, within the 16 m detection radius. The player
        // can chase or hit with ranged arts throughout the step.
        if (f.Repositioning && f.Delay > 0 && !exposed)
        {
            float step = Math.Clamp(14-gap,0,23*dt);
            var next = actor.Pos-forward*step;
            actor.Dashing = step>0 && Mathf.Abs(next.X)<=WorldArt.Limit && Mathf.Abs(next.Z)<=WorldArt.Limit
                && ClearTownPath(actor.Pos,next-forward*.6f);
            if (actor.Dashing) actor.Pos = next;
            actor.LocalMotion = actor.Dashing ? Vector3.Back*6 : Vector3.Zero;
            actor.Tag.Text = "FOLLOW-UP";
            actor.Pose(time,dt,actor.Dashing);
            return true;
        }
        if (!exposed && !marking && f.Delay <= 0 &&
            f.Mind.CanCommitAt(j.Realm,gap,Released,f.Repositioning,canDive) &&
            (canDive || Mathf.Abs(body.Position.Y-actor.Pos.Y) <= 1.6f))
        {
            CommitGuardianStrike(f,forward,gap,canDive);
        }

        // Pause completely during the punish window. Afterwards the archer
        // backs off, the swordsman circles and the Hollow chases its prey.
        Vector3 velocity = Vector3.Zero;
        if (!exposed && f.Windup <= 0 && f.Countercurrent != BowBeat.Breach)
        {
            float preferred = j.Realm switch { 0 => 9, 1 => 2.6f, _ => 2 };
            float approach = Mathf.Clamp((gap-preferred)*2,-3,actor.Flying ? 10 : j.Realm==2 ? 6 : 4.6f);
            float strafe = gap > 12 || j.Realm==2 ? 0 : (f.Mind.Turns%2==0 ? 1 : -1)*(actor.Flying ? 4.5f : 2);
            velocity = forward*approach + forward.Cross(Vector3.Up)*strafe;
            if (!ClearTownPath(actor.Pos,actor.Pos+velocity.Normalized()*.7f)) velocity = Vector3.Zero;
            actor.Pos += velocity*dt;
        }
        actor.LocalMotion = velocity.Rotated(Vector3.Up,-actor.Root.Rotation.Y);
        if (f.Windup<=0) actor.Tag.Text = f.ParriedUntil>time ? "STAGGERED" : exposed ? "EXPOSED" : j.BossName;
        if (f.Countercurrent == BowBeat.Breach)
            actor.Tag.Text = exposed ? "BOW BREACHED · EXPOSED" : "BOW BREACHED";
        actor.Pose(time,dt,velocity.LengthSquared()>.01f);
        return true;
    }

    void CommitGuardianStrike(Foe f, Vector3 forward, float gap, bool dive)
    {
        ClearTollVolleyReangle(f);
        bool offered = OfferCountercurrentRain(f, gap, dive);
        f.Mind.CountercurrentRead = offered;
        // The health gate is authoritative: TickSignature finishes the
        // entire shield/stagger phrase before ordinary tactics can resume.
        // Never apply this solo Warden response to the legacy party AI.
        bool postSignature=!Online && (j.Realm is 1 or 2) && f.SignatureUntil==0 &&
            f.Hp<=SignatureProgress.Gate(f.Max) && (j.Realm==1 || f.A.Pos.Y<.8f && body.Position.Y<.8f);
        var phraseFinal=FourGatesFinalAnswer(f,gap,dive);
        var attack = f.Mind.Commit(j.Realm,gap,Released,f.Repositioning,dive,postSignature:postSignature,
            allowTollCloseAnswer:TollCloseSolo(f),allowWardenCrossAnswer:WardenCrossSolo(f),wardenPhraseFinal:phraseFinal);
        // Preserve the full escape window. Quicken the reset between exchanges.
        if (f.A.Flying && attack.Move!=GuardianMove.Skyfall)
            attack = attack with { Recovery=attack.Recovery*.76f };
        f.AttackPlan = attack;
        BossMotion(f,Vector3.Zero);
        f.Repositioning = false;
        f.StrikeAxis = forward;
        f.Takeoff = f.A.Pos;
        f.Aim = attack.Move==GuardianMove.Skyfall ? body.Position : Flat(body.Position)+Vector3.Up*f.Takeoff.Y;
        f.Mark = attack.Shape is GuardianShape.Lane or GuardianShape.Parallel
            ? f.Takeoff + forward*attack.Depth : attack.Melee || f.Mind.ChoirGroundAnswer ? f.Takeoff : f.Aim;
        f.Duration = f.Windup = attack.Tell;
        if (f.Mind.Toll == TollOutcome.Hit)
        {
            f.NextArt = Mathf.Max(f.NextArt,time + attack.Tell);
            if (TracingToll) GD.Print($"[toll {time:F2}] volley warning={attack.Tell:F2} axis={forward}");
        }
        f.Ring = false;
        f.A.Tag.Text = f.Mind.ChoirGroundAnswer?"GROUND ANSWER":
            f.Mind.TollCloseAnswer?"CLOSE ANSWER · SIDESTEP":attack.GuardPressure ? "GUARD DRAIN" : attack.Name;
        f.A.ShotTarget = f.Aim + Vector3.Up;
        PaintGuardianStrike(f);
        if(GuardianHandoffEnabled && attack.Move==GuardianMove.Arrow && f.Mind.Turns==1)HandoffNorthCast(f);
        FourGatesCommitted(f,attack,phraseFinal,gap);
        // Cero's actual 1.48 s warning owns the one protected pressure
        // ignition. Same .73s charge/.60 pitch (~1.22s playback), with
        // an audible opening and the original late growl. No premature
        // impact, extra voice, per-tick replay or change to the hit.
        if(attack.Move==GuardianMove.Cero)
        {
            if(!audio.PlayGuardianCeroTell())audio.Play(AnimeSfxKind.CeroCharge,.60f,-7.5f);
        }
        else if(!attack.GuardPressure || !audio.PlayGuardPressureTell(attack.Move switch
            { GuardianMove.Rain=>0,GuardianMove.Binding=>1,GuardianMove.Tremor=>2,_=>-1 }))
            audio.Play(AnimeSfxKind.KidoChime,j.Realm==2 ? .68f : 1.22f,-8);
        CountercurrentCommitted(f, attack, gap, offered);
    }

    bool TollCloseSolo(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&
        f.SignatureUntil==0&&!InFlight&&!f.A.InAir&&!f.A.Flying&&body.Position.Y<.8f&&f.A.Pos.Y<.8f;

    // The late solo Warden may answer an observed lateral lane escape
    // only while both fighters actually have grounded footing.
    bool WardenCrossSolo(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&!Participating&&
        j.Realm==1&&f.Boss&&f.Hp>0&&life>0&&f.SignatureUntil==0&&
        f.Hp<=SignatureProgress.Gate(f.Max)&&body.IsOnFloor()&&!InFlight&&
        !f.A.InAir&&!f.A.Flying&&body.Position.Y<.8f&&f.A.Pos.Y<.8f&&Engaged(f);

    bool WardenLateralEscape(Foe f,bool inMark,bool visible)
    {
        if(f.AttackPlan.Move!=GuardianMove.FlashCut||inMark||!visible||!WardenCrossSolo(f)||
            guard||dodge>0||time<evadeUntil||
            counterTarget==f&&perfectUntil>time||!ClearTownPath(f.Takeoff,body.Position))return false;
        var offset=body.Position-f.Mark;
        // The player left the sides of the actual committed line, not the
        // end, the vertical band, cover or an invulnerability window.
        return Mathf.Abs(offset.Dot(f.StrikeAxis.Cross(Vector3.Up)))>f.AttackPlan.Width&&
            Mathf.Abs(offset.Dot(f.StrikeAxis))<=f.AttackPlan.Depth&&
            Mathf.Abs(offset.Y)<=f.AttackPlan.Height;
    }

    void TickGuardianStrike(Foe f, float dt)
    {
        var attack = f.AttackPlan;
        CheckCountercurrent(f);
        float lead = GuardianPresentationProgress.ReleaseLead(j.Realm);
        if (f.Windup > lead && f.Windup-dt <= lead) f.A.BeginStrike(attack.Melee ? 3 : 1);
        f.Windup = Mathf.Max(0,f.Windup-dt);
        var paint=(ShaderMaterial)f.Warning!.MaterialOverride;
        paint.SetShaderParameter("progress",1-f.Windup/f.Duration);
        paint.SetShaderParameter("release_beat",GuardianPresentationProgress.FinalBeat(f.Windup,lead));
        bool leap = attack.Move == GuardianMove.Pounce;
        float travel = leap ? .48f : .22f;
        bool actRush=GuardianRushActingEligible(f,attack);
        Vector3 rushBefore=actRush?f.A.Pos:Vector3.Zero;
        if (attack.Move==GuardianMove.Skyfall)
        {
            var start=f.A.Pos;
            float t=1-f.Windup/f.Duration;
            var landing=f.Aim-f.StrikeAxis*Mathf.Min(1.5f,Flat(f.Aim-f.Takeoff).Length());
            var next=f.Takeoff.Lerp(landing,Mathf.SmoothStep(.18f,1,t));
            next.Y=AerialProgress.DiveHeight(f.Takeoff.Y,f.Aim.Y,t);
            if (!ClearPhysicalMovementSegment(start,next))
            {
                if (f.Countercurrent == BowBeat.Fall) f.EndCountercurrent();
                ClearWarning(f);
                f.Delay=.65f;
                BossMotion(f,Vector3.Zero);
                return;
            }
            f.A.Pos=next;
            BossMotion(f,(next-start)/dt);
        }
        else if (attack.Rush && f.Windup < travel)
        {
            var landing = f.Aim - f.StrikeAxis*Mathf.Min(1.25f,Flat(f.Aim-f.Takeoff).Length());
            float t = 1-f.Windup/travel;
            var next = f.Takeoff.Lerp(landing,t);
            bool planarClear=ClearTownPath(f.Takeoff,next);
            if (!planarClear) next = Flat(f.A.Pos)+Vector3.Up*f.Takeoff.Y;
            if (leap)
            {
                next.Y = Mathf.Min(TraversalCeiling,next.Y+6*t*(1-t));
                // The ordinary ground path has already been checked. A
                // raised Pounce can still hit an overhead beam at its actual
                // swept height. Use the existing blocked-dive exit, without
                // changing the established horizontal obstruction branch.
                if(planarClear&&!ClearPhysicalMovementSegment(f.A.Pos,next))
                {
                    ClearWarning(f);
                    f.Delay=.65f;
                    BossMotion(f,Vector3.Zero);
                    return;
                }
                f.A.InAir = next.Y>.05f;
                f.A.VerticalSpeed = t<1 ? 6*(1-2*t)/travel : 0;
            }
            f.A.Pos = next;
        }
        if(actRush)f.A.CueGuardianRushActing(attack.Move,f.Duration,f.Windup,travel,f.A.Pos-rushBefore,dt);
        f.A.Pose(time,dt,false,f.Windup>travel);
        if (f.Windup > 0) return;
        BossMotion(f,Vector3.Zero);
        bool inMark = GuardianThreat(f,body.Position);
        bool visible = ClearTownPath(f.A.Pos,body.Position);
        bool hit = inMark && visible;
        ClearWarning(f);
        GuardianStrikeImpact(f);
        float before = life,priorPrecision=perfectUntil;
        bool reply = f.Mind.Toll == TollOutcome.Hit;
        f.Mind.Toll = default;
        if (hit) LauncherHit(f,attack.Damage,attack.Launcher);
        if (reply && TracingToll)
            GD.Print($"[toll {time:F2}] volley impact={hit} guard={guard} damage={(f.Mind.Last==null?before:before-life):F1} ko={f.Mind.Last==null}");
        if (f.Mind.Last == null) return; // Knockout reset the encounter.
        if(j.Realm==1)f.Mind.ObserveWardenFlashCut(WardenLateralEscape(f,inMark,visible));
        bool avoided = life >= before;
        if(j.Realm==0&&attack.Move==GuardianMove.Repulse)
            f.Mind.ObserveTollRepulse(TollCloseSolo(f)&&hit&&avoided&&guard&&
                counterTarget==f&&precision=="Perfect parry"&&perfectUntil>priorPrecision&&perfectUntil>time);
        if(j.Realm==2)
            f.Mind.ObserveChoirLeap(!Online && f.SignatureUntil==0 && f.Hp<=SignatureProgress.Gate(f.Max),
                avoided && !inMark && visible);
        CountercurrentImpact(f, inMark, visible, avoided);
        if (!avoided && guard && attack.GuardPressure)
        {
            energy = Mathf.Max(0,energy-35);
            Notify("Guard strained   ·   −35 SP");
        }
        f.Delay = attack.Recovery + (avoided ? .6f : 0);
        bool defended = guard || dodge>0 || time<evadeUntil || counterTarget==f && perfectUntil>time;
        if (exchange?.Enemy!=f && f.Hp>SignatureProgress.Gate(f.Max) && f.Mind.ShouldRegroup(avoided,defended,Released))
        {
            f.Repositioning = true;
            f.Delay = .7f + (avoided ? attack.Recovery : 0);
            // Reserve the next tell before a ground echo or choir note can start.
            if (j.Realm!=1) f.NextArt = Mathf.Max(f.NextArt,time+f.Delay+.1f);
        }
        f.OpenUntil = avoided ? time + attack.Recovery : 0;
        WitnessTollVolleyReangle(f,inMark,visible,reply,avoided);
        if (avoided && guard && counterTarget==f && perfectUntil>time && attack.Launcher)
            f.ParriedUntil=f.OpenUntil;
        if(f.OpenUntil>time)GuardianOpeningFlash(f,f.ParriedUntil>time);
        FourGatesResolved(f,inMark,visible,avoided,guard&&counterTarget==f&&
            precision=="Perfect parry"&&perfectUntil>priorPrecision&&perfectUntil>time);
        f.A.Tag.Text = f.ParriedUntil>time ? "STAGGERED" : avoided ? "EXPOSED" : j.BossName;
    }
}

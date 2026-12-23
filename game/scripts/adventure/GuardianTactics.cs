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
        public float OpenUntil;
        public bool Repositioning;

        public void ResetTactics()
        {
            Tracking = false;
            ParriedUntil=0;
            BurstUntil = NextBurst = 0;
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
            string hint = GuardianThreat(f,body.Position) ? attack.Cue : "Safe";
            if(attack.Launcher && f.LaunchReady<=time && hint!="Safe")hint="Launcher   ·   Guard or dodge";
            return $"{attack.Name}   ·   {hint}   /   {f.Windup:0.0} s";
        }
        if (f.ParriedUntil>time) return $"Staggered   ·   {f.ParriedUntil-time:0.0} s";
        if (f.OpenUntil > time) return $"Exposed   ·   +20% damage   /   {f.OpenUntil-time:0.0} s";
        if (f.Tracking && f.A.FastTravel) return focus==f ? "Aerial pursuit" : "Aerial pursuit   ·   Tab  Lock on";
        if (f.Repositioning) return "Follow-up   ·   Watch the next mark";
        return null;
    }

    // Online guardians retain the replicated attacks. Solo uses the same
    // windup, perfect dodge, parry, X clash, knockout and 55% shield lifecycle.
    bool TickGuardianTactics(Foe f, float dt)
    {
        if (!Engaged(f)) return false;
        var actor = f.A;
        f.Mind.Observe(guard,Released,dt);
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
        actor.Dashing = false;
        if (!ClearTownPath(actor.Pos,body.Position)) return false;
        bool exposed = time < f.OpenUntil;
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
        if (!exposed && !marking && f.Delay <= 0 && gap <= 16 &&
            (canDive || Mathf.Abs(body.Position.Y-actor.Pos.Y) <= 1.6f))
        {
            CommitGuardianStrike(f,forward,gap,canDive);
        }

        // Pause completely during the punish window. Afterwards the archer
        // backs off, the swordsman circles and the Hollow chases its prey.
        Vector3 velocity = Vector3.Zero;
        if (!exposed && f.Windup <= 0)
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
        actor.Pose(time,dt,velocity.LengthSquared()>.01f);
        return true;
    }

    void CommitGuardianStrike(Foe f, Vector3 forward, float gap, bool dive)
    {
        var attack = f.Mind.Commit(j.Realm,gap,Released,f.Repositioning,dive);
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
            ? f.Takeoff + forward*attack.Depth : attack.Melee ? f.Takeoff : f.Aim;
        f.Duration = f.Windup = attack.Tell;
        if (f.Mind.Toll == TollOutcome.Hit)
        {
            f.NextArt = Mathf.Max(f.NextArt,time + attack.Tell);
            if (TracingToll) GD.Print($"[toll {time:F2}] volley warning={attack.Tell:F2} axis={forward}");
        }
        f.Ring = false;
        f.A.Tag.Text = attack.GuardPressure ? "GUARD DRAIN" : attack.Name;
        f.A.ShotTarget = f.Aim + Vector3.Up;
        PaintGuardianStrike(f);
        audio.Play(AnimeSfxKind.KidoChime,j.Realm==2 ? .68f : 1.22f,-8);
    }

    void TickGuardianStrike(Foe f, float dt)
    {
        var attack = f.AttackPlan;
        float lead = j.Realm==1 ? .22f : .16f;
        if (f.Windup > lead && f.Windup-dt <= lead) f.A.BeginStrike(attack.Melee ? 3 : 1);
        f.Windup = Mathf.Max(0,f.Windup-dt);
        ((ShaderMaterial)f.Warning!.MaterialOverride).SetShaderParameter("progress",1-f.Windup/f.Duration);
        bool leap = attack.Move == GuardianMove.Pounce;
        float travel = leap ? .48f : .22f;
        if (attack.Move==GuardianMove.Skyfall)
        {
            var start=f.A.Pos;
            float t=1-f.Windup/f.Duration;
            var landing=f.Aim-f.StrikeAxis*Mathf.Min(1.5f,Flat(f.Aim-f.Takeoff).Length());
            var next=f.Takeoff.Lerp(landing,Mathf.SmoothStep(.18f,1,t));
            next.Y=AerialProgress.DiveHeight(f.Takeoff.Y,f.Aim.Y,t);
            if (!ClearFlightPath(start,next))
            {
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
            if (!ClearTownPath(f.Takeoff,next)) next = Flat(f.A.Pos)+Vector3.Up*f.Takeoff.Y;
            if (leap)
            {
                next.Y = Mathf.Min(TraversalCeiling,next.Y+6*t*(1-t));
                f.A.InAir = next.Y>.05f;
                f.A.VerticalSpeed = t<1 ? 6*(1-2*t)/travel : 0;
            }
            f.A.Pos = next;
        }
        f.A.Pose(time,dt,false,f.Windup>travel);
        if (f.Windup > 0) return;
        BossMotion(f,Vector3.Zero);
        bool hit = GuardianThreat(f,body.Position) && ClearTownPath(f.A.Pos,body.Position);
        ClearWarning(f);
        GuardianStrikeImpact(f);
        float before = life;
        bool reply = f.Mind.Toll == TollOutcome.Hit;
        f.Mind.Toll = default;
        if (hit) LauncherHit(f,attack.Damage,attack.Launcher);
        if (reply && TracingToll)
            GD.Print($"[toll {time:F2}] volley impact={hit} guard={guard} damage={(f.Mind.Last==null?before:before-life):F1} ko={f.Mind.Last==null}");
        if (f.Mind.Last == null) return; // Knockout reset the encounter.
        bool avoided = life >= before;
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
        if (avoided && guard && counterTarget==f && perfectUntil>time && attack.Launcher)
            f.ParriedUntil=f.OpenUntil;
        f.A.Tag.Text = f.ParriedUntil>time ? "STAGGERED" : avoided ? "EXPOSED" : j.BossName;
    }
}

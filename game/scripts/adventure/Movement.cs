using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    StepChain steps = new();
    float stepRecovery = .68f, echoUntil, combatUntil, shiftAt, distanceCredit, wallDistance, nextTrick;
    bool shiftPending, shifting, trackStep;
    int verticalStep;
    float stepLift;
    bool CommittedToCombat => duel || focus != null || time < combatUntil || CanPursue ||
        recovery > 0 || guard || flow.ChainUntil > time || InsideRaid(body.Position);
    bool MovementCombat => CommittedToCombat || foes.Exists(f => f.Windup > 0 && f.Hp > 0 && InsideAttack(f));
    bool TravelStep => Form != 0 && !MovementCombat;

    void ResetMovement()
    {
        ResetTraversal();
        if (wake!=null) wake.Emitting=false;
        lastPace=0;
        steps = new();
        combatUntil = echoUntil = distanceCredit = wallDistance = nextTrick = 0;
        verticalStep = 0;
        stepLift = 0;
        shiftPending = shifting = trackStep = false;
        dodge = dash = 0;
        StopCourse();
    }

    void PressShift()
    {
        // In a fight the press must still hit the original 190 ms dodge window.
        shifting = true;
        shiftAt = time;
        shiftPending = !MovementCombat;
        if (!shiftPending) Dodge();
    }

    void ReleaseShift()
    {
        if (shiftPending && time - shiftAt < .18f && panel == null && !duel && !OnlineBusy)
            Dodge();
        shiftPending = shifting = false;
    }

    bool SpendStep()
    {
        if (dash > 0 || dodge > 0) return false;
        int cost = StepCost;
        if (TravelStep)
        {
            if (!SpendExertion(cost)) { Notify("Recover exertion before stepping again"); return false; }
        }
        else
        {
            if (energy < cost) return false;
            energy -= cost;
        }
        dodge = Footwork.Duration;
        int lift = Input.IsKeyPressed(Key.Ctrl) && InFlight ? -1 : Input.IsKeyPressed(Key.Space) ? 1 : 0;
        verticalStep = !duel && Form != 0 && MovementCombat ? lift : 0;
        stepLift = Flying && TravelStep ? FlightProgress.StepLift(MovementInput(),lift,pitch) : 0;
        BeginStep();
        stepRecovery = footwork.Cooldown;
        if (!duel && Form != 0)
        {
            var m = j.Mobility;
            stepRecovery = steps.Spend(time,m.Steps,m.Footwork,stepRecovery);
            trackStep = true;
        }
        dash = stepRecovery;
        return true;
    }

    Vector3 MoveAdventure(Vector3 motion,Vector3 dir,float dt)
    {
        bool held = panel == null && shifting && Input.IsKeyPressed(Key.Shift);
        bool sprint = held && time-shiftAt >= .18f;
        if (!held || sprint) shiftPending = false;
        if (!held) shifting = false;
        // Running through a warning should allow escape before impact. A new
        // press still dodges immediately, and an actual hit interrupts travel.
        motion = Traverse(motion,dir,dt,sprint,Traveling && sprint ? CommittedToCombat : MovementCombat);
        if (dodge > 0)
        {
            if (verticalStep != 0)
            {
                var (from,to)=footwork.ProgressInterval(dodge,dt);
                motion = Vector3.Up * (verticalStep * 5f * (to-from) / dt);
            }
            else if (stepLift != 0)
            {
                var planar = Flat(motion);
                motion = planar * Mathf.Sqrt(1-stepLift*stepLift) + Vector3.Up * (planar.Length()*stepLift);
            }
            motion = PursuitVelocity(dt,motion);
        }
        motion.Y = Mathf.Min(motion.Y,(TraversalCeiling-body.Position.Y)/dt);
        return motion;
    }

    void AfterMovement(Vector3 before,float dt)
    {
        var m = j.Mobility;
        player.TravelStyle = m.Style;
        player.FastTravel = Traveling;
        player.Flying = Flying;
        player.OnWall = WallRunning;
        player.LocalWallNormal = WallRunning ? body.GetWallNormal().Rotated(Vector3.Up,-player.Root.Rotation.Y) : Vector3.Zero;
        // Riding the local express is passive travel. Only credit the player's own movement.
        var delta = body.Position-before-FloorMotion*dt;
        if (trackStep && dodge > 0 && dodge <= dt)
        {
            // A vertical burst is displacement, never a launch velocity.
            if (verticalStep != 0 || stepLift != 0 || HeightStep) body.Velocity = Vector3.Zero;
            if (body.Position.DistanceTo(stepOrigin) >= 1.5f)
            {
                Pulse(body.Position,.53f,SpiritTone,.16f);
                if ((Pursuing && practice == null) || steps.Count(time) >= 2) Trick();
            }
            trackStep = false;
        }
        if (Traveling && dodge <= 0 && Form != 0 && delta.LengthSquared() < 25)
        {
            float distance = Flat(delta).Length();
            if (distance > dt*7) distanceCredit += distance;
            if (distanceCredit >= 100) { distanceCredit -= 100; MovementReward(1); }
            if (WallRunning)
            {
                wallDistance += delta.Length();
                if (wallDistance >= 8) { Trick(); wallDistance = 0; }
            }
        }
        if (!WallRunning) wallDistance = 0;
        TravelEffects(dt,delta);
        TickCourse(before);
    }

    void Trick()
    {
        if (time < nextTrick) return;
        nextTrick = time + 4;
        MovementReward(3);
    }

    void MovementReward(int amount)
    {
        var gain = j.RecordMovement(amount);
        if (!gain.Changed) return;
        if (saveAt == 0) saveAt = time+1;
        hud.TrainingHint = gain.Notice.Length > 0 ? gain.Notice : $"+{amount} movement   ·   {j.MovementScore} / {j.NextMovementXp}";
        trainingHintUntil = time+2;
        if (gain.Notice.Length > 0) audio.Play(AnimeSfxKind.KidoChime);
    }

    void UpdateMovementHud()
    {
        hud.TravelStep = TravelStep;
        hud.Stamina = Exertion;
        hud.MovementLine = "";
        if (duel) return;
        var m = j.Mobility;
        int count = m.Steps;
        int left = Math.Max(0,count-steps.Count(time));
        hud.MovementLine = Flying ? $"{TravelSpeed:0} m/s    ·    {flightClearance:0} m above ground" :
            traversal.Winded ? $"Winded   ·   {Exertion:0} / 35 to recover" :
            Traveling || AirWalking || Exertion < 99 ?
            $"{body.GetRealVelocity().Length():0} m/s    ·    {body.Position.Y:0} m high    ·    {Exertion:0} exertion" :
            Form == 0 ? "Hold Shift to sprint" : practice!=null || j.OpeningActive ?
                $"{m.Title}    ·    Steps  {left} / {count}" : $"F  Fly    ·    {m.Title}    ·    {left}/{count}";
    }
}

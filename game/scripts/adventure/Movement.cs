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
    const float CombatStepInputWindow=.10f;
    float bufferedCombatStepUntil;
    bool CommittedToCombat => duel || focus != null || time < combatUntil || CanPursue ||
        recovery > 0 || guard || flow.ChainUntil > time || InsideRaid(body.Position);
    bool MovementCombat => CommittedToCombat || foes.Exists(f => f.Windup > 0 && f.Hp > 0 && InsideAttack(f) ||
        RiftCeroThreat(f)||WardenFinalLatticeThreat(f)||OrdinaryCommittedCastThreat(f));
    bool TravelStep => Form != 0 && !MovementCombat;

    void ResetMovement()
    {
        ResetTraversal();
        player?.ClearAerialStepActing();
        DropBufferedCombatStep();
        ClearKineticStepWake();
        if (wake!=null) wake.Emitting=false;
        lastPace=0;
        steps = new();
        combatUntil = echoUntil = distanceCredit = wallDistance = nextTrick = 0;
        verticalStep = 0;
        stepLift = 0;
        shiftPending = shifting = trackStep = false;
        elevatedStepInkPending=false;
        dodge = dash = 0;
        StopCourse();
    }

    // One local combat input edge may wait for the final six 60 Hz
    // ticks of the original step lockout. No travel tap/boost, shared
    // authority, tutorial, exchange or beam-struggle control is changed.
    bool CombatStepBufferContext=>Form!=0&&life>0&&panel==null&&!duel&&!Online&&!OnlineBusy&&
        !PartyJoined&&PartyMembers.Count<=1&&!inDojo&&dojo==null&&!j.OpeningActive&&
        practice==null&&!Participating&&clash==null&&MovementCombat;

    void DropBufferedCombatStep()=>bufferedCombatStepUntil=0;

    void DispatchBufferedCombatStep()
    {
        if(bufferedCombatStepUntil<=0)return;
        if(time>bufferedCombatStepUntil||!CombatStepBufferContext)
        {
            DropBufferedCombatStep();return;
        }
        if(dash>0||dodge>0)return;
        DropBufferedCombatStep();
        // The existing input uses current directional controls and lock
        // bearing when it actually becomes legal. Never spend early or
        // retry if another current gate (such as SP) rejects the step.
        Dodge();
    }

    void PressShift()
    {
        DropBufferedCombatStep();
        // In a fight an already-legal press still immediately reaches
        // the original 190 ms dodge window.
        shifting = true;
        shiftAt = time;
        shiftPending = !MovementCombat;
        if (shiftPending)return;
        float lockedFor=Mathf.Max(dash,dodge);
        if(lockedFor>0&&lockedFor<=CombatStepInputWindow+AttackBeat.KeyTolerance&&
            CombatStepBufferContext&&energy>=StepCost)
        {
            // One existing physics dispatch tick tolerates the edge of
            // the admitted input window; the cooldown is still exact.
            bufferedCombatStepUntil=time+CombatStepInputWindow+1f/60f;
            if(SupersedesGroundTechnique())flow.DropTechnique();
            return;
        }
        Dodge();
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
        // Only this successful paid combat Shift can arm local aerial
        // acting. No ordinary travel, vertical step, pursuit or NPC dash.
        if(Actor.AerialStepActingEnabled)
            player.ArmAerialStepActing(AerialStepActingContext&&
                !body.IsOnFloor()&&verticalStep==0&&!HeightStep&&
                footwork.Heading.Y<=.001f&&MovementInput().Y<=.001f);
        return true;
    }

    bool AerialStepActingContext=>Form!=0&&life>0&&panel==null&&!duel&&!Guest&&!OnlineBusy&&
        !inDojo&&dojo==null&&!j.OpeningActive&&practice==null&&!Participating&&clash==null&&
        !AirWalking&&!WallRunning&&MovementCombat;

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
        MawChoiceMovement(before,dt);
        WatchLanternMovement(before,dt);
        var m = j.Mobility;
        player.TravelStyle = m.Style;
        player.FastTravel = Traveling;
        player.Flying = Flying;
        player.OnWall = WallRunning;
        player.LocalWallNormal = WallRunning ? body.GetWallNormal().Rotated(Vector3.Up,-player.Root.Rotation.Y) : Vector3.Zero;
        ResolveStepInk(before,body.Position);
        AdvanceKineticStepWake(before,dt);
        ResolveKyokaMirage();
        UpdateAntithesisMark();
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
        TickCourse(before,dt);
        TickSkylineFlight(before,dt);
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
        hud.MovementCue = default;
        hud.FlightFuel = default;
        hud.AirWalkTime = default;
        if (duel) return;
        var m = j.Mobility;
        hud.FlightFuel=FlightHudFuel.Read(Flying,MovementCombat,energy,Exertion,j.Movement.Control);
        hud.AirWalkTime=AirWalkHudTime.Read(AirWalking,MovementCombat,traversal,j.Movement.Control);
        int count = m.Steps;
        int left = Math.Max(0,count-steps.Count(time));
        hud.MovementLine = Flying ? $"{TravelSpeed:0} m/s · {flightClearance:0} m up" :
            hud.AirWalkTime.Active ? $"Air walk · {body.Position.Y:0} m" :
            traversal.Winded ? $"Winded   ·   {Exertion:0} / 35 to recover" :
            Traveling || AirWalking || Exertion < 99 ?
            $"{body.GetRealVelocity().Length():0} m/s    ·    {body.Position.Y:0} m high    ·    {Exertion:0} exertion" :
            Form == 0 ? "Hold Shift to sprint" : practice!=null || j.OpeningActive ?
                $"{m.Title}    ·    Steps  {left} / {count}" : $"{m.Title}    ·    {left}/{count} steps";

        // The Adventure controls are explicit physical game-key checks, not
        // the separate sandbox InputMap. Describe the keys this controller
        // actually accepts and mirror its live availability conditions.
        if(j.OpeningActive||inDojo||Participating)return;
        bool combat=MovementCombat, airborne=InFlight;
        bool lowFlight=combat?energy<TraversalState.CatchCost:traversal.Winded||Exertion<TraversalState.CatchCost;
        bool footingSpent=flow.AirSpent||combat&&AirSpent;
        bool busy=recovery>0||dodge>0;
        bool allowFlight=Form!=0&&practice==null;
        bool caught=AirWalking;
        bool up=panel==null&&Input.IsKeyPressed(Key.Space);
        bool down=panel==null&&Input.IsKeyPressed(Key.Ctrl);
        bool canRise=body.Position.Y<TraversalCeiling-.1f&&(Flying||caught&&traversal.RisingAllowed);
        bool hover=(Flying||caught)&&!busy&&!up&&!down&&!traversal.TakingOff&&
            Mathf.Abs(body.GetRealVelocity().Y)<.7f;
        bool canCatch=airborne&&Form!=0&&!Flying&&!caught&&!busy&&!flow.AirSpent&&!AirSpent&&!lowFlight;
        string stepName=Form switch {1=>"Shunpo",2=>"Hirenkyaku",3 or 5=>"Sonído",4=>"Bringer Light",_=>"Dodge"};
        string flightStatus=Flying?hud.FlightFuel.FlightStatus:footingSpent?"Land":busy||time<flightLockout?"Wait":lowFlight?(combat?"10 SP":"Recover"):"Ready";
        string stepStatus=dash>0||dodge>0?"Cooling":TravelStep&&traversal.Winded?"Recover":
            (TravelStep?Exertion:energy)<StepCost?(TravelStep?"Recover":"Need SP"):"Ready";
        hud.MovementCue=new(true,allowFlight,Flying,caught,airborne,hover,up,down,canRise,busy,canCatch,
            stepName,stepStatus,flightStatus);
    }
}

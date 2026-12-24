using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool EscorpionChaseEnabled=OS.GetCmdlineUserArgs().Contains("--escorpion-sting-chase");
    // Capture the exact existing mark, never retain the enemy or create a
    // second marker. ClearSting, refresh, despawn or phase change invalidates it.
    ulong stingChaseId;
    bool stingChaseSegunda;

    bool StingChaseLane(Foe foe)
    {
        if(Form!=5||!Released||j.Aspect!=ArrancarAspect.Escorpion||j.Movement.Footwork<2||
            !CombatStepBufferContext||ContractActive||RaidActive||WarActive||guard||InFlight||
            Flying||AirWalking||WallRunning||time<perfectUntil||flow.CounterUntil>time||
            time<pursuitUntil&&pursuitTarget!=null||focus!=foe||foe.Hp<=0||!foes.Contains(foe)||
            foe==bladeShadow||foe.WorldId is <1 or >6||foe.Heavyweight||foe.ContractElite||
            foe.ContractKind>=0||foe.FieldGuard||foe.A.InAir||foe.A.Flying||
            Friendly(foe)||!CanFightHere(foe,body.Position)||!Engaged(foe)||
            !IsInstanceValid(foe.Sting)||foe.Sting!.IsQueuedForDeletion())return false;

        // Reserve enough original time for even the longest ground cut,
        // with one dispatch tick on each edge. No extension or auto attack.
        float needed=Footwork.Duration+AttackBeat.For(5,3).Contact+2f/60f;
        if(foe.StingUntil<=time+needed||release.Remaining<=needed)return false;
        var delta=foe.A.Pos-body.Position;
        float gap=Flat(delta).Length();
        return Mathf.Abs(delta.Y)<.25f&&delta.Length()<=AerialProgress.PursuitRange(j.Movement.Footwork)&&
            gap>Footwork.ElevatedApproach(5,gap,0).X+AttackBeat.For(5,1).Range&&
            ClearPhysicalMovementSegment(body.Position,foe.A.Pos);
    }

    // Called after actual capped positive primary damage. Only the direct
    // paid 20 m Bala comes here, never a breakthrough (18/30 m) or splash.
    void OfferStingChase(Foe foe)
    {
        if(!EscorpionChaseEnabled||!StingChaseLane(foe))return;
        stingChaseId=foe.Sting!.GetInstanceId();
        stingChaseSegunda=release.Segunda;
        if(energy>=StepCost&&dash<=0)
            Notify("Escorpión   ·   W + Shift to close   /   LMB to consume the mark");
    }

    void TakeStingChase()
    {
        if(!EscorpionChaseEnabled||stingChaseId==0)return;
        // Only the first paid step can use the opening. The stock precision,
        // elevated and encounter pursuits already ran and always win.
        ulong mark=stingChaseId;
        stingChaseId=0;
        if(chasing||HeightStep||verticalStep!=0||stepLift!=0||dodge<=0||
            MovementInput()!=System.Numerics.Vector2.UnitY||Input.IsKeyPressed(Key.Space)||
            Input.IsKeyPressed(Key.Ctrl)||focus is not {} foe||!StingChaseLane(foe)||
            foe.Sting!.GetInstanceId()!=mark||release.Segunda!=stingChaseSegunda)return;
        foreach(var other in foes)
            if(other.Hp>0&&(other.Windup>0&&InsideAttack(other)||RiftCeroThreat(other)||
                WardenFinalLatticeThreat(other)||OrdinaryCommittedCastThreat(other)))return;

        // Snapshot once. Ordinary ProgressInterval and MoveAndSlide own the
        // whole displacement, collision and end velocity. Leave chasing false
        // so this step does not mint a pursuit Trick or consume the diamond.
        var lane=Flat(foe.A.Pos-stepOrigin);
        float budget=AerialProgress.PursuitRange(j.Movement.Footwork);
        pursuitOffset=lane.Normalized()*Footwork.ElevatedApproach(5,lane.Length(),0,budget).X;
    }
}

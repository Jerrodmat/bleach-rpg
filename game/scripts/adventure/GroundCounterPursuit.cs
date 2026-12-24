namespace Adventure;

public partial class Expedition
{
    // The current committed story-guardian lane and actual perfect dodge
    // own this opportunity. No stale label, whiff, other attack, ordinary
    // step, untrained build or already in-range reward qualifies.
    bool GroundPrecisionOffer(string label,Foe f)
    {
        if(label!="Perfect dodge"||dodge<=0||!body.IsOnFloor()||Online||OnlineBusy||
            PartyJoined||PartyMembers.Count>1||duel||inDojo||j.OpeningActive||ContractActive||
            RaidActive||WarActive||Form==0||j.Movement.Footwork<=0||!f.Boss||
            f.Hp<=0||f.A.InAir||f.A.Flying||f.SignatureUntil!=0||
            f.Windup<=0||f.Warning==null||f.AttackPlan.Shape==GuardianShape.Disc||
            !InsideAttack(f)||!Engaged(f)||(focus!=null&&focus!=f))return false;
        float gap=f.A.Pos.DistanceTo(body.Position);
        return gap>AttackBeat.Counter(Form).Range&&gap<=AerialProgress.PursuitRange(j.Movement.Footwork);
    }

    bool GroundCounterPursuitReady=>groundPrecisionPursuit&&CanPursue&&
        pursuitTarget==counterTarget&&perfectUntil>time&&flow.CounterUntil>time;
    // Attack checks this before Strike for all three LMB paths (edge, buffer, hold).
    // Keep the ground rule intact and reuse its existing pursuit reminder.
    bool GroundCounterOutsideReach()=>
        (GroundCounterPursuitReady&&pursuitTarget!.A.Pos.DistanceTo(body.Position)>AttackBeat.Counter(Form).Range)||
        AerialCounterOutsideReach();
}

namespace Adventure;

public partial class Expedition
{
    Foe? precisionBountyWitness;
    float precisionBountyUntil;

    void ResetPrecisionBountyWitness()
    {
        precisionBountyWitness=null;precisionBountyUntil=0;
    }
    bool PrecisionPatrolAllowed(Foe f)=>j.PrecisionBounty(j.Realm)&&j.Jobs[j.Realm]<3&&
        !duel&&!Online&&!OnlineBusy&&!inDojo&&!j.OpeningActive&&!Participating&&!HasFieldActivity&&
        j.Invasion==RiftPhase.Quiet&&!InDanger(body.Position)&&!InsideRaid(body.Position)&&
        f.Hp>0&&f.WorldId is >=1 and <=6&&OnWatch(f)&&!Friendly(f)&&!f.Heavyweight&&!f.FieldGuard&&
        f!=practice&&f!=bladeShadow&&f.ContractKind<0;

    void PrecisionBountyDefense(Foe? source,string label)
    {
        ResetPrecisionBountyWitness();
        if(source==null||label is not ("Perfect dodge" or "Perfect parry")||!PrecisionPatrolAllowed(source))return;
        precisionBountyWitness=source;
        precisionBountyUntil=flow.CounterUntil;
    }

    void PrecisionBountyContact(Foe f)
    {
        if(precisionBountyWitness!=f||!flow.Confirmed||!flow.Countering||counterTarget!=f||
            flow.Started>precisionBountyUntil||time>precisionBountyUntil+AttackBeat.Counter(Form).Contact+.04f||
            !PrecisionPatrolAllowed(f))return;
        ResetPrecisionBountyWitness();
        if(!j.RecordPrecisionPatrol(f.WorldId))return;
        SaveJourney();
        Notify(j.Jobs[j.Realm]==3?"Precision patrol complete · Return to the job board":
            $"Precision patrol · {j.Jobs[j.Realm]}/3 distinct counters");
    }
}

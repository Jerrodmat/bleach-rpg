using Godot;
using System.Collections.Generic;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public float GuardBrokenUntil;
    }

    float trainingReachUntil, decoyUntil, flowRefundReady, interruptUntil;
    Vector3 decoyOrigin;
    Foe? shelterSource;
    float shelterTime;
    readonly Dictionary<PartyMember,float> partyInterrupt = new();

    void ResetTrainingCombat()
    {
        trainingReachUntil = decoyUntil = flowRefundReady = interruptUntil = 0;
        shelterSource = null;
        partyInterrupt.Clear();
    }

    void TrainingDefense(Foe source)
    {
        if (dodge > 0)
        {
            if (j.ActiveSignature == TrainingSignature.Pursuit) trainingReachUntil = time + 2;
            if (j.ActiveSignature == TrainingSignature.Echo)
            {
                decoyOrigin = stepOrigin;
                decoyUntil = echoUntil = time + 1;
                LeaveEcho();
            }
        }
        else if (j.ActiveSignature == TrainingSignature.Shelter)
        {
            if (OnlineHost && PartyMembers.Count > 1)
            {
                shelterSource = source;
                shelterTime = time;
            }
            else ward = Mathf.Max(ward,1);
        }
    }

    // Party damage is dispatched by the host after its own parry window is resolved.
    long ShelterAlly(Foe source,Func<PartyMember,bool>? threatened=null)
    {
        if (shelterSource != source || shelterTime != time) return 0;
        shelterSource = null;
        return ShelterCandidate(threatened);
    }

    // The ordinary caller retains its original nearest-living choice. A
    // shaped Dread strike supplies its actual danger predicate so a nearer
    // already-safe ally cannot consume the one earned interception.
    long ShelterCandidate(Func<PartyMember,bool>? threatened=null)
    {
        long nearest = 0;
        float best = 4 * 4;
        foreach (var (id,m) in PartyMembers)
        {
            if (id == 1 || m.Hp <= 0 || threatened!=null&&!threatened(m)) continue;
            float distance = body.Position.DistanceSquaredTo(m.Position);
            if (distance <= best)
            {
                nearest = id;
                best = distance;
            }
        }
        return nearest;
    }

    Vector3 TrainingTarget(Foe f)
    {
        if (f.Heavyweight) return body.Position;
        if (time < decoyUntil && j.ActiveSignature == TrainingSignature.Echo) return decoyOrigin;
        return footwork.Feinting ? stepOrigin : body.Position;
    }

    float TrainingAirReach() => !duel && time < trainingReachUntil && j.ActiveSignature == TrainingSignature.Pursuit &&
        (!flow.Aerial || flow.Step == 3 || time >= flow.ChainUntil) ? 4 : 0;
    void ConsumeTrainingReach()
    {
        if (flow.Step == 1) trainingReachUntil = 0;
    }

    static bool CanMoveWithTraining(Foe f) => !f.Heavyweight && !f.ContractElite && f.Hp > 0;
    void InterruptElite(Foe f)
    {
        if (f.ContractKind < 0 || !f.ContractElite || f.Windup <= 0) return;
        ClearWarning(f);
        f.Delay = Mathf.Max(f.Delay,1.2f);
        Pulse(f.A.Pos,1.8f,cyan);
    }

    void TrainingReaction(Foe f,int slot)
    {
        if (Guest || f == practice || f.Hp <= 0) return;
        switch (j.ActiveSignature)
        {
            case TrainingSignature.Breaker when slot > 0 && time < interruptUntil:
                InterruptElite(f);
                break;
            case TrainingSignature.Shatter when slot == 0 && flow.Countering:
                f.GuardBrokenUntil = time + 2;
                break;
            case TrainingSignature.Anchor when slot == 0 && !flow.Countering && flow.Step == 3 && CanMoveWithTraining(f):
                f.Shove = Vector3.Zero;
                break;
        }
    }

    void PullTrainingGroup(Vector3 center,long id,PatrolStanding standing)
    {
        foreach (var f in foes)
        {
            if (f == practice || Friendly(f,id,standing) || !CanMoveWithTraining(f) || f.A.Pos.DistanceSquaredTo(center) > 36) continue;
            var delta = Flat(center - f.A.Pos);
            if (delta.LengthSquared() < .01f || !ClearTownPath(f.A.Pos,center)) continue;
            f.Stun = Mathf.Max(f.Stun,.25f);
            f.Shove = delta.LimitLength(2) * 9;
        }
    }

    void TrainingContact(Foe target,Discipline d,bool linked,ref string technique)
    {
        bool finisher = d is Discipline.Zanjutsu or Discipline.Hoho && flow.Step == 3;
        var trial = j.RecordSignatureTrial(d,finisher,linked,true);
        if (trial.Changed)
        {
            technique = trial.Notice;
            if (saveAt == 0) saveAt = time + 1;
        }
        if (d == Discipline.Zanjutsu && finisher && j.ActiveSignature == TrainingSignature.Breaker)
            interruptUntil = time + 2;
        if (d != Discipline.Arts) return;
        interruptUntil = 0;
        if (!linked) return;
        if (j.ActiveSignature == TrainingSignature.Flow && time >= flowRefundReady)
        {
            energy = Mathf.Min(100,energy + 5);
            flowRefundReady = time + 3;
            if (!trial.Changed) technique = "Flow   ·   +5 SP";
        }
        if (!Guest && j.ActiveSignature == TrainingSignature.Vortex && target.Hp > 0)
            PullTrainingGroup(target.A.Pos,1,j.PatrolIdentity);
    }

    // Apply guest displacement and interruptions only to host-validated hits.
    void PartyTrainingReaction(long id,PartyMember m,Foe f,int slot,int step,bool air,bool counter,
        bool primary,bool linked)
    {
        if (f.Hp <= 0 || f == practice) return;
        switch (m.TrainingSignature)
        {
            case TrainingSignature.Anchor when slot == 0 && !counter && step == 3 && CanMoveWithTraining(f):
                f.Shove = Vector3.Zero;
                break;
            case TrainingSignature.Shatter when counter && slot == 0:
                f.GuardBrokenUntil = time + 2;
                break;
            case TrainingSignature.Breaker:
                if (slot == 0 && step == 3 && !counter && !air) partyInterrupt[m] = time + 2;
                if (slot > 0 && partyInterrupt.Remove(m,out float until) && time < until) InterruptElite(f);
                break;
            case TrainingSignature.Vortex when linked && slot > 0 && primary:
                PullTrainingGroup(f.A.Pos,id,m.Standing);
                break;
        }
    }
}

using Godot;

namespace Adventure;

// Original bounded Antithesis gameplay interpretation: actual injury
// between a designated pair, returned through the existing paid finale.
// No extra hit, free heal, generic reflect, new damage authority, or rewind.
public partial class Expedition
{
    float currentLife;
    ulong lifeRevision;
    // This private non-exported combat value keeps its familiar float API.
    // Every existing writer is unchanged. Only actual HP changes advance
    // the revision, making same-value heal/cost round trips non-forgeable.
    float life
    {
        get=>currentLife;
        set{if(currentLife!=value){currentLife=value;lifeRevision++;}}
    }

    Foe? antithesisTarget;
    Label3D? antithesisMark;
    AntithesisInjury antithesisInjury;
    bool antithesisArmed;

    sealed class AntithesisAttempt(Foe target,AntithesisInjury injury,int authoredHeal)
    {
        public readonly Foe Target=target;
        public readonly AntithesisInjury Injury=injury;
        public readonly int AuthoredHeal=authoredHeal;
        public AntithesisBudget Budget;
    }

    bool AntithesisActive=>!Online&&!OnlineBusy&&!duel&&!inDojo&&!j.OpeningActive&&
        !Participating&&!ContractActive&&!RaidActive&&!WarActive&&Form==2&&Released&&
        j.ActiveSchool?.Name=="Polar Shift";

    bool AntithesisOrdinary(Foe foe)=>FieldCastActor(foe)&&foe.Hp>0&&!foe.Heavyweight&&!foe.ContractElite&&
        foe!=bladeShadow&&!Friendly(foe)&&foes.Contains(foe);

    bool AntithesisTargetReady(Foe? foe)=>foe!=null&&foe==antithesisTarget&&AntithesisActive&&
        AntithesisOrdinary(foe)&&sequence.Marked(foe,time);

    void RecordAntithesisSight(Foe foe,int dealt)
    {
        ClearAntithesis();
        if(dealt<=0||!AntithesisActive||!AntithesisOrdinary(foe)||!sequence.Marked(foe,time))return;
        antithesisTarget=foe;
        antithesisMark=Actor.Label(foe.A.Root,"↔ ANTITHESIS",2.46f,new Color("85e8ff"));
        antithesisMark.Name="AntithesisInjuryMark";
    }

    // Actual Hurt records only its own accepted, post-ward/guard/cover
    // nonlethal loss, and only from the currently designated living foe.
    // Latest injury, not a pool of unrelated HP losses.
    void RecordAntithesisInjury(Foe? attacker,float beforeHit)
    {
        if(antithesisTarget==null||life>=beforeHit)return;
        antithesisInjury=default;antithesisArmed=false;
        if(life>0&&AntithesisTargetReady(attacker))
            antithesisInjury=new(beforeHit-life,lifeRevision);
        UpdateAntithesisMark();
    }

    int AntithesisPotential(Foe? foe)
    {
        if(!AntithesisTargetReady(foe)||life<=0)return 0;
        float loss=antithesisInjury.At(lifeRevision);
        float effective=Mathf.Max(0,Mathf.Min(j.TechniqueFor(12,release.Segunda).Heal,MaxLife-life));
        return Mathf.FloorToInt(Mathf.Min(loss,effective*.5f));
    }

    int ArmAntithesis(Foe target)
    {
        int available=AntithesisPotential(target);
        if(available<=0)return 0;
        antithesisArmed=true;
        UpdateAntithesisMark();
        return available;
    }

    void UpdateAntithesisMark()
    {
        if(antithesisTarget==null)return;
        if(!AntithesisTargetReady(antithesisTarget)||life<=0){ClearAntithesis();return;}
        if(antithesisInjury.At(lifeRevision)<=0){antithesisInjury=default;antithesisArmed=false;}
        int ready=AntithesisPotential(antithesisTarget);
        if(IsInstanceValid(antithesisMark))
            antithesisMark!.Text=ready<=0?"↔ ANTITHESIS":antithesisArmed?
                $"↔ RETURN UP TO {ready}":$"↔ WOUND · RETURN {ready}?";
    }

    void ClearAntithesis()
    {
        if(IsInstanceValid(antithesisMark))
        {
            antithesisMark!.Hide();
            antithesisMark.GetParent()?.RemoveChild(antithesisMark);
            antithesisMark.QueueFree();
        }
        antithesisTarget=null;antithesisMark=null;antithesisInjury=default;antithesisArmed=false;
    }

    // A local immutable capture before the normal finale consumes setup.
    // Nothing is spent if the eventual contact is rejected.
    AntithesisAttempt? CaptureAntithesis(Foe? target,int heal)=>antithesisArmed&&
        heal>0&&AntithesisPotential(target)>0?new(target!,antithesisInjury,heal):null;

    int ApplyAntithesisBudget(AntithesisAttempt? attempt,Foe foe,int dealt)
    {
        if(attempt==null||attempt.Budget.Applied||attempt.Target!=foe||!AntithesisActive||
            !AntithesisOrdinary(foe)||life<=0)return dealt;
        // Execute only on the accepted primary after the existing complete
        // damage pipeline, so no multiplier, boss phase or extra hit can
        // inflate returned HP. Any intervening healing/cost/loss voids it.
        var budget=AntithesisBudget.Allocate(attempt.Injury.At(lifeRevision),
            MaxLife-life,attempt.AuthoredHeal,foe.Hp,dealt);
        if(!budget.Applied)return dealt;
        // Consume the effective heal in this SAME authoritative contact.
        // CastTechnique skips its later flat heal ONLY on this success.
        // At this boundary returned damage + actual healing == old heal.
        attempt.Budget=budget;
        life=Mathf.Min(MaxLife,life+budget.Heal);
        Pulse(body.Position,.48f,new Color("9ce9ff"),.23f);
        AntithesisExchangeArt.Draw(worldActors,body.Position,foe.A.Pos,Forward,
            budget.ReturnDamage,budget.Heal,release.Vollstandig);
        return dealt+budget.ReturnDamage;
    }
}

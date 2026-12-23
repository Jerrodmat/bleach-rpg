using System;

namespace Adventure;

// A wound means one observed post-defense hit, not an accumulated missing
// health counter. Any changed HP assignment invalidates its exact revision,
// even if later healing and damage restore the same numeric HP value.
internal readonly record struct AntithesisInjury(float Loss,ulong LifeRevision)
{
    internal float At(ulong revision)=>revision==LifeRevision&&float.IsFinite(Loss)&&Loss>0?Loss:0;
}

// Allocate the existing *effective* final-art recovery budget into two
// outcomes. Returned damage is integer-valued like the existing damage
// pipeline. At least that many HP must also be recovered. A dying target
// cannot absorb more than its remaining HP after the ordinary hit.
internal readonly record struct AntithesisBudget(int ReturnDamage,float Heal,float OriginalHeal)
{
    internal bool Applied=>ReturnDamage>0;
    internal static AntithesisBudget Allocate(float wound,float missing,int authoredHeal,int foeHp,int normalDamage)
    {
        if(!float.IsFinite(wound)||!float.IsFinite(missing)||wound<=0||missing<=0||
            authoredHeal<=0||normalDamage<=0||foeHp<=normalDamage)return default;
        float effective=Math.Min(missing,authoredHeal);
        int returned=(int)Math.Floor(Math.Min(wound,Math.Min(effective*.5f,foeHp-normalDamage)));
        return returned<=0?default:new(returned,effective-returned,effective);
    }
}

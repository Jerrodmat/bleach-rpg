namespace Adventure;

public sealed partial class Journey
{
    internal bool QuietCourier=>Route==2&&Awakened&&!IsDraftRehearsal&&!IsTestRun&&CombatLevel>=5&&
        CourierRoute(Talent.Seal) is CourierMemoryAction.Accept or CourierMemoryAction.Recover or CourierMemoryAction.Return;
    internal bool QuietPad=>QuietCourier&&Errands[1]==1&&ActiveDiscipline is {Name:"Cloud Pad"};
}

// Physical evidence lasts only for this visit. The normal courier owns every saved step.
internal sealed class QuietImprint
{
    internal enum Leg { Start, Patrol, Ink, Launch, Wet, Read }
    internal Leg Stage { get; private set; }
    internal float Until { get; private set; }
    bool ready,advanced;
    float distance;

    internal void Cross(bool hidden,bool onRoad,bool atMark,bool available)
    {
        if(Stage is Leg.Wet or Leg.Read)return;
        if(Stage==Leg.Launch){ready=available&&atMark;return;}
        if(!hidden||!onRoad){Stage=Leg.Start;return;}
        if(!atMark)return;
        Stage=Stage switch{Leg.Start=>Leg.Patrol,Leg.Patrol=>Leg.Ink,_=>Leg.Launch};
        ready=Stage==Leg.Launch&&available;
    }

    internal void Cast(float now,float gap,float duration,bool newPad)
    {
        if(Stage!=Leg.Launch||!ready||!newPad||!float.IsFinite(now+gap+duration)||duration<=0||gap<=3.6f)return;
        ready=advanced=false;
        distance=gap;
        Until=now+duration;
        Stage=Leg.Wet;
    }

    internal void Carry(float now,float gap,bool protectedOnFoot,bool stepping,bool near)
    {
        if(Stage!=Leg.Wet)return;
        if(!protectedOnFoot||!float.IsFinite(now+gap)||now>=Until){Stage=Leg.Launch;return;}
        if(stepping&&distance-gap>=.35f)advanced=true;
        if(!stepping&&!advanced){Stage=Leg.Launch;return;}
        if(advanced&&near)Stage=Leg.Read;
    }
}

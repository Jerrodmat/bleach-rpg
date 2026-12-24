namespace Adventure;

public sealed partial class Journey
{
    internal bool CanHearEmptyCup=>Route==2&&Awakened&&OriginComplete&&!OpeningActive&&
        !IsTestRun&&!IsDraftRehearsal&&Realm==2&&Cleared>=2&&
        (SchriftCount(Schrift.Horizon)==SchriftBook.Goal||SchriftCount(Schrift.Tithe)==SchriftBook.Goal);
}

// One physical visit. The saved inscription and trial counters are owned by Journey.
// The cup has no independent cooldown. Its last tap must actually trigger Echo.
internal sealed class EmptyCupTrial(Journey owner)
{
    internal bool Answered {get;private set;}
    internal bool Mine(Journey current)=>ReferenceEquals(owner,current)&&current.CanHearEmptyCup;
    int next;
    internal void BreakRhythm()=>next=0;

    internal bool Contact(Journey current,int slot,bool air,int step,Schrift effect,float arrowLeft)
    {
        if(Answered)return false;
        if(!Mine(current)||current.CurrentSchrift!=Schrift.Echo||
            !float.IsFinite(arrowLeft)||arrowLeft<=0)
        {
            BreakRhythm();return false;
        }
        if(slot==1){next=1;return false;}
        if(slot!=0||!air||next==0||step!=next){BreakRhythm();return false;}
        if(step<3){next++;return false;}
        BreakRhythm();
        return Answered=effect==Schrift.Echo;
    }
}

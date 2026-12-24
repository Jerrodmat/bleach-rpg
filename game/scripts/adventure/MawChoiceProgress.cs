using System.Numerics;
using System.Text.Json.Serialization;
namespace Adventure;

internal enum MawChoice { None,Shelter,Clear }
internal enum MawChoicePhase { Waiting,First,AwaitWarning,Warning,Safe,Return,Failed }
internal static class MawChoiceBook
{
    internal static bool Enabled;
    internal static bool Valid(MawChoice choice)=>choice is MawChoice.Shelter or MawChoice.Clear;
    internal static int Last(MawChoice choice)=>choice==MawChoice.Shelter?DistrictLife.FirstGuard:DistrictLife.LastGuard;
    internal static string Name(MawChoice choice)=>choice==MawChoice.Shelter?"Shelter the living":"Clear the road";
    internal static bool Interior(Vector3 p)=>float.IsFinite(p.X+p.Y+p.Z)&&MathF.Abs(p.Y)<=1.1f&&
        p.X*p.X+p.Z*p.Z<=MawBasinProgress.Radius*MawBasinProgress.Radius;
    internal static bool Arena(Vector3 p)=>float.IsFinite(p.X+p.Y+p.Z)&&MathF.Abs(p.Y)<=8&&p.X*p.X+p.Z*p.Z<=12*12;
    internal static bool Safe(MawChoice choice,Vector3 p)
    {
        if(!Interior(p))return false;
        return choice==MawChoice.Shelter?p.X*p.X+p.Z*p.Z<=3f*3f:
            MathF.Min(MathF.Abs(p.X+p.Z),MathF.Abs(p.X-p.Z))*.70710678f>=1.6f;
    }
}
internal sealed class MawChoiceRun(MawChoice choice)
{
    internal MawChoice Choice {get;}=choice;
    internal MawChoicePhase Phase {get;private set;}=MawChoicePhase.Waiting;
    internal int Last=>MawChoiceBook.Last(Choice);
    Vector3 lastPoint,warningStart;
    bool continuous;
    internal string Failure {get;private set;}="";
    internal void Fail(string why){Phase=MawChoicePhase.Failed;Failure=why;}
    // Actual adjacent, post-MoveAndSlide local positions from the field.
    // Nothing can be earned by a map click, flying, a travel reset or a
    // pre-existing dead guard. No new combat clock or movement authority.
    internal void Step(Vector3 before,Vector3 after,float dt,bool grounded,bool fresh,bool firstDead,bool lastAlive,bool warningLive)
    {
        if(Phase is MawChoicePhase.Failed or MawChoicePhase.Return)return;
        bool finite=float.IsFinite(before.X+before.Y+before.Z+after.X+after.Y+after.Z+dt)&&dt>0&&dt<=.1f;
        if(Phase==MawChoicePhase.Waiting)
        {
            if(!finite||!grounded||!fresh||MawChoiceBook.Arena(before)||!MawChoiceBook.Arena(after)||
                Vector3.Distance(before,after)>Math.Max(2,112*dt))return;
            Phase=MawChoicePhase.First;continuous=true;lastPoint=after;return;
        }
        if(!finite||Vector3.Distance(before,after)>Math.Max(2,112*dt)||continuous&&Vector3.Distance(before,lastPoint)>.75f)
        {Fail("Route interrupted · Return to Nima to retry.");return;}
        lastPoint=after;
        if(Phase==MawChoicePhase.Safe&&Choice==MawChoice.Shelter&&grounded&&
            MawChoiceBook.Arena(before)&&!MawChoiceBook.Arena(after)&&firstDead&&lastAlive)
        {Phase=MawChoicePhase.Return;return;}
        if(!MawChoiceBook.Arena(after)){Fail("Left the basin before completing your choice.");return;}
        if(Phase is MawChoicePhase.AwaitWarning or MawChoicePhase.Warning or MawChoicePhase.Safe)
        {
            if(!firstDead||!lastAlive){Fail("The chosen survivor or first guard changed. Retry at Nima.");return;}
        }
        if(Phase==MawChoicePhase.Warning&&(!grounded||!warningLive))
            Fail("The committed warning was interrupted. Retry at Nima.");
    }
    internal void Death(int id,bool calm)
    {
        if(!DistrictLife.IsGuard(id)||Phase is MawChoicePhase.Waiting or MawChoicePhase.Return or MawChoicePhase.Failed)return;
        if(Phase==MawChoicePhase.First)
        {
            if(id==Last||calm){Fail("The wrong guard fell first. Retry at Nima.");return;}
            Phase=MawChoicePhase.AwaitWarning;return;
        }
        if(Phase==MawChoicePhase.Safe&&Choice==MawChoice.Clear&&id==Last&&calm)
        {Phase=MawChoicePhase.Return;return;}
        Fail("The survivor fell before the chosen safe passage was proven.");
    }
    internal void Warning(int id,MawPattern pattern,Vector3 at,bool grounded,bool threatened)
    {
        if(Phase!=MawChoicePhase.AwaitWarning)return;
        if(id!=Last||pattern!=MawBasinProgress.Pattern(Last)||!grounded||!threatened||!MawChoiceBook.Interior(at)||
            !MawBasinProgress.Hits(pattern,at.X,at.Y,at.Z)||Vector3.Distance(at,lastPoint)>.75f)
        {Fail("Start inside the committed red shape on the ground. Retry at Nima.");return;}
        warningStart=at;Phase=MawChoicePhase.Warning;
    }
    internal void Impact(int id,MawPattern pattern,Vector3 at,bool grounded,bool hit)
    {
        if(Phase!=MawChoicePhase.Warning)return;
        if(id!=Last||pattern!=MawBasinProgress.Pattern(Last)||!grounded||hit||
            !MawChoiceBook.Safe(Choice,at)||Vector3.Distance(at,warningStart)<1||Vector3.Distance(at,lastPoint)>.75f)
        {Fail("Reach the genuine safe sector before impact. Retry at Nima.");return;}
        Phase=MawChoicePhase.Safe;
    }
}
public sealed partial class Journey
{
    [JsonInclude] private int MawChoiceReceipt {get;set;}
    internal MawChoice MawRemembrance=>MawChoiceReceipt is 1 or 2?(MawChoice)MawChoiceReceipt:MawChoice.None;
    internal bool MawChoiceAvailable=>Realm==2&&Awakened&&!OpeningActive&&!IsTestRun&&HasDeed(0)&&HasDeed(1)&&HasDeed(2);
    internal bool RecordMawChoice(MawChoiceRun run)
    {
        if(!MawChoiceBook.Enabled||!MawChoiceAvailable||MawRemembrance!=MawChoice.None||
            run.Phase!=MawChoicePhase.Return||!MawChoiceBook.Valid(run.Choice))return false;
        MawChoiceReceipt=(int)run.Choice;return true;
    }
}

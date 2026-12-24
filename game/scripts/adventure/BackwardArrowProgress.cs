using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum BackwardArrowStage { Offered, Commissioned, StreetProof, ShadowProof, Street, Shadow }

// A trial never survives a save, menu break, or world change. Only the
// completed crossing or the last carriage can commit an irreversible choice.
internal sealed class BackwardArrowTrial(bool shadow,Vector3 start)
{
    internal static bool Enabled;
    internal const float X=48, StartZ=21, FinishZ=10, HalfTrain=27.9f;
    internal static bool AtPrint(Vector3 p)=>MathF.Abs(p.X-X)<=1.15f&&MathF.Abs(p.Y)<=.18f&&MathF.Abs(p.Z-StartZ)<=1.05f;
    internal static bool Clear(float trainZ)=>trainZ<FinishZ-HalfTrain||trainZ>StartZ+1.05f+HalfTrain;
    internal bool Shadow=>shadow;
    internal bool Complete {get;private set;}
    internal bool Failed {get;private set;}=!AtPrint(start);
    internal float Held {get;private set;}
    Vector3 last=start;
    float tail;
    ulong previousFrame;

    internal void Sample(Vector3 p,float trainZ,float dt,ulong frame,bool eligible,bool sense)
    {
        if(Complete||Failed)return;
        if(!eligible||!float.IsFinite(dt)||dt<=0||dt>.1f||
            !float.IsFinite(trainZ)||!float.IsFinite(p.X)||!float.IsFinite(p.Y)||!float.IsFinite(p.Z)||
            previousFrame!=0&&frame!=previousFrame+1||
            Vector3.Distance(p,last)>9*dt+.035f||MathF.Abs(p.X-X)>1.15f||MathF.Abs(p.Y)>.18f||
            p.Z>StartZ+1.05f||p.Z<FinishZ-1)
        {Failed=true;return;}
        previousFrame=frame;
        if(!shadow)
        {
            if(!Clear(trainZ))Failed=true;
            else if(p.Z<=FinishZ)Complete=true;
        }
        else
        {
            if(!AtPrint(p)){Failed=true;return;}
            // The same real train must move past the print. Waiting through
            // a wrap or holding Q beside a stationary prop cannot finish.
            float rear=trainZ-HalfTrain;
            bool moving=rear>tail&&rear-tail<=28*dt+.05f;
            if(!sense||Vector3.Distance(last,p)>.45f*dt||Held>0&&!moving)Held=0;
            else if(rear>=StartZ-2*HalfTrain&&rear<=StartZ)Held+=dt;
            else
            {
                Complete=Held>=1&&tail<=StartZ&&rear>StartZ&&moving;
                Held=0;
            }
            tail=rear;
        }
        last=p;
    }
}

public sealed partial class Journey
{
    [JsonInclude,JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    private int BackwardArrowRecord {get;set;}
    internal BackwardArrowStage BackwardArrow=>BackwardArrowRecord is >=0 and <=5&&(Realm!=0||HeardResident(1))?
        (BackwardArrowStage)BackwardArrowRecord:BackwardArrowStage.Offered;
    internal bool BackwardArrowAvailable=>BackwardArrowTrial.Enabled&&Realm==0&&Awakened&&
        Route>0&&!OpeningActive&&!IsTestRun;
    internal int BackwardArrowRoad=>BackwardArrow switch {
        BackwardArrowStage.Offered or BackwardArrowStage.StreetProof=>1,
        BackwardArrowStage.ShadowProof=>2,_=>-1};
    internal bool BeginBackwardArrow(int road)
    {
        if(!BackwardArrowAvailable||road!=1||!HeardResident(1)||BackwardArrow!=BackwardArrowStage.Offered)return false;
        BackwardArrowRecord=(int)BackwardArrowStage.Commissioned;
        return true;
    }
    internal bool TraceBackwardArrow(BackwardArrowTrial trial)
    {
        if(!BackwardArrowAvailable||!HeardResident(1)||BackwardArrow!=BackwardArrowStage.Commissioned||
            !trial.Complete)return false;
        BackwardArrowRecord=(int)(trial.Shadow?BackwardArrowStage.ShadowProof:BackwardArrowStage.StreetProof);
        return true;
    }
    internal bool FinishBackwardArrow(int road)
    {
        if(!BackwardArrowAvailable||!HeardResident(1)||road!=BackwardArrowRoad||
            BackwardArrow is not (BackwardArrowStage.StreetProof or BackwardArrowStage.ShadowProof))return false;
        BackwardArrowRecord=(int)(road==1?BackwardArrowStage.Street:BackwardArrowStage.Shadow);
        return true;
    }
}

using System.Text.Json.Serialization;

namespace Adventure;

internal enum AquiferStage { Invalid=-1, Offered, Tracing, Released, Orrery, Quartz }

// Local X follows the road east from the lip of the restored bowl.
// This is a continuous stroke, not proximity to any sequence of checkpoints.
internal sealed class AquiferTrace
{
    internal const float Length=32, Bank=1.8f;
    internal static float Bend(float x)=>4*MathF.Sin(MathF.Tau*x/Length);
    internal float Front {get;private set;}=-1;
    float previousX,previousZ;
    internal bool Full=>Front>=Length-.6f;
    internal void Reset()=>Front=-1;

    internal bool Advance(float x,float y,float z,float dt,bool drawing)
    {
        float dx=x-previousX,dz=z-previousZ;
        float stride=dt*8+.06f;
        bool valid=drawing&&float.IsFinite(x)&&float.IsFinite(y)&&float.IsFinite(z)&&
            dt is >0 and <=.1f&&MathF.Abs(y)<=.55f&&x>=-.6f&&x<=Length+.6f&&
            MathF.Abs(z-Bend(MathF.Max(0,x)))<=Bank&&
            (Front<0?x<=.6f:dx*dx+dz*dz<=stride*stride);
        if(!valid){Reset();return false;}
        Front=MathF.Max(0,x);
        previousX=x;previousZ=z;
        return Full;
    }
}

public sealed partial class Journey
{
    // Old characters and unaccepted offers keep their original serialized shape.
    [JsonInclude,JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    private int AquiferStep {get;set;}
    internal AquiferStage Aquifer=>AquiferStep is >=0 and <=4?(AquiferStage)AquiferStep:AquiferStage.Invalid;
    internal bool AquiferAvailable=>!IsTestRun&&Realm==2&&CanTravel(2)&&ChroniclePathOpen(8)&&
        HasDeed(0)&&Aquifer!=AquiferStage.Invalid;

    internal bool AcceptAquifer()
    {
        if(!AquiferAvailable||Aquifer!=AquiferStage.Offered)return false;
        AquiferStep=(int)AquiferStage.Tracing;
        return true;
    }

    internal bool ReleaseAquifer(AquiferTrace trace)
    {
        if(!AquiferAvailable||Aquifer!=AquiferStage.Tracing||!trace.Full)return false;
        trace.Reset();
        AquiferStep=(int)AquiferStage.Released;
        return true;
    }

    internal bool WaterSpring(AquiferStage site)
    {
        if(!AquiferAvailable||Aquifer!=AquiferStage.Released||
            site is not (AquiferStage.Orrery or AquiferStage.Quartz))return false;
        AquiferStep=(int)site;
        return true;
    }
}

using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Large silhouette art study, not a rig/movement/save field.
    // Requires V4 tailoring; V6 folded sewn hem composes independently.
    internal static bool HeroBattleCutV8Enabled=OS.GetCmdlineUserArgs().Contains("hero-battle-cut-v8");
    bool heroBattleCutV8;

    // The last set of exact native posed trouser slices overlapped in X
    // from mid thigh to ankle. Remove only the medial half's spare width,
    // maintaining the outer pressed sweep and actual skin/cuff/hip owners.
    // The shader's deep-knee bridge uses identical parameters.
    static float HeroBattleInnerX(float x,float angle,float t,int side)
    {
        float inner=Mathf.Max(0,-side*Mathf.Cos(angle));
        float free=Mathf.SmoothStep(.14f,.48f,t);
        float inset=.126f*free*Mathf.Pow(inner,1.15f)*(.76f+.24f*t);
        float centered=x-side*.018f*t;
        float clearance=Mathf.Max(0,Mathf.Abs(centered)-.102f*inner);
        return x+side*Mathf.Min(inset,clearance);
    }

    // Real ankle-length art: reveal the tabi/stance while keeping the
    // original sole, contact plane, boot skin, IK and collision unchanged.
    static float HeroBattleHemLift(float angle,float t,int side)
    {
        float inner=Mathf.Max(0,-side*Mathf.Cos(angle));
        return .049f*Mathf.SmoothStep(.64f,1,t)*(.91f+.09f*inner);
    }

    static Vector3 HeroBattleSleeve(Vector3 p,float angle,float t,int side)
    {
        float rear=Mathf.Pow(Mathf.Max(0,Mathf.Sin(angle)),2);
        if(rear<=0||t<.14f)return p;
        float wing=Mathf.SmoothStep(.14f,.54f,t)*rear;
        float blade=side>0?1:0;
        float hem=Mathf.Pow(t,1.52f);
        // Preserve the shoulder cap and every wrist-facing cuff point.
        // The free trailing rear wing still hangs below the wrist but
        // no longer swallows the weapon arm in an oversized cloth mass.
        p.X=Mathf.Lerp(p.X,side*.014f*hem,wing*(.085f+.025f*blade));
        p.Z=Mathf.Lerp(p.Z,.102f*hem,wing*(.09f+.03f*blade));
        p.Y+=wing*(.066f+.035f*blade);
        return p;
    }
}

using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

internal readonly record struct WatchSightRead(bool Ridge,bool Paired,bool Facing,float Split);
internal static class WatchSightline
{
    public const string Title="The Watcher's Sightline";
    public const float ListenSeconds=.95f;
    // Actual ExecutionHill() west stair foot/landing and two original signals
    // above the open summit, clear of the two execution pillars at z=-109.
    public static readonly Vector3 Approach=new(-49.2f,0,-75.5f);
    public static readonly Vector3 Landing=new(-49.2f,18,-104.5f);
    public static readonly Vector3 NearEcho=new(-41,20,-104.5f), FarEcho=new(-26,21.5f,-104.5f);
    public static WatchSightRead Read(Vector3 feet,Vector3 forward)
    {
        if(!float.IsFinite(feet.X+feet.Y+feet.Z+forward.X+forward.Z))return default;
        bool ridge=feet.X is >=-51.1f and <=-42f &&
            feet.Y is >=17.35f and <=19.3f && feet.Z is >=-110 and <=-98;
        var eye=feet+Vector3.UnitY*1.4f;
        var a=NearEcho-eye;var b=FarEcho-eye;
        var face=new Vector3(forward.X,0,forward.Z);
        if(a.LengthSquared()<.001f||b.LengthSquared()<.001f||face.LengthSquared()<.001f)return default;
        float dot=Math.Clamp(Vector3.Dot(Vector3.Normalize(a),Vector3.Normalize(b)),-1,1);
        float split=MathF.Acos(dot)*180/MathF.PI;
        bool paired=ridge && a.LengthSquared()<b.LengthSquared() && split<=4f;
        var aim=new Vector3(b.X,0,b.Z);
        bool facing=aim.LengthSquared()>.001f &&
            Vector3.Dot(Vector3.Normalize(aim),Vector3.Normalize(face))>=.9781476f; // 12 degrees
        return new(ridge,paired,facing,split);
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int WatchSightlineStage { get; set; }
    internal int WatchSightStage=>WatchSightlineStage is >=0 and <=2?WatchSightlineStage:0;
    internal bool WatchSightAvailable=>Awakened&&!OpeningActive&&Cleared>=2&&RealmVisitStep(1)>=2;
    internal bool AcceptWatchSightline()
    {
        if(Realm!=1||!WatchSightAvailable||WatchSightStage!=0)return false;
        WatchSightlineStage=1;return true;
    }
    internal string CompleteWatchSightline()
    {
        if(Realm!=1||!WatchSightAvailable||WatchSightStage!=1)return "";
        WatchSightlineStage=2;
        return Reward(48,20,"Watch signal restored · +20 coins");
    }
}

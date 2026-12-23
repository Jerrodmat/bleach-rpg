using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum QuietRoadStage { Offered, Stealth, Lure, StealthProof, LureProof, StealthComplete, LureComplete }

internal readonly record struct QuietRoadRoute(int WorldId)
{
    public bool Valid=>WorldId is 1 or 2;
    public Vector3 Home=>new(WorldId==1?-66:66,0,0);
    public Vector3 Outward=>WorldId==1?-Vector3.UnitX:Vector3.UnitX;
    public Vector3 Start=>Home-Outward*16+Vector3.UnitZ*4.5f;
    public Vector3 Exit=>Home+Outward*16+Vector3.UnitZ*4.5f;
    public Vector3 Lure=>Home-Outward*12+Vector3.UnitZ*4.5f;
    public float Projection(Vector3 p)=>Vector3.Dot(p-Home,Outward);
    public bool Contains(Vector3 p)=>Valid&&float.IsFinite(p.X+p.Y+p.Z)&&
        MathF.Abs(Projection(p))<=20&&MathF.Abs(p.Y)<=1.25f&&p.Z is >=-1 and <=9.5f;
    public bool NearStart(Vector3 p)=>Vector3.DistanceSquared(p,Start)<=2.4f*2.4f;
    public bool NearExit(Vector3 p)=>Vector3.DistanceSquared(p,Exit)<=2.4f*2.4f;
    public bool NearLure(Vector3 p)=>Vector3.DistanceSquared(p,Lure)<=2.4f*2.4f;
    // Actual hidden detection radius is 2.5m. A live visible patrol within
    // 7m would have detected an ordinary unsuppressed traveler; being too
    // close or circling at a large distance does not earn evidence.
    public bool Witness(Vector3 player,Vector3 enemy,float radius,bool visible,bool engaged)
    {
        float distance=Vector3.Distance(player,enemy);
        return Contains(player)&&visible&&!engaged&&radius>0&&distance>=radius+.15f&&distance<=7f;
    }
    public bool DrawnAway(Vector3 player,Vector3 enemy,Vector3 burstEnemy,bool engaged,bool visible)=>
        Contains(player)&&NearLure(player)&&engaged&&visible&&Projection(enemy)<=-5.5f &&
        Projection(burstEnemy)-Projection(enemy)>=5f;
}

internal sealed class QuietRoadRun(QuietRoadStage mode,QuietRoadRoute route,float clock,float life)
{
    public QuietRoadStage Mode {get;}=mode;
    public QuietRoadRoute Route {get;}=route;
    public float Deadline {get;private set;}=clock+15;
    public float PreviousLife {get;set;}=life;
    public bool Started {get;private set;}
    public bool Witnessed {get;private set;}
    public bool Burst {get;private set;}
    public Vector3 BurstEnemy {get;private set;}
    public void Begin(float clock){Started=true;Deadline=clock+8;}
    public void Witness()=>Witnessed=true;
    public void MarkBurst(float clock,Vector3 enemy){Burst=true;BurstEnemy=enemy;Deadline=clock+4;}
}

public sealed partial class Journey
{
    [JsonInclude] private int QuietRoadReceipt {get;set;}
    internal QuietRoadStage QuietRoad=>QuietRoadReceipt is >=0 and <=6?(QuietRoadStage)QuietRoadReceipt:QuietRoadStage.Offered;
    internal bool QuietRoadAvailable=>Awakened&&!OpeningActive&&Cleared>=3;
    internal bool QuietRoadAccepted=>QuietRoad is QuietRoadStage.Stealth or QuietRoadStage.Lure;
    internal bool QuietRoadProven=>QuietRoad is QuietRoadStage.StealthProof or QuietRoadStage.LureProof;
    internal bool QuietRoadComplete=>QuietRoad is QuietRoadStage.StealthComplete or QuietRoadStage.LureComplete;
    internal bool ChooseQuietRoad(QuietRoadStage choice)
    {
        if(!QuietRoadAvailable||Realm!=2||QuietRoadProven||QuietRoadComplete||
            choice is not (QuietRoadStage.Stealth or QuietRoadStage.Lure))return false;
        QuietRoadReceipt=(int)choice;return true;
    }
    internal bool ProveQuietRoad(QuietRoadStage mode)
    {
        if(!QuietRoadAvailable||Realm!=2||!QuietRoadAccepted||QuietRoad!=mode)return false;
        QuietRoadReceipt=(int)(mode==QuietRoadStage.Stealth?QuietRoadStage.StealthProof:QuietRoadStage.LureProof);
        return true;
    }
    internal string ClaimQuietRoad()
    {
        if(!QuietRoadAvailable||Realm!=2||!QuietRoadProven)return "";
        QuietRoadReceipt=(int)(QuietRoad==QuietRoadStage.StealthProof?QuietRoadStage.StealthComplete:QuietRoadStage.LureComplete);
        return Reward(75,30,"The Quiet Road · +30 coins");
    }
}

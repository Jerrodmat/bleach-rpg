using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

// A round lives in the host's world. The only durable state is the reward
// ledger in each journey, so joining a different host cannot replay a prize.
internal sealed class EventProgress
{
    public const int Period=150, Window=110;
    public int Round {get; private set;}=-1;
    public int Mask {get; private set;}
    public int Lit=>BitOperations.PopCount((uint)Mask);
    public bool Complete=>Mask==15;
    readonly HashSet<long> helpers=[];
    public bool Helped(long id)=>helpers.Contains(id);

    public static int Cycle(float clock)=>(int)MathF.Floor(Math.Max(0,clock)/Period);
    public static int Seconds(float clock)=>Math.Max(0,(int)MathF.Ceiling(Window-Math.Max(0,clock)%Period));
    public static int Rest(float clock)=>(int)MathF.Ceiling(Period-Math.Max(0,clock)%Period);
    public void Reset(int round,int mask=0)
    {
        Round=round;
        Mask=mask;
        helpers.Clear();
    }

    // Meet on two streets first in the citadel. In the desert, find the
    // opposing pair before trying the two roads across the dunes.
    public bool Available(int realm,int road)
    {
        if(road is <0 or >3 || (Mask & (1<<road))!=0)return false;
        return realm switch {
            0=>true,
            1=>road%2==0||(Mask&5)==5,
            2=>road%2==1||(Mask&10)==10,
            _=>false
        };
    }

    public bool Light(float clock,int round,int realm,int road,long id,float distance)
    {
        if(id<=0||!float.IsFinite(clock)||clock<0||round!=Cycle(clock)||round!=Round||
           !(distance is >=0 and <=4.5f)||Seconds(clock)==0||!Available(realm,road))return false;
        Mask|=1<<road;
        helpers.Add(id);
        return true;
    }

    public static string Gift(int form)=>form switch {
        1=>"Soul burial   ·   Gain a 4 s ward",
        2=>"Weave Reishi   ·   Restore 30 SP",
        3=>"Feed on residue   ·   Recover 25 HP",
        4=>"Wake the wick   ·   Refresh Chain Snare and Pulse Reel",
        5=>"Split the seal   ·   Refresh Bala and Sonído",
        _=>"Awaken to light a beacon"
    };
}

public sealed partial class Journey
{
    [JsonInclude] private int RoadsLit {get;set;}
    public bool WaylightsCleared=>(RoadsLit&(1<<Realm))!=0;
    internal string FinishWaylights()
    {
        if(!Awakened||WaylightsCleared)return "";
        RoadsLit|=1<<Realm;
        return Reward(35,15,"Waylights   ·   +15 coins");
    }
}

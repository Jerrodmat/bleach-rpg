using System;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum RaidPhase { Waiting, Seals, Retreat, Gather, Exposed, Echo, Failed }

// The host controls both seals and all damage windows. The second seal check
// is a health gate so even an overlevelled party sees both rhythms.
internal sealed class RaidProgress(int realm=0, bool dread=false)
{
    public const float Warning=2f, SealTime=9f, Opening=4.5f;
    public const int MaxRounds=4, DreadAllyPercent=15, DreadCoins=100, DreadXp=250;
    public bool Dread { get; }=dread;
    public int Round { get; private set; }
    public int Echo { get; private set; }
    public int Beat => Round==0?0:EchoBeat(realm,Round,Echo);
    // Rotate the first shape each round. Below half, follow with the next
    // shape before opening the shield. All players see the same sequence.
    public static int EchoBeat(int realm,int round,int echo) =>
        (round-1+echo)%SignatureProgress.Count(realm);
    public static float EchoTime(int realm) => realm==2 ? 1.85f : 1.45f;
    public static string DreadName(int realm) => realm switch
    {
        0 => "The Last Toll", 1 => "The Iron Cantor", _ => "The Hollow Hymn"
    };
    public RaidPhase Phase { get; private set; }
    public bool Second { get; private set; }
    public bool Relay { get; private set; }
    public int Lights { get; private set; }
    public float Until { get; private set; }
    public int Players { get; private set; }=1;
    bool nextGather, assisted;

    public static int Health(int realm,bool dread=false) =>
        dread ? 52_000 + 6_000*realm : 460 + 660*realm;
    public static int DreadWaveDamage(int realm) => 450+45*realm;
    public int Impact(RaidPhase attack) => Dread
        ? DreadWaveDamage(realm)-(attack==RaidPhase.Seals?150:0)
        : (attack==RaidPhase.Seals ? 18 : 30) + 4*realm;

    // Dread warnings cover the full column above the paint, including flyers.
    public static bool Threat(int realm,RaidPhase attack,int beat,float x,float z)
    {
        float r2=x*x+z*z;
        if(r2>SignatureProgress.Radius*SignatureProgress.Radius)return false;
        return attack switch
        {
            RaidPhase.Retreat => r2<=25,
            RaidPhase.Gather => r2>=2.35f*2.35f,
            RaidPhase.Echo => SignatureProgress.SignedDistance(realm,beat,x,z,TollPattern.Returning)<=0,
            RaidPhase.Seals => true,
            _ => false
        };
    }

    public int Damage(int hp,int maximum,int raw)
    {
        if(Phase!=RaidPhase.Exposed || raw<=0)return 0;
        // Dread has a fixed solo floor. Keep most of each ally's damage
        // so bringing a second and third fighter makes the deadline easier.
        int weight=100+(Dread?DreadAllyPercent:60)*(Players-1);
        int scaled=(int)Math.Max(1,raw*100L/weight);
        return Math.Min(scaled,Math.Max(0,hp-(Second?0:maximum/2)));
    }

    public void BeginSeals(float clock,bool second)
    {
        Second=second;
        Round=Echo=0;
        Phase=RaidPhase.Seals;
        Lights=0;
        assisted=false;
        Relay=Players==1;
        Until=clock+(Dread?6:SealTime);
    }

    // Returns the attack that landed this tick. A missed check deals a
    // recoverable pulse and allows a single helper to link both seals.
    public RaidPhase? Tick(float clock,int players,int standing)
    {
        if(Phase==RaidPhase.Failed || players<1 && (!Dread || Phase==RaidPhase.Waiting))return null;
        Players=Math.Clamp(players,1,4);
        if(Phase==RaidPhase.Waiting)BeginSeals(clock,false);
        if(Phase==RaidPhase.Seals)
        {
            Relay=assisted || Players==1 || Relay && Lights!=0;
            Lights=(Relay?Lights|standing:standing)&3;
            if(Lights==3)
            {
                Round=1;
                Phase=Second?RaidPhase.Gather:RaidPhase.Retreat;
                Until=clock+Warning;
                nextGather=!Second;
            }
            else if(clock>=Until)
            {
                Until=clock+(Dread?6:SealTime);
                assisted=Relay=true;
                return RaidPhase.Seals;
            }
            return null;
        }
        if(clock<Until)return null;
        if(Phase==RaidPhase.Exposed)
        {
            if(Dread && Round>=MaxRounds){Phase=RaidPhase.Failed;return null;}
            if(Dread)Round++;
            Echo=0;
            Phase=nextGather?RaidPhase.Gather:RaidPhase.Retreat;
            nextGather=!nextGather;
            Until=clock+Warning;
            return null;
        }
        var attack=Phase;
        if(Dread && (attack!=RaidPhase.Echo || Second && Echo==0))
        {
            if(attack==RaidPhase.Echo)Echo++;
            Phase=RaidPhase.Echo;
            Until=clock+EchoTime(realm);
            return attack;
        }
        Phase=RaidPhase.Exposed;
        Until=clock+Opening;
        return attack;
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int RaidFlags { get; set; }
    [JsonInclude] public int RaidWins { get; private set; }
    public bool RaidCleared => (RaidFlags & (1<<Realm))!=0;
    internal string WinRaid(bool dread=false)
    {
        if(!Awakened)return "";
        bool first=!RaidCleared;
        int previous=TrophyRank(Realm);
        RaidFlags|=1<<Realm;
        if(RaidWins<int.MaxValue)RaidWins++;
        if(dread)DreadWins[Realm]=Math.Min(3,DreadWins[Realm]+1);
        int before=Coins;
        string notice=dread?RaidProgress.DreadName(Realm)+" defeated":first?"Resonance restored":"Encore";
        if(TrophyRank(Realm)>previous)notice+=" · "+TrophyNotice;
        int xp=dread?RaidProgress.DreadXp:first?65:12;
        int coins=dread?RaidProgress.DreadCoins:first?30:8;
        return WithFightCoins(before,Reward(xp,coins,notice));
    }
}

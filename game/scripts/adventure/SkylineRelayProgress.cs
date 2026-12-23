using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

internal enum SkylineRelayStage { New, Accepted, Complete }
internal enum SkylineFlightPhase { Ground, Climbing, AboveDeck, Landed }

// Coordinates of the existing KarakuraRadio tower: Lot(92,-164), mast
// at local z=-16.4, top white service roof 34.70+1.04+.105=35.845 m.
// The pad is offset from the central mast and fully inside its 5.18 m roof.
internal sealed class SkylineFlightRun
{
    internal static readonly Vector3 Ground=new(92,0,-158.2f);
    internal static readonly Vector3 Deck=new(92.85f,35.845f,-179.5f);
    internal const float GroundRadius=2.2f,DeckRadius=1.5f;
    internal SkylineFlightPhase Phase {get;private set;}
    Vector3 last;
    static bool Finite(Vector3 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&float.IsFinite(p.Z);
    internal static float Gap(Vector3 a,Vector3 b)=>new Vector2(a.X-b.X,a.Z-b.Z).Length();
    internal static bool NearGround(Vector3 p)=>MathF.Abs(p.Y-Ground.Y)<=1.1f&&Gap(p,Ground)<=GroundRadius;
    internal static bool NearDeck(Vector3 p)=>MathF.Abs(p.Y-Deck.Y)<=.28f&&Gap(p,Deck)<=DeckRadius;
    internal void Reset(){Phase=SkylineFlightPhase.Ground;last=default;}

    // Samples are actual adjacent post-MoveAndSlide physics positions, not
    // a button click or map position. Losing continuity (travel, a teleport,
    // leaving the local area or landing elsewhere) never earns the roof.
    internal bool Step(Vector3 before,Vector3 after,bool flying,bool grounded,bool airWalking,bool safe,float dt)
    {
        var was=Phase;
        if(!safe||!Finite(before)||!Finite(after)||!float.IsFinite(dt)||dt<=0||dt>.25f||
            Vector3.Distance(before,after)>MathF.Max(3,112*dt)||
            Phase!=SkylineFlightPhase.Ground&&Vector3.Distance(before,last)>.75f||
            Gap(after,Deck)>40)
        {Reset();return Phase!=was;}

        if(Phase==SkylineFlightPhase.Ground)
        {
            if(flying&&!grounded&&!airWalking&&NearGround(before)&&after.Y>before.Y+.005f)
                Phase=SkylineFlightPhase.Climbing;
        }
        else if(Phase==SkylineFlightPhase.Climbing)
        {
            if(!flying||grounded||airWalking)Reset();
            else if(after.Y>=Deck.Y+1&&Gap(after,Deck)<=2.6f)
                Phase=SkylineFlightPhase.AboveDeck;
        }
        else if(Phase==SkylineFlightPhase.AboveDeck)
        {
            if(grounded&&!flying&&!airWalking)
            {
                if(NearDeck(after))Phase=SkylineFlightPhase.Landed;
                else Reset();
            }
            else if(airWalking||after.Y<Deck.Y-.3f||Gap(after,Deck)>3.4f)
            {
                if(flying&&!grounded&&!airWalking)Phase=SkylineFlightPhase.Climbing;
                else Reset();
            }
        }
        else if(!grounded||flying||airWalking||!NearDeck(after))Reset();

        if(Phase!=SkylineFlightPhase.Ground)last=after;
        return Phase!=was;
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int SkylineRelayRecord {get;set;}
    internal bool SkylineRelayAvailable=>Awakened&&!OpeningActive;
    internal SkylineRelayStage SkylineRelay=>SkylineRelayAvailable&&SkylineRelayRecord is >=0 and <=2
        ?(SkylineRelayStage)SkylineRelayRecord:SkylineRelayStage.New;
    internal bool BeginSkylineRelay()
    {
        if(!SkylineRelayAvailable||Realm!=0||SkylineRelay!=SkylineRelayStage.New)return false;
        SkylineRelayRecord=(int)SkylineRelayStage.Accepted;return true;
    }
    internal bool FinishSkylineRelay(out int movement)
    {
        movement=0;
        if(Realm!=0||SkylineRelay!=SkylineRelayStage.Accepted)return false;
        SkylineRelayRecord=(int)SkylineRelayStage.Complete;
        int before=MovementScore;
        RecordMovement(20);movement=MovementScore-before;
        return true;
    }
}

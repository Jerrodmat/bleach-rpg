using System.Numerics;

namespace Adventure;

// Optional transient escort on Lv84's existing solo detour. The ordinary
// contract receipt and already-existing bounty are its only durable rewards.
internal sealed class ScoutEscortProgress(Vector3 site)
{
    internal const int Tier=84, MaxIntegrity=3, Legs=3;
    internal const float Speed=3.6f, Nearby=6.5f, Interact=3.6f;
    internal Vector3 Site=>site;
    internal Vector3 Start=>site+new Vector3(0,0,11);
    internal Vector3 Position {get;private set;}=site+new Vector3(0,0,11);
    internal int Side {get;private set;}
    internal int Arrived {get;private set;}
    internal int Integrity {get;private set;}=MaxIntegrity;
    internal bool Holding {get;private set;}
    internal bool Complete=>Arrived==Legs;
    internal bool Failed=>Integrity==0;
    internal bool CanBeHit=>Side!=0&&!Complete&&!Failed;
    internal Vector3 Point(int side,int leg)=>site+new Vector3(side*(leg==0?5:10),0,leg==0?6:leg==1?1:-5);
    internal Vector3 Next=>Side==0||Complete?Position:Point(Side,Arrived);

    internal bool Choose(int side)
    {
        if(Side!=0||Failed||side is not (-1 or 1))return false;
        Side=side;return true;
    }
    internal bool ToggleHold()
    {
        if(!CanBeHit)return false;
        Holding=!Holding;return true;
    }
    internal bool Hit()
    {
        if(!CanBeHit)return false;
        Integrity--;return true;
    }
    internal Vector3 Candidate(float delta)
    {
        if(!CanBeHit||Holding||!float.IsFinite(delta)||delta<=0)return Position;
        var d=Next-Position;float length=d.Length(),step=Speed*Math.Min(delta,.1f);
        return length<=step?Next:Position+d*(step/length);
    }
    internal bool Advance(float delta,Vector3 player,bool grounded,bool clear,bool safe)
    {
        if(!CanBeHit||Holding||!grounded||!clear||!safe||
            !float.IsFinite(player.X+player.Y+player.Z)||Vector3.DistanceSquared(player,Position)>Nearby*Nearby)return false;
        var next=Candidate(delta);
        if(next==Position)return false;
        Position=next;
        if(Position==Next)Arrived++;
        return true;
    }
}

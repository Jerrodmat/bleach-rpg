using System;
using System.Collections.Generic;
using System.Linq;

namespace Adventure;

// Transient host state. Membership never changes a character's save.
internal sealed class PartyProgress
{
    public const int Limit = 4;
    public const float AidRange = 12, AidDelay = 20, RallyDelay = 5;
    public const int AidHeal = 35;
    readonly Dictionary<long,Seat> seats = new();
    sealed class Seat(int number)
    {
        public int Number = number;
        public bool Ready;
        public float NextAid, NextRally;
    }
    public int Number(long id) => seats.TryGetValue(id,out var seat) ? seat.Number : -1;
    public bool AllReady => seats.Count >= 2 && seats.Values.All(s => s.Ready);
    public bool IsReady(long id) => seats.TryGetValue(id,out var seat) && seat.Ready;

    public bool Add(long id, int preferred = -1)
    {
        if (id is <= 0 or > int.MaxValue || seats.ContainsKey(id) || seats.Count >= Limit) return false;
        if (id != 1 && !seats.ContainsKey(1)) return false;
        int n = preferred == -1 ? Enumerable.Range(0,Limit).First(s=>seats.Values.All(x=>x.Number!=s)) : preferred;
        if (n is < 0 or >= Limit || (id==1)!=(n==0) || seats.Values.Any(x=>x.Number==n)) return false;
        seats.Add(id,new Seat(n));
        return true;
    }

    public bool Remove(long id) => id!=1 && seats.Remove(id);
    public bool SetReady(long id,bool ready)
    {
        if (!seats.TryGetValue(id,out var seat) || seat.Ready==ready) return false;
        seat.Ready = ready;
        return true;
    }

    public bool TryRally(long id,float now)
    {
        if (!seats.TryGetValue(id,out var seat) || !float.IsFinite(now) || now < seat.NextRally) return false;
        seat.NextRally = now + RallyDelay;
        return true;
    }

    public bool TryAid(long from,long to,float distance,float hp,float maxHp,float now)
    {
        if (from==to || !seats.TryGetValue(from,out var seat) || !seats.ContainsKey(to) ||
            !float.IsFinite(now) || now < seat.NextAid || !(distance is >=0 and <=AidRange) ||
            !float.IsFinite(maxHp) || !(hp>0 && hp<maxHp)) return false;
        seat.NextAid = now + AidDelay;
        return true;
    }
}

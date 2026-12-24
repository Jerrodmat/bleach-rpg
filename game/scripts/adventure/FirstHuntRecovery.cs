using Godot;

namespace Adventure;

public partial class Expedition
{
    // No progression, auto-target, input replay or new combat authority.
    // This receipt is scoped to a genuine first-hunt attack that the
    // existing range/line-of-sight gate has already rejected.
    bool ExplainFirstHuntMiss(int slot,float reach)
    {
        if(OS.GetCmdlineUserArgs().Contains("--legacy-first-hunt-cues")||
            j.Opening!=OpeningStep.Hunt||duel||Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||inDojo||
            slot is not (0 or 1)||life<=0||perfectUntil>time&&flow.CounterUntil>time)
            return false;
        Foe? foe=focus is {Hp:>0} selected?selected:
            foes.LastOrDefault(f=>f.Hp>0&&!f.Boss&&f!=practice&&f!=bladeShadow);
        if(foe==null)return false;
        string control=slot==0?"LMB":"1";
        float gap=body.Position.DistanceTo(foe.A.Pos);
        if(!ClearTownPath(body.Position,foe.A.Pos))
            Notify("Path blocked · Move around the obstacle, then "+control);
        else if(gap>reach)
            Notify($"Out of reach · {gap:0.0} m / {reach:0.0} m · Move closer, then {control}");
        else if(slot==1&&focus==null)
            Notify("Target in reach · Tab to lock, then 1");
        else return false;
        return true;
    }
}

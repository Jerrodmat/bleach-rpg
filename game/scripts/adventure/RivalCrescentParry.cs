using Godot;

namespace Adventure;

public partial class Expedition
{
    bool RivalCrescentSolo(Foe f)=>RiftRivalFight(f)&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&j.RivalResistance==0&&life>0&&f.Hp>0&&foes.Contains(f);

    // Only the fresh accepted hit resolution of the enemy's normal Crescent,
    // not an earlier dodge, Cero, ordinary block, safe whiff, or another foe.
    void WitnessRivalCrescentParry(Foe f,bool struck,float before,float priorPrecision)
    {
        if(f.InvasionRole!=RiftPhase.Rival)return;
        f.RivalCrescentParryUntil=0;
        if(RivalCrescentSolo(f)&&struck&&f.RivalOpening&&guard&&life>=before&&
            counterTarget==f&&precision=="Perfect parry"&&perfectUntil>priorPrecision&&perfectUntil>time)
            f.RivalCrescentParryUntil=perfectUntil;
    }

    bool RivalCrescentReady(Foe f)=>RivalCrescentSolo(f)&&f.RivalOpening&&f.Delay>0&&
        f.RivalCrescentParryUntil>time&&f.RivalCrescentParryUntil==perfectUntil&&
        counterTarget==f&&precision=="Perfect parry";

    string RivalOpenCue(Foe f)=>RivalCrescentReady(f)&&flow.CounterUntil>time?
        "OPEN · LMB COUNTER":"OPEN · STEP IN";

    bool ConsumeRivalCrescentParry(Foe f)
    {
        if(!RivalCrescentReady(f))return false;
        f.RivalCrescentParryUntil=0;
        Notify("Crescent parried · Learned guard broken");
        return true;
    }
}

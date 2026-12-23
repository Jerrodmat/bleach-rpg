using Godot;

namespace Adventure;

public partial class Expedition
{
    // Only the actual ordinary grounded Choir Cero. Elective old contests,
    // generic field casts, other guardian moves, shield phases, online and
    // airborne fights keep their existing paths.
    bool ChoirCeroContest(Foe f)
    {
        if(Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||duel||inDojo||
            panel!=null||Participating||clash!=null||practice!=null||!j.Awakened||j.Realm!=2||
            time<clashReady||dodge>0||InFlight||life<=0||
            focus!=f||!f.Boss||f.Hp<=0||f.Stun>0||f.Windup<=0||f.Warning==null||
            f.SignatureUntil!=0||f.A.InAir||f.A.Flying||f.AttackPlan.Move!=GuardianMove.Cero)
            return false;
        var delta=f.A.Pos-body.Position;
        return delta.Length() is >=4 and <=18&&Flat(delta).Normalized().Dot(Forward)>.65f&&
            Engaged(f)&&InsideAttack(f);
    }

    // UI reflects actual currently available hotbar and action costs;
    // Attack itself still validates, pays and consumes its original cooldown
    // before the actual accepted ability enters the existing beam contest.
    bool ChoirCoreReady(int slot)=>(slot==1||slot==4&&Form==5)&&j.Unlocked(slot)&&
        Array.IndexOf(hud.SkillIds,slot)>=0&&slot!=SealedSlot&&cooldown[slot-1]<=0&&
        energy>=slot*10&&!guard&&(recovery<=0||slot>0&&flow.CanLink(time));
}

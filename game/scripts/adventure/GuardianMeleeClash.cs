using Godot;

namespace Adventure;

public partial class Expedition
{
    bool GuardianMeleeRecoilOwner(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&
        f.Boss&&f.Hp>0&&f.SignatureUntil==0&&life>0&&foes.Contains(f)&&Engaged(f);

    // Match the actual locked local melee geometry and authority, not the
    // boss's realm or an arbitrary idle X challenge. Existing other X paths
    // (including generic and party) remain exactly as authored.
    bool GuardianMeleeClash(Foe f)=>GuardianMeleeRecoilOwner(f)&&
        f.Windup>0&&f.Warning!=null&&f.AttackPlan.Melee&&!f.A.InAir&&!f.A.Flying&&!InFlight&&
        InsideAttack(f);
}

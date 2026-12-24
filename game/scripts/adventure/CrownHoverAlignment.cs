using Godot;
namespace Adventure;

public partial class Expedition
{
    // The Salt Crown's existing shock has a much narrower vertical band
    // than the common melee acquisition threshold. Only a live, sustained
    // hovering local opponent calls for a closer pre-tell aerial alignment.
    // A normal jump (before or during a tell), retreat, broken spire and
    // all shared/other encounter paths retain their authored counterplay.
    bool CrownHoverTarget(Foe f,Vector3 sensed,bool aggro)=>
        aggro&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&ContractActive&&!RaidActive&&!WarActive&&!Participating&&
        f.ContractGuardian&&f.ContractKind==11&&f.Hp>0&&life>0&&!f.Exposed&&
        f.Windup<=0&&f.CastUntil<=0&&f.CrownRestUntil<=time&&
        (Flying||AirWalking)&&!body.IsOnFloor()&&sensed.IsEqualApprox(body.Position);
}

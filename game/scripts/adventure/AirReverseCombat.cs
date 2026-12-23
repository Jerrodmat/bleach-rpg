namespace Adventure;

public partial class Expedition
{
    // Real story-guardian launch exchange only. Keep current raid, contract,
    // party and voluntary launch rules. An already cooling player launch
    // cannot be refreshed by a defensive parry.
    bool AirReverseAvailable(Exchange e)=>!Online&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&!duel&&!inDojo&&!e.PlayerAttacks&&
        e.Enemy.Boss&&e.Enemy.Hp>0&&!e.Enemy.SignatureLocked&&e.Enemy.NextPunish<=time;
}

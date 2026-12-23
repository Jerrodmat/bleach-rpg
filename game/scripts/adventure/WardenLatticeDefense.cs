namespace Adventure;

public partial class Expedition
{
    // Prison Lattice owns SignatureUntil rather than the ordinary Windup.
    // Its final X already permits the normal late parry. Give the same
    // actual closing threat to the existing paid precision step; the
    // first shielded beat, party authority and signature clock stay intact.
    bool WardenFinalLatticeThreat(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&
        PartyMembers.Count<=1&&!duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&
        !RaidActive&&!WarActive&&!Participating&&j.Realm==1&&f.Boss&&f.Hp>0&&life>0&&
        f.SignatureLocked&&f.SignatureBeat==SignatureProgress.Count(1)-1&&
        f.SignatureUntil>time&&Engaged(f)&&SignatureThreat(body.Position,f.A.Pos,f.SignatureBeat);

    bool WardenFinalLatticeDodge()
    {
        foreach(var f in foes)
        {
            if(!WardenFinalLatticeThreat(f)||f.SignatureUntil-time>dodge)continue;
            // Dodge() already spent the actual step and checked ordinary
            // warnings. This does not resolve or interrupt the signature.
            Perfect("Perfect dodge",f);
            return true;
        }
        return false;
    }
}

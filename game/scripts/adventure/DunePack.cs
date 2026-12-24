using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool DunePackEnabled=OS.GetCmdlineUserArgs().Contains("--dune-pack");

    // Only ordinary solo patrols in Hueco Mundo. No rift, basin pair,
    // contract, shared party, challenge, opening, duel or practice actors.
    bool DunePackMember(Foe f)=>DunePackEnabled&&j.Realm==2&&j.Awakened&&
        !OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&!RaidActive&&!WarActive&&
        !ContractActive&&!Participating&&clash==null&&practice==null&&life>0&&
        f.Hp>0&&(f.WorldId is >=1 and <=6)&&FieldCastActor(f)&&!Friendly(f);

    // Use the locked landing while the Hunter is moving. A flanker just
    // outside the disc overlap test could otherwise telegraph as the player
    // sidesteps, then strike inside the Hunter's earned OPEN interval.
    bool DuneHunterSpace(Foe other)
    {
        bool committed=other.HunterLunge&&other.Windup>0&&other.Warning!=null;
        if(!committed&&other.HunterRestUntil<=time)return false;
        var site=committed?other.HunterLanding:other.A.Pos;
        return HuecoHunter(other)&&other.Stun<=0&&other.Vertical==0&&
            InsideBlast(body.Position,site,4.2f,false)&&
            Engaged(other)&&ClearTownPath(site,body.Position);
    }

    // Cast selection precedes ordinary melee spacing. Switching lock
    // cannot stack a fresh tracking Bala on an unresolved melee threat.
    bool DuneCastWait(Foe other)=>DunePackMember(other)&&
        (DuneHunterSpace(other)||other.Windup>0&&other.Warning!=null&&
            Engaged(other)&&InsideAttack(other));
}

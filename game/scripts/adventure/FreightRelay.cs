using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool FreightRelayEnabled=OS.GetCmdlineUserArgs().Contains("--freight-relay");

    // Both guards fire tracking Bala. A lock swap can otherwise start
    // a second cast before the first one lands. Defer only the start.
    // TickEnemy still drives pursuit and TickCast retries from live state.
    bool FreightCastOccupied(Foe foe)
    {
        if(j.Realm!=0 || !j.Awakened || j.OpeningActive || j.IsDraftRehearsal ||
            duel || inDojo || Online || OnlineBusy || PartyJoined || PartyMembers.Count>1 ||
            HasFieldActivity || Participating || clash!=null || j.LocalRift || life<=0 ||
            hunter==null || flanker==null || (foe!=hunter && foe!=flanker) ||
            hunter.WorldId!=DistrictLife.FirstGuard || flanker.WorldId!=DistrictLife.LastGuard ||
            !InDanger(body.Position))return false;
        var owner=foe==hunter?flanker:hunter;
        return owner.Hp>0 && owner.CastUntil>time && owner.HadoWarning==null &&
            Engaged(owner) && owner.A.Pos.DistanceTo(body.Position)<=21 &&
            ClearTownPath(owner.A.Pos,body.Position);
    }
}

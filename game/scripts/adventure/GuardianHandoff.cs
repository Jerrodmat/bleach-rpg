using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly bool GuardianHandoffEnabled=OS.GetCmdlineUserArgs().Contains("--guardian-handoff");

    // The North Sentry ticks before the Tollkeeper. On the first arrow,
    // its cast has already lost threat ownership, but would otherwise
    // offer a paid intercept until next tick's normal retreat.
    void HandoffNorthCast(Foe boss)
    {
        if(j.Realm!=0 || !j.BossReady || boss!=Guardian || boss.WorldId!=7 ||
            boss.SignatureUntil!=0 || boss.Windup<=0 || boss.Warning==null ||
            Online || OnlineBusy || PartyJoined || PartyMembers.Count>1 || practice!=null ||
            RaidActive || WarActive || ContractActive || Participating || clash!=null ||
            life<=0 || j.LocalRift || j.IsDraftRehearsal)return;
        var sentry=foes.Find(f=>f.WorldId==3);
        if(sentry==null || !FieldCastActor(sentry) || sentry.Hp<=0 || Friendly(sentry) ||
            sentry.Windup>0 || sentry.CastUntil<=time || sentry.Stun>0 || sentry.Vertical!=0 ||
            !(sentry.A.Pos.DistanceSquaredTo(boss.A.Pos)<16*16))return;
        ClearEnemyCast(sentry);
        sentry.A.Tag.Text=FoeName(sentry);
    }
}

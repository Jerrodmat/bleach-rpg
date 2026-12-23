namespace Adventure;

public partial class Expedition
{
    // Only the three actual local AI callers opt in. The existing Warn
    // entry stays silent for practice and replicated warning hydration.
    // Use the actual same threat geometry, including HunterLanding, not
    // a guessed range or actor type from the player's chosen origin.
    void AnnounceOrdinaryThreat(Foe f)
    {
        if(Online||OnlineBusy||duel||inDojo||j.OpeningActive||WarActive||RaidActive||ContractActive||Participating||
            f.Hp<=0||f==practice||f.Boss||f.IsRaid||f.FieldGuard||f.ContractKind>=0||
            f.InvasionRole!=RiftPhase.Quiet||!OnWatch(f)||Friendly(f)||f.A.MovementAudioForm!=3||
            !Engaged(f)||!InsideAttack(f))return;
        int family=EnemyProgress.Role(f.WorldId) switch
        {
            EnemyRole.Hunter=>0,EnemyRole.Flanker=>1,EnemyRole.Sentry=>2,_=>-1
        };
        if(family>=0)audio.PlayOrdinaryThreat(family);
    }
}

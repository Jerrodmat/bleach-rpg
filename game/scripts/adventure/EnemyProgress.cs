namespace Adventure;

// Role comes from the shared spawn slot, so the host and every guest draw
// the same attack footprint even if their characters awakened at different times.
internal enum EnemyRole { None, Hunter, Flanker, Sentry }
internal enum SentryRecovery { None, Kneel, Withdraw }

internal readonly record struct EnemyOrder(float Forward, float Side, bool Strike = false);

internal static class EnemyProgress
{
    public const float SentryRest = 1.7f;
    public const float HadoHalfWidth=.90f;
    public const float HadoHeight=2.25f;
    internal static bool TeachesHado(int id,int realm,bool opening,bool online,bool duel,bool awakened) =>
        realm==1 && (id is 3 or 6) && !opening && !online && !duel && awakened;

    internal static float HadoLength(float gap)=>Math.Clamp(gap+1f,5.5f,19f);
    internal static bool HadoHits(float side,float forward,float height,float length) =>
        float.IsFinite(side+forward+height+length) &&
        Math.Abs(side)<=HadoHalfWidth && forward>=0 && forward<=length &&
        Math.Abs(height)<=HadoHeight;
    internal static bool PreferClose(float gap,float aimedGap) => gap<=3.5f && aimedGap>8;

    // Slot three is also used by an opening ambush. Slot six is the western
    // patrol and can become a faction objective. Only the north road teaches.
    public static bool TeachesToll(int id, int realm, bool opening, bool online, bool duel) =>
        id == 3 && realm == 0 && !opening && !online && !duel;

    public static SentryRecovery AfterSweep(bool engaged, bool dealtDamage) =>
        !engaged ? SentryRecovery.None : dealtDamage ? SentryRecovery.Withdraw : SentryRecovery.Kneel;

    public static EnemyRole Role(int id) => id switch
    {
        1 or 4 or DistrictLife.FirstGuard => EnemyRole.Hunter,
        2 or 5 or DistrictLife.LastGuard => EnemyRole.Flanker,
        3 or 6 => EnemyRole.Sentry,
        _ => EnemyRole.None
    };

    public static float Radius(int id) => Role(id) switch
    {
        EnemyRole.Flanker => 2.45f,
        EnemyRole.Sentry => 3.25f,
        _ => 2.7f
    };

    public static float Warning(int id, bool awakened) =>
        Balance.Warning(false, awakened, false) + (Role(id)==EnemyRole.Sentry ? .28f : 0);

    // Later patrols close on ranged attackers and punish a missed sweep.
    // Slow down before committing so the last step and full tell stay readable.
    public static float Pursuit(int id,int realm,float gap,bool veteran) =>
        !veteran || realm==0 || gap<=4 ? 1 : Role(id) switch
        {
            EnemyRole.Hunter => 1+.45f*realm,
            EnemyRole.Flanker => 1+.35f*realm,
            EnemyRole.Sentry => 1+.15f*realm,
            _ => 1
        };

    public static (int Damage,float Recovery) Strike(int id,int realm) => Role(id) switch
    {
        EnemyRole.Hunter => (9+7*realm,1.7f-.2f*realm),
        EnemyRole.Flanker => (9+6*realm,1.7f-.35f*realm),
        EnemyRole.Sentry => (9+13*realm,SentryRest),
        _ => (9+4*realm,1.7f)
    };

    // Compare two attack cylinders. Encounters on different rooftops and
    // separate party members across the street can proceed independently.
    public static bool Overlap(float radius, float other, float horizontalSquared, float height) =>
        horizontalSquared <= (radius+other)*(radius+other) && MathF.Abs(height) <= 4.5f;

    // Speeds relative to the line of pursuit. A flanker curves in rather
    // than warping behind the player. A sentry leaves room for a melee punish.
    public static EnemyOrder Decide(int id, float gap, float height, float recovery, bool giveSpace, bool awakened,
        SentryRecovery sentry = SentryRecovery.None)
    {
        var role=Role(id);
        if(role==EnemyRole.None)return default;
        if(id==3 && sentry!=SentryRecovery.None && recovery>0)
        {
            // Back up 1.5 m on the committed axis, then plant until the normal
            // cooldown expires. A miss leaves the full window to step back in.
            return sentry==SentryRecovery.Withdraw && recovery>SentryRest-.6f ? new(-2.5f,0) : default;
        }
        float reach=Radius(id)-.4f;
        if(!giveSpace && recovery<=0 && gap<reach && MathF.Abs(height)<=2.25f)
            return new(0,0,true);

        float hand=id<=3 ? 1 : -1;
        if(giveSpace && gap<4.2f)
            return new(Math.Clamp((gap-3.25f)*2,-1.55f,1.5f),hand*.95f);

        if(awakened && role==EnemyRole.Flanker && recovery>.75f && gap<4)
            return new(Math.Clamp((gap-3.6f)*2,-2,0),hand*1.65f);

        if(gap<reach){
            float preferred=role==EnemyRole.Sentry ? 2.4f : 1.65f;
            return new(Math.Clamp((gap-preferred)*2,-1.4f,1.4f),0);
        }

        return role switch
        {
            EnemyRole.Flanker => awakened ? new(2.45f,hand*1.85f) : new(2.18f,hand*1.1f),
            EnemyRole.Hunter when awakened && gap>4 => new(3.65f,0),
            EnemyRole.Sentry => new(2.1f,0),
            _ => new(2.6f,0)
        };
    }
}

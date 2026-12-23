using System;

namespace Adventure;

/// <summary>Adventure only. Apply before discipline, release and faction bonuses.</summary>
internal static class Balance
{
    // Compare a full grounded string against its authored recovery. Keep the bow
    // below melee throughput at point blank, since it works out to 18 metres.
    // Counters and aerial strikes have their own timings and ignore Kendo style.
    public static int Basic(int power, int form, CombatFlow flow, int strikePercent)
    {
        int tempo = flow.Aerial || flow.Countering ? 100 : form switch
        {
            1 => 117, // sword stance damage and timing also apply
            2 => 106, // bow
            5 => 111, // long blade
            _ => 100  // human, claws and fists
        };
        // Round once. Applying each percentage separately distorts low-level damage.
        long scaled = (long)power * strikePercent * flow.DamageScale * tempo;
        return Math.Max(1, (int)((scaled + 500_000) / 1_000_000));
    }

    // A level-one player can finish a thief in one clean string. After awakening,
    // the two opening cuts should leave room for a finisher on a fresh target.
    public static int FoeHp(int realm, bool boss, bool awakened) => (realm,boss) switch
    {
        (0,false) => awakened ? 72 : 42,
        (1,false) => 155,
        (_,false) => 230,
        (0,true) => 380,
        (1,true) => 860,
        _ => 1440
    };

    // Each nearby ally adds 45% effective guardian health. Preserve the
    // health bar and phase when players leave, arrive or are knocked out.
    public static int GuardianHit(int damage, int players)
    {
        int weight = 100 + 45 * (Math.Clamp(players,1,4)-1);
        return damage <= 0 ? 0 : Math.Max(1,(int)((100L*damage + weight/2)/weight));
    }

    // Nao’s training partner demonstrates the tempo of the next live fight.
    public static float Warning(bool boss, bool awakened, bool practice) =>
        boss ? 1.22f : !awakened || practice ? 1.02f : .81f;
}

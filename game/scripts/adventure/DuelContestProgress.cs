using System;
using System.Collections.Generic;
using BleachRpg.Core.Combat;

namespace Adventure;

internal readonly record struct DuelImpact(AttackTier Tier, int Power, float Damage)
{
    public const float Window = .14f;
    public bool Beam => Tier != AttackTier.Blade;
    public bool Pairs(DuelImpact other, float gap) => Beam == other.Beam && gap is >= 0 and <= Window;

    // Progression affects collisions only, up to a twofold advantage.
    public static int Force(Journey journey,Discipline discipline) =>
        Math.Clamp(100 + journey.Power - 12 + journey.Stats.CoreBonus(discipline),100,200);

    public static DuelImpact From(int form, int slot, CombatFlow flow, int force=100)
    {
        // Preserve the rhythm and weight of each weapon.
        AttackTier tier = slot switch
        {
            4 when form == 5 => AttackTier.GranRey,
            4 => AttackTier.Cero,
            1 when form == 5 => AttackTier.Bala,
            1 => AttackTier.Bolt,
            _ when form == 2 => AttackTier.Bolt,
            _ => AttackTier.Blade
        };
        int strength = slot != 0 ? 100 : flow.Countering ? 135 :
            (flow.Step == 3 ? 115 : 100) * flow.DamageScale / 100;
        float recovery = form == 1 && !flow.Aerial
            ? AttackBeat.For(form, flow.Step).Recovery : flow.Beat.Recovery;
        float basic = recovery * (form == 2 ? 28 : 35) * flow.DamageScale / 100;
        float damage = slot switch { 1 => 22, 4 => 48, _ => flow.Countering ? 22 : MathF.Round(basic) };
        return new(tier, AttackContest.Rating(strength, tier)*Math.Clamp(force,100,200)/100, damage);
    }
}

// The host alone assigns the tick and resolves scores. Clients replay each
// accepted input using the same clock value, with no AI contribution.
internal sealed class DuelContestProgress(int id, DuelImpact host, DuelImpact guest)
{
    static readonly int[] Targets = [33, 76, 108];
    public int Id => id;
    public DuelImpact Host => host;
    public DuelImpact Guest => guest;
    public AttackContest Match { get; } = AttackContest.Compare(host.Power, guest.Power);
    public IReadOnlyList<int> Beats => Match.Close ? Targets : Array.Empty<int>();
    public int Tick { get; private set; }
    public int Duration => Match.Close ? SwordClashSession.TotalDurationTicks : 32;
    public bool Done => Tick >= Duration;
    readonly int[] points = new int[2], retryAt = new int[2], mask = new int[2];
    public int Score(bool guestSide) => points[guestSide ? 1 : 0];
    public bool Hit(bool guestSide, int beat) => (mask[guestSide ? 1 : 0] & (1 << beat)) != 0;
    public int Margin => points[0] - points[1];
    public float Push => Match.Close ? Margin / 6f : (Match.FirstWins ? 1 : -1) * Math.Clamp((Tick - 9) / 23f, 0, 1);
    public int Outcome => Match.Close ? Math.Sign(Margin) : Match.FirstWins ? 1 : -1;
    public float Damage => Outcome == 0 ? 0 :
        (Outcome > 0 ? Host : Guest).Damage * (Match.Close ? 1 : Match.Remaining);

    public void Advance() => Tick = Math.Min(Tick + 1, Duration);

    public int Tap(bool guestSide, int tick)
    {
        int side = guestSide ? 1 : 0;
        if (!Match.Close || tick < retryAt[side] || tick >= Duration) return 0;
        for (int i = 0; i < Targets.Length; i++)
        {
            int delta = Math.Abs(tick - Targets[i]);
            if (Hit(guestSide, i) || delta > SwordClashSession.GoodWindowTicks) continue;
            mask[side] |= 1 << i;
            int value = delta <= SwordClashSession.PerfectWindowTicks ? 2 : 1;
            points[side] += value;
            return value;
        }
        retryAt[side] = tick + SwordClashSession.SpamLockoutTicks;
        return 0;
    }
}

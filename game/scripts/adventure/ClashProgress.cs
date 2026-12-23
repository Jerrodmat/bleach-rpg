using System;
using System.Collections.Generic;
using BleachRpg.Core.Combat;

namespace Adventure;

// Runs on its own 60 Hz clock while the rest of the encounter holds still.
internal sealed class ClashProgress
{
    public const float BeamCost = 15;
    public const float Recovery = ClashArbiter.ClashAntiSpamIcdTicks / 60f;
    readonly AbilitySystemComponent hero = new("player"), foe = new("foe");
    readonly SwordClashSession blade = new("lock", "player", "foe", 0);
    readonly BeamClashEntity? beam;
    static readonly int[] pulses = [45, 102, 160, 208];
    readonly HashSet<int> struck = [];
    int retry;
    public bool Ranged => beam != null;
    public int Tick { get; private set; }
    public IReadOnlyList<int> Beats => Ranged ? pulses : blade.BeatTicks;
    public int Duration => Ranged ? BeamClashEntity.MaxDurationTicks : SwordClashSession.TotalDurationTicks;
    public float Spirit => hero.Attributes.GetCurrent(AttributeId.Reiatsu);
    public float Push => beam?.Progress ?? Math.Clamp((blade.MomentumA - blade.MomentumB) / 100f, -1, 1);
    public ClashWinner Result { get; private set; }
    public bool Scored(int beat) => struck.Contains(beat);
    public bool Ready => Tick >= retry && Result == ClashWinner.InProgress;

    public ClashProgress(bool ranged, float spirit, bool paid = false)
    {
        if (ranged)
        {
            if (!paid && spirit < BeamCost) throw new ArgumentOutOfRangeException(nameof(spirit));
            beam = new("struggle", "player", "foe", 0, -.27f);
            if (!paid) spirit -= BeamCost;
        }
        hero.Attributes.SetBase(AttributeId.Reiatsu, spirit);
    }

    public BeatRating Press(bool surge)
    {
        if (!Ready) return BeatRating.MissOrSpamLockout;
        foreach (int beat in Beats)
        {
            int delta = Math.Abs(beat - Tick);
            if (delta > SwordClashSession.GoodWindowTicks || !struck.Add(beat)) continue;
            if (beam == null) return blade.SubmitTimingInput(hero.OwnerId, Tick, hero, surge);
            bool perfect = delta <= SwordClashSession.PerfectWindowTicks;
            beam.TriggerResonancePulse(true, perfect ? .27f : .23f);
            Result = beam.Winner;
            return perfect ? BeatRating.Perfect : BeatRating.Good;
        }
        retry = Tick + SwordClashSession.SpamLockoutTicks;
        return BeatRating.MissOrSpamLockout;
    }

    public void Advance(bool pour)
    {
        if (Result != ClashWinner.InProgress) return;
        Tick++;
        if (beam != null)
        {
            // The opponent takes one short breath each second.
            Result = beam.StepTick(Tick, hero, foe, pour, Tick % 60 < 45);
            return;
        }
        // A trained enemy scores two good beats. Three good taps or two perfect taps win.
        if (Tick == Beats[0]+6 || Tick == Beats[2]+6)
            blade.SubmitTimingInput(foe.OwnerId, Tick, foe);
        Result = blade.EvaluateAtTick(Tick);
    }
}

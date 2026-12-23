using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Adventure;

public enum HollowMutation { Talons, Glands, Marrow, Siphon }

public sealed partial class Journey
{
    private static readonly string[] HollowForms = ["Small Hollow", "Medium Hollow", "Large Hollow", "Menos Grande", "Adjuchas", "Vasto Lorde"];
    private const int FinalHunt = 12;
    private const int MutationCount = 4;
    private bool IsHollow => Route == 3 && Awakened;

    [JsonInclude] private int Consumed { get; set; }
    [JsonInclude] private bool ReleasedKill { get; set; }
    [JsonInclude] private int Evolved { get; set; }
    [JsonInclude] private int EvolutionSchema { get; set; }
    [JsonInclude] private int MutationBits { get; set; }

    public int HollowKills => IsHollow ? Math.Clamp(Consumed, 0, FinalHunt) : 0;
    public bool HuntedInRelease => IsHollow && ReleasedKill;
    private int EarnedForm => HollowKills switch
    {
        >= FinalHunt when OriginComplete && Cleared >= 3 && HuntedInRelease => 5,
        >= 7 when OriginComplete && Cleared >= 1 => 4,
        >= 3 => 3,
        >= 2 => 2,
        >= 1 => 1,
        _ => 0
    };

    // Legacy saves used four ranks (Hollow, Gillian, Adjuchas, Vasto Lorde).
    // Migrate lazily on access: existing advanced characters keep their form,
    // release style, mutations, story and hunt requirements unchanged.
    public int HollowEvolutionStage => IsHollow ? Math.Clamp(EvolutionSchema switch
    {
        0 => Evolved is >= 1 and <= 3 ? Evolved + 2 : 0,
        1 => Evolved,
        _ => 0
    }, 0, EarnedForm) : 0;
    // The existing release and discipline gates intentionally retain their four ranks.
    public int HollowStage => Math.Max(0, HollowEvolutionStage - 2);
    public string HollowTitle => IsHollow ? HollowForms[HollowEvolutionStage] : Race;
    public bool CanEvolve => IsHollow && !OpeningActive && EarnedForm > HollowEvolutionStage && !HollowNeedsTechnique;
    public string NextStage => HollowForms[Math.Min(HollowEvolutionStage + 1, HollowForms.Length - 1)];
    public bool HollowEvolutionComplete => IsHollow && HollowEvolutionStage == HollowForms.Length - 1;
    public int HollowDamageBonus => HollowEvolutionStage switch { 1 => 2, 2 => 3, 3 => 4, 4 => 8, 5 => 12, _ => 0 };
    public int MutationSlots => HollowStage;
    public (float Width, float Height, float Depth) HollowFormScale => HollowEvolutionStage switch
    {
        1 => (.86f, .86f, .86f),
        2 => (1.24f, 1.20f, 1.22f),
        3 => (.82f, 1.78f, .91f),
        4 => (1.29f, 1.21f, 1.30f),
        5 => (.97f, 1.14f, .98f),
        _ => (.64f, .64f, .64f)
    };
    // Solo ground LMB targeting envelope in metres, deliberately not a body
    // collider or a change to existing claw animation timing / art IDs.
    internal static float HollowGroundReachAt(int stage) => stage switch
    {
        1 => 3.75f,
        2 => 4.20f,
        3 => 3.85f,
        4 => 4.30f,
        5 => 3.90f,
        _ => 3.50f
    };
    internal float HollowGroundClawReach => HollowGroundReachAt(HollowEvolutionStage);

    public string HollowFormEffect(int stage) => (stage switch
    {
        0 => "Small Hollow - light, compact hunting form.",
        1 => "Medium Hollow - +2% damage; air claws and counters restore 4 SP.",
        2 => "Large Hollow - +3% damage; claw finishers restore 4 HP.",
        3 => "Menos Grande (Gillian) - +4% damage; one mutation and the Hide release perk.",
        4 => "Adjuchas - +8% damage; two mutations and the Pursuit release perk.",
        _ => "Vasto Lorde - +12% damage; three mutations and the Ambush release perk."
    })+$" Solo ground claw reach: {HollowGroundReachAt(stage):0.00} m.";
    // One call per live kill, even if the local four-enemy quest is already full.
    public bool ConsumeHollow(bool released)
    {
        if (!IsHollow) return false;
        // A kill as Adjuchas counts even if an earlier form already filled the
        // lifetime hunt counter or recorded a released kill on an older save.
        bool duringRelease = released && OriginComplete;
        bool questKill = duringRelease && MarkHollowQuest(PackMark.LastHunt);
        if (HollowKills == FinalHunt && !questKill && !(duringRelease && !ReleasedKill)) return false;
        Consumed = Math.Min(HollowKills + 1, FinalHunt);
        ReleasedKill |= duringRelease;
        return true;
    }

    public bool EvolveHollow()
    {
        if (!CanEvolve) return false;
        MutationBits = EquippedBits;
        int next = HollowEvolutionStage + 1;
        PackMarks = PackMark.None;
        EvolutionSchema = 1;
        Evolved = next;
        return true;
    }

    private int EquippedBits => MutationBits is >= 0 and < (1 << MutationCount)
        && BitOperations.PopCount((uint)MutationBits) <= MutationSlots ? MutationBits : 0;
    public int EquippedMutations => BitOperations.PopCount((uint)EquippedBits);
    public bool HasMutation(HollowMutation mutation) =>
        Enum.IsDefined(mutation) && (EquippedBits & (1 << (int)mutation)) != 0;
    public bool ToggleMutation(HollowMutation mutation)
    {
        if (!Enum.IsDefined(mutation) || MutationSlots == 0 ||
            (!HasMutation(mutation) && EquippedMutations >= MutationSlots)) return false;
        MutationBits = EquippedBits ^ (1 << (int)mutation);
        return true;
    }

    // The menu describes the same authored mutation bonuses as combat.
    // Keep these values shared rather than creating a preview balance table.
    internal const int TalonDamageBonus=10,GlandDamageBonus=12,MarrowHealth=9,SiphonSpirit=8;

    public int MutatedDamage(int damage, int slot)
    {
        int bonus = HollowDamageBonus;
        if (slot == 0 && HasMutation(HollowMutation.Talons)) bonus += TalonDamageBonus;
        if (slot is 1 or 2 or 4 && HasMutation(HollowMutation.Glands)) bonus += GlandDamageBonus;
        return (damage * (100 + bonus) + 50) / 100;
    }

    public (int Health, int Spirit) MutationRecovery(int slot, int step, bool aerial, bool counter)
    {
        if (slot != 0) return (0, 0);
        return (step == 3 ? (HasMutation(HollowMutation.Marrow) ? MarrowHealth : HollowEvolutionStage == 2 ? 4 : 0) : 0,
            aerial || counter ? (HasMutation(HollowMutation.Siphon) ? SiphonSpirit : HollowEvolutionStage == 1 ? 4 : 0) : 0);
    }
}

using System;
using System.Text.Json.Serialization;

namespace Adventure;

public enum Banner { None, Home, Lantern }
public enum RiftPhase { Quiet, Herald, Rival }

public sealed partial class Journey
{
    public const int PatrolGoal = 3;
    public const int RiftDuration = 90;
    public const string RivalName = "Ena Vale";

    [JsonInclude] private Banner Oath { get; set; }
    [JsonInclude] private int HomeRenown { get; set; }
    [JsonInclude] private int LanternRenown { get; set; }
    [JsonInclude] private int Patrol { get; set; }
    [JsonInclude] private int BreachRealm { get; set; }
    [JsonInclude] private RiftPhase Wave { get; set; }
    [JsonInclude] private float TimeLeft { get; set; }
    [JsonInclude] private int LearnedSlot { get; set; } = -1;
    [JsonInclude] private int Defenses { get; set; }
    [JsonInclude] private int Escapes { get; set; }

    public Banner Allegiance => Awakened && Enum.IsDefined(Oath) ? Oath : Banner.None;
    public string HomeFaction => Route switch
    {
        1 => "Thirteenth Division",
        2 => "Silver Cross",
        3 => "Ashfang Pack",
        4 => "Keepsake Society",
        5 => "Pale Court",
        _ => "Unaffiliated"
    };
    public string FactionName => Allegiance switch
    {
        Banner.Home => HomeFaction,
        Banner.Lantern => "Lantern Pact",
        _ => "Unaffiliated"
    };
    public int Reputation(Banner side) => !Awakened ? 0 : Math.Clamp(side switch
    {
        Banner.Home => HomeRenown,
        Banner.Lantern => LanternRenown,
        _ => 0
    }, 0, 6);
    internal static int FactionBonusAt(int renown)=>6+3*(Math.Clamp(renown,0,6)/2);
    public int FactionBonus(Banner side) => side is Banner.Home or Banner.Lantern
        ? FactionBonusAt(Reputation(side)) : 0;
    public string Standing => FactionRankAt(Reputation(Allegiance));
    internal static string FactionRankAt(int renown)=>(Math.Clamp(renown,0,6)/2) switch
    {
        1 => "Scout", 2 => "Sentinel", 3 => "Warden", _ => "Recruit"
    };
    public int PatrolCount => Math.Clamp(Patrol, 0, PatrolGoal - 1);
    public int RiftWins => Math.Clamp(Defenses, 0, 9999);
    public int RiftLosses => Math.Clamp(Escapes, 0, 9999);
    public int RivalResistance => RiftWins > 0 && LearnedSlot is 0 or 1 or 2 or 4 ? LearnedSlot : -1;
    public string RivalRead => RivalResistance switch
    {
        -1 => "No resistance yet", 0 => "Resists basic attacks", _ => "Resists " + Skill(RivalResistance)
    };
    public RiftPhase Invasion => Allegiance != Banner.None && CanTravel(BreachRealm) &&
        TimeLeft is > 0 and <= RiftDuration && Enum.IsDefined(Wave) ? Wave : RiftPhase.Quiet;
    public bool LocalRift => Invasion != RiftPhase.Quiet && Realm == BreachRealm;
    public string RiftRealm => Invasion == RiftPhase.Quiet ? "" : RealmLabel(BreachRealm);
    public int RiftSeconds => Invasion == RiftPhase.Quiet ? 0 : (int)MathF.Ceiling(TimeLeft);
    public int RivalHp => (1 + Realm) * (105 + Math.Min(5, RiftWins) * 15);

    public bool JoinFaction(Banner side)
    {
        if (!Awakened || !Enum.IsDefined(side) || side == Allegiance || Invasion != RiftPhase.Quiet) return false;
        Oath = side;
        Patrol = 0;
        Wave = RiftPhase.Quiet;
        return true;
    }

    public int FactionStrike(int slot, int damage, bool rival)
    {
        int bonus = Allegiance == (slot == 0 ? Banner.Home : Banner.Lantern) ? FactionBonus(Allegiance) : 0;
        int total = (damage * (100 + bonus) + 50) / 100;
        return rival && slot == RivalResistance ? Math.Max(1, total * 55 / 100) : total;
    }

    public bool PatrolKill()
    {
        if (Allegiance == Banner.None || Invasion != RiftPhase.Quiet) return false;
        Patrol = PatrolCount + 1;
        if (Patrol == PatrolGoal)
        {
            Patrol = 0;
            BreachRealm = Realm;
            TimeLeft = RiftDuration;
            Wave = RiftPhase.Herald;
        }
        return true;
    }

    void ChangeRenown(int delta)
    {
        int next = Math.Clamp(Reputation(Allegiance) + delta, 0, 6);
        if (Allegiance == Banner.Home) HomeRenown = next;
        else LanternRenown = next;
    }

    // The clock runs only in the threatened realm. Save the phase, never transient Godot actors.
    public string AdvanceRift(float seconds)
    {
        if (!LocalRift || !float.IsFinite(seconds) || seconds <= 0) return "";
        TimeLeft = Math.Max(0, TimeLeft - seconds);
        if (TimeLeft > 0) return "";
        Wave = RiftPhase.Quiet;
        Escapes = Math.Min(9999, RiftLosses + 1);
        ChangeRenown(-1);
        return $"{RivalName} escaped   ·   {FactionName} renown {Reputation(Allegiance)}/6";
    }

    public string DefeatInvader(RiftPhase phase, int slot)
    {
        if (!LocalRift || Invasion != phase || slot is not (0 or 1 or 2 or 4)) return "";
        if (phase == RiftPhase.Herald)
        {
            Wave = RiftPhase.Rival;
            return $"{RivalName} steps through the rift   ·   {RivalRead}";
        }
        Wave = RiftPhase.Quiet;
        TimeLeft = 0;
        LearnedSlot = slot;
        Defenses = Math.Min(9999, RiftWins + 1);
        ChangeRenown(1);
        return Reward(55 + 20 * Realm, 30, $"Rift closed   ·   {FactionName} renown {Reputation(Allegiance)}/6   ·   +30 coins");
    }
}

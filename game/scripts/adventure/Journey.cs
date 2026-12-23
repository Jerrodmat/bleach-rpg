using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Adventure;

/// <summary>Local character and quest state. Combat reports each confirmed kill once.</summary>
public sealed partial class Journey
{
    private const int TrialGoal = 3;
    private const int HuntGoal = 4;
    private const int LevelCap = 100;
    private static readonly string[] Races = ["Human", "Soul Reaper", "Quincy", "Hollow", "Fullbringer", "Arrancar"];
    private static readonly string[] Trials = ["The first bell", "A blade for the lost", "A thread of silver",
        "The hungry mask", "The last link", "A name beneath bone"];
    private static readonly string[][] Arts =
    [
        ["Palm Bolt", "Pulse", "Focus", "Surge"],
        ["Wind Cut", "Bell Sweep", "Spirit Ward", "Dawnfall"],
        ["Star Arrow", "Arrow Rain", "Silver Veil", "Nova"],
        ["Fang Shot", "Rend", "Devour", "Rupture"],
        ["Chain Snare", "Pulse Reel", "Iron Promise", "Chain Break"],
        ["Bala", "Crescent", "Hierro", "Cero"]
    ];

    private sealed record Hunt(string Realm, string Title, string Enemy, string Boss);
    private static readonly Hunt[] Hunts =
    [
        new("Karakura Town", "The silent crossing", "Bell Thief", "The Tollkeeper"),
        new("Seireitei", "The stolen chime", "Fallen Guard", "Warden Shino"),
        new("Hueco Mundo", "Echoes in the sand", "Dune Stalker", "The Bone Choir")
    ];

    public static int RouteCount => Races.Length - 1; // Form zero is the unawakened human body.
    public static string RouteName(int route) => Races[route];
    public static string TrialName(int route) => Trials[route];
    public static string OriginText(int route) => route switch
    {
        1 => "One cadet is missing from roll call. Take your first assignment in the Academy yard and listen for the voice in your blade.",
        2 => "You’re the only student who hears the bell after school. Find Iori outside Karakura High and awaken your bow.",
        3 => "You wake in Hueco Mundo, small enough to fit between the ribs of a dead giant. Kill the Hollow stalking you and claim your first meal.",
        4 => "Your sister used to tug twice on your bracelet to say she was safe. Last night the chain pulled twice. Wake the soul inside it.",
        5 => "Someone carved your old name into the bell. Each time it rings, your mask grows back a little. Cut the name free.",
        _ => "The crossing bell fell silent. Five different echoes answer in its place."
    };

    public string OriginEnding => Route switch
    {
        1 => "The bell answers your last cut. For a moment you see a child on the far bank, waving goodbye. Your blade is humming.",
        2 => "Your arrows scatter the tangled Reishi. A hundred fine threads rise from the crowd, each pointing a lost soul home.",
        3 => "The voices fall silent. In the hollow behind your mask, you hear the slow beat of a heart you thought you lost.",
        4 when PlatformStory => "Two links tighten around your wrist. Through the chain you feel a train brake hard, somewhere under the east road.",
        4 => "Two links tighten around your wrist. You tug twice in reply. For the first time in years, you feel your sister squeeze your hand.",
        5 => "The inscription crumbles. You still remember your name. Now you can say it without feeling bone creep across your face.",
        _ => ""
    };

    // Keep each instruction beside the hit that satisfies it. An action can
    // advance only one step, even if it hits several enemies.
    private readonly record struct Hit(int Slot, int Step, bool Aerial, bool Counter, float Distance);
    private sealed record Challenge(string Hint, Func<Hit, bool> Matches, int Art=0);
    private static readonly Challenge[][] Origins =
    [
        [],
        [
            new("LMB · Land a ground cut", h => h.Slot == 0 && !h.Aerial),
            new("1 · Land Wind Cut", h => h.Slot == 1, Art:1),
            new("Land a counter or ground finisher", h => h.Slot == 0 && (h.Counter || (!h.Aerial && h.Step == 3)))
        ],
        [
            new("1 · Star Arrow from 10 m or farther", h => h.Slot == 1 && h.Distance >= 10, Art:1),
            new("Space + LMB · Hit from the air", h => h.Slot == 0 && h.Aerial),
            new("2 · Arrow Rain within 6 m", h => h.Slot == 2, Art:2)
        ],
        [
            new("Space + LMB · Strike from the air", h => h.Slot == 0 && h.Aerial),
            new("LMB · Claw a foe on the ground", h => h.Slot == 0 && !h.Aerial),
            new("2 · Land Rend", h => h.Slot == 2, Art:2)
        ],
        [
            new("1 · Catch a foe with Chain Snare", h => h.Slot == 1, Art:1),
            new("LMB · Punch a foe", h => h.Slot == 0),
            new("2 · Hit with Pulse Reel", h => h.Slot == 2, Art:2)
        ],
        [
            new("1 · Hit with Bala within 5 m", h => h.Slot == 1 && h.Distance <= 5, Art:1),
            new("2 · Land Crescent", h => h.Slot == 2, Art:2),
            new("Counter or land an air strike", h => h.Slot == 0 && (h.Counter || h.Aerial))
        ]
    ];
    [JsonInclude] public int OriginStep { get; private set; }
    internal bool TrialMovesComplete => Awakened && OriginStep == Origins[Route].Length;
    public bool OriginComplete => TrialMovesComplete && (Route!=1 || !OpeningActive || BellflowerRank is >=1 and <=3);
    internal int OriginProofArt => Awakened && !TrialMovesComplete && Route>0 ? Origins[Route][OriginStep].Art : 0;
    public string OriginHint => !Awakened || OriginComplete ? "" : TrialMovesComplete ?
        "Complete Bellflower’s lesson after the ambush." : BoundHint(Origins[Route][OriginStep].Hint);
    public string OriginChecklist()
    {
        var lines = new string[Origins[Route].Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string marker = i < OriginStep ? "✓" : i == OriginStep ? "◆" : "◇";
            lines[i] = $"{marker}   {BoundHint(Origins[Route][i].Hint)}";
        }
        return string.Join("\n", lines);
    }

    public string OriginHit(int slot, int step, bool aerial, bool counter, float distance)
    {
        if (!Awakened || TrialMovesComplete) return "";
        var objectives = Origins[Route];
        if (!objectives[OriginStep].Matches(new Hit(slot, step, aerial, counter, distance))) return "";
        OriginStep++;
        return TrialMovesComplete
            ? Reward(35, 15, ReleaseUnlocked ? $"{TrialName(Route)} complete · V to release" :
                Route==5 ? "Trial complete · J for Vela’s commission in Karakura" : "Sword forms mastered · Answer Bellflower after the ambush")
            : $"{TrialName(Route)} · {OriginStep}/{objectives.Length}";
    }
    public static string ArtName(int route,int index) => Arts[route][index];
    public static string RealmLabel(int realm) => Hunts[realm].Realm;

    [JsonInclude] public int Level { get; private set; } = 1;
    [JsonInclude] public int Xp { get; private set; }
    [JsonInclude] public int Coins { get; private set; }
    [JsonInclude] public int Realm { get; private set; }
    [JsonInclude] public int Route { get; private set; }
    [JsonInclude] public int Training { get; private set; }
    [JsonInclude] public bool Awakened { get; private set; }
    [JsonInclude] public int Cleared { get; private set; }
    [JsonInclude] public int[] Jobs { get; private set; } = [-1,-1,-1];
    [JsonInclude] public int[] Errands { get; private set; } = [0,0,0];
    [JsonInclude] public bool[] Examined { get; private set; } = [false,false,false];
    public string Clue => Realm switch { 0=>"cracked bell",1=>"stolen clapper",_=>"singing bone" };
    public bool NeedsClue => !OpeningActive && Awakened && !Examined[Realm];
    public string Investigate()
    {
        if(!NeedsClue)return Objective;
        Examined[Realm]=true;
        return Reward(25,5,"Found the "+Clue);
    }

    public void Rest() { if(Coins>=10)Coins-=10; }
    public string Collect(bool job)
    {
        if (job && Jobs[Realm] == 3) {
            Jobs[Realm] = -1;
            ClearPrecisionBounty(Realm);
            return Reward(36, 18, "Contract complete");
        }
        if (!job && Errands[Realm] == 2) {
            Errands[Realm] = 3;
            return Reward(50, 25, "Memory restored");
        }
        return "Objective incomplete.";
    }
    [JsonInclude] private int[] Progress { get; set; } = new int[Hunts.Length];

    public int NextXp => 60 + (Level - 1) * 20;
    public int BaseHp => 100 + (CombatLevel - 1) * 12 + (Awakened ? 20 : 0);
    public int MaxHp => BaseHp + Stats.Health;
    public int Power => 12 + (CombatLevel - 1) * 2 + (Awakened ? 4 : 0);
    public int Kills => Progress[Realm];
    public int Goal => Awakened ? HuntGoal : TrialGoal;
    public bool BossReady => Awakened && !NeedsClue && (Kills == Goal || FrontierTrailComplete);
    public string Race => RouteName(Awakened ? Route : 0);
    public string RealmName => RealmLabel(Realm);
    public string EnemyName => Hunts[Realm].Enemy;
    public string BossName => Hunts[Realm].Boss;
    public string Title => OpeningActive ? OpeningTitle : Awakened ? Hunts[Realm].Title : TrialName(Route);
    public string Objective => Route switch
    {
        _ when OpeningActive => OpeningGoal,
        0 => "Choose a path to investigate the missing bell.",
        _ when Training < TrialGoal => $"Drills {Training}/{TrialGoal} · Hunt {Kills}/{Goal}\n{DrillHints(false)}",
        _ when NeedsClue => $"Find the {Clue} on the west road",
        _ when BossReady => $"Defeat {BossName}",
        _ when TrailAvailable => $"{TrailLead} ({RealmVisitStep(Realm)}/3) or hunt {EnemyName} ({Kills}/{Goal})",
        _ when KarakuraTrailQualified => $"Restore Route 7 ({(int)NextBusSite}/4) or hunt {EnemyName} ({Kills}/{Goal})",
        _ when !Awakened => $"Defeat {EnemyName} · {Kills}/{Goal} to awaken",
        _ => $"Hunt {EnemyName} · {Kills}/{Goal}"
    };

    public string Skill(int slot) => slot is >= 1 and <= 4
        ? Arts[Awakened || slot > 1 ? Route : 0][slot - 1] : "";

    public bool Unlocked(int slot) => slot switch
    {
        1 => true,
        2 => Awakened,
        3 => Awakened && Level >= 4,
        4 => Awakened && Level >= 6,
        _ => false
    };

    public string Choose(int route)
    {
        if (OpeningActive) return OpeningGoal;
        if (Awakened) return $"Already awakened as {Race}.";
        if (route < 1 || route >= Races.Length) return "Choose a path first.";
        Route = route;
        MigrateArrancar();
        return $"{RouteName(route)} trial · {Objective}";
    }

    public string Defeat(bool boss = false)
    {
        if (OpeningActive) return OpeningGoal;
        if (Route == 0) return Objective;
        if (boss)
        {
            if (!BossReady) return Objective;
            // Equal first-clear value for both routes. Never report fictional
            // kills to bounties, mastery, faction patrols or the party.
            int skipped = FrontierTrailComplete ? Goal - Kills : 0;
            Progress[Realm] = 0;
            string message = $"{BossName} defeated";
            if (Realm == Cleared)
            {
                Cleared++;
                message+=" · "+TrophyNotice;
                if (Cleared==1) message+=$" · Learned {TechniqueName(13)} [{KeyForArt(13)}]";
                message += Cleared < Hunts.Length
                    ? $" · {RealmLabel(Cleared)} unlocked"
                    : " · The bell rings again in all three realms.";
            }
            return Reward(60 + 32 * Realm + skipped * HuntXp, 40 + 20 * Realm + skipped * HuntCoins, message);
        }

        if (Kills == Goal) return Objective;
        Progress[Realm]++;
        return Reward(HuntXp, HuntCoins, $"{EnemyName} {Kills}/{Goal}");
    }

    int HuntXp => 20 + 12 * Realm;
    int HuntCoins => 5 + 3 * Realm;

    private string Reward(int xp, int coins, string message)
    {
        if(IsDraftRehearsal)return message;
        // Training and combat may be completed in either order.
        if (!Awakened && Training == TrialGoal && Kills == TrialGoal)
        {
            Awakened = true;
            Progress[Realm] = 0;
            xp += 35;
            message = $"{Race} awakened · {Skill(1)} + {Skill(2)}";
        }
        Coins = (int)Math.Min(int.MaxValue, (long)Coins + coins);
        if (Level == LevelCap) return message;
        Xp += xp;
        message += $" · +{xp} XP";
        while (Xp >= NextXp && Level < LevelCap)
        {
            Xp -= NextXp;
            Level++;
            message += $" · Lv {Level}";
            if (Level >= 8 && Level % 2 == 0) message += " · B +1 training";
            if (Awakened && (Level == 4 || Level == 6)) message += $" · Learned {Skill(Level == 4 ? 3 : 4)}";
        }
        if (Level == LevelCap) Xp = 0;
        return message;
    }

    public bool CanTravel(int realm) => !OpeningActive && realm >= 0 && realm < Hunts.Length && realm <= Cleared;

    public string Travel(int realm)
    {
        if (!CanTravel(realm))
            return Cleared < Hunts.Length ? $"Defeat {Hunts[Cleared].Boss} first." : "Unknown realm.";
        Realm = realm;
        return $"{RealmName} · {Objective}";
    }

    private static readonly JsonSerializerOptions SaveOptions = new() { IgnoreReadOnlyProperties = true };

    public bool Save(string absolutePath)
    {
        if (IsTestRun) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(absolutePath))!);
            string temp = absolutePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, SaveOptions));
            File.Move(temp, absolutePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    public static Journey Load(string absolutePath)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<Journey>(File.ReadAllText(absolutePath), SaveOptions);
            return ValidateSave(saved) ?? new Journey();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new Journey();
        }
    }

    internal static Journey? ValidateSave(Journey? saved)
    {
        if (saved == null || !saved.Valid()) return null;
        if (!saved.Awakened || saved.OriginStep < 0 || saved.OriginStep > Origins[saved.Route].Length)
            saved.OriginStep = 0;
        saved.MigrateArrancar();
        saved.CheckSchoolHistory();
        saved.ValidateSchoolForms();
        saved.ValidateTraining();
        saved.ValidateMovement();
        saved.ValidateTrophies();
        saved.ValidateBattleSets();
        saved.ValidatePrecisionBounties();
        return saved;
    }

    private bool Valid()
    {
        if (Examined is not { Length: 3 } || Jobs is not { Length: 3 } || Errands is not { Length: 3 } ||
            Level is < 1 or > LevelCap || Xp < 0 || Xp >= NextXp || Coins < 0 ||
            Route < 0 || Route >= Races.Length || Training is < 0 or > TrialGoal ||
            Cleared < 0 || Cleared > Hunts.Length || (!OpeningActive && !CanTravel(Realm)) ||
            Progress == null || Progress.Length != Hunts.Length) return false;

        if (OpeningActive) return ValidOpening();
        for (int i = 0; i < Progress.Length; i++)
            if (Progress[i] < 0 || Progress[i] > Goal || (i > Cleared && Progress[i] != 0)) return false;

        if (Awakened) return Route > 0 && Level >= 3 && Training == TrialGoal;
        return Cleared == 0 && (Training < TrialGoal || Kills < TrialGoal)
            && (Route > 0 || (Training == 0 && Kills == 0));
    }
}

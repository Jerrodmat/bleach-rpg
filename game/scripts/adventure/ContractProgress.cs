using System;
using System.Text.Json.Serialization;

namespace Adventure;

public readonly record struct ContractEnemy(int Kind, string Name, string Role, int Hp,
    int Damage, float Warning, string Cue, int Strength)
{
    public bool Elite => Kind is 2 or 6 or 10;
    public bool Guardian => Kind is 3 or 7 or 11;
}

public sealed class Contract(int tier, int realm, string name, string objective,
    int[] first, int[] second, int[] final)
{
    public int Tier { get; } = tier;
    public int Realm { get; } = realm;
    public string Name { get; } = name;
    public string Objective { get; } = objective;

    // The caller can add party members' flankers without changing the authored encounter.
    public int[] Wave(int step) => step switch
    {
        0 => [..first],
        1 => [..second],
        2 => [..final],
        _ => throw new ArgumentOutOfRangeException(nameof(step))
    };

    public bool HasDetour => Tier is >=40 and <100;
    public string DetourName => !HasDetour ? "" : Tier<60 ? "Outer patrol" : Realm switch
    {
        0 => "The Night Inspector", 1 => "The Oathkeeper", _ => "The Pale Regent"
    };
    public int[] Pack(int step,int members,bool detour=false)
    {
        if (detour && HasDetour && step==1)
        {
            if (Tier>=60) return [4*Realm+3];
            // A longer route lets the player trade a pack for a lone elite.
            return [4*((Realm+1)%3)+2];
        }
        var pack=Wave(step);
        if (members<3 || Tier<20 || pack.Length!=2 ||
            Array.Exists(pack, id=>Contracts.Enemy(Tier,id).Elite)) return pack;
        return [..pack,Realm==2?8:0];
    }
}

public static class Contracts
{
    public const int First = 8, Last = 100, Count = (Last - First) / 2 + 1;
    public static bool Valid(int tier) => tier is >= First and <= Last && tier % 2 == 0;
    internal static int Index(int tier) => Valid(tier)
        ? (tier - First) / 2 : throw new ArgumentOutOfRangeException(nameof(tier));

    // Kinds are stable across the planner, host and guests. A contract never samples
    // player stats. HP is measured in reference ground strings, damage in % of base HP.
    private readonly record struct Profile(string Name, string Role, double Strings, int Hit,
        float Warning, string Cue);
    private static readonly Profile[] Profiles =
    [
        new("Rail Skitter", "Scout", 1, 10, .85f, "Rails spark along a fixed line. Sidestep the rush or meet it with a parry."),
        new("Chime Moth", "Support", 1.3, 9, 1.15f, "A tether brightens an ally's shell. Hit the moth, or in solo pull its linked ally out of the circle to snap the thread for the same three seconds."),
        new("Crossing Brute", "Elite", 4.5, 22, 1.25f, "A raised barrier precedes a slam. In solo, a close grounded finisher behind the locked shield stops the slam. Or dodge and punish the two-second recovery."),
        new("The Last Conductor", "Guardian", 14, 24, 1.35f, "One track lights up, then a second. Bait the first charge into a signal to cancel the next."),
        new("Ink Sentry", "Ranged", 1.2, 12, 1f, "A brush draws the shot's path. Cross it after aim locks or interrupt the stroke."),
        new("Gate Lancer", "Frontline", 2, 15, .95f, "The spear lowers into a lane. Parry the thrust or circle past the tip. Opposed solo lancers can cross their live thrusts: let both commit, then physically step clear of both lanes to interrupt the second."),
        new("Seal Magistrate", "Elite", 5, 20, 1.1f, "A seal follows your last cast. Leave its border or finish a string to dispel it."),
        new("The Empty Standard", "Guardian", 16, 25, 1.3f, "The banner copies a thrust one beat later. Cut the banner or dodge both lines. In solo, win a weapon clash to stop the echo; a lost clash leaves the second thrust."),
        new("Salt Jackal", "Scout", 1.1, 11, .8f, "The howling jackal commits first. Launch it or dodge toward its partner."),
        new("Dune Cantor", "Support", 1.5, 12, 1.2f, "A rising note marks the next blast. Stagger the singer or leave the marked sand. A close light interruption can make it retreat toward a living melee ally during its normal recovery; chase it or isolate the pair."),
        new("Glass Burrower", "Elite", 5.5, 23, 1.25f, "Two ridges converge inside the red breach. Move out, jump or time a parry. In solo, a clean escape or precision defense exposes the flank; a hit still leaves normal recovery."),
        new("The Salt Crown", "Guardian", 18, 26, 1.4f, "Three spires conduct a wave. A heavy hit opens a safe lane; stay low inside the gap for a stationary opening in solo play, or jump the expanding ring.")
    ];

    private static readonly ContractEnemy[,] Enemies = MakeEnemies();
    private static ContractEnemy[,] MakeEnemies()
    {
        var enemies = new ContractEnemy[Count, Profiles.Length];
        for (int tier = First; tier <= Last; tier += 2)
        {
            int power = 2 * tier + 14, health = 12 * tier + 108;
            double chain = 4 * power * (1.25 + .01 * Math.Min(20, tier / 2 - 3));
            for (int kind = 0; kind < Profiles.Length; kind++)
            {
                var p = Profiles[kind];
                int strength = (kind % 4) switch { 2 => 140, 3 => 150, _ => 125 };
                enemies[Index(tier), kind] = new(kind, p.Name, p.Role,
                    (int)Math.Round(chain * p.Strings, MidpointRounding.AwayFromZero),
                    (health * p.Hit + 50) / 100, p.Warning, p.Cue, (power * strength + 50) / 100);
            }
        }
        return enemies;
    }

    public static ContractEnemy Enemy(int tier, int kind) => kind is >= 0 and < 12
        ? Enemies[Index(tier), kind] : throw new ArgumentOutOfRangeException(nameof(kind));
    public static Contract Get(int tier) => Ladder[Index(tier)];

    // Introduce each tell individually. Later breaches bring enemies across realms.
    // Keep a single support or shooter per pair and leave guardians a clear arena.
    private static readonly Contract[] Ladder =
    [
        new(8, 0, "Last train out", "Restore the signal before the last passenger fades.", [0], [0,1], [2]),
        new(10, 1, "The wet ledger", "Recover the book of missing names from the gate patrol.", [4], [5], [4,5]),
        new(12, 2, "Tracks in salt", "Silence the call that leads travelers into the dunes.", [8], [8,8], [8,9]),
        new(14, 1, "A borrowed hand", "Free the scribe whose brush signs the death warrants.", [5], [5,4], [6]),
        new(16, 2, "Under the glass", "Hunt the beast beneath the caravan trail.", [9], [8,9], [10]),
        new(18, 0, "The midnight local", "Stop the empty train from taking on a new crew.", [0,1], [2], [3]),
        new(20, 0, "White tickets", "Break the patrol that marks passengers for collection.", [0,0], [0,1], [2,1]),
        new(22, 1, "The second signature", "Find the seal hidden behind the escort.", [4,5], [5,5], [6]),
        new(24, 2, "Hollow footprints", "Follow a missing scout through the singing sand.", [8,8], [9,8], [10,8]),
        new(26, 1, "A flag without wind", "Bring down the banner that commands the dead.", [5,5], [6], [7]),
        new(28, 0, "Rush hour", "Clear the crossing before the morning crowd arrives.", [0,1], [2,0], [2,1]),
        new(30, 2, "Three pale spires", "Break the crown at the heart of the salt flats.", [8,9], [10], [11]),
        new(32, 0, "Ink on the rails", "Drive the masked archers back through the breach.", [0,4], [0,0], [2,4]),
        new(34, 1, "The silk guard", "Sever the moths' bond to the gate watch.", [5,1], [5,4], [6,1]),
        new(36, 2, "Visitors at dusk", "Stop the lancers hunting the stranded caravan.", [5,8], [5,9], [10,5]),
        new(38, 0, "One way home", "Cut a path through the guard to the night train.", [5,1], [2,5], [3]),
        new(40, 1, "The scarlet writ", "Strike the false names from the magistrate's list.", [0,4], [5,1], [6,5]),
        new(42, 2, "Paper storm", "Trace the flying warrants to the stolen press.", [8,4], [5,8], [10,4]),
        new(44, 0, "Sand in the gears", "Protect the switching yard from the pack.", [8,8], [0,9], [2,8]),
        new(46, 1, "Parade of ghosts", "Break the march before it reaches the city.", [5,9], [6,0], [7]),
        new(48, 2, "The singing shell", "Find the buried nest beneath the moths.", [8,1], [5,9], [10,1]),
        new(50, 0, "Signal in the dust", "Drive the tunnel beast out from under the rails.", [0,8], [2,1], [10,0]),
        new(52, 1, "The chained gate", "Cross the barricade and defeat its keeper.", [0,5], [2,4], [6,8]),
        new(54, 2, "A crown of iron", "Keep the gate guard from taking the salt throne.", [5,4], [10,5], [11]),
        new(56, 0, "The final stamp", "End the magistrate's inspection of the living.", [5,0], [2,0], [6,4]),
        new(58, 1, "Under painted stone", "Catch the burrower tunneling beneath the archive.", [8,4], [6,5], [10,8]),
        new(60, 2, "The amber car", "Find the train carriage that vanished into the dunes.", [0,9], [10,0], [2,1]),
        new(62, 0, "Cinder trail", "Follow the jackals to the runaway engine.", [8,1], [2,8], [3]),
        new(64, 1, "Silent appeal", "Release the captives held by a forbidden hymn.", [8,9], [5,5], [6,9]),
        new(66, 2, "Fallen checkpoint", "Recover the orders carried by the last sentry.", [4,8], [6,8], [10,9]),
        new(68, 0, "The toll at dawn", "Drive the tax patrol away from the first train.", [5,4], [6,1], [2,5]),
        new(70, 1, "The long salute", "Silence the horn and tear down the banner.", [0,9], [6,4], [7]),
        new(72, 2, "Names under glass", "Save the ledger from the shifting dunes.", [8,1], [10,4], [6,5]),
        new(74, 0, "Westbound howl", "Keep the pack from crossing the river.", [8,0], [2,9], [10,8]),
        new(76, 1, "Stone and steel", "Clear the two barricades at the archive doors.", [5,8], [2,1], [6,0]),
        new(78, 2, "The bone orchard", "Clear the spires before another crown grows.", [0,1], [10,9], [11]),
        new(80, 0, "Red lanterns", "Find the source of the false distress calls.", [2,0], [6,1], [3]),
        new(82, 1, "An empty scabbard", "Reclaim the officer's blade from the invading pack.", [5,9], [10,8], [6,4]),
        new(84, 2, "The broken compass", "Escort the lost scouts past the ambush.", [8,5], [6,9], [10,1]),
        new(86, 1, "Raising the standard", "Disband the guard before a new army forms.", [2,5], [6,8], [7]),
        new(88, 0, "The night shift", "Rescue the workers trapped on the far platform.", [0,4], [10,1], [2,9]),
        new(90, 2, "The last oasis", "Stop the crown from salting the water.", [6,0], [10,1], [11]),
        new(92, 0, "Dead man's switch", "Seal the line against the final carriage.", [10,0], [2,4], [3]),
        new(94, 1, "The order to retreat", "Cover the evacuation and break the honor guard.", [10,5], [6,1], [7]),
        new(96, 2, "A sea of glass", "Prevent the crown from claiming the caravan.", [2,8], [10,4], [11]),
        new(98, 0, "The home signal", "Turn the last train back toward the living.", [6,5], [2,1], [3]),
        new(100, 2, "Keeper of the crossing", "Defeat three champions beyond the last gate.", [3], [7], [11])
    ];

    private static readonly string[] Names = ["Off", "Crossing bell", "Signal amber", "Dawn lantern",
        "Ink violet", "Winter silk", "Salt rose", "Glass tide"];
    private static readonly string[] Colors = ["ffffff", "ffd78a", "ff973d", "fa5864",
        "ac7cf8", "9acbff", "ff9bbe", "55eae6"];
    public static string BadgeName(int id) => id is >= 0 and <= 7 ? Names[id] : Names[0];
    public static string BadgeColor(int id) => id is >= 0 and <= 7 ? Colors[id] : Colors[0];
}

public sealed partial class Journey : IJsonOnDeserialized
{
    // Each three paid waves equal one finish and one regional token. Deriving unlocks
    // and balances from this same ledger avoids separate save writes for each reward.
    [JsonInclude] private int[] ContractReceipts { get; set; } = new int[Contracts.Count];
    [JsonInclude] private int PurchasedBadges { get; set; }
    [JsonInclude] private bool CleanGuardian { get; set; }
    [JsonInclude] private int Bounties { get; set; }
    [JsonInclude] public int ChampionBestMs { get; private set; }
    [JsonInclude] public int ContractBadge { get; private set; }

    public string ContractTitle => CleanGuardian ? "Untouched" : "";
    // First-clear ledger already persists. The final receipt cannot be earned
    // until all prior contracts are clear, including after a save is loaded.
    internal bool ContractLadderComplete => ContractCleared(Contracts.Last);
    internal string ContractChampionGoal => ChampionBestMs>0
        ? $"F2 · Optional champion rematch   /   Best {ChampionBestMs/1000f:0.00} s"
        : "F2 · Optional solo champion time trial";
    public int ContractTier
    {
        get
        {
            int tier = Contracts.First;
            while (tier < Contracts.Last && ContractCleared(tier)) tier += 2;
            return tier;
        }
    }

    public bool ContractCleared(int tier) =>
        Contracts.Valid(tier) && ContractReceipts[Contracts.Index(tier)] >= 3;
    public bool ContractUnlocked(int tier) => Cleared == 3 && Contracts.Valid(tier)
        && (tier == Contracts.First || ContractCleared(tier - 2));
    public bool CanPlayContract(int tier) => ContractUnlocked(tier) && Realm == Contracts.Get(tier).Realm;
    public int ContractStep(int tier) =>
        Contracts.Valid(tier) ? ContractReceipts[Contracts.Index(tier)] % 3 : 0;

    // Each incomplete paid receipt chain is a real resumable checkpoint,
    // including rematches of earlier tiers. This is a read-only view of the
    // existing ledger, never a second set of quest or resume flags.
    internal int[] SavedContractCheckpoints()=>Enumerable.Range(0,Contracts.Count)
        .Select(i=>Contracts.First+2*i)
        .Where(tier=>ContractUnlocked(tier)&&ContractStep(tier)>0).ToArray();

    internal int ContractRemainingXp(int tier,int step)
    {
        int total=ContractXp(tier);
        return total-Math.Clamp(step,0,2)*((total+2)/5);
    }

    // The board can preview an upcoming tier before travel. At cap it offers cosmetics only.
    public int ContractXp(int tier)
    {
        if (!Contracts.Valid(tier) || tier == Contracts.Last || Level == LevelCap) return 0;
        int full = 40 * tier + 100;
        return ContractCleared(tier) ? full * 2 / 5 : full;
    }

    public bool BountyPaid(int tier) => Contracts.Valid(tier) && tier is >=60 and <100 &&
        (Bounties & (1 << ((tier-60)/2))) != 0;

    public string CreditContract(int tier, int step, bool clean = false, bool detour = false, int soloMs = 0)
    {
        if (!CanPlayContract(tier) || step != ContractStep(tier)) return "";

        int total = ContractXp(tier);
        // Repeats can have fractional fifths. Bank the exact remainder on the final wave.
        int advance = (total + 2) / 5;
        bool first = !ContractCleared(tier);
        int index = Contracts.Index(tier);
        ContractReceipts[index]++;
        var contract = Contracts.Get(tier);
        // Untouched is earned on a clean guardian wave, not only the
        // finale. The optional high-tier detour is also a guardian wave.
        bool earnedTitle = clean && !CleanGuardian &&
            Array.Exists(contract.Pack(step,1,detour),kind=>Contracts.Enemy(tier,kind).Guardian);
        if (earnedTitle) CleanGuardian = true;
        if (step < 2)
        {
            string checkpoint = $"Checkpoint {step + 1}/3";
            if (step == 1 && detour && tier is >=60 and <100 && !BountyPaid(tier))
            {
                Bounties |= 1 << ((tier-60)/2);
                checkpoint += " · Bounty +1 token";
            }
            if (earnedTitle) checkpoint += " · " + ContractTitle;
            return Reward(advance, 0, checkpoint);
        }


        string notice = $"{contract.Name} · +1 token";
        if (tier==100 && soloMs>0 && (ChampionBestMs==0 || soloMs<ChampionBestMs))
        {
            ChampionBestMs=soloMs;
            notice+=$" · Best {soloMs/1000f:0.00} s";
        }
        if (first && tier == Contracts.Last)
            notice += $" · All {Contracts.Count} contracts complete";
        if (first && tier == Contracts.First)
        {
            ContractBadge = 1;
            notice += " · Crossing bell";
        }
        if (earnedTitle) notice += " · " + ContractTitle;
        return Reward(total - 2 * advance, 0, notice);
    }

    public int ContractTokens(int realm)
    {
        if (realm is < 0 or > 2) return 0;
        int tokens = 0;
        for (int tier = Contracts.First; tier <= Contracts.Last; tier += 2)
            if (Contracts.Get(tier).Realm == realm)
                tokens += ContractReceipts[Contracts.Index(tier)] / 3 + (BountyPaid(tier)?1:0);
        for (int id = 2 + realm * 2; id < 4 + realm * 2; id++)
            if (OwnsBadge(id)) tokens -= 3;
        return tokens;
    }

    public bool OwnsBadge(int id) => id switch
    {
        0 => true,
        1 => ContractCleared(Contracts.First),
        >= 2 and <= 7 => (PurchasedBadges & (1 << id)) != 0,
        _ => false
    };

    public bool EquipBadge(int id)
    {
        if (!OwnsBadge(id))
        {
            if (id is < 2 or > 7 || ContractTokens((id - 2) / 2) < 3) return false;
            PurchasedBadges |= 1 << id;
        }
        ContractBadge = id;
        return true;
    }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (Cleared != 3 || ContractReceipts is not { Length: Contracts.Count })
            ContractReceipts = new int[Contracts.Count];

        bool unlocked = true, beatGuardian = false;
        for (int i = 0; i < Contracts.Count; i++)
        {
            // Put a generous upper bound on malformed counters before summing tokens.
            if (!unlocked || ContractReceipts[i] is < 0 or > 3_000_000) ContractReceipts[i] = 0;
            unlocked = ContractReceipts[i] >= 3;
            if (unlocked && !beatGuardian)
            {
                int tier = Contracts.First + 2 * i;
                beatGuardian = Array.Exists(Contracts.Get(tier).Wave(2), kind => Contracts.Enemy(tier, kind).Guardian);
            }
        }
        CleanGuardian &= beatGuardian;
        if (!ContractCleared(100) || ChampionBestMs<0) ChampionBestMs=0;
        int oldBounties=Bounties;
        Bounties=0;
        for(int tier=60;tier<100;tier+=2)
            if(ContractReceipts[Contracts.Index(tier)]>=2)
                Bounties |= oldBounties & (1 << ((tier-60)/2));
        int purchased = PurchasedBadges;
        PurchasedBadges = 0;
        for (int id = 2; id <= 7; id++)
            if ((purchased & (1 << id)) != 0 && ContractTokens((id - 2) / 2) >= 3)
                PurchasedBadges |= 1 << id;
        if (!OwnsBadge(ContractBadge)) ContractBadge = 0;
    }
}

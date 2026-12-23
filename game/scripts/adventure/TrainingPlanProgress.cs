using System;
using System.Text.Json.Serialization;

namespace Adventure;

// Persisted in saves and the party profile. Each group follows Discipline order.
public enum TrainingSignature { None, Breaker, Pursuit, Shelter, Flow, Anchor, Echo, Shatter, Vortex }

public readonly record struct TrainingPlan(Build Points, TrainingSignature Signature = TrainingSignature.None)
{
    public const int Limit = 20, Required = 8;
    public static TrainingSignature First(Discipline d) => (TrainingSignature)(1+(int)d);
    public static TrainingSignature Alternate(Discipline d) => (TrainingSignature)(5+(int)d);
    public bool Uses(Discipline d) => Signature == First(d) || Signature == Alternate(d);

    // Preserve the relative investment when helping at a lower contract level.
    // Award whole points first, then largest remainders in discipline order.
    public TrainingPlan AtLevel(int level)
    {
        int budget = Math.Max(0,level/2-3), spent = Points.Spent;
        var points = Points;
        if (spent > budget)
        {
            Span<int> scaled = stackalloc int[4];
            Span<int> remainders = stackalloc int[4];
            int spare = budget;
            for (int i=0;i<4;i++)
            {
                int weight = Points[(Discipline)i] * budget;
                scaled[i] = weight / spent;
                remainders[i] = weight % spent;
                spare -= scaled[i];
            }
            while (spare-- > 0)
            {
                int best = 0;
                for (int i=1;i<4;i++) if (remainders[i]>remainders[best]) best=i;
                scaled[best]++;
                remainders[best] = -1;
            }
            points = new(scaled[0],scaled[1],scaled[2],scaled[3]);
        }
        if (Signature == TrainingSignature.None) return new(points);
        var d = (Discipline)(((int)Signature - 1) % 4);
        return points[d] < Required || level < Journey.TrialLevel && Signature == Alternate(d)
            ? new(points) : new(points,Signature);
    }

    public TrainingPlan Adjust(Discipline d, int delta, int budget)
    {
        var points = Points.Adjust(d,delta,budget,Limit);
        return new(points, Uses(d) && points[d] < Required ? TrainingSignature.None : Signature);
    }

    public TrainingPlan Cycle(Discipline d, bool alternate)
    {
        if (Points[d] < Required) return this;
        return this with { Signature = !Uses(d) ? First(d) :
            Signature == First(d) && alternate ? Alternate(d) : TrainingSignature.None };
    }

    // Preview only the base chain and training effects. Like the offline planner,
    // exclude temporary buffs and the target's defensive actions.
    public static (int Hits,int Spare) Preview(TrainingStats stats,int hp,int power,int form,int style=0)
    {
        var flow = new CombatFlow();
        float time = 0;
        int Next()
        {
            var strike = flow.Strike(time,form,style:style);
            time += strike.Recovery;
            return Balance.Basic(power,form,flow,strike.PowerPercent);
        }
        int first = Next(), second = Next(), third = Next();
        int Hits(TrainingStats draft)
        {
            int a = draft.Damage(first,Discipline.Zanjutsu);
            int b = draft.Damage(second,Discipline.Zanjutsu);
            int c = draft.Damage(third,Discipline.Zanjutsu);
            int cycles = (hp - 1) / (a + b + c);
            int left = hp - cycles * (a + b + c);
            return 3 * cycles + (left <= a ? 1 : left <= a + b ? 2 : 3);
        }
        int hits = Hits(stats), spare = 0;
        for (int n=stats.Training.Zanjutsu-1; n>=0; n--)
        {
            if (Hits(stats with { Training = stats.Training with { Zanjutsu = n } }) != hits) break;
            spare++;
        }
        return (hits,spare);
    }
}

// Value-only menu snapshot; never added to the player's saved Journey.
public readonly record struct TrainingDraft(Build FocusA,Build FocusB,bool UseB,TrainingPlan PlanA,TrainingPlan PlanB);

public sealed partial class Journey
{
    public const int TrialLevel = 60, SignatureGoal = 5;
    [JsonInclude] public TrainingPlan TrainingA { get; private set; }
    [JsonInclude] public TrainingPlan TrainingB { get; private set; }
    [JsonInclude] private int[] SignatureTrials { get; set; } = new int[4];
    public int TrainingBudget => Awakened ? Math.Max(0, Level / 2 - 3) : 0;
    public TrainingPlan ActivePlan => UsingB ? TrainingB : TrainingA;
    public Build ActiveTraining => ActivePlan.Points;
    // Transient only. Keep XP requirements and both saved plans at full level.
    private int syncTier;
    public int CombatLevel => syncTier > 0 ? Math.Min(Level,syncTier) : Level;
    public void SyncContract(int tier) => syncTier = Cleared == 3 && Contracts.Valid(tier) ? tier : 0;
    public TrainingPlan CombatPlan => CombatLevel < Level ? ActivePlan.AtLevel(CombatLevel) : ActivePlan;
    public TrainingSignature ActiveSignature => CombatPlan.Signature;
    public int TrainingAvailable => TrainingBudget - ActiveTraining.Spent;
    public int SignatureCount(Discipline d) => SignatureTrials[(int)d];
    public bool AlternateUnlocked(Discipline d) => SignatureCount(d) == SignatureGoal;

    // Trial eligibility intentionally uses the equipped saved plan, not
    // a menu draft or its temporary contract-level projection.
    internal bool CanTrainSignature(Discipline d) => Enum.IsDefined(d) && Level >= TrialLevel &&
        ActiveTraining[d] >= TrainingPlan.Required && !AlternateUnlocked(d);

    internal string SignatureTrialCaption(Discipline d, TrainingPlan draft)
    {
        if (AlternateUnlocked(d))
            return draft.Points[d] < TrainingPlan.Required ? "Learned · needs 8" :
                draft.Signature == TrainingPlan.Alternate(d) ? "Selected" : TrainingPlan.Alternate(d)+" ready";
        if (Level < TrialLevel) return "Trial at Lv "+TrialLevel;
        string progress = $" · {SignatureCount(d)}/{SignatureGoal}";
        if (!CanTrainSignature(d))
            return (draft.Points[d] >= TrainingPlan.Required ? "Equip draft" : "Invest 8") + progress;
        string action = d switch
        {
            Discipline.Zanjutsu => "Ground finish",
            Discipline.Hoho => "Air finish",
            Discipline.Hakuda => "Counters",
            _ => "Linked arts"
        };
        return action + progress;
    }

    // Count once per confirmed action. Practice, misses and extra sweep targets don't qualify.
    public Gain RecordSignatureTrial(Discipline d, bool finisher, bool linked, bool live)
    {
        if (IsDraftRehearsal || !live || !CanTrainSignature(d)) return default;
        bool qualifies = d switch
        {
            Discipline.Zanjutsu or Discipline.Hoho => finisher,
            Discipline.Hakuda => true, // confirmed counter only
            Discipline.Arts => linked,
            _ => false
        };
        if (!qualifies) return default;
        SignatureTrials[(int)d]++;
        return new(true, AlternateUnlocked(d)
            ? $"{TrainingPlan.Alternate(d)} unlocked   ·   B to equip"
            : $"{d} trial   ·   {SignatureCount(d)}/{SignatureGoal}");
    }

    bool SignatureValid(TrainingPlan plan)
    {
        if (!Enum.IsDefined(plan.Signature)) return false;
        if (plan.Signature == TrainingSignature.None) return true;
        var d = (Discipline)(((int)plan.Signature - 1) % 4);
        return plan.Points[d] >= TrainingPlan.Required &&
            (plan.Signature == TrainingPlan.First(d) || AlternateUnlocked(d));
    }

    bool ValidPlan(TrainingPlan plan) => plan.Points.Valid(TrainingBudget,TrainingPlan.Limit) && SignatureValid(plan);

    public bool EquipPlans(Build focusA, Build focusB, bool useB, TrainingPlan a, TrainingPlan b)
    {
        if (!ValidPlan(a) || !ValidPlan(b) || !Equip(focusA,focusB,useB)) return false;
        (TrainingA,TrainingB) = (a,b);
        return true;
    }

    void ValidateTrainingPlans()
    {
        if (!Awakened || Level < TrialLevel || SignatureTrials is not { Length: 4 })
            SignatureTrials = new int[4];
        for (int i = 0; i < SignatureTrials.Length; i++)
            if (SignatureTrials[i] is < 0 or > SignatureGoal) SignatureTrials[i] = 0;
        TrainingPlan Repair(TrainingPlan plan)
        {
            if (!plan.Points.Valid(TrainingBudget,TrainingPlan.Limit)) return default;
            return SignatureValid(plan) ? plan : new(plan.Points);
        }
        TrainingA = Repair(TrainingA);
        TrainingB = Repair(TrainingB);
    }
}

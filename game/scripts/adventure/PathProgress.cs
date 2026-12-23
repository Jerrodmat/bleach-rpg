using System.Text;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Store catalog keys. A translation, display-name change or different list order
    // must never change the player's goal or grant a second first-clear reward.
    [JsonInclude] private string? SchoolGoal { get; set; }
    [JsonInclude] internal bool StoryFirst { get; private set; }
    internal void ToggleStoryFirst()=>StoryFirst=!StoryFirst;
    internal bool FollowForms=>!StoryFirst || SharedTask is PartyTask.Release or PartyTask.Master or PartyTask.Finished;
    [JsonInclude] private HashSet<string> ProvenSchools { get; set; } = [];

    internal School? PinnedSchool => SchoolGoal == null ? null : Array.Find(Schools,s=>s.Name==SchoolGoal);
    internal int PinIndex => SchoolGoal==null ? -1 : Array.FindIndex(Schools,s=>s.Name==SchoolGoal);
    internal bool PinSchool(int index)
    {
        if(index == -1){ SchoolGoal=null; return true; }
        if(School.Find(Route,index) is not {} school || index==SchoolIndex)return false;
        SchoolGoal=school.Name;
        return true;
    }

    internal void CheckSchoolHistory()
    {
        if(PinnedSchool==null || SchoolGoal==SelectedSchool) SchoolGoal=null;
        ProvenSchools ??= [];
        ProvenSchools.IntersectWith(Schools.Select(s=>s.Name));
    }

    internal bool Proven(School school) => ProvenSchools.Contains(school.Name);
    internal const int ProofXp=30, ProofCoins=10;
    internal string ProveSchool(School school, int move, int bonus)
    {
        if(OpeningActive || IsTestRun || move!=12 || bonus!=school.Bonus ||
            school!=ActiveSchool || !ProvenSchools.Add(school.Name))return "";
        int before=Coins;
        return WithFightCoins(before,Reward(ProofXp,ProofCoins,$"{school.Title} mastered"));
    }

    internal static string ArsenalTitle(int route) => route switch
    {
        1 => "Zanpakutō", 2 => "Bow schools", 3 => "Hollow schools", 4 => "Fullbring schools", _ => "Resurrecciones"
    };

    internal string FirstRelease => Route switch
    {
        1=>"Shikai", 2=>"Reishi Storm", 3=>"Ravenous Instinct", 4=>"Fullbring", _=>"Resurrección"
    };
    // Always drawn from the first tier. Highlight three different ways to
    // play before presenting the whole collection, which can run to 69 entries.
    internal int[] FirstSchools => Route switch
    {
        1=>[1,2,4], 2=>[0,2,5], 3=>[0,2,3], 4=>[3,4,5], _=>[0,3,11]
    };

    internal static string PlayStyle(Pattern pattern)=>pattern switch
    {
        Pattern.Weave=>"Chain arts", Pattern.Barrage=>"Keep distance", Pattern.Duel=>"Close combat",
        Pattern.Ambush=>"Hit and run", Pattern.Pursuit=>"Air combos", Pattern.Blitz=>"Fast burst",
        Pattern.Trap=>"Delayed strike", Pattern.Echo=>"Focus one foe", _=>"Precision"
    };
    internal static string GuardianAt(int index) => Hunts[index].Boss;
    internal int SchoolsAt(int gate) => Schools.Count(s=>s.Gate==gate && s.Name is not ("Broken Glove" or "Black Antlers"));
    internal string SchoolRequirement(School s)=>GoalPlan(s).Compact;

    // Compare unaccented names, attack names and alternate titles, including macrons.
    static string SearchKey(string text)
    {
        var key=new StringBuilder();
        foreach(char c in text.Normalize(NormalizationForm.FormD))
            if(char.IsLetterOrDigit(c))key.Append(char.ToLowerInvariant(c));
        return key.ToString();
    }

    internal int[] FindSchools(string query,Discipline? stat,bool ready)
    {
        string term=SearchKey(query);
        return Enumerable.Range(0,Schools.Length).Where(i=>{
            var s=Schools[i];
            return (!ready || CanStudy(s)) && (!stat.HasValue || s.Stat==stat)
                && (term.Length==0 || SearchKey($"{s.Title} {s.AdvancedTitle} {s.Source} {s.Name} {s.Starter.Name} {s.Finale.Name} {s.Motif} {s.Pattern}").Contains(term));
        }).OrderBy(i=>Schools[i].Gate).ToArray();
    }

    internal string Stakes => (Route,StoryChapter) switch
    {
        (_,StoryLength) => "The crossings are safe. Test your strongest build on a hunt contract.",
        (1,<=2) => "One cadet is missing. Find her name before the last bell.",
        (1,3) => "Shino will burn Miki’s class register. Get it out tonight.",
        (1,_) => "The Choir holds the missing children. Call them home.",
        (2,<=2) => "Iori’s father vanished. His thread still tugs at the school.",
        (2,3) => "Cut the wrong thread and a whole street loses its way home.",
        (2,_) => "Guide the families home before cutting the last knot.",
        (3,<=2) => "You always saved half a meal. Find who you were feeding.",
        (3,3) => "Shino has your six cubs in cages. Bring the pack together.",
        (3,_) => "Five cubs got out. Maw is still trapped in the Choir.",
        (4,<=2) => "Your sister is trapped on a train. Find her platform.",
        (4,3) => "Only the dead can leave Neri’s train. Find another way off.",
        (4,_) => "Neri can see the platform. Silence the Choir and pull her out.",
        (5,<=2) => "Someone is scraping your name off a tooth. Find out why.",
        (5,3) => "Two souls share your name. Give the other one a voice.",
        (5,_) => "Free the other soul from the Choir so it can choose a name.",
        _ => "Find out why the crossing bell fell silent."
    };

    internal string NextReward => OpeningActive ? Opening switch
    {
        OpeningStep.Briefing => "First hunt   ·   45 XP + 5 coins",
        OpeningStep.Hunt => "45 XP + 5 coins   ·   Recover the "+OpeningRelic,
        OpeningStep.Echo => "Choose a story perk"+(!Awakened?" and awaken":""),
        OpeningStep.Ambush => "70 XP + 15 coins   ·   "+(Route==1?"Shikai exam":"Crossing"),
        _ when AcademySpar || AcademyLesson => $"Shikai   ·   {SchoolsAt(0)} blades at graduation",
        _ => "Karakura   ·   25 XP + 5 coins"
    } : SharedTask switch
    {
        PartyTask.Read => $"Chapter {StoryChapter+1}   ·   {GiftAt(StoryChapter).Xp} XP + {GiftAt(StoryChapter).Coins} coins",
        PartyTask.Release when Route==5 && !OriginComplete => "35 XP   ·   Vela’s commission",
        PartyTask.Release => $"{FirstRelease}   ·   {SchoolsAt(0)} schools",
        PartyTask.Aya or PartyTask.Ren => "Return the keepsake   ·   50 XP + 25 coins",
        PartyTask.Investigate => $"25 XP   ·   Open the hunt for {BossName}",
        PartyTask.Hunt => $"{HuntXp} XP per hunt   ·   Draw out {BossName}",
        PartyTask.Guardian => Cleared<2 ? $"Open {RealmLabel(Cleared+1)}   ·   {SchoolsAt(Cleared+1)} schools" : "Restore the bells   ·   Final chapter",
        PartyTask.Master or PartyTask.Platform or PartyTask.Patrol => $"Advance toward chapter {StoryChapter+1}",
        PartyTask.Awaken or PartyTask.Drills => "Awaken   ·   Learn two core arts",
        PartyTask.Travel when Cleared<3 => "Next guardian   ·   "+GuardianAt(Cleared),
        _ => "Win contracts for XP and coins"
    };

    internal string LevelReward
    {
        get
        {
            if(Level>=LevelCap)return "Maximum level   ·   Improve your arts through combat";
            int next=Level+1;
            string extra=next<=FocusCap ? " + 1 focus" : next%2==0 && Awakened ? " + 1 training point" : "";
            if(Awakened && next is 4 or 6)extra+=" + "+Skill(next==4?3:4);
            return $"Lv {next}    +12 HP + 2 power{extra}";
        }
    }

    internal string FocusPerk(Discipline d) => d switch
    {
        Discipline.Zanjutsu=>"Finishers refresh "+Skill(1),
        Discipline.Hoho=>"Perfect dodges reset your dash",
        Discipline.Hakuda=>$"Counters heal {Stats.CounterHealAmount} HP",
        _=>"Linked arts halve their cooldown"
    };

    internal bool ShiftFocus(Discipline d,int delta)
    {
        if(delta is not (-1 or 1) || !Enum.IsDefined(d))return false;
        var next=ActiveBuild.Adjust(d,delta,Focus);
        return next!=ActiveBuild && (UsingB ? Equip(BuildA,next,true) : Equip(next,BuildB,false));
    }

    // A real build draft is a deep, in-memory copy of this legal character,
    // not the school catalogue's artificially level-6 preview. Both sets are
    // validated through the same EquipPlans authority on the copy alone.
    internal bool IsDraftRehearsal {get;private set;}
    internal Journey? RehearseDraft(TrainingDraft draft)
    {
        if(IsTestRun||OpeningActive||!Awakened||!ReleaseUnlocked||ActiveSchool==null||CombatLevel!=Level)return null;
        var copy=ValidateSave(System.Text.Json.JsonSerializer.Deserialize<Journey>(
            System.Text.Json.JsonSerializer.Serialize(this,SaveOptions),SaveOptions));
        if(copy==null||copy.ActiveSchool==null||!copy.EquipPlans(draft.FocusA,draft.FocusB,draft.UseB,draft.PlanA,draft.PlanB))return null;
        copy.IsTestRun=true;
        copy.IsDraftRehearsal=true;
        return copy;
    }

    // Rehearsals run in a separate world with a fresh, unsaveable character.
    // Copy hotkeys by value. Missing or removed moves are filled in the
    // rehearsal only, so it's always possible to try both parts of the pair.
    internal Journey Rehearsal(int index)
    {
        if(School.Find(Route,index) is not {} school)throw new ArgumentOutOfRangeException(nameof(index));
        var demo=new Journey{
            IsTestRun=true, Route=Route, Level=6, Realm=1, Awakened=true, Training=TrialGoal,
            OriginStep=Origins[Route].Length, Cleared=3, Pages=StoryLength,
            BellflowerRank=3, BladeQuestStarted=true, BladeProofs=7, BladePact=true,
            SurveyRank=2, Remembered=AllBeasts, Hotbar=(int[])Hotbar.Clone()
        };
        demo.MigrateArrancar();
        demo.Equip(default(Build).Adjust(school.Stat,2,demo.Focus),default,false);
        if(!demo.Study(index))throw new InvalidOperationException(school.Name);
        return demo;
    }
}

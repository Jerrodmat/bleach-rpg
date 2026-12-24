using System;
using System.Text.Json.Serialization;

namespace Adventure;

// The set stores stable catalog keys and player choices, never derived power,
// cooldowns, release charge, progression receipts, or an extra equipped item.
// Null is the legacy/ordinary kit: leave the current origin selection alone.
// Only explicitly recorded equipment travels with a kit, never earned proof.
internal sealed record OriginEquipment(int Route,int Selection);
internal sealed record BattleSet(int Route, Build Focus, TrainingPlan Training,
    string? SchoolKey, string? TechniqueKey, Talent Talent, int Trophy,
    int[] Bar, OriginEquipment? OriginGear=null);

public sealed partial class Journey
{
    internal const int BattleSetCount=3;
    [JsonInclude] private BattleSet?[] BattleSets { get; set; }=new BattleSet?[BattleSetCount];

    internal bool CanManageBattleSets=>Awakened && ReleaseUnlocked && !OpeningActive && !IsTestRun;

    internal BattleSet? SavedBattleSet(int slot)=>BattleSets is {Length:BattleSetCount} &&
        (uint)slot<BattleSetCount ? BattleSets[slot] : null;

    internal OriginEquipment? CurrentOriginGear()=>!Awakened?null:Route switch{
        2=>new(2,(int)CurrentSchrift),
        3=>new(3,EquippedBits),
        4=>new(4,(int)Treasure),
        5 when ResurreccionUnlocked=>new(5,(int)Aspect),
        _=>null};

    internal bool CanCaptureOriginGear=>CurrentOriginGear() is {} gear&&ValidOriginGear(gear);

    bool ValidOriginGear(OriginEquipment? gear)
    {
        if(gear==null)return true;
        if(!Awakened||gear.Route!=Route)return false;
        int choice=gear.Selection;
        return Route switch{
            2=>Enum.IsDefined((Schrift)choice)&&SchriftCount((Schrift)choice)==SchriftBook.Goal,
            3=>choice>=0&&choice<(1<<MutationCount)&&System.Numerics.BitOperations.PopCount((uint)choice)<=MutationSlots,
            4=>Fullbringer&&Enum.IsDefined((Keepsake)choice),
            5=>ResurreccionUnlocked&&Enum.IsDefined((ArrancarAspect)choice),
            _=>false};
    }

    void RestoreOriginGear(OriginEquipment gear)
    {
        // Only reached after the complete kit and the existing equip gates
        // have passed. Setting the validated mutation mask atomically avoids
        // the intermediate slot-limit conflict of toggling a full loadout.
        switch(Route){
            case 2:EquipSchrift((Schrift)gear.Selection);break;
            case 3:MutationBits=gear.Selection;break;
            case 4:EquipKeepsake((Keepsake)gear.Selection);break;
            case 5:EquipAspect((ArrancarAspect)gear.Selection);break;
        }
    }

    internal string OriginGearCaption(OriginEquipment gear)=>gear.Route switch{
        2=>SchriftBook.Title((Schrift)gear.Selection),
        3=>gear.Selection==0?"No mutations":string.Join(", ",Enum.GetValues<HollowMutation>()
            .Where(m=>(gear.Selection&(1<<(int)m))!=0)),
        4=>$"{KeepsakeName((Keepsake)gear.Selection)} · current attunement {Attunement((Keepsake)gear.Selection)}/{AttunementGoal}",
        5=>AspectName((ArrancarAspect)gear.Selection),
        _=>""};

    internal BattleSet CurrentBattleSet(bool includeOriginGear=false)=>new(Route,ActiveBuild,ActivePlan,ActiveSchool?.Name,
        ActiveDiscipline?.Name,ActiveTalent,Trophy.Id,EquippedSkills(),includeOriginGear?CurrentOriginGear():null);

    // Compare the actual stored choices rather than record identity or the
    // int[] reference. Only an explicit saved equipment selection is
    // compared; origin mastery, progress and trophy rank always remain shared.
    internal static string[] BattleSetChanges(BattleSet current,BattleSet saved)
    {
        var changes=new List<string>();
        if(current.Focus!=saved.Focus)changes.Add("Focus");
        if(current.Training!=saved.Training)changes.Add("Training & signature");
        if(current.SchoolKey!=saved.SchoolKey)changes.Add("Release school");
        if(current.TechniqueKey!=saved.TechniqueKey)changes.Add("Race technique");
        if(current.Talent!=saved.Talent)changes.Add("Passive");
        if(current.Trophy!=saved.Trophy)changes.Add("Trophy");
        if(saved.OriginGear!=null&&current.OriginGear!=saved.OriginGear)changes.Add("Origin equipment");
        if(!current.Bar.SequenceEqual(saved.Bar))
        {
            int slots=current.Bar.Zip(saved.Bar,(a,b)=>a!=b).Count(changed=>changed)+
                Math.Abs(current.Bar.Length-saved.Bar.Length);
            changes.Add($"Hotbar ({slots} {(slots==1?"slot":"slots")})");
        }
        return changes.ToArray();
    }

    internal School? SetSchool(BattleSet set)=>set.SchoolKey==null?null:
        Array.Find(Schools,s=>s.Name==set.SchoolKey);
    internal DisciplineArt? SetTechnique(BattleSet set)=>set.TechniqueKey==null?null:
        Array.Find(Disciplines,d=>d.Name==set.TechniqueKey);

    bool ValidBattleSet(BattleSet? set,bool requireAvailableTalent=true)
    {
        if(set==null || !CanManageBattleSets || set.Route!=Route ||
            !set.Focus.Valid(Focus) || !ValidPlan(set.Training) ||
            !(HasTalent(set.Talent)||!requireAvailableTalent&&
                (OwnsTrainingFolio(set.Talent)||OathRole.For(set.Talent)?.Earned(this)==true)) || !ValidOriginGear(set.OriginGear) || set.Trophy is <0 or >3 ||
            set.Trophy!=0 && TrophyRank(set.Trophy-1)==0 ||
            set.Bar is not {Length:BarSize})return false;
        if(set.SchoolKey!=null && (SetSchool(set) is not {} school || !CanStudy(school)))return false;
        if(set.TechniqueKey!=null && (SetTechnique(set) is not {} art || !art.Learned(this)))return false;

        int present=0;
        foreach(int id in set.Bar)
        {
            if(id==0)continue;
            // Core placeholders for locked Lv4/6 arts are legal in the normal bar.
            // Slot 14 belongs to the preset's technique rather than today's one.
            if(id is <1 or >SkillCount || (present&(1<<id))!=0 ||
                id==14 && set.TechniqueKey==null || id is >4 and <14 && !LearnedSkill(id))
                return false;
            present|=1<<id;
        }
        return true;
    }

    internal bool BattleSetAvailable(int slot)=>ValidBattleSet(SavedBattleSet(slot));

    internal bool StoreBattleSet(int slot,bool includeOriginGear=false)
    {
        if((uint)slot>=BattleSetCount || !CanManageBattleSets||includeOriginGear&&!CanCaptureOriginGear)return false;
        var set=CurrentBattleSet(includeOriginGear);
        if(!ValidBattleSet(set))return false;
        if(BattleSets is not {Length:BattleSetCount})BattleSets=new BattleSet?[BattleSetCount];
        BattleSets[slot]=set;
        return true;
    }

    // All gates and both build budgets are checked before mutating any active
    // selection. The chosen destination is explicit; never overwrite the other
    // A/B draft or grant a missing school/technique/talent/trophy.
    internal bool EquipBattleSet(int slot,bool useB)
    {
        var set=SavedBattleSet(slot);
        if(!ValidBattleSet(set))return false;
        var value=set!;
        var fa=useB?BuildA:value.Focus;var fb=useB?value.Focus:BuildB;
        var pa=useB?TrainingA:value.Training;var pb=useB?value.Training:TrainingB;
        if(!EquipPlans(fa,fb,useB,pa,pb))return false;
        // Reuse the same gate/side-effect of the regular release picker.
        Study(value.SchoolKey==null?-1:Array.FindIndex(Schools,s=>s.Name==value.SchoolKey));
        if(value.TechniqueKey==null)SelectedTechnique=null;
        else ChooseDiscipline(Array.FindIndex(Disciplines,d=>d.Name==value.TechniqueKey));
        EquipTalent(value.Talent);
        EquipTrophy(value.Trophy);
        if(value.OriginGear is {} gear)RestoreOriginGear(gear);
        Hotbar=(int[])value.Bar.Clone();
        // Restore the exact saved assignment. New abilities still exist in F1;
        // do not auto-insert them into a deliberately empty saved position.
        SeenSkills=0;
        for(int id=1;id<=SkillCount;id++)
            if(LearnedSkill(id))SeenSkills|=1<<id;
        return true;
    }

    // Rehearse the exact legal selection on a separate, unsaveable copy
    // before touching either parent build, origin item, or hotbar. An
    // ordinary saved set intentionally retains the current shared gear.
    internal Journey? RehearseBattleSet(int slot)
    {
        if(!CanManageBattleSets||CombatLevel!=Level||!BattleSetAvailable(slot)||
            SavedBattleSet(slot) is not {SchoolKey:not null})return null;
        var copy=ValidateSave(System.Text.Json.JsonSerializer.Deserialize<Journey>(
            System.Text.Json.JsonSerializer.Serialize(this,SaveOptions),SaveOptions));
        if(copy==null||!copy.EquipBattleSet(slot,UsingB)||copy.ActiveSchool==null)return null;
        copy.IsTestRun=true;
        copy.IsDraftRehearsal=true; // same frozen mastery / reward rules as the real build draft
        return copy;
    }

    internal void ValidateBattleSets()
    {
        if(BattleSets is not {Length:BattleSetCount})
            BattleSets=new BattleSet?[BattleSetCount];
        for(int i=0;i<BattleSets.Length;i++)
            // An earned opt-in passive is a valid recorded selection
            // even while its feature is disabled. Keep the receipt/preset;
            // normal availability and equip still require the feature.
            if(!ValidBattleSet(BattleSets[i],requireAvailableTalent:false))BattleSets[i]=null;
    }
}

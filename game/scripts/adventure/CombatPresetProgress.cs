using System;
using System.Text.Json.Serialization;

namespace Adventure;

// The set stores stable catalog keys and player choices, never derived power,
// cooldowns, release charge, progression receipts, or an extra equipped item.
internal sealed record BattleSet(int Route, Build Focus, TrainingPlan Training,
    string? SchoolKey, string? TechniqueKey, Talent Talent, int Trophy,
    int[] Bar);

public sealed partial class Journey
{
    internal const int BattleSetCount=3;
    [JsonInclude] private BattleSet?[] BattleSets { get; set; }=new BattleSet?[BattleSetCount];

    internal bool CanManageBattleSets=>Awakened && ReleaseUnlocked && !OpeningActive && !IsTestRun;

    internal BattleSet? SavedBattleSet(int slot)=>BattleSets is {Length:BattleSetCount} &&
        (uint)slot<BattleSetCount ? BattleSets[slot] : null;

    internal BattleSet CurrentBattleSet()=>new(Route,ActiveBuild,ActivePlan,ActiveSchool?.Name,
        ActiveDiscipline?.Name,ActiveTalent,Trophy.Id,EquippedSkills());

    // Compare the actual stored choices rather than record identity or the
    // int[] reference. Origin mastery, progression and dynamic trophy rank
    // are deliberately not part of the existing saved kit.
    internal static string[] BattleSetChanges(BattleSet current,BattleSet saved)
    {
        var changes=new List<string>();
        if(current.Focus!=saved.Focus)changes.Add("Focus");
        if(current.Training!=saved.Training)changes.Add("Training & signature");
        if(current.SchoolKey!=saved.SchoolKey)changes.Add("Release school");
        if(current.TechniqueKey!=saved.TechniqueKey)changes.Add("Race technique");
        if(current.Talent!=saved.Talent)changes.Add("Passive");
        if(current.Trophy!=saved.Trophy)changes.Add("Trophy");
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

    bool ValidBattleSet(BattleSet? set)
    {
        if(set==null || !CanManageBattleSets || set.Route!=Route ||
            !set.Focus.Valid(Focus) || !ValidPlan(set.Training) ||
            !HasTalent(set.Talent) || set.Trophy is <0 or >3 ||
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

    internal bool StoreBattleSet(int slot)
    {
        if((uint)slot>=BattleSetCount || !CanManageBattleSets)return false;
        var set=CurrentBattleSet();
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
        Hotbar=(int[])value.Bar.Clone();
        // Restore the exact saved assignment. New abilities still exist in F1;
        // do not auto-insert them into a deliberately empty saved position.
        SeenSkills=0;
        for(int id=1;id<=SkillCount;id++)
            if(LearnedSkill(id))SeenSkills|=1<<id;
        return true;
    }

    internal void ValidateBattleSets()
    {
        if(BattleSets is not {Length:BattleSetCount})
            BattleSets=new BattleSet?[BattleSetCount];
        for(int i=0;i<BattleSets.Length;i++)
            if(!ValidBattleSet(BattleSets[i]))BattleSets[i]=null;
    }
}

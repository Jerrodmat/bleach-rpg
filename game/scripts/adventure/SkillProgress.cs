using System;
using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    public const int BarSize = 10, SkillCount = 14;
    [JsonInclude] private int[] Hotbar { get; set; } = [1,2,3,4,0,0,0,0,0,0];
    [JsonInclude] private int SeenSkills { get; set; }

    public bool LearnedSkill(int id) => id switch
    {
        >= 1 and <= 4 => Unlocked(id),
        >= 5 and <= 10 => FoundRoost(id-5),
        11 => Awakened,
        12 => ReleaseUnlocked,
        13 => Cleared > 0,
        14 => ActiveDiscipline!=null,
        _ => false
    };

    // Slots are positions. Cooldowns, unlocks, mastery and saves refer to stable move IDs.
    // A new move fills a free slot once. Later player removals must survive a reload.
    private void UpdateBar()
    {
        if (Hotbar is not {Length: BarSize}) ResetBar();
        int present = 0;
        for (int i=0; i<BarSize; i++)
        {
            int id=Hotbar[i];
            if (id is <1 or >SkillCount || (id>4 && !LearnedSkill(id)) || (present & 1<<id)!=0)
                Hotbar[i]=0;
            else present |= 1<<id;
        }
        int learned = 0;
        for (int id=1; id<=SkillCount; id++)
        {
            if (!LearnedSkill(id)) continue;
            int bit=1<<id;
            learned |= bit;
            if (((SeenSkills | present) & bit)!=0) continue;
            int index=Array.IndexOf(Hotbar,0);
            if (index>=0) Hotbar[index]=id;
        }
        SeenSkills=learned;
    }

    public int[] EquippedSkills()
    {
        UpdateBar();
        return (int[])Hotbar.Clone();
    }

    public static string KeyLabel(int index) => ((index+1)%BarSize).ToString();
    public string KeyForArt(int id)
    {
        UpdateBar();
        int index=id>0 ? Array.IndexOf(Hotbar,id) : -1;
        return index<0 ? "Equip via F1" : KeyLabel(index);
    }

    public bool BindSkill(int index, int id)
    {
        if ((uint)index>=BarSize || (id!=0 && !LearnedSkill(id))) return false;
        UpdateBar();
        if (Hotbar[index]==id) return false;
        int other=id==0 ? -1 : Array.IndexOf(Hotbar,id);
        if (other>=0) Hotbar[other]=Hotbar[index];
        Hotbar[index]=id;
        return true;
    }

    public void ResetBar()
    {
        Hotbar=[1,2,3,4,0,0,0,0,0,0];
        SeenSkills=0;
    }

    string BoundHint(string hint) => hint.StartsWith("1 ·") || hint.StartsWith("2 ·")
        ? KeyForArt(hint[0]-'0') + hint[1..] : hint;
}

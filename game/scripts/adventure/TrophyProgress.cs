using System;
using System.Text.Json.Serialization;

namespace Adventure;

// One equipped trophy per origin. Zero is an empty slot on old saves.
internal readonly record struct BossTrophy(int Id,int Rank)
{
    public bool Valid => Id==0 ? Rank==0 : Id is >=1 and <=3 && Rank is >=1 and <=5;
    public string Name => Id switch
    {
        1 => "Cracked Clapper", 2 => "Warden’s Knot", 3 => "Singing Fang", _ => "None"
    };
    int Percent => Rank*(Id switch { 1=>6, 2=>10, 3=>3, _=>0 });
    public string Effect => Id switch
    {
        1 => $"+{Percent}% finisher damage",
        2 => $"+{Percent}% counter damage",
        3 => $"+{Percent}% art damage",
        _ => ""
    };

    // Apply after the host validates the strike, before a shield or HP gate.
    public int Damage(int amount,int slot,int step,bool counter)
    {
        bool match=Id switch
        {
            1 => slot==0 && !counter && step==3,
            2 => slot==0 && counter,
            3 => slot>0,
            _ => false
        };
        return match && Valid ? (amount*(100+Percent)+50)/100 : amount;
    }
}

public sealed partial class Journey
{
    [JsonInclude] private int[] DreadWins { get; set; }=new int[3];
    [JsonInclude] private int TrophySlot { get; set; }
    // Derive the first two ranks from existing clears, including older saves.
    internal int TrophyRank(int realm) => (RaidFlags & (1<<realm))!=0
        ? 2+DreadWins[realm] : Cleared>realm ? 1 : 0;
    internal BossTrophy Trophy => TrophySlot==0 ? default : new(TrophySlot,TrophyRank(TrophySlot-1));
    // This is a derived display list, not a new inventory, save field or
    // reward. Existing clears and raid flags remain the only source.
    internal BossTrophy[] OwnedTrophies()=>Enumerable.Range(1,3)
        .Select(id=>new BossTrophy(id,TrophyRank(id-1)))
        .Where(item=>item.Rank>0).ToArray();

    internal string TrophyNotice
    {
        get
        {
            var item=new BossTrophy(Realm+1,TrophyRank(Realm));
            return $"{item.Name} {item.Rank}/5 · {item.Effect} · "+
                (Trophy.Id==item.Id?"Equipped upgrade":"J · Boss trophies");
        }
    }

    internal bool EquipTrophy(int id)
    {
        if(id is <0 or >3 || id!=0 && TrophyRank(id-1)==0)return false;
        TrophySlot=id;
        return true;
    }

    void ValidateTrophies()
    {
        RaidFlags=Awakened?RaidFlags & 7:0;
        if(DreadWins is not {Length:3})DreadWins=new int[3];
        for(int i=0;i<3;i++)
            if((RaidFlags & (1<<i))==0 || DreadWins[i] is <0 or >3)DreadWins[i]=0;
        if(!EquipTrophy(TrophySlot))TrophySlot=0;
    }
}

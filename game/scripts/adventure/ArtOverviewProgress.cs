namespace Adventure;

// Read the four labels already resolved by ArtsBook. A fresh KeyForArt or
// EquippedSkills call would run UpdateBar, including its one-time auto-fill.
internal sealed record ArtOverview(int Earned,int Learned,int Bound,int Closest,string Next,ArtEffectRow[] Rows)
{
    internal static ArtOverview Read(Journey j,IReadOnlyList<string> keys)
    {
        bool LearnedArt(int id)=>j.Awakened&&j.Unlocked(id);
        bool Equipped(int id)=>LearnedArt(id)&&keys[id-1]!="Equip via F1";
        int earned=0,learned=0,bound=0,closest=0,least=int.MaxValue;
        var rows=new ArtEffectRow[8];
        for(int id=1;id<=4;id++)
        {
            if(LearnedArt(id))learned++;
            if(Equipped(id))bound++;
            int rank=j.ArtRank(id),uses=j.ArtUses(id);
            earned+=rank;
            for(int tier=1;tier<=2;tier++)
            {
                int left=(tier==1?Journey.ArtTrained:Journey.ArtMastered)-uses;
                if(Equipped(id)&&tier==rank+1&&left<least){closest=id;least=left;}
                var perk=j.PreviewPerk(id,tier);
                int target=perk.Slot;
                string link=target==0?"":!LearnedArt(target)?"Locked":
                    Equipped(target)?"Key "+keys[target-1]:"Unbound";
                string state=!LearnedArt(id)?"Locked":rank>=tier?"Earned":left+" left";
                rows[(id-1)*2+tier-1]=new(id,tier,rank>=tier,state,perk.Describe(j.Route),target,link);
            }
        }
        string next=closest>0?
            $"Next on your bar   ·   {j.Skill(closest)} [{keys[closest-1]}]   ·   {least} more "+(least==1?"cast":"casts"):
            bound==0?"Choose an art on the left, then press F1 to bind it.":
            bound<learned?"Equipped arts mastered. Try an unbound art next.":
            learned<4?"Equipped arts mastered. Check the next unlock in Details.":"All four arts mastered.";
        return new(earned,learned,bound,closest,next,rows);
    }
}

internal sealed record ArtEffectRow(int Id,int Tier,bool Earned,string State,string Effect,int Target,string Link);

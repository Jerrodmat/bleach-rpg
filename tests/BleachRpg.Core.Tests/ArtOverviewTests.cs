using Adventure;
using Xunit;

public sealed class ArtOverviewTests
{
    static Journey Character(int route,int level=6)
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            File.WriteAllText(file,"{\"Route\":"+route+",\"Level\":"+level+",\"Training\":3,\"Awakened\":true,\"OriginStep\":3,\"Pages\":1}");
            var j=Journey.Load(file);
            Assert.Equal(route,j.Route);Assert.True(j.Awakened);
            return j;
        }
        finally{if(File.Exists(file))File.Delete(file);}
    }

    static string[] Labels(Journey j)=>Enumerable.Range(1,4).Select(i=>j.Unlocked(i)?j.KeyForArt(i):"—").ToArray();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EveryEffectUsesActualTargetAndBothEarnedRanks(int route)
    {
        var j=Character(route);var labels=Labels(j);
        var initial=ArtOverview.Read(j,labels);
        Assert.Equal((0,4,4,1),(initial.Earned,initial.Learned,initial.Bound,initial.Closest));
        for(int id=1;id<=4;id++)
        for(int cast=0;cast<Journey.ArtMastered;cast++)Assert.True(j.RecordArt(id));
        var view=ArtOverview.Read(j,labels);
        Assert.Equal((8,4,4,0),(view.Earned,view.Learned,view.Bound,view.Closest));
        Assert.Equal(8,view.Rows.Length);
        foreach(var row in view.Rows)
        {
            var p=j.PreviewPerk(row.Id,row.Tier);
            Assert.Equal(p.Slot,row.Target);
            Assert.Equal(p.Describe(route),row.Effect);
            Assert.Equal(p.Slot==0?"":"Key "+p.Slot,row.Link);
            Assert.True(row.Earned);Assert.Equal("Earned",row.State);
        }
    }

    [Fact]
    public void UnboundPreferredArtDoesNotHideAnotherTrainableArt()
    {
        var j=Character(1);
        for(int n=0;n<4;n++)j.RecordArt(2);
        Assert.True(j.BindSkill(1,0));Assert.Equal(2,j.SuggestedArt);
        var empty=ArtOverview.Read(j,Labels(j));
        Assert.Equal(1,empty.Closest);Assert.Equal("Unbound",empty.Rows[1].Link);
        Assert.True(j.BindSkill(9,2));var bar=j.EquippedSkills();
        var view=ArtOverview.Read(j,Labels(j));
        Assert.Equal("Key 0",view.Rows[1].Link);Assert.Equal("Key 0",view.Rows[2].Link);
        Assert.Equal(2,view.Closest);Assert.Contains("1 more cast",view.Next);
        Assert.Equal(bar,j.EquippedSkills());Assert.Equal(4,j.ArtUses(2));
        foreach(int id in Enumerable.Range(1,4))Assert.True(j.BindSkill(Array.IndexOf(j.EquippedSkills(),id),0));
        var none=ArtOverview.Read(j,Labels(j));
        Assert.Equal(0,none.Bound);Assert.Equal(0,none.Closest);Assert.Contains("F1",none.Next);
    }

    [Fact]
    public void ReservedSlotIsNotAUsableTarget()
    {
        var j=Character(5,4);
        Assert.Equal("4",j.KeyForArt(4));Assert.False(j.Unlocked(4));
        var v=ArtOverview.Read(j,Labels(j));
        Assert.Equal(3,v.Bound);Assert.Equal(3,v.Learned);
        Assert.Equal("Locked",v.Rows[1].Link);Assert.Equal("Locked",v.Rows[5].Link);
        Assert.Equal("Locked",v.Rows[6].State);Assert.Equal(0,j.ArtUses(4));
    }
}

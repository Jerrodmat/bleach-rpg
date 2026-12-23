using Adventure;
using Xunit;

public sealed class SpiritChronicleTests
{
    static Journey Arrive(int realm)
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        for(int i=1;i<=realm;i++){
            j.Investigate();for(int k=0;k<4;k++)j.Defeat();
            j.Defeat(true);j.Travel(i);
        }
        Assert.Equal(realm,j.Realm);Assert.True(j.ChronicleOpen);
        return j;
    }

    [Fact]
    public void StableOuterSitesUseDistinctLevelAxes()
    {
        Assert.Equal(9,SpiritChronicle.All.Length);
        Assert.Equal(Enumerable.Range(0,9),SpiritChronicle.All.Select(s=>s.Id));
        foreach(var site in SpiritChronicle.All)
        {
            Assert.Equal(3,SpiritChronicle.For(site.Realm).Count());
            Assert.True(WorldLayout.CellAt(site.Anchor.X,site.Anchor.Z).Streamable);
            Assert.True(Math.Max(Math.Abs(site.Anchor.X),Math.Abs(site.Anchor.Z))>=384);
            Assert.Equal(site.Anchor,site.Point(0));
            Assert.Equal(22f,System.Numerics.Vector3.Distance(site.Anchor,site.Trace));
            Assert.Equal(44f,System.Numerics.Vector3.Distance(site.Trace,site.Rest));
            Assert.NotEqual(site.Trace,site.Rest);
            Assert.Equal(3,site.Choices.Length);
            Assert.InRange(site.Correct,0,2);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ExactStageWrongAnswerRealmAndRewardRulesSurviveReload(int realm)
    {
        var j=Arrive(realm);
        int original=j.Coins, kills=j.Kills, cleared=j.Cleared, chapter=j.StoryChapter;
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            foreach(var s in SpiritChronicle.For(realm))
            {
                int before=j.Coins;
                Assert.Empty(j.ResolveChronicle(s.Id,s.Correct));
                Assert.False(j.AdvanceChronicle(s.Id,1));
                Assert.False(j.AdvanceChronicle(((realm+1)%3)*3,0));
                Assert.True(j.AdvanceChronicle(s.Id,0));
                Assert.False(j.AdvanceChronicle(s.Id,0));
                Assert.True(j.Save(file));j=Journey.Load(file);
                Assert.Equal(1,j.ChronicleStage(s.Id));
                Assert.True(j.AdvanceChronicle(s.Id,1));
                Assert.Empty(j.ResolveChronicle(s.Id,(s.Correct+1)%3));
                Assert.Equal(2,j.ChronicleStage(s.Id));Assert.Equal(before,j.Coins);
                Assert.NotEmpty(j.ResolveChronicle(s.Id,s.Correct));
                Assert.Equal(3,j.ChronicleStage(s.Id));
                Assert.Equal(before+(j.ChronicleCount(realm)==3?23:8),j.Coins);
                Assert.True(j.Save(file));j=Journey.Load(file);
                Assert.Empty(j.ResolveChronicle(s.Id,s.Correct));
            }
            Assert.Equal(original+39,j.Coins);
            Assert.Equal(3,j.ChronicleTotal);Assert.Equal(3,j.ChronicleCount(realm));
            Assert.Equal((kills,cleared,chapter),(j.Kills,j.Cleared,j.StoryChapter));
        }
        finally{File.Delete(file);}
    }
}

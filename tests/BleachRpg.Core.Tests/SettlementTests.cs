using Adventure;
using Xunit;

public sealed class SettlementTests
{
    static Journey Awaken(int origin)
    {
        var j=new Journey();
        j.Choose(origin);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        return j;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EveryOriginCanRestoreAllFivePostsAlone(int origin)
    {
        var j=Awaken(origin);
        int restored=0;
        foreach(var post in Settlement.All)
        {
            if(post.Realm!=j.Realm)
            {
                Assert.False(j.RestorePost(post,post.Correct));
                j.Investigate();
                for(int k=0;k<4;k++)j.Defeat();
                j.Defeat(true);
                j.Travel(post.Realm);
            }

            Assert.False(j.PackSupply(post));
            Assert.False(j.RestorePost(post,-1));
            Assert.False(j.RestorePost(post,(post.Correct+1)%post.Answers.Length));
            Assert.InRange(post.Correct,0,post.Answers.Length-1);
            Assert.False(j.Settled(post.Origin));
            int coins=j.Coins;
            Assert.True(j.RestorePost(post,post.Correct));
            Assert.Equal(coins,j.Coins);
            Assert.True(j.Settled(post.Origin));
            Assert.Equal(++restored,j.SettlementCount);
            Assert.False(j.RestorePost(post,post.Correct));
        }
        Assert.Equal(5,j.SettlementCount);
    }

    [Fact]
    public void OneEmergencySupplyPerJourneyPersistsAcrossReloads()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var post=Settlement.All[0];
            Assert.False(new Journey().RestorePost(post,post.Correct));
            var j=Awaken(1);
            Assert.True(j.RestorePost(post,post.Correct));
            Assert.True(j.Save(path));
            j=Journey.Load(path);
            Assert.True(j.Settled(post.Origin));
            Assert.True(j.SupplyPacked);
            Assert.False(j.PackSupply(post));
            Assert.False(j.UseSupply(float.NaN));
            Assert.False(j.UseSupply(0));
            Assert.False(j.UseSupply(j.MaxHp*.5f+.01f));
            Assert.True(j.UseSupply(j.MaxHp*.5f));
            Assert.True(j.Save(path));
            j=Journey.Load(path);
            Assert.False(j.SupplyPacked);
            Assert.False(j.UseSupply(1));
            Assert.True(j.PackSupply(post));
            Assert.True(j.UseSupply(1));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FieldSuppliesReflectTheVisitorsOrigin()
    {
        var supplies=Enumerable.Range(1,5).Select(FieldSupply.For).ToArray();
        Assert.All(supplies,s=>Assert.InRange(s.Heal,25,45));
        Assert.Equal(4,supplies[0].Ward);
        Assert.Equal(45,supplies[1].Spirit);
        Assert.Equal(45,supplies[2].Heal);
        Assert.True(supplies[3].RefreshArts);
        Assert.True(supplies[4].RefreshStep);
    }
}

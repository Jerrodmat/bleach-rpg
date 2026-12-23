using Adventure;
using Xunit;

public class WarTests
{
    [Fact]
    public void GuestMatchesTheHostsCaptureAndDisputeReadout()
    {
        var replica=new WarCapture();
        for (int percent=0;percent<=100;percent++)
        {
            replica.Mirror(percent,100-percent,1);
            Assert.Equal(percent,replica.Percent(0));
            Assert.Equal(100-percent,replica.Percent(1));
            Assert.Equal(percent!=100,replica.Blocked(0));
            Assert.False(replica.Blocked(1));
        }
        Assert.False(replica.Helped(1));
    }

    [Fact]
    public void SoloMayPushThePatrolAwayAndTakeOneCircleAtATime()
    {
        var war=new WarCapture();
        int first=war.Occupy(1,2,12,WarCapture.Radius,6);
        war.Advance(4,first,1);
        Assert.True(war.Blocked(0));
        Assert.Equal(0,war.Percent(0));
        war.Advance(1.5f,first,2);
        war.Advance(35,0,3);
        Assert.Equal(50,war.Percent(0));
        war.Advance(1.5f,first,0);
        Assert.False(war.Won);
        int second=war.Occupy(1,2,12,6,0);
        war.Advance(3,second,1);
        Assert.True(war.Won);
        Assert.True(war.Helped(1));
    }

    [Fact]
    public void SplitPartyCanClaimTogetherWithoutAcceleratingAStackedRing()
    {
        var war=new WarCapture();
        int allies=war.Occupy(1,1,54,1,5) | war.Occupy(2,4,71,2,4) | war.Occupy(3,5,65,4,2);
        Assert.Equal(0,war.Occupy(4,3,55,10,15));
        Assert.Equal(0,war.Occupy(5,0,55,0,6));
        Assert.Equal(0,war.Occupy(6,2,0,6,0));
        war.Advance(float.NaN,allies,0);
        war.Advance(1.5f,allies,0);
        Assert.Equal(50,war.Percent(0));
        Assert.Equal(50,war.Percent(1));
        war.Advance(1.5f,allies,0);
        Assert.True(war.Won);
        Assert.True(war.Helped(2));
        Assert.True(war.Helped(3));
        Assert.False(war.Helped(4));
        Assert.False(war.Helped(5));
        Assert.False(war.Helped(6));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EachOriginCanCaptureAndReflagWithoutFarmingFirstRewards(int route)
    {
        var j=new Journey();
        j.Choose(route);
        Assert.Empty(j.ClaimWest());
        for (int i=0;i<3;i++){j.RecordUse((Discipline)i,true); j.Defeat();}
        Assert.Empty(j.ClaimWest());
        Assert.True(j.JoinFaction(Banner.Home));
        int coins=j.Coins;
        Assert.NotEmpty(j.ClaimWest());
        Assert.Equal(j.HomeFaction,j.WestBanner);
        Assert.True(j.WestHeld);
        Assert.True(j.JoinFaction(Banner.Lantern));
        Assert.Equal(j.HomeFaction,j.WestBanner);
        j.ClaimWest();
        j.ClaimWest();
        Assert.Equal(1,j.Reputation(Banner.Home));
        Assert.Equal(0,j.Reputation(Banner.Lantern));
        Assert.Equal(coins+20,j.Coins);
        Assert.Equal("Lantern Pact",j.WestBanner);

        j.Investigate();
        while(j.Kills<j.Goal) j.Defeat();
        j.Defeat(true);
        j.Travel(1);
        Assert.False(j.WestHeld);
        j.ClaimWest();
        Assert.Equal(1,j.Reputation(Banner.Lantern));

        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.Equal(1,loaded.Realm);
            Assert.True(loaded.WestHeld);
            loaded.Travel(0);
            Assert.Equal(Banner.Lantern,loaded.WestOwner);
        }
        finally { File.Delete(path); }
    }
}

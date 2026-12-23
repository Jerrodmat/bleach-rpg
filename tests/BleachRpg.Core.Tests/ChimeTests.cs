using Adventure;
using Xunit;

public sealed class ChimeTests
{
    [Fact]
    public void ShopRoofAndBridgeRequireAnOriginAndRewardJustOnce()
    {
        var journey=new Journey();
        Assert.Empty(journey.CarryChime(0));
        journey.Choose(2);
        int coins=journey.Coins;
        Assert.Empty(journey.CarryChime(1));
        Assert.NotEmpty(journey.CarryChime(0));
        Assert.Empty(journey.CarryChime(2));
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Assert.True(journey.Save(path));
            journey=Journey.Load(path);
            Assert.Equal(1,journey.ChimeStep);
            Assert.NotEmpty(journey.CarryChime(1));
            Assert.NotEmpty(journey.CarryChime(2));
            Assert.True(journey.Save(path));
            journey=Journey.Load(path);
            Assert.Equal(3,journey.ChimeStep);
            for(int site=-1;site<=3;site++)Assert.Empty(journey.CarryChime(site));
            Assert.Equal(coins+12,journey.Coins);
            Assert.Equal(BusSite.Crossing,journey.NextBusSite);
        }
        finally { File.Delete(path); }
    }
}

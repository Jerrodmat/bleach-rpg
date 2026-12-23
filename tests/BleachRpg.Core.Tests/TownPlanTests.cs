using Adventure;
using Xunit;

public sealed class TownPlanTests
{
    [Fact]
    public void EachMinuteDisplaysOnceAndWrapsAtMidnight()
    {
        for(int t=0;t<1440;t++)
        {
            int minute=(t+840)%1440;
            string expected=$"{minute/60:00}:{minute%60:00}";
            Assert.Equal(expected,TownPlan.Clock(t));
            Assert.Equal(expected,TownPlan.Clock(t-1440));
            Assert.Equal(expected,TownPlan.Clock(t+1440));
        }
    }

    [Fact]
    public void TimeChoicesHaveDistinctLightingAndWeather()
    {
        Assert.Equal(0f,TownPlan.Sky(0).Lights);
        Assert.Equal(1f,TownPlan.Sky(168).Rain);
        Assert.Equal(1f,TownPlan.Sky(240).Dusk);
        Assert.Equal(1f,TownPlan.Sky(360).Night);
        Assert.Equal(1f,TownPlan.Sky(360).Lights);
        Assert.Equal(0f,TownPlan.Sky(360).Rain);
    }

    [Fact]
    public void StampsCanBeFoundInAnyOrderAndPayOnceAcrossReloads()
    {
        var journey=new Journey();
        Assert.Empty(journey.VisitTownSite(0));
        journey.Choose(2);
        int coins=journey.Coins;
        Assert.Empty(journey.VisitTownSite(-1));
        Assert.Empty(journey.VisitTownSite(3));
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            foreach(int site in new[]{2,0,1})
            {
                Assert.Equal(coins,journey.Coins);
                Assert.NotEmpty(journey.VisitTownSite(site));
                Assert.True(journey.Save(file));
                journey=Journey.Load(file);
                Assert.True(journey.VisitedTownSite(site));
                Assert.Empty(journey.VisitTownSite(site));
            }
            Assert.Equal(3,journey.TownVisits);
            Assert.Equal(coins+10,journey.Coins);
        }
        finally { File.Delete(file); }
    }
}

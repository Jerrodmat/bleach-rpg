using Adventure;
using Xunit;

public sealed class TownLifeTests
{
    [Fact]
    public void BusRouteNeedsBothSpiritsAndOnlyRewardsOnceAfterReload()
    {
        var j = new Journey();
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".json");
        try
        {
            Assert.Empty(j.FindBusClue(BusSite.Crossing, true));
            j.Choose(5);
            int initial = j.Coins;
            Assert.Empty(j.FindBusClue(BusSite.Clinic, true));
            Assert.NotEmpty(j.FindBusClue(BusSite.Crossing, false));
            Assert.Empty(j.FindBusClue(BusSite.School, false));
            Assert.Empty(j.FindBusClue(BusSite.Tea, true));
            Assert.NotEmpty(j.FindBusClue(BusSite.School, true));
            Assert.NotEmpty(j.FindBusClue(BusSite.Tea, false));
            Assert.True(j.Save(file));
            j = Journey.Load(file);
            Assert.Equal(BusSite.Clinic, j.NextBusSite);
            Assert.Equal(initial,j.Coins);
            Assert.Empty(j.FindBusClue(BusSite.Clinic, false));
            Assert.NotEmpty(j.FindBusClue(BusSite.Clinic, true));
            Assert.True(j.Save(file));
            j = Journey.Load(file);
            Assert.True(j.BusRestored);
            foreach (var site in Enum.GetValues<BusSite>())
                Assert.Empty(j.FindBusClue(site, true));
            Assert.Equal(initial+8,j.Coins);
            Assert.False(new Journey().BusRestored);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void BusProgressBelongsToKarakura()
    {
        var j = new Journey();
        j.Choose(2);
        for (int i=0; i<3; i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        j.Investigate();
        for (int i=0; i<4; i++) j.Defeat();
        j.Defeat(true);
        j.Travel(1);
        Assert.Equal(1, j.Realm);
        Assert.Empty(j.FindBusClue(BusSite.Crossing,true));
        j.Travel(0);
        Assert.NotEmpty(j.FindBusClue(BusSite.Crossing,true));
    }

    [Fact]
    public void SidewalkTrafficStopsReturnsAndOnlyWrapsOutsideSight()
    {
        foreach (var schedule in FootTraffic.Schedules)
        {
            var directions = new HashSet<int>();
            var prev = schedule.At(-.1f,0,0);
            for (int i=0; i<2400; i++)
            {
                var p = schedule.At(i*.1f,0,0);
                directions.Add(p.Direction);
                float distance = Math.Abs(p.X-prev.X) + Math.Abs(p.Z-prev.Z);
                if (distance > .19f)
                {
                    Assert.True(MathF.Max(MathF.Abs(prev.X),MathF.Abs(prev.Z)) > 60);
                    Assert.True(MathF.Max(MathF.Abs(p.X),MathF.Abs(p.Z)) > 60);
                }
                Assert.InRange(MathF.Abs(schedule.AlongX ? p.Z : p.X),5,7);
                Assert.True(FootTraffic.Clear(p.X,p.Z));
                prev = p;
            }
            Assert.Equal(3,directions.Count);
        }
        Assert.False(FootTraffic.Clear(48,15));
        Assert.False(FootTraffic.Clear(255,-6));
        Assert.False(FootTraffic.Clear(WorldLayout.Limit+1,0));
    }
}

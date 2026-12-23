using Adventure;
using Xunit;

public sealed class ResidentTests
{
    [Fact]
    public void EachRealmHasIndependentVoicesAndOneRewardPerJourney()
    {
        var tales=new HashSet<string>();
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            for(int race=1;race<=5;race++)
            {
                var j=new Journey();
                Assert.Empty(j.HearResident(2));
                j.Choose(race);
                for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
                for(int realm=0;realm<3;realm++)
                {
                    j.Travel(realm);
                    Assert.Equal(0,j.LocalVoices);
                    Assert.True(tales.Add(j.StreetMemory));
                    int coins=j.Coins;
                    Assert.Empty(j.HearResident(-1));
                    Assert.Empty(j.HearResident(3));
                    j.HearResident(2);
                    j.HearResident(0);
                    Assert.Empty(j.HearResident(0));
                    Assert.Equal(coins,j.Coins);
                    Assert.True(j.Save(file));
                    j=Journey.Load(file);
                    Assert.Equal(2,j.LocalVoices);
                    j.HearResident(1);
                    Assert.Equal(3,j.LocalVoices);
                    Assert.Equal(coins+8,j.Coins);
                    Assert.Empty(j.HearResident(1));
                    j.Investigate();
                    for(int k=0;k<4;k++)j.Defeat();
                    j.Defeat(true);
                }
                j.Travel(0);
                Assert.Equal(3,j.LocalVoices);
                Assert.Empty(j.HearResident(1));
            }
        }
        finally { File.Delete(file); }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void WalkersUseContinuousRoutesInsideOpenLane(int road)
    {
        var last=ResidentWalk.At(road,0);
        var directions=new HashSet<int>();
        for(int tick=1;tick<=600;tick++)
        {
            float now=tick*.1f;
            var p=ResidentWalk.At(road,now);
            float cycle=11 + 2*(road switch { 0=>11, 1=>24, _=>19 })/1.5f;
            var repeated=ResidentWalk.At(road,now+cycle);
            Assert.InRange(Math.Abs(p.X-repeated.X)+Math.Abs(p.Z-repeated.Z),0f,.0001f);
            Assert.InRange(Math.Abs(p.X-last.X)+Math.Abs(p.Z-last.Z),0f,.151f);
            Assert.Equal(4.5f,Math.Min(Math.Abs(p.X),Math.Abs(p.Z)));
            directions.Add(p.Direction);
            last=p;
        }
        Assert.Equal(3,directions.Count);
    }
}

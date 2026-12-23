using Adventure;
using Xunit;

public class EventTests
{
    [Theory]
    [InlineData(0,3,0,2,1)]
    [InlineData(1,0,2,3,1)]
    [InlineData(2,3,1,2,0)]
    public void RoadOrderAndSharedCredit(int realm,int a,int b,int c,int d)
    {
        var lights=new EventProgress();
        lights.Reset(0);
        Assert.Equal(realm==0,lights.Available(realm,c));
        Assert.True(lights.Light(2,0,realm,a,1,1));
        Assert.False(lights.Light(3,0,realm,a,9,1));
        Assert.False(lights.Helped(9));
        Assert.True(lights.Light(10,0,realm,b,3,3.5f));
        Assert.True(lights.Light(40,0,realm,c,1,3));
        Assert.True(lights.Light(109.9f,0,realm,d,3,4));
        Assert.Equal(4,lights.Lit);
        Assert.True(lights.Complete && lights.Helped(1) && lights.Helped(3));
        lights.Reset(1);
        Assert.False(lights.Complete||lights.Helped(1)||lights.Helped(3));
    }

    [Fact]
    public void ExpiredOrRemoteRequestsDoNotLightBeacons()
    {
        var lights=new EventProgress();
        lights.Reset(0);
        Assert.Equal(0,EventProgress.Seconds(110));
        Assert.Equal(40,EventProgress.Rest(110));
        Assert.False(lights.Light(110,0,0,1,1,2));
        Assert.False(lights.Light(150,0,0,1,1,2));
        lights.Reset(1);
        Assert.False(lights.Light(150,0,0,1,1,2));
        Assert.False(lights.Light(150,1,0,1,1,4.6f));
        Assert.False(lights.Light(150,1,0,1,1,float.NaN));
        Assert.False(lights.Light(150,1,0,4,1,2));
        Assert.False(lights.Light(150,1,0,1,0,2));
        Assert.Equal(0,lights.Lit);
        Assert.True(lights.Light(150,1,0,1,1,3));
    }

    [Fact]
    public void EachOriginHasItsOwnGiftAndPrizesSurviveReload()
    {
        Assert.Equal(5,Enumerable.Range(1,5).Select(EventProgress.Gift).Distinct().Count());
        string file=Path.GetTempFileName();
        try{
            for(int route=1;route<=5;route++){
                var j=new Journey();
                j.Choose(route);
                Assert.Empty(j.FinishWaylights());
                for(int n=0;n<3;n++){j.RecordUse((Discipline)n,true);j.Defeat();}
                for(int realm=0;realm<3;realm++){
                    j.Travel(realm);
                    Assert.False(j.WaylightsCleared);
                    int money=j.Coins;
                    Assert.NotEmpty(j.FinishWaylights());
                    Assert.True(j.Save(file));
                    j=Journey.Load(file);
                    Assert.True(j.WaylightsCleared);
                    Assert.Empty(j.FinishWaylights());
                    Assert.Equal(money+15,j.Coins);
                    j.Investigate();
                    for(int i=0;i<4;i++)j.Defeat();
                    j.Defeat(true);
                }
            }
        }finally{File.Delete(file);}
    }
}

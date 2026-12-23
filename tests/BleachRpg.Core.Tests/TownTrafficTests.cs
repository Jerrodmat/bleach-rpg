using Adventure;
using Xunit;

public sealed class TownTrafficTests
{
    [Fact]
    public void EastboundBusDwellsAtCrossingAndLoopsSmoothly()
    {
        for (int i=2; i<=5;i++) Assert.Equal(24f,TownService.Schedule(i,0,true,true));
        for (int i=-50;i<105;i++)
        {
            float d=TownService.Schedule(i,0,true,true);
            Assert.InRange(TownService.Schedule(i+.01f,0,true,true)-d,-.001f,.082f);
            Assert.Equal(d + TownService.Repeat,TownService.Schedule(i+50,0,true,true),3);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void VehiclesWaitForGroundedPlayerThenMoveWithoutTeleporting(bool east)
    {
        var car=new TownService(east);
        float dt=1/60f;
        float obstacle=east?39:17;
        for(int i=0;i<14*60;i++)
        {
            float t=i*dt;
            float prev=car.X;
            car.Prepare(t,0,0);
            car.YieldTo(obstacle,i<600 ? 0:6,car.Lane);
            car.Move(t,dt,0,0,14);
            Assert.True(car.Visible);
            if(i>0) Assert.InRange((car.X-prev)*car.Direction,-.001f,11*dt+.001f);
            if(i<600) Assert.True((obstacle-car.X)*car.Direction > car.Bumper+1.5f);
            if(i==599) Assert.True(car.Speed<.01f);
        }
        Assert.True((car.X-obstacle)*car.Direction > 3);
    }

    [Fact]
    public void TimeChangesWhoIsOutsideWithoutChangingRoads()
    {
        Assert.True(StreetShift.Meeting(TownQuarter.Campus,8));
        Assert.False(StreetShift.Meeting(TownQuarter.Campus,11));
        Assert.True(StreetShift.Meeting(TownQuarter.Campus,15));
        Assert.False(StreetShift.Meeting(TownQuarter.Market,8));
        Assert.True(StreetShift.Meeting(TownQuarter.Market,19));
        Assert.True(StreetShift.Working(2,1));
        Assert.False(StreetShift.Working(2,14));
        Assert.True(StreetShift.Working(1,14));
        Assert.False(StreetShift.Working(1,18));
    }
}

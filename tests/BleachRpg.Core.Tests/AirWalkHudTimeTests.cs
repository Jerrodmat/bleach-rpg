using Adventure;
using Xunit;

// Core preflight: HUD reads the actual support clock, never spends it or
// creates a new timer. Native scene additionally verifies real inputs.
public class AirWalkHudTimeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CombatCountdownPausesAndExpiresWithActualFooting(int control)
    {
        var state=new TraversalState();
        var stats=new MobilityStats(3,"Adept",0,control,0,0,18,40,18,3);
        Assert.True(state.Catch(1,false,true,100));
        float limit=.65f+.15f*control;
        var initial=AirWalkHudTime.Read(state.AirWalking,true,state,control);
        Assert.True(initial.Active);
        Assert.Equal(limit,initial.Duration,5);
        Assert.Equal(limit,initial.Remaining,5);
        state.Tick(.20f,stats,1,true,false,false,false,false,0);
        var beforePause=AirWalkHudTime.Read(state.AirWalking,true,state,control);
        Assert.Equal(limit-.2f,beforePause.Remaining,5);
        state.Tick(.30f,stats,1,false,false,false,false,false,0);
        Assert.True(state.AirWalking);
        Assert.False(AirWalkHudTime.Read(state.AirWalking,false,state,control).Active);
        var resumed=AirWalkHudTime.Read(state.AirWalking,true,state,control);
        Assert.Equal(beforePause,resumed);
        state.Tick(resumed.Remaining-.19f,stats,1,true,false,false,false,false,0);
        var low=AirWalkHudTime.Read(state.AirWalking,true,state,control);
        Assert.True(low.Active&&low.Low);
        Assert.Equal(.19f,low.Remaining,5);
        state.Tick(.20f,stats,1,true,false,false,false,false,0);
        Assert.False(state.AirWalking);
        Assert.True(state.AirSpent);
        Assert.False(AirWalkHudTime.Read(state.AirWalking,true,state,control).Active);
        Assert.False(state.Catch(1,false,true,100));
    }
}

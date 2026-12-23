using System;
using System.Numerics;
using Adventure;
using Xunit;

public sealed class PitchCatchTests
{
    [Fact]
    public void EveryCatchDependsOnActualDescendingBallHeightAndReach()
    {
        var run=new PitchCatchRun();
        for(int round=0;round<PitchCatchRun.Goal;round++)
        {
            Assert.Equal(round,run.Catches);
            Assert.Equal(PitchCatchPhase.Ready,run.Phase);
            Assert.True(PitchCatchRun.InField(run.Mark));
            Assert.False(run.Catch(run.Mark,true));
            Assert.True(run.Tick(PitchCatchRun.ReadySeconds));
            Assert.Equal(PitchCatchPhase.Flight,run.Phase);
            Assert.False(run.Catch(run.Mark,true));
            for(int i=0;i<180&&!run.Window;i++)run.Tick(1f/60);
            Assert.True(run.Window);
            Assert.False(run.Catch(run.Mark,false));
            Assert.False(run.Catch(PitchCatchRun.Thrower,true));
            Assert.True(run.Reach(run.Mark));
            Assert.True(run.Catch(run.Mark,true));
            Assert.False(run.Catch(run.Mark,true));
        }
        Assert.Equal(PitchCatchPhase.Complete,run.Phase);
        Assert.False(run.Retry());
        Assert.False(run.Tick(4));
        Assert.Equal(3,run.Catches);
    }

    [Fact]
    public void MissRetainsTheSameMarkAndCannotGiveCredit()
    {
        var run=new PitchCatchRun();
        var mark=run.Mark;
        Assert.False(run.Retry());
        Assert.True(run.Tick(PitchCatchRun.ReadySeconds));
        Assert.True(run.Tick(PitchCatchRun.FlightSeconds));
        Assert.Equal(PitchCatchPhase.Miss,run.Phase);
        Assert.Equal(mark+Vector3.UnitY*.16f,run.Ball);
        Assert.False(run.Catch(mark,true));
        Assert.True(run.Retry());
        Assert.Equal(mark,run.Mark);
        Assert.Equal(0,run.Catches);
        Assert.Equal(PitchCatchPhase.Ready,run.Phase);
        Assert.Equal(0f,run.Age);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    [InlineData(0f)]
    public void InvalidElapsedDoesNotAdvance(float dt)
    {
        var run=new PitchCatchRun();
        Assert.False(run.Tick(dt));
        Assert.Equal(0f,run.Age);
        Assert.Equal(PitchCatchPhase.Ready,run.Phase);
    }
}

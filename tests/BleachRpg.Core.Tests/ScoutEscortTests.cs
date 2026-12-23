using System.Numerics;
using Adventure;
using Xunit;

public sealed class ScoutEscortTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void OnlyGroundedNearbyClearSafePhysicalStepsReachChosenShelter(int side)
    {
        var site=new Vector3(-128,0,384);
        var run=new ScoutEscortProgress(site);
        Assert.Equal(site+new Vector3(0,0,11),run.Position);
        Assert.False(run.Advance(.1f,run.Position,true,true,true));
        Assert.True(run.Choose(side));
        Assert.False(run.Choose(-side));
        var start=run.Position;
        Assert.False(run.Advance(.1f,run.Position+Vector3.UnitX*7,true,true,true));
        Assert.False(run.Advance(.1f,run.Position,false,true,true));
        Assert.False(run.Advance(.1f,run.Position,true,false,true));
        Assert.False(run.Advance(.1f,run.Position,true,true,false));
        Assert.False(run.Advance(float.NaN,run.Position,true,true,true));
        Assert.True(run.ToggleHold());
        Assert.False(run.Advance(.1f,run.Position,true,true,true));
        Assert.Equal(start,run.Position);
        Assert.True(run.ToggleHold());
        for(int i=0;i<100&&!run.Complete;i++)
        {
            var prior=run.Position;
            Assert.True(run.Advance(10,run.Position,true,true,true)); // clamp long frame
            Assert.InRange(Vector3.Distance(prior,run.Position),0,ScoutEscortProgress.Speed*.1f+.001f);
        }
        Assert.True(run.Complete);
        Assert.Equal(run.Point(side,2),run.Position);
        Assert.False(run.Hit()); // actual safe shelter has been reached
    }

    [Fact]
    public void FailedAttemptCannotAdvanceAndNewTransientAttemptStartsIntact()
    {
        var run=new ScoutEscortProgress(Vector3.Zero);
        Assert.False(run.Hit()); // not yet accepted escort
        Assert.True(run.Choose(1));
        for(int i=0;i<ScoutEscortProgress.MaxIntegrity;i++)Assert.True(run.Hit());
        Assert.True(run.Failed);
        Assert.False(run.Hit());Assert.False(run.Choose(-1));
        Assert.False(run.Advance(.1f,run.Position,true,true,true));
        var fresh=new ScoutEscortProgress(Vector3.Zero);
        Assert.False(fresh.Failed);Assert.Equal(0,fresh.Side);
        Assert.Equal(ScoutEscortProgress.MaxIntegrity,fresh.Integrity);
    }
}

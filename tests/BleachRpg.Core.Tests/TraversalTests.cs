using Adventure;
using Xunit;

public class TraversalTests
{
    static readonly MobilityStats Master = new(6, "Grandmaster", 3, 3, 0, 0, 30, 100, 35, 4);

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void FullSpeedNeedsRunUpAndEndsImmediatelyInCombat(int hz)
    {
        var run = new TraversalState();
        float dt = 1f / hz;
        run.Tick(dt, Master, 1, false, true, false, true, false, 6);
        Assert.Equal(Master.SprintSpeed, run.SpeedLimit);
        for (int i = 0; i < hz; i++)
            run.Tick(dt, Master, 1, false, true, false, true, false, 0);
        Assert.Equal(100, run.Exertion);
        Assert.Equal(Master.TravelSpeed, run.SpeedLimit);
        for (int i = 0; i < hz; i++)
            run.Tick(dt, Master, 1, false, true, false, true, false, 100);
        Assert.Equal(88.8f, run.Exertion, 2);
        run.Tick(dt, Master, 1, true, true, false, true, false, 100);
        Assert.Equal(10, run.SpeedLimit);
        run.Tick(dt, Master, 1, false, true, false, true, false, 10);
        Assert.Equal(Master.SprintSpeed, run.SpeedLimit);
    }

    [Fact]
    public void WindedRunnersKeepOrdinarySprintWhileReserveRefills()
    {
        var run = new TraversalState();
        Assert.True(run.Spend(97));
        Assert.False(run.Spend(8));
        Assert.False(run.Catch(3, false, false, 100));
        run.Tick(.3f, Master, 3, false, true, false, true, false, 100);
        Assert.True(run.Winded);
        Assert.Equal(Master.SprintSpeed, run.SpeedLimit);
        run.Tick(1, Master, 3, false, true, false, true, false, 30);
        Assert.False(run.Spend(8));
        // Combat steps still draw spirit even if travel was exhausting.
        Assert.True(run.Catch(3, false, true, 10));
        run.Tick(2, Master, 3, false, true, false, true, false, 30);
        Assert.True(run.Spend(8));
    }

    [Fact]
    public void MasteryAllowsHoverButCannotRenewACombatFoothold()
    {
        var run = new TraversalState();
        Assert.True(run.Catch(2, false, false, 0));
        Assert.Equal(90, run.Exertion);
        run.Tick(60, Master, 2, false, false, false, false, false, 0);
        Assert.True(run.AirWalking);
        run.Tick(.6f, Master, 2, true, false, false, false, false, 0);
        run.Tick(1, Master, 2, false, false, false, false, false, 0);
        run.Tick(.6f, Master, 2, true, false, false, false, false, 0);
        Assert.False(run.AirWalking);
        Assert.False(run.Catch(2, false, true, 100));
        run.Tick(.1f, Master, 2, false, true, false, false, false, 0);
        Assert.False(run.Catch(2, false, true, 9));
        Assert.True(run.Catch(2, false, true, 10));
        run.Tick(.1f, Master, 2, true, false, true, true, false, 0);
        Assert.False(run.AirWalking);
        Assert.False(run.Traveling);
        Assert.False(run.Catch(2, false, false, 100));
    }

    [Theory]
    [InlineData(1, 0, false)]
    [InlineData(1, 1, true)]
    [InlineData(4, 0, true)]
    public void WallRunRequiresAnAirborneApproachAndReboundClearsTheWall(int form, int control, bool allowed)
    {
        var run = new TraversalState();
        var stats = Master with { Control = control };
        run.Tick(.1f, stats, form, false, true, false, true, true, 0);
        Assert.False(run.WallRunning);
        run.Tick(.1f, stats, form, true, false, false, true, true, 0);
        Assert.False(run.WallRunning);
        run.Tick(.1f, stats, form, false, false, false, true, true, 0);
        Assert.Equal(allowed, run.WallRunning);
        if (!allowed) return;
        run.Rebound();
        run.Tick(.1f, stats, form, false, false, false, false, true, 0);
        Assert.False(run.WallRunning);
        Assert.True(run.Rebounding);
        run.Tick(.1f, stats, form, false, false, false, true, false, 12);
        Assert.False(run.Rebounding);
    }

    [Fact]
    public void OriginSpecialtiesAreIndependentOfInvestment()
    {
        var stats = Master with { Control = 0 };
        var bow = new TraversalState();
        var sword = new TraversalState();
        Assert.True(bow.Catch(2, false, false, 0));
        Assert.True(sword.Catch(1, false, false, 0));
        bow.Tick(6, stats, 2, false, false, false, false, false, 0);
        sword.Tick(6, stats, 1, false, false, false, false, false, 0);
        Assert.True(bow.AirWalking);
        Assert.False(sword.AirWalking);
        Assert.True(TraversalState.Acceleration(stats, 3) > TraversalState.Acceleration(stats, 1));
        Assert.True(TraversalState.Brake(stats, 1) > TraversalState.Brake(stats, 2));
        Assert.True(TraversalState.Ascent(stats, 5) > TraversalState.Ascent(stats, 2));
        Assert.True(TraversalState.Ascent(Master, 1) > TraversalState.Ascent(stats, 1));
        Assert.True(TraversalState.Brake(Master, 1) > TraversalState.Brake(stats, 1));
    }
}

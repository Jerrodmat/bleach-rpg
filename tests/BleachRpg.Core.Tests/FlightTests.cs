using System.Numerics;
using Adventure;
using Xunit;

public class FlightTests
{
    static readonly MobilityStats Master = new(6, "Grandmaster", 3, 3, 0, 0, 30, 100, 35, 4);

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void TakeoffSurvivesFloorContactAndCruiseSurvivesExhaustion(int hz)
    {
        var state = new TraversalState();
        Assert.True(state.Launch(1, false, false, 0, true));
        Assert.Equal(90, state.Exertion);
        float dt = 1f / hz;
        state.Tick(dt, Master, 1, false, true, false, false, false, 0);
        Assert.True(state.TakingOff);
        // At full Control the remaining 90 exertion lasts just over ten seconds.
        for (int i = 0; i < hz*11 && !state.Winded; i++)
            state.Tick(dt, Master, 1, false, false, false, true, true, 100);
        Assert.True(state.Winded);
        Assert.False(state.TakingOff);
        Assert.False(state.WallRunning);
        Assert.True(state.Flying);
        Assert.Equal(Master.SprintSpeed, state.SpeedLimit);
        for (int i = 0; i < hz*30; i++)
            state.Tick(dt, Master, 1, false, false, false, false, false, 0);
        Assert.True(state.Flying);
        Assert.Equal(100, state.Exertion);
        state.Tick(dt, Master, 1, false, true, false, false, false, 0);
        Assert.False(state.Flying);
        Assert.False(state.AirSpent);
    }

    [Fact]
    public void FlightSharesTheCombatFootholdAndRequiresAwakening()
    {
        var state = new TraversalState();
        Assert.False(state.Launch(0, false, false, 100, true));
        Assert.False(state.Launch(1, true, false, 100, true));
        Assert.False(state.Launch(1, false, true, 9, true));
        Assert.True(state.Launch(1, false, true, 10, false));
        Assert.Equal(100, state.Exertion);
        Assert.False(state.TakingOff);
        Assert.False(state.Catch(1, false, true, 100));
        state.StopFlight();
        Assert.False(state.Launch(1, false, true, 100, false));
        Assert.True(state.Launch(1, false, false, 0, false));
        Assert.True(FlightProgress.SpiritDrain(3) < FlightProgress.SpiritDrain(0));
    }

    [Fact]
    public void FreeLookDoesNotSteerCruiseAndLevelBoostToleratesSmallPitch()
    {
        Assert.Equal(Vector3.Zero, FlightProgress.Goal(0, 0, 0, 1, 30, 15, 5, true));
        Assert.Equal(-30, FlightProgress.Goal(0, 1, 0, 1, 30, 15, null, false).Z);
        Assert.Equal(-30, FlightProgress.Goal(0, 1, 0, .18f, 30, 15, null, true).Z);
        Assert.True(FlightProgress.Goal(0, 1, 0, -.7f, 30, 15, null, true).Y > 0);
        Assert.True(FlightProgress.Goal(0, 1, 0, .7f, 30, 15, null, true).Y < 0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void DiagonalBoostAndStepRespectDistanceBudget(int lift)
    {
        var velocity = FlightProgress.Goal(1, 1, lift, -.7f, 100, 18, null, true);
        Assert.Equal(100, velocity.Length(), 3);
        float y = FlightProgress.StepLift(Vector2.One, lift, -.7f);
        Assert.InRange(y, -.71f, .71f);
        Assert.Equal(lift, FlightProgress.StepLift(Vector2.Zero, lift, .14f));
    }

    [Fact]
    public void LockMatchesHeightOnlyWhenApproachingAndAllowsOverrides()
    {
        Assert.Equal(5, FlightProgress.Goal(0, 1, 0, .9f, 10, 5, 15, false).Y);
        Assert.Equal(-.75f, FlightProgress.Goal(0, 1, 0, .9f, 10, 5, -.25f, false).Y);
        Assert.Equal(0, FlightProgress.Goal(1, 0, 0, .9f, 10, 5, 15, false).Y);
        Assert.True(FlightProgress.Goal(0, 1, -1, .9f, 10, 5, 15, false).Y < 0);
    }

    [Fact]
    public void FlareSlowsTheDiveWithoutStoppingShortOfTheSurface()
    {
        Assert.Equal(90, FlightProgress.ApproachSurface(90, 80));
        Assert.InRange(FlightProgress.ApproachSurface(90, 1), 4, 14);
        Assert.Equal(4, FlightProgress.ApproachSurface(90, 0));
        Assert.Equal(0, FlightProgress.ApproachSurface(0, 0));
    }

    [Theory]
    [InlineData(0,10)]
    [InlineData(1,8)]
    [InlineData(2,6)]
    [InlineData(3,4)]
    public void FlightMeterEchoesActualCombatSpiritAndTravelExertion(int control,int drain)
    {
        var combat=FlightHudFuel.Read(true,true,14,91,control);
        Assert.True(combat.Flying && combat.CombatDrain && combat.Low);
        Assert.Equal(14,combat.Amount);
        Assert.Equal(drain,combat.DrainRate);
        Assert.Equal(FlightProgress.SpiritDrain(control),combat.DrainRate);
        Assert.Equal("14 SP",combat.Label);
        Assert.Equal($"−{drain} SP/s",combat.FlightStatus);
        var travel=FlightHudFuel.Read(true,false,14,91,control);
        Assert.True(travel.Flying && !travel.CombatDrain && !travel.Low);
        Assert.Equal(91,travel.Amount);
        Assert.Equal(0,travel.DrainRate);
        Assert.Equal("91 exert.",travel.Label);
        Assert.Equal("Active",travel.FlightStatus);
        Assert.False(FlightHudFuel.Read(false,true,0,91,control).Flying);
    }
}

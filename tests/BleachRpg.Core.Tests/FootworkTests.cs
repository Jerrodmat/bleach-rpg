using Adventure;
using System.Numerics;
using Xunit;

public class FootworkTests
{
    static Vector2 Run(Footwork step, int hz = 60, Vector2 input = default)
    {
        var position = Vector2.Zero;
        float dt = 1f / hz;
        for (float left = Footwork.Duration - dt; left > 0; left -= dt)
            position += step.Travel(left, dt, input);
        return position;
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void DiagonalStepsKeepTheirRangeAndDuelsStayNormalized(int hz)
    {
        var step = new Footwork();
        for (int form = 0; form < 6; form++)
        {
            step.Begin(form, false, Vector2.One, 0);
            Assert.Equal(form == 0 ? 4.37f : 6f, Run(step, hz).Length(), 4);
            step.Begin(form, true, Vector2.One, 0);
            Assert.Equal(4.37f, Run(step, hz, Vector2.UnitX).Length(), 4);
            Assert.False(step.Feinting);
            Assert.False(new TraversalState().Catch(form, true, true, 100));
        }
    }

    [Theory]
    [InlineData(-1, -1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void LockOnFlanksKeepTheirRadiusThroughEveryTick(int side, int sign)
    {
        var step = new Footwork();
        step.Begin(1, false, new(side, 0), 2);
        var position = new Vector2(0, -2);
        const float dt = 1f / 60;
        for (float left = Footwork.Duration - dt; left > 0; left -= dt)
        {
            position += step.Travel(left, dt, Vector2.Zero);
            Assert.Equal(2f, position.Length(), 4);
        }
        Assert.Equal(2f * sign, position.X, 4);
        Assert.Equal(0, position.Y, 4);
    }

    [Fact]
    public void TravelRangeIsSeparateFromLockOnAndDuelRanges()
    {
        var step = new Footwork();
        for(int form=1;form<=5;form++)
        {
            step.Begin(form,false,Vector2.UnitY,0,50);
            Assert.Equal(50f,Run(step).Length(),3);
            step.Begin(form,false,Vector2.UnitY,30,50);
            Assert.Equal(form==1 ? 8f : 6f,Run(step).Length(),3);
            step.Begin(form,true,Vector2.UnitY,0,50);
            Assert.Equal(4.37f,Run(step).Length(),3);
        }
        step.Begin(0,false,Vector2.UnitY,0,50);
        Assert.Equal(4.37f,Run(step).Length(),3);
    }

    [Fact]
    public void SpecialistChainEndsInFullRecoveryAndScalesCosts()
    {
        var chain = new StepChain();
        for(int i=0;i<7;i++)
        {
            float now=i*.24f;
            Assert.Equal(i,chain.Surcharge(now,3));
            Assert.Equal(i*2,chain.Surcharge(now,1));
            Assert.Equal(i==6?.68f:.22f,chain.Spend(now,7,3,.68f));
        }
        Assert.Equal(0,chain.Count(2.15f));
        Assert.Equal(.24f,chain.Spend(3,2,0,.24f));
        Assert.Equal(.68f,chain.Spend(3.25f,2,0,.68f));
    }

    [Fact]
    public void ApproachStopsAtSwordRangeOrFlanksAtPointBlank()
    {
        var step = new Footwork();
        step.Begin(1, false, Vector2.UnitY, 12);
        Assert.Equal(8f, Run(step).Y, 4);
        step.Begin(2, false, Vector2.UnitY, 12);
        Assert.Equal(6f, Run(step).Y, 4);
        step.Begin(1, false, Vector2.UnitY, 5);
        Assert.Equal(3.4f, Run(step).Y, 4);
        step.Begin(1, false, Vector2.UnitY, 1.5f);
        Assert.True(step.Orbiting);
        step.Begin(1, false, -Vector2.UnitY, 2);
        Assert.False(step.Orbiting);
        Assert.Equal(-6f, Run(step).Y, 4);
    }

    [Fact]
    public void OnlyFreeHirenkyakuCanSteerAndItCannotInstantlyReverse()
    {
        var step = new Footwork();
        foreach (int form in new[] { 0, 1, 2, 3, 4, 5 })
        {
            step.Begin(form, false, Vector2.UnitY, 0);
            var end = Run(step, input: Vector2.UnitX);
            Assert.True(end.Y > 0);
            Assert.Equal(form == 2, end.X > 1);
        }
        step.Begin(2, false, Vector2.UnitY, 5);
        Assert.Equal(0, Run(step, input: Vector2.UnitX).X);
    }

    [Fact]
    public void BringerLightChainsOnlyInPairsAndOnlyOutsideDuels()
    {
        var step = new Footwork();
        step.Begin(4, false, Vector2.UnitY, 0);
        Assert.Equal(.24f, step.Cooldown);
        step.Tick(step.Cooldown);
        step.Begin(4, false, Vector2.UnitX, 0);
        Assert.Equal(.68f, step.Cooldown);
        Assert.Equal(6f, Run(step).X, 4);
        step.Tick(step.Cooldown);
        step.Begin(4, false, Vector2.UnitY, 0);
        Assert.Equal(.24f, step.Cooldown);
        step.Tick(.7f);
        step.Begin(4, false, Vector2.UnitY, 0);
        Assert.Equal(.24f, step.Cooldown);
        step.Begin(4, true, Vector2.UnitY, 0);
        Assert.Equal(1f, step.Cooldown);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void ArrancarCirclesBehindWithoutDrawingAggroAway(int side)
    {
        var step = new Footwork();
        step.Begin(5, false, new(side, 0), 2);
        var finish = new Vector2(0, -2) + Run(step);
        Assert.Equal(2f, finish.Length(), 4);
        Assert.Equal(MathF.Sqrt(2) * side, finish.X, 4);
        Assert.Equal(MathF.Sqrt(2), finish.Y, 4);
        Assert.False(step.Feinting);
    }

    [Fact]
    public void SonidoFeintOutlastsTheStepButExpiresOnItsOwn()
    {
        var step = new Footwork();
        step.Begin(3, false, Vector2.Zero, 0);
        step.Tick(Footwork.Duration);
        Assert.True(step.Feinting);
        step.Tick(.14f);
        Assert.False(step.Feinting);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AirStepRequiresSpiritAndCannotBeRenewedBeforeLanding(bool attack)
    {
        var flight = new TraversalState();
        Assert.False(flight.Catch(0, false, true, 100));
        Assert.False(flight.Catch(1, false, true, TraversalState.CatchCost - 1));
        Assert.True(flight.Catch(1, false, true, TraversalState.CatchCost));
        flight.Tick(.1f, default, 1, true, false, attack, false, false, 0);
        Assert.Equal(!attack, flight.AirWalking);
        flight.Tick(TraversalState.CombatDuration, default, 1, true, false, false, false, false, 0);
        Assert.False(flight.AirWalking);
        Assert.False(flight.Catch(1, false, true, 100));
        flight.Tick(.1f, default, 1, true, true, false, false, false, 0);
        Assert.True(flight.Catch(1, false, true, 100));
    }
}

using Adventure;
using Xunit;

public class AerialTests
{
    [Fact]
    public void AerialWarningsHaveVerticalLimitsAndKeepTheInnerSanctuary()
    {
        Assert.True(AerialProgress.InBlast(2.7f, 0, 2.7f, false));
        Assert.False(AerialProgress.InBlast(2.71f, 0, 2.7f, false));
        Assert.False(AerialProgress.InBlast(1, 3, 2.7f, false));
        Assert.False(AerialProgress.InBlast(1, -3, 2.7f, false));
        Assert.True(AerialProgress.InBlast(2.35f, 2, 9, true));
        Assert.False(AerialProgress.InBlast(2.34f, 2, 9, true));
        Assert.False(AerialProgress.InBlast(3, 2.26f, 9, true));
        Assert.False(AerialProgress.InBlast(0, 2, 1.7f, false));
    }

    [Fact]
    public void OnlyBossesFlyAndOrdinaryJumpsDontTriggerPursuit()
    {
        Assert.False(AerialProgress.Pursue(false,0,22));
        Assert.False(AerialProgress.Pursue(false,3,22));
        Assert.False(AerialProgress.Pursue(true,0,1.2f));
        Assert.True(AerialProgress.Pursue(true,0,2.8f));
        Assert.True(AerialProgress.Pursue(true,22,0));
    }

    [Fact]
    public void AVerticalEscapeKeepsAnEngagedBossButHorizontalRetreatBreaksContact()
    {
        Assert.False(AerialProgress.InRange(true,false,false,16,4,100,4));
        Assert.True(AerialProgress.InRange(true,true,false,16,4,100,4));
        Assert.True(AerialProgress.InRange(true,false,true,16,4,100,4));
        Assert.False(AerialProgress.InRange(false,true,true,9,4,100,4));
        Assert.False(AerialProgress.InRange(true,true,true,16,49*49,0,4));
        Assert.False(AerialProgress.InRange(true,true,true,16,4,0,73*73));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void AClosingBurstBrakesWithoutOvershooting(int hz)
    {
        float distance=24, dt=1f/hz;
        Assert.True(AerialProgress.ChaseDistance(distance,dt,true)>AerialProgress.ChaseDistance(distance,dt,false));
        for(int i=0;i<2*hz;i++)
        {
            float step=AerialProgress.ChaseDistance(distance,dt,i<.24f*hz);
            Assert.InRange(step,0,distance);
            distance-=step;
        }
        Assert.Equal(0,distance);
    }

    [Fact]
    public void DiveRisesHoldsAndFallsToTheCommittedHeight()
    {
        Assert.Equal(0,AerialProgress.DiveHeight(0,0,0));
        Assert.Equal(6,AerialProgress.DiveHeight(0,0,.5f));
        Assert.Equal(100,AerialProgress.DiveHeight(100,99,.5f));
        Assert.Equal(12,AerialProgress.DiveHeight(12,2,.5f));
        Assert.InRange(AerialProgress.DiveHeight(12,2,.9f),2.1f,11.9f);
        Assert.Equal(2,AerialProgress.DiveHeight(12,2,1),3);
        var mind=new GuardianMind();
        var dive=mind.Commit(1,7,false,dive:true);
        Assert.Equal(GuardianMove.Skyfall,dive.Move);
        Assert.True(dive.Hits(0,0,0));
        Assert.False(dive.Hits(0,0,3));
        Assert.False(dive.Hits(4,0,0));
        Assert.NotEqual(dive.Move,mind.Commit(1,7,false,dive:true).Move);
        Assert.Equal(GuardianMove.CrossCut,mind.Commit(1,7,true,dive:true).Move);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void PursuitTracksKnockbackWithoutMakingUpDistanceBlockedByWalls(int hz)
    {
        var footwork = new Footwork();
        footwork.Begin(2, false, System.Numerics.Vector2.UnitY, 4);
        float dt = 1f / hz;
        float clear = 0, blocked = 0;
        for (float left = Footwork.Duration - dt; left > 0; left -= dt)
        {
            var (from, to) = footwork.ProgressInterval(left, dt);
            float fraction = to - from;
            Assert.InRange(fraction, 0, 1);
            clear += fraction;
            if (left < Footwork.Duration / 2) blocked += fraction;
        }
        Assert.Equal(1, clear, 4);
        Assert.InRange(blocked, .2f, .8f);
        Assert.InRange(38 * AerialProgress.ShoveTravel, 3, 4);
        Assert.True(AerialProgress.InterceptHeight(0, 9.05f) > 1);
        Assert.Equal(0, AerialProgress.InterceptHeight(1, -13));
    }

    [Fact]
    public void ApproachMatchesAltitudeAndLimitsTotalThreeDimensionalTravel()
    {
        var near = Footwork.ElevatedApproach(3, 4, -2);
        Assert.Equal(2.4f, near.X, 4);
        Assert.Equal(-2, near.Y);
        var overhead = Footwork.ElevatedApproach(2, 0, 3);
        Assert.Equal(-1.6f, overhead.X, 4);
        Assert.Equal(3, overhead.Y);
        Assert.Equal(8, Footwork.ElevatedApproach(1, 10, 12).Length(), 4);
        Assert.Equal(6, Footwork.ElevatedApproach(3, 10, 12).Length(), 4);
        Assert.Equal(9, Footwork.ElevatedApproach(3, 10, 12, 9).Length(), 4);
    }

    [Fact]
    public void FootworkInvestmentUnlocksAndExtendsPursuit()
    {
        Assert.Equal(0, AerialProgress.PursuitWindow(0));
        Assert.Equal(0, AerialProgress.PursuitRange(0));
        for (int rank = 1; rank <= 3; rank++)
        {
            Assert.True(AerialProgress.PursuitWindow(rank) > AerialProgress.PursuitWindow(rank - 1));
            Assert.True(AerialProgress.PursuitRange(rank) > AerialProgress.PursuitRange(rank - 1));
        }
    }
}

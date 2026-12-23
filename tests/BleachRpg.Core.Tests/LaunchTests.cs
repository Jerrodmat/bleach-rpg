using Adventure;
using Xunit;

public class LaunchTests
{
    [Fact]
    public void BothDirectionsRequireAnUnshieldedBossAndOnlyPlayersNeedStagger()
    {
        Assert.True(LaunchProgress.CanLaunch(true,false,false,false,3,0));
        Assert.False(LaunchProgress.CanLaunch(true,false,false,true,3,0));
        Assert.True(LaunchProgress.CanLaunch(true,false,true,true,3,0));
        foreach(bool attacking in new[]{false,true})
        {
            Assert.False(LaunchProgress.CanLaunch(false,false,true,attacking,3,0));
            Assert.False(LaunchProgress.CanLaunch(true,true,true,attacking,3,0));
            Assert.False(LaunchProgress.CanLaunch(true,false,true,attacking,6,0));
            Assert.False(LaunchProgress.CanLaunch(true,false,true,attacking,3,97));
        }
    }

    [Theory]
    [InlineData(30,0,7.5f)]
    [InlineData(60,13,20.5f)]
    [InlineData(120,0,100)]
    public void VictimRisesBeforeTheFlashStepThenBothLandOnTheSurface(int hz,float floor,float peak)
    {
        var arc=new LaunchProgress(peak,floor);
        float start=peak-7.5f;
        Assert.Equal(start,arc.VictimHeight(start,0));
        Assert.True(arc.VictimHeight(start,.14f)>start+3);
        Assert.Equal(start,arc.AttackerHeight(start,floor,.14f));
        Assert.Equal(0,LaunchProgress.Step(.1f));
        Assert.Equal(1,LaunchProgress.Step(LaunchProgress.StepEnd));
        foreach(float beat in new[]{LaunchProgress.First,LaunchProgress.Second,LaunchProgress.Smash})
        {
            Assert.Equal(peak,arc.AttackerHeight(start,floor,beat));
            Assert.Equal(peak,arc.VictimHeight(start,beat));
        }
        float previous=peak;
        for(int tick=0;tick<hz*4;tick++)
        {
            float t=(float)tick/hz;
            float y=arc.VictimHeight(start,t);
            Assert.InRange(y,floor,FlightProgress.Ceiling);
            Assert.InRange(arc.AttackerHeight(start,floor,t),floor,peak);
            if(t<LaunchProgress.Smash)continue;
            Assert.True(y<=previous);
            previous=y;
        }
        Assert.Equal(floor,arc.VictimHeight(start,arc.Impact),3);
        Assert.Equal(floor,arc.AttackerHeight(start,floor,arc.Finish),3);
        Assert.True(arc.AttackerHeight(start,floor,arc.Impact)>floor);
    }

    [Fact]
    public void DefenderCanBreakOutBeforeAnyAirHitButNotAfterTheSmash()
    {
        Assert.False(LaunchProgress.CanEscape(.05f));
        Assert.True(LaunchProgress.CanEscape(LaunchProgress.StepStart));
        Assert.True(LaunchProgress.CanEscape(LaunchProgress.Second));
        Assert.True(LaunchProgress.CanEscape(LaunchProgress.Smash-.01f));
        Assert.False(LaunchProgress.CanEscape(LaunchProgress.Smash));
    }

    [Fact]
    public void AConvertedCounterStartsAFreshThreeHitAirString()
    {
        var flow=new CombatFlow();
        flow.RewardTiming(0);
        flow.Strike(.1f,1);
        Assert.True(flow.Countering);
        flow.StartLaunch();
        for(int i=1;i<=3;i++)
        {
            flow.Strike(.2f+i*.3f,1,true);
            Assert.False(flow.Countering);
            Assert.Equal(i,flow.Step);
        }
        Assert.True(flow.AirSpent);
    }
}

using Adventure;
using Xunit;

public class ReleaseCameraTests
{
    [Theory]
    [InlineData(0f,.085f)]
    [InlineData(.55f,.1125f)]
    [InlineData(1f,.135f)]
    public void WideSilhouetteRevealMatchesExistingUnfoldWindow(float power,float maximum)
    {
        Assert.Equal(0f,ReleaseCameraProgress.Reveal(.13f,power,true,0f));
        Assert.Equal(maximum,ReleaseCameraProgress.Reveal(.32f,power,true,0f),5);
        Assert.Equal(maximum,ReleaseCameraProgress.Reveal(.39f,power,true,0f),5);
        Assert.Equal(maximum*.5f,ReleaseCameraProgress.Reveal(.63f,power,true,0f),5);
        Assert.Equal(0f,ReleaseCameraProgress.Reveal(.87f,power,true,0f));
        Assert.Equal(0f,ReleaseCameraProgress.Reveal(12f,power,true,0f));
    }

    [Fact]
    public void ReducedMotionAndUnarmedOrNonLocalReleaseNeverMoveTheCamera()
    {
        foreach(float age in new[]{0f,.22f,.34f,.54f,.87f})
        {
            Assert.Equal(0f,ReleaseCameraProgress.Reveal(age,1f,false,0f));
            Assert.Equal(0f,ReleaseCameraProgress.Reveal(age,-1f,true,0f));
        }
    }

    [Fact]
    public void ExistingCombatFramingHasPriority()
    {
        float peak=ReleaseCameraProgress.Reveal(.34f,1f,true,0f);
        Assert.Equal(0f,ReleaseCameraProgress.Reveal(.34f,1f,true,1f));
        Assert.Equal(peak*.5f,ReleaseCameraProgress.Reveal(.34f,1f,true,.5f),5);
        Assert.Equal(peak,ReleaseCameraProgress.Reveal(.34f,1f,true,-.5f));
        Assert.Equal(0f,ReleaseCameraProgress.Reveal(.34f,1f,true,2f));
    }

    [Fact]
    public void At60HzTheCueHasOneMonotonicRiseAndFall()
    {
        float prev=0;
        int moving=0;
        for(int frame=0;frame<75;frame++)
        {
            float age=frame/60f;
            float value=ReleaseCameraProgress.Reveal(age,1f,true,0f);
            Assert.InRange(value,0f,.136f);
            // Plateau straddles the 0.39-second mark without a second pulse.
            if(age<.39f) Assert.True(value>=prev);
            else Assert.True(value<=prev);
            if(value>0)moving++;
            prev=value;
        }
        Assert.InRange(moving,43,45);
        Assert.Equal(0f,prev);
    }
}

using Adventure;
using Xunit;

public class CombatCameraArmTests
{
    [Fact]
    public void UnobstructedZoomRemainsImmediate()
    {
        var arm=new CombatCameraArm();
        Assert.Equal(6.8f,arm.Resolve(6.8f,6.8f,0));
        Assert.Equal(2.4f,arm.Resolve(2.4f,2.4f,1f/60));
        Assert.Equal(10f,arm.Resolve(10f,10f,1f/60));
    }

    [Fact]
    public void WallsAlwaysRetractImmediatelyIncludingWhilePaused()
    {
        var arm=new CombatCameraArm();
        Assert.Equal(8f,arm.Resolve(8,8,1f/60));
        Assert.Equal(2f,arm.Resolve(8,2,1f/60));
        Assert.Equal(2f,arm.Resolve(8,8,0));
        Assert.Equal(1.25f,arm.Resolve(8,1.25f,0));
        Assert.True(arm.Resolve(8,8,1f/60)>1.25f);
    }

    [Theory]
    [InlineData(24)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void RecoveryIsCappedMonotoneAndReturnsPromptly(int fps)
    {
        var arm=new CombatCameraArm();
        float dt=1f/fps;
        float previous=arm.Resolve(8,2,dt);
        for(int i=1;i<=fps/2;i++)
        {
            float next=arm.Resolve(8,8,dt);
            Assert.InRange(next,previous,8f);
            Assert.InRange(next-previous,0f,CombatCameraArm.MaxReturnSpeed*dt+.0001f);
            previous=next;
        }
        // Linear until gap reaches 1m, exponential thereafter. After .5s:
        // 8 - exp(-18*(.5-5/18)) = 7.981684m.
        Assert.InRange(previous,7.980f,7.984f);
    }

    [Fact]
    public void OneTickWallFlickerCannotPopTheCameraOut()
    {
        var arm=new CombatCameraArm();
        arm.Resolve(6.8f,6.8f,1f/60);
        for(int i=0;i<12;i++)
        {
            Assert.Equal(2f,arm.Resolve(6.8f,2,1f/60));
            Assert.InRange(arm.Resolve(6.8f,6.8f,1f/60),2f,2.301f);
        }
    }

    [Fact]
    public void TrapChangesRespectLatestClearance()
    {
        var arm=new CombatCameraArm();
        arm.Resolve(8,2,1f/60);
        for(int i=0;i<12;i++)
        {
            float safe=i%3==0?.73f:i%3==1?4f:2.3f;
            Assert.InRange(arm.Resolve(8,safe,1f/60),0f,safe);
        }
    }

    [Fact]
    public void ResetDoesNotInheritOldWallOnRealmChange()
    {
        var arm=new CombatCameraArm();
        arm.Resolve(8,1,1f/60);
        arm.Reset();
        Assert.Equal(7f,arm.Resolve(7,7,1f/60));
    }

    [Fact]
    public void InvalidInputIsFiniteAndConservative()
    {
        var arm=new CombatCameraArm();
        Assert.Equal(0f,arm.Resolve(float.NaN,8,1f/60));
        Assert.Equal(0f,arm.Resolve(8,float.NaN,1f/60));
        Assert.Equal(0f,arm.Resolve(8,8,float.NaN));
        Assert.InRange(arm.Resolve(8,8,1f/60),0f,.301f);
    }
}

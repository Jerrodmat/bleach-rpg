using Adventure;
using Xunit;

public class RiftRivalTests
{
    [Fact] public void EmpoweredPhaseRequiresALivingRivalAtActualGate()
    {
        Assert.False(RiftRivalProgress.Empowered(59,105));
        Assert.True(RiftRivalProgress.Empowered(57,105));
        Assert.True(RiftRivalProgress.Empowered(55,100));
        Assert.False(RiftRivalProgress.Empowered(0,100));
        Assert.False(RiftRivalProgress.Empowered(1,0));
    }
    [Fact] public void CommittedCeroHasExactBoundariesAndSafeSides()
    {
        Assert.True(RiftRivalProgress.Hits(1.35f,7,0,8));
        Assert.True(RiftRivalProgress.Hits(-1.35f,0,2.25f,8));
        Assert.True(RiftRivalProgress.Hits(0,8,-2.25f,8));
        Assert.False(RiftRivalProgress.Hits(1.351f,7,0,8));
        Assert.False(RiftRivalProgress.Hits(0,-.001f,0,8));
        Assert.False(RiftRivalProgress.Hits(0,8.001f,0,8));
        Assert.False(RiftRivalProgress.Hits(0,7,2.251f,8));
        Assert.False(RiftRivalProgress.Hits(float.NaN,7,0,8));
    }
}

using Adventure;
using System.Numerics;
using Xunit;

public sealed class RailRideTests
{
    [Fact]
    public void ContinuousMeasuredPlatformMotionOnlyAccumulatesCarriedDistance()
    {
        var ride=new RailRideProgress();var p=Vector3.Zero;const float dt=1f/60;
        for(int n=0;n<34;n++)
        {
            var next=p+Vector3.UnitZ*(23*dt);
            bool ready=ride.Step(p,next,true,23,dt);p=next;
            if(n<32)Assert.False(ready);
        }
        Assert.Equal(RailRideProgress.Needed,ride.Distance,3);
        Assert.False(ride.Step(p,p+Vector3.UnitZ*.3f,false,23,dt));Assert.Equal(0,ride.Distance);
    }
    [Fact]
    public void NoPlatformNoProofAndTeleportOrDiscontinuityClearsHistory()
    {
        var ride=new RailRideProgress();var p=Vector3.Zero;
        Assert.False(ride.Step(p,p+Vector3.UnitZ,true,0,.1f));
        Assert.False(ride.Step(p,p+Vector3.UnitZ*2.3f,true,23,.1f));p+=Vector3.UnitZ*2.3f;
        Assert.False(ride.Step(p,p+Vector3.UnitZ*2.3f,true,23,.1f));p+=Vector3.UnitZ*2.3f;
        Assert.True(ride.Distance>0);
        Assert.False(ride.Step(p,p+Vector3.UnitZ*20,true,23,.1f));Assert.Equal(0,ride.Distance);
        Assert.False(ride.Step(p,p+Vector3.UnitZ*2.3f,true,23,.1f));p+=Vector3.UnitZ*2.3f;
        var jumped=p+Vector3.UnitX*3;
        Assert.False(ride.Step(jumped,jumped+Vector3.UnitZ*2.3f,true,23,.1f));Assert.Equal(0,ride.Distance);
        Assert.False(ride.Step(p,p+Vector3.UnitZ*2,true,float.NaN,.1f));
    }
}

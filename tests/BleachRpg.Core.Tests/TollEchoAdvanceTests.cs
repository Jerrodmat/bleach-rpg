using Adventure;
using System.Numerics;
using Xunit;

public sealed class TollEchoAdvanceTests
{
    [Theory]
    [InlineData(2.35f)]
    [InlineData(3.6f)]
    public void OnlyPhysicalForwardExitTowardLockedBowQualifies(float radius)
    {
        var center=new Vector3(8,3,14);
        var bow=center+new Vector3(9,0,0);
        Assert.True(TollEchoAdvance.CanMark(center,bow,radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center,radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center+new Vector3(radius-.01f,0,0),radius));
        Assert.True(TollEchoAdvance.Qualifies(center,bow,center+new Vector3(radius+.1f,0,0),radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center-new Vector3(radius+1,0,0),radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center+new Vector3(0,0,radius+1),radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center+new Vector3(radius+.1f,2.26f,0),radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,center+new Vector3(radius+.1f,0,18),radius));
        Assert.False(TollEchoAdvance.Qualifies(center,bow,new Vector3(float.NaN,0,0),radius));
        Assert.False(TollEchoAdvance.CanMark(center,center+new Vector3(radius+.7f,0,0),radius));
    }
}

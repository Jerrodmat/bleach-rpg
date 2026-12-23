using Adventure;
using Xunit;
public class HollowGroundReachTests
{
    [Theory]
    [InlineData(0,3.5f)]
    [InlineData(1,3.75f)]
    [InlineData(2,4.2f)]
    [InlineData(3,3.85f)]
    [InlineData(4,4.3f)]
    [InlineData(5,3.9f)]
    public void GroundReachFollowsAuthoredBodyWidth(int stage,float reach)=>Assert.Equal(reach,Journey.HollowGroundReachAt(stage));
}

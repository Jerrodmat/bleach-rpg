using Adventure;
using Xunit;

public class BruteHingeTests
{
    [Theory]
    [InlineData(0,-1.5f,0,true)]
    [InlineData(0,-3,0,true)]
    [InlineData(1,-1,.5f,true)]
    [InlineData(1.01f,-1,0,false)]
    [InlineData(0,1.5f,0,false)]
    [InlineData(0,-.54f,0,false)]
    [InlineData(0,-3.01f,0,false)]
    [InlineData(0,-1.5f,.51f,false)]
    public void HoldsExactCommittedRearBand(float side,float forward,float height,bool eligible)=>
        Assert.Equal(eligible,BruteHingeProgress.Eligible(side,forward,height));
}

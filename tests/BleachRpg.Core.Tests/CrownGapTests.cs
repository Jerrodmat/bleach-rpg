using Adventure;
using Xunit;

public class CrownGapTests
{
    [Fact]
    public void EarnedGapMatchesRealWaveButNotEscapesAboveOrOutside()
    {
        var crown=ContractAttack.For(11);
        Assert.True(crown.CrownGap(0,3.1f,0,true));
        Assert.True(crown.CrownGap(0,8,.8f,true));
        Assert.True(crown.CrownGap(1.73f,3,0,true));
        Assert.False(crown.CrownGap(1.74f,3,0,true));
        Assert.False(crown.CrownGap(0,8.01f,0,true));
        Assert.False(crown.CrownGap(0,3.1f,.81f,true));
        Assert.False(crown.CrownGap(0,-3.1f,0,true));
        Assert.False(crown.CrownGap(0,3.1f,0,false));
        Assert.False(crown.CrownGap(0,0,0,true));
        for(int x=-90;x<=90;x+=3)
        for(int z=-90;z<=90;z+=3)
        {
            float side=x*.1f,forward=z*.1f;
            bool inside=crown.Contains(11,side,forward,0,false);
            Assert.Equal(inside&&!crown.Contains(11,side,forward,0,true),
                crown.CrownGap(side,forward,0,true));
        }
        Assert.Equal(1.85f,crown.Recovery);
        Assert.Equal(8f,crown.Width);
        Assert.Equal("JUMP THE WAVE",crown.Call);
    }
}

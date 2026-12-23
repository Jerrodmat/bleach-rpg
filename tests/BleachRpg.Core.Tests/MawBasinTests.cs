using Adventure;
using Xunit;

public class MawBasinTests
{
    [Fact] public void BothKillOrdersHaveDifferentPatternAndSameSafeOuterMargin()
    {
        Assert.Equal(MawPattern.Teeth,MawBasinProgress.Pattern(14));
        Assert.Equal(MawPattern.Cross,MawBasinProgress.Pattern(15));
        Assert.Equal(MawPattern.None,MawBasinProgress.Pattern(9));
        Assert.False(MawBasinProgress.Hits(MawPattern.Teeth,0,0,0));
        Assert.True(MawBasinProgress.Hits(MawPattern.Teeth,3.2f,0,0));
        Assert.True(MawBasinProgress.Hits(MawPattern.Teeth,10.5f,0,0));
        Assert.False(MawBasinProgress.Hits(MawPattern.Teeth,10.501f,0,0));
        Assert.True(MawBasinProgress.Hits(MawPattern.Cross,5,0,5));
        Assert.True(MawBasinProgress.Hits(MawPattern.Cross,5,0,-5));
        Assert.False(MawBasinProgress.Hits(MawPattern.Cross,5,0,0));
        Assert.False(MawBasinProgress.Hits(MawPattern.Cross,8,0,8));
        Assert.False(MawBasinProgress.Hits(MawPattern.Cross,5,2.251f,5));
        Assert.False(MawBasinProgress.Hits(MawPattern.Teeth,float.NaN,0,0));
    }
}

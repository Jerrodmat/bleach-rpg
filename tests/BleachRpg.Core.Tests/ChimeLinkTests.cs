using Adventure;
using Xunit;

public class ChimeLinkTests
{
    [Theory]
    [InlineData(0,true,true,false)]
    [InlineData(42.249f,true,true,false)]
    [InlineData(42.25f,true,true,true)]
    [InlineData(63.99f,true,true,true)]
    [InlineData(64,true,false,false)]
    [InlineData(36,false,false,false)]
    public void UsesOriginalExactRangeAndSight(float squared,bool clear,bool connected,bool strained)
    {
        Assert.Equal(connected,ChimeLinkProgress.Connected(squared,clear));
        Assert.Equal(strained,ChimeLinkProgress.Strained(squared));
        Assert.Equal(3f,ChimeLinkProgress.Mute);
    }
}

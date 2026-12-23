using Adventure;
using Xunit;

public sealed class PlatformPulseTests
{
    [Fact]
    public void ExistingTwoFlashWindowsOwnExactlyOneOnsetEach()
    {
        var p=new PlatformPulseProgress();
        Assert.True(p.Observe(0,true,out bool lit));Assert.True(lit);
        Assert.False(p.Observe(.10f,true,out lit));Assert.True(lit);
        Assert.False(p.Observe(.20f,true,out lit));Assert.False(lit);
        Assert.True(p.Observe(.35f,true,out lit));Assert.True(lit);
        Assert.False(p.Observe(.49f,true,out lit));Assert.True(lit);
        Assert.False(p.Observe(.60f,true,out lit));Assert.False(lit);
        Assert.True(p.Observe(1.81f,true,out lit));Assert.True(lit);
        Assert.False(p.Observe(2.03f,true,out lit));Assert.False(lit);
        Assert.True(p.Observe(2.16f,true,out lit));Assert.True(lit);
    }

    [Fact]
    public void AnnouncementDoesNotRepeatAndCanceledOrSkippedWindowsDoNotPlayLater()
    {
        var p=new PlatformPulseProgress();
        Assert.True(p.Observe(0,false,out _));
        Assert.True(p.Observe(.36f,false,out _));
        Assert.False(p.Observe(1.81f,false,out bool lit));Assert.False(lit);
        p.Reset();
        Assert.True(p.Observe(0,true,out _));
        Assert.False(p.Observe(.65f,true,out lit));Assert.False(lit);
        Assert.True(p.Observe(1.85f,true,out _)); // not the skipped second note
        p.Reset();
        Assert.True(p.Observe(0,true,out _)); // new explicit Q owns its own pair
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void InvalidTimeCannotLightOrEmit(float time)
    {
        var p=new PlatformPulseProgress();
        Assert.False(p.Observe(time,true,out bool lit));
        Assert.False(lit);
    }
}

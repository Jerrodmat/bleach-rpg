using Adventure;
using Xunit;

public class PartyReleaseClockTests
{
    [Fact]
    public void LastActiveSnapshotExpiresWithoutAnInactivePacketExactlyOnce()
    {
        var clock=new PartyReleaseClock();
        Assert.False(clock.Expire(10));
        clock.Renew(10,11.5f);
        Assert.False(clock.Expire(10.64f));
        Assert.True(clock.Expire(10.66f));
        Assert.False(clock.Expire(11));
    }

    [Fact]
    public void NormalAgeUpdatesDoNotPrematurelyFoldOrKeepTheFormAliveIndefinitely()
    {
        var clock=new PartyReleaseClock();
        clock.Renew(10,11.5f);
        clock.Renew(10.10f,11.60f);
        Assert.False(clock.Expire(10.64f));
        Assert.True(clock.Expire(10.66f));
    }

    [Fact]
    public void ARealStageAdvanceRenewsTheFullDuration()
    {
        var clock=new PartyReleaseClock();
        clock.Renew(1,11.5f);
        clock.Renew(1.2f,0);
        Assert.False(clock.Expire(1.66f));
        Assert.False(clock.Expire(13.34f));
        Assert.True(clock.Expire(13.36f));
    }

    [Fact]
    public void InactiveOrInvalidSnapshotCannotLeaveASecondPendingFold()
    {
        var clock=new PartyReleaseClock();
        clock.Renew(1,11.5f);
        clock.Clear();
        Assert.False(clock.Expire(2));
        clock.Renew(3,11.5f);
        clock.Renew(float.NaN,0);
        clock.Renew(3.2f,float.NaN);
        Assert.True(clock.Expire(3.66f));
        Assert.False(clock.Expire(9));
    }
}

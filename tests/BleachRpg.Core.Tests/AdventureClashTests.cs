using Adventure;
using BleachRpg.Core.Combat;
using Xunit;

public sealed class AdventureClashTests
{
    static void Until(ClashProgress match,int tick,bool pour=false)
    {
        while(match.Tick<tick && match.Result==ClashWinner.InProgress)match.Advance(pour);
    }

    [Theory]
    [InlineData(false,132)]
    [InlineData(true,240)]
    public void NoInputLosesAndLocksResult(bool beam,int duration)
    {
        var match=new ClashProgress(beam,100);
        Until(match,duration);
        Assert.Equal(ClashWinner.FighterB,match.Result);
        match.Advance(true);
        Assert.Equal(duration,match.Tick);
        Assert.Equal(BeatRating.MissOrSpamLockout,match.Press(true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GoodBeatsWinWithoutSpendingExtraSpirit(bool beam)
    {
        var match=new ClashProgress(beam,100);
        foreach(var beat in match.Beats)
        {
            Until(match,beat-6);
            Assert.Equal(BeatRating.Good,match.Press(false));
            Assert.True(match.Scored(beat));
            Assert.Equal(BeatRating.MissOrSpamLockout,match.Press(true));
        }
        Until(match,match.Duration);
        Assert.Equal(ClashWinner.FighterA,match.Result);
        Assert.Equal(beam?85:100,match.Spirit);
    }

    [Fact]
    public void SurgeWidensTimingWindowAndSpamLocksOut()
    {
        var match=new ClashProgress(false,100);
        Until(match,match.Beats[0]-6);
        Assert.Equal(BeatRating.Perfect,match.Press(true));
        Assert.Equal(85f,match.Spirit);
        Until(match,match.Beats[1]-9);
        Assert.Equal(BeatRating.MissOrSpamLockout,match.Press(false));
        Until(match,match.Beats[1]);
        Assert.False(match.Ready);
        Assert.Equal(BeatRating.MissOrSpamLockout,match.Press(false));
        Assert.False(match.Scored(match.Beats[1]));
    }

    [Fact]
    public void BeamPourNeedsSpiritAndOneWellTimedPulseCanTurnTheFight()
    {
        Assert.Throws<ArgumentOutOfRangeException>(()=>new ClashProgress(true,14));
        var match=new ClashProgress(true,100);
        Until(match,match.Beats[1],true);
        Assert.Equal(BeatRating.Perfect,match.Press(false));
        Until(match,match.Duration,true);
        Assert.Equal(ClashWinner.FighterA,match.Result);
        Assert.InRange(match.Spirit,28.99f,29.01f);
    }
}

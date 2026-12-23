using Adventure;
using Xunit;

public sealed class DuelProgressTests
{
    static void Start(DuelProgress duel)
    {
        int serial = duel.Serial;
        Assert.True(duel.Confirm(serial, true));
        Assert.True(duel.Confirm(serial, false));
        Assert.True(duel.CountingDown);
        Assert.True(duel.Start(serial));
        Assert.True(duel.Fighting);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CountdownRequiresTwoDistinctPlayersAndHostSignal(bool first)
    {
        var duel = new DuelProgress();
        Assert.False(duel.Start(1));
        Assert.False(duel.Finish(1, 150, 0));
        Assert.True(duel.Confirm(1, first));
        Assert.False(duel.Confirm(1, first));
        Assert.False(duel.CountingDown);
        Assert.False(duel.Start(1));
        Assert.True(duel.Confirm(1, !first));
        Assert.True(duel.CountingDown);
        Assert.False(duel.Fighting);
        Assert.False(duel.Start(0));
        Assert.True(duel.Start(1));
        Assert.False(duel.Start(1));
        Assert.False(duel.Confirm(1, first));
    }

    [Fact]
    public void HostAndGuestScoreFromOppositePerspectivesThroughThreeRounds()
    {
        var host = new DuelProgress();
        var guest = new DuelProgress();
        foreach (var (hostHp, guestHp) in new[] { (14, 0), (0, 78), (46, 43) })
        {
            Start(host);
            Start(guest);
            int serial = host.Serial;
            Assert.True(host.Finish(serial, hostHp, guestHp));
            Assert.True(guest.Finish(serial, guestHp, hostHp));
            Assert.Equal(host.Wins, guest.Losses);
            Assert.Equal(guest.Wins, host.Losses);
            Assert.False(guest.Confirm(serial, true));
            Assert.False(host.Finish(serial, 14, 0));
        }
        Assert.True(host.Complete && guest.Complete);
        Assert.Equal("Match won", host.Result);
        Assert.Equal("Match lost", guest.Result);
        Assert.Equal(2, host.Wins);
        Assert.Equal(1, host.Losses);
    }

    [Fact]
    public void TimeoutDrawReplaysRoundAndRejectsDelayedResult()
    {
        var duel = new DuelProgress();
        Start(duel);
        Assert.True(duel.Finish(1, 75, 75));
        Assert.Equal(1, duel.Round);
        Assert.Equal(2, duel.Serial);
        Start(duel);
        Assert.False(duel.Finish(1, 0, 5));
        Assert.True(duel.Finish(2, 72.2f, 72.1f));
        Assert.Equal((1, 0), (duel.Wins, duel.Losses));
    }

    [Fact]
    public void SweepKeepsScoreUntilBothPlayersAcceptRematch()
    {
        var duel = new DuelProgress();
        for (int i = 1; i <= 2; i++)
        {
            Start(duel);
            Assert.True(duel.Finish(i, 0, 12));
        }
        Assert.True(duel.Complete);
        Assert.True(duel.Confirm(3, false));
        Assert.Equal(2, duel.Losses);
        Assert.True(duel.Confirm(3, true));
        Assert.False(duel.Complete);
        Assert.Equal((1, 0, 0), (duel.Round, duel.Wins, duel.Losses));
        Assert.True(duel.Start(3));
        Assert.False(duel.Finish(1, 50, 0));
    }

    [Fact]
    public void RoundRecapCountsContactActualHealingAndParriesAndResetsOnNextFight()
    {
        var duel = new DuelProgress();
        Start(duel);
        Assert.Contains("Aim", duel.Advice);
        duel.RecordStrike(0, 0, 0);
        duel.RecordStrike(2, 0, 30);
        Assert.Contains("heal", duel.Advice);
        duel.RecordStrike(3, 12, 0);
        Assert.Contains("RMB", duel.Advice);
        duel.Parry();
        Assert.True(duel.Finish(1, 45, 0));
        duel.RecordStrike(0, 0, 12);
        duel.Parry();
        Assert.Equal((1, 12, 1), (duel.Hits, duel.Healing, duel.Parries));
        Start(duel);
        Assert.Equal((0, 0, 0), (duel.Hits, duel.Healing, duel.Parries));
        Assert.False(duel.UsedWard);
    }
}

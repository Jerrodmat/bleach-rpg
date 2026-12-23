using Adventure;
using Xunit;

public class BalanceTests
{
    static (int Opening, int Total, float Dps) Chain(int power, int form, int style = 0, bool air = false)
    {
        var flow = new CombatFlow();
        int opening = 0, damage = 0;
        float elapsed = 0;
        for (int step = 1; step <= 3; step++)
        {
            var strike = flow.Strike(elapsed, form, air, style);
            Assert.Equal(step, flow.Step);
            damage += Balance.Basic(power, form, flow, strike.PowerPercent);
            if (step == 2) opening = damage;
            elapsed += strike.Recovery;
        }
        return (opening, damage, damage / elapsed);
    }

    [Fact]
    public void FirstHuntRewardsTheFinisherAndAllowsMoreTimeToReadAWindup()
    {
        var player = new Journey();
        int hp = Balance.FoeHp(0, false, false);
        var chain = Chain(player.Power, 0);
        Assert.True(chain.Opening < hp && hp <= chain.Total);
        float first = Balance.Warning(false, false, false);
        Assert.Equal(first, Balance.Warning(false, false, true));
        Assert.True(first >= Balance.Warning(false, true, false) + .2f);
        Assert.Equal(1.22f, Balance.Warning(true, true, false));
    }

    [Theory]
    [InlineData(1, 107, 77.35)]
    [InlineData(2, 77, 66.04)]
    [InlineData(3, 73, 70.67)]
    [InlineData(4, 73, 74.19)]
    [InlineData(5, 81, 71.49)]
    public void OnAwakeningFreshThievesSurviveTwoHitsAndFallToTheThird(
        int form, int total, double rate)
    {
        var player = new Journey();
        player.Choose(form);
        for (int i = 0; i < 3; i++)
        {
            player.RecordUse((Discipline)i, true);
            player.Defeat();
        }
        Assert.True(player.Awakened);
        var chain = Chain(player.Power, form);
        Assert.Equal(total, chain.Total);
        Assert.Equal(rate, chain.Dps, 2);
        int hp = Balance.FoeHp(player.Realm, false, player.Awakened);
        for (int style = 0; style < (form == 1 ? Kendo.Styles.Length : 1); style++)
        {
            var result = Chain(player.Power, form, style);
            Assert.True(result.Opening < hp && hp <= result.Total);
        }
        Assert.True(hp < Balance.FoeHp(1, false, true));
        Assert.True(hp < Balance.FoeHp(0, true, true));
    }

    [Fact]
    public void UnbuffedDefaultGroundDamagePerSecondStaysWithinTwentyPercentAcrossLevels()
    {
        for (int power = 20; power <= 214; power += 2)
        {
            var rates = Enumerable.Range(1, Journey.RouteCount)
                .Select(form => Chain(power, form).Dps).ToArray();
            Assert.True(rates.Max() <= rates.Min() * 1.2f, $"Power {power}: {string.Join(", ", rates)}");
        }
    }

    [Fact]
    public void AirAndCounterUseTheirOwnDamageWithoutGroundTimingAdjustment()
    {
        for (int form = 1; form <= Journey.RouteCount; form++)
        {
            Assert.Equal(73, Chain(20, form, style: 3, air: true).Total);
            var flow = new CombatFlow();
            flow.RewardTiming(0);
            var strike = flow.Strike(.2f, form, style: 3);
            Assert.True(strike.Counter);
            Assert.Equal(64, Balance.Basic(20, form, flow, strike.PowerPercent));
        }
    }
}

using Adventure;
using Xunit;

public sealed class FightRewardTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OpeningShowsActualRewardsAndLevelOnlyOnce(int route)
    {
        var j = Journey.Begin(route);
        if (j.Opening == OpeningStep.Briefing) j.AcceptOpening();
        string first = j.SoloKillReward();
        Assert.Contains("+45 XP", first);
        Assert.Contains("+5 coins", first);
        Assert.DoesNotContain("Lv ", first);
        Assert.Empty(j.SoloKillReward());
        Assert.Equal(5, j.Coins);

        j.ReadStory(0);
        int before = j.Coins;
        string next = j.SoloKillReward();
        Assert.Contains("+70 XP", next);
        Assert.Contains("+15 coins", next);
        Assert.Contains("Lv 2", next);
        Assert.Equal(before + 15, j.Coins);
        Assert.Equal(2, j.Level);
        Assert.Equal(55, j.Xp);
        Assert.Equal(OpeningStep.Crossing, j.Opening);
    }

    [Fact]
    public void FieldHuntsAndGuardianKeepProgressAndUnlockText()
    {
        var j = Journey.Begin(3);
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        j.CrossOpening();
        j.Investigate();
        for (int i=1; i<=j.Goal; i++)
        {
            string reward = j.SoloKillReward();
            Assert.Contains($"{i}/{j.Goal}", reward);
            Assert.Contains("+20 XP", reward);
            Assert.Contains("+5 coins", reward);
        }
        Assert.DoesNotContain("coins", j.SoloKillReward());
        string boss = j.SoloKillReward(true);
        Assert.Contains("+60 XP", boss);
        Assert.Contains("+40 coins", boss);
        Assert.Contains("Seireitei unlocked", boss);
        Assert.Contains("Cracked Clapper 1/5",boss);
        Assert.Contains("+6% finisher damage",boss);
        Assert.Contains("J · Boss trophies",boss);
        Assert.Equal(new[]{new BossTrophy(1,1)},j.OwnedTrophies());
        Assert.Equal(default,j.Trophy); // earned, not silently equipped
    }

    [Fact]
    public void TrialOnTheSameStrikeReportsOnlyItsOwnExtraCoins()
    {
        var j = Journey.Begin(1);
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(1,1,false,false,2);
        string kill = j.SoloKillReward();
        int beforeTrial = j.Coins;
        string trial = j.OriginHit(0,3,false,false,1);
        string combined = j.WithFightCoins(beforeTrial,kill+" · "+trial);
        Assert.Equal(2, combined.Split("+15 coins").Length-1);
        Assert.Contains("+35 XP",combined);
        Assert.Contains("Sword forms mastered",combined);
        Assert.False(j.ShikaiUnlocked);
        Assert.Equal(beforeTrial+15,j.Coins);
    }

    [Fact]
    public void CappedWalletAndMaxLevelNeverAdvertiseUnearnedCurrencyOrXp()
    {
        var j = System.Text.Json.JsonSerializer.Deserialize<Journey>(
            """{"Route":1,"Level":100,"Training":3,"Awakened":true,"Coins":2147483646}""")!;
        string first = j.SoloKillReward();
        Assert.Contains("+1 coin",first);
        Assert.DoesNotContain(" XP",first);
        Assert.Equal(int.MaxValue,j.Coins);
        Assert.DoesNotContain("coin",j.SoloKillReward());
    }
}

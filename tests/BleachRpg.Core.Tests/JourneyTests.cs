using Adventure;
using Xunit;

public class JourneyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void StoryAndContractsSurviveReload(int route)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".json");
        try
        {
            var j = Journey.Load(path);
            Assert.Equal("Human",j.Race);
            Assert.Equal(1,j.Level);
            j.Choose(route);
            j.Jobs[0]=0;
            j.Errands[0]=1;
            for(int i=0;i<3;i++) { j.RecordUse((Discipline)i, practice:true); j.Defeat(); j.Jobs[0]++; }
            Assert.True(j.Awakened);
            j.Choose(route%Journey.RouteCount+1);
            Assert.Equal(route,j.Route);
            Assert.True(j.Save(path));
            j=Journey.Load(path);
            Assert.Equal(1,j.Errands[0]);
            int coins=j.Coins;
            j.Collect(true);
            j.Collect(true);
            Assert.Equal(coins+18,j.Coins);
            for(int r=0;r<3;r++){
                j.Travel(r);
                Assert.Equal(r,j.Realm);
                Assert.False(j.CanTravel(r+1));
                for(int k=0;k<4;k++)j.Defeat();
                Assert.False(j.BossReady);
                j.Investigate();
                Assert.True(j.Save(path));
                j=Journey.Load(path);
                Assert.True(j.BossReady);
                j.Defeat(true);
                Assert.Equal(r+1,j.Cleared);
            }
            Assert.True(j.Unlocked(4));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1, "Soul Reaper", "Wind Cut", "Dawnfall")]
    [InlineData(2, "Quincy", "Star Arrow", "Nova")]
    [InlineData(3, "Hollow", "Fang Shot", "Rupture")]
    [InlineData(4, "Fullbringer", "Chain Snare", "Chain Break")]
    [InlineData(5, "Arrancar", "Bala", "Cero")]
    public void ReleaseTrialNeedsOrderedHitsAndPaysOnce(int route, string race, string firstArt, string lastArt)
    {
        string path = Path.GetTempFileName();
        try
        {
            var j = new Journey();
            j.Choose(route);
            Assert.Equal("Palm Bolt", j.Skill(1));
            Assert.Equal("", j.OriginHit(0, 1, false, false, 2));
            Assert.Equal("", j.OriginHit(1, 1, false, false, 12));
            for (int i = 0; i < 3; i++)
            {
                j.RecordUse((Discipline)i, true);
                j.Defeat();
            }
            Assert.Equal(race, j.Race);
            Assert.Equal(firstArt, j.Skill(1));
            Assert.Equal(lastArt, j.Skill(4));
            Assert.False(j.OriginComplete);
            Assert.Equal(0, j.OriginStep);
            Assert.Equal("", j.OriginHit(2, 1, false, false, 2));
            Assert.Contains(j.OriginHint, j.OriginChecklist());
            if (route == 2) Assert.Empty(j.OriginHit(1, 1, false, false, 9.99f));
            if (route == 5) Assert.Empty(j.OriginHit(1, 1, false, false, 5.01f));
            int startingCoins = j.Coins;
            string first = j.OriginHit(route is 1 or 3 ? 0 : 1, 1, route == 3, false, route == 2 ? 10 : 5);
            Assert.NotEmpty(first);
            Assert.Equal(1, j.OriginStep);
            Assert.True(j.Save(path));
            j = Journey.Load(path);
            Assert.Equal(1, j.OriginStep);
            Assert.NotEmpty(j.OriginHit(route switch { 1 => 1, 5 => 2, _ => 0 }, 1, route == 2, false, 2));
            Assert.False(j.OriginComplete);
            if (route is 1 or 5)
            {
                Assert.Empty(j.OriginHit(0, 2, false, false, 2));
                Assert.NotEmpty(j.OriginHit(0, 3, route == 5, false, 2));
            }
            else Assert.NotEmpty(j.OriginHit(2, 1, false, false, 2));
            Assert.True(j.Save(path));
            j = Journey.Load(path);
            Assert.True(j.OriginComplete);
            Assert.Empty(j.OriginHint);
            Assert.NotEmpty(j.OriginEnding);
            Assert.Empty(j.OriginHit(2, 1, false, false, 2));
            Assert.Empty(j.OriginHit(0, 3, false, true, 2));
            Assert.Equal(startingCoins + 15, j.Coins);
            Assert.Equal(35, j.Xp);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void CounterCanFinishSwordTrials(int route)
    {
        var j = new Journey();
        j.Choose(route);
        for (int i = 0; i < 3; i++)
        {
            j.RecordUse((Discipline)i, true);
            j.Defeat();
        }
        j.OriginHit(route == 1 ? 0 : 1, 1, false, false, 2);
        j.OriginHit(route == 1 ? 1 : 2, 1, false, false, 2);
        j.OriginHit(0, 1, false, true, 2);
        Assert.True(j.OriginComplete);
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"OriginStep\": 9")]
    [InlineData(", \"OriginStep\": -1")]
    public void LegacyOrInvalidTrialStepPreservesAwakening(string field)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"Route":2,"Training":3,"Level":4,"Awakened":true,"Progress":[2,0,0]""" + field + "}");
            var j = Journey.Load(path);
            Assert.True(j.Awakened);
            Assert.Equal(2, j.Kills);
            Assert.Equal(0, j.OriginStep);
            Assert.NotEmpty(j.OriginHint);
        }
        finally { File.Delete(path); }
    }
}

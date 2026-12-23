using Adventure;
using Xunit;

public class TrainingTests
{
    [Theory]
    [InlineData(Discipline.Zanjutsu)]
    [InlineData(Discipline.Hoho)]
    [InlineData(Discipline.Hakuda)]
    [InlineData(Discipline.Arts)]
    public void AnyThreeDifferentDrillsAwakenAfterHunt(Discipline skip)
    {
        var j = new Journey();
        Assert.False(j.RecordUse(skip, false).Changed);
        Assert.Equal(0, j.Focus);
        j.Choose(2);
        Assert.Equal(1, j.Available);
        for (int i = 0; i < 3; i++) j.Defeat();
        Assert.False(j.Awakened);
        foreach (var d in Enum.GetValues<Discipline>())
        {
            if (d == skip) continue;
            Assert.True(j.RecordUse(d, true).Changed);
            Assert.False(j.RecordUse(d, true).Changed);
            Assert.Equal(1, j.Count(d));
        }
        Assert.Equal("Quincy", j.Race);
        Assert.Equal(3, j.Level);
        Assert.Equal(0, j.Xp);
        Assert.Equal(0, j.Kills);
        j.RecordUse(skip, false);
        Assert.Equal(3, j.Training);
        Assert.Equal(0, j.Xp);
    }

    [Fact]
    public void RepeatedLiveHitsRaiseOnlyMasteryAndStopAtCap()
    {
        var j = new Journey();
        j.Choose(3);
        const Discipline d = Discipline.Hoho;
        for (int i = 1; i <= 50; i++)
        {
            Assert.True(j.RecordUse(d, false).Changed);
            Assert.Equal(i switch { <5 => 1, <12 => 2, <25 => 3, <50 => 4, _ => 5 }, j.Rank(d));
        }
        Assert.False(j.RecordUse(d, false).Changed);
        Assert.Equal(1, j.Training);
        Assert.Equal(15, j.Xp);
        Assert.Equal(10, j.Stats.DodgeCost);
        Assert.Equal(110, j.Stats.Damage(100, d));
        Assert.Equal(100, j.Stats.Damage(100, Discipline.Arts));
    }

    [Fact]
    public void BuildBudgetIsIndependentAndChangesAreAtomic()
    {
        var j = new Journey();
        j.Choose(1);
        var first = default(Build).Adjust(Discipline.Hakuda, 1, j.Focus);
        var second = new Build(0, 0, 0, 1);
        Assert.Equal(first, first.Adjust(Discipline.Arts, 1, j.Focus));
        Assert.Equal(first, first.Adjust(Discipline.Hoho, -1, j.Focus));
        Assert.True(j.Equip(first, second, false));
        Assert.Equal(112, j.MaxHp);
        Assert.Equal(0, j.Available);
        Assert.False(j.Equip(default, new(2,0,0,0), true));
        Assert.Equal(first, j.ActiveBuild);
        Assert.Equal(second, j.BuildB);
        Assert.True(j.Equip(first, second, true));
        Assert.Equal(100, j.MaxHp);
        Assert.Equal(106, j.Stats.Damage(100, Discipline.Arts));
        Assert.True(j.Equip(first, default, true));
        Assert.Equal(1, j.Available);
        Assert.False(new Build(4,0,0,0).Valid(6));
        Assert.False(new Build(-1,0,0,0).Valid(6));
    }

    [Fact]
    public void TechniquesRequireInvestmentNotJustMastery()
    {
        var stats = new TrainingStats(new(1,1,1,1),new(5,5,5,5));
        Assert.False(stats.RefreshShot(true));
        Assert.False(stats.RefreshDash);
        Assert.Equal(0, stats.CounterHeal);
        Assert.Equal(16, stats.ArtCooldown(16, true));
        var combo = stats with { Points = new(2,0,0,2) };
        Assert.True(combo.RefreshShot(true));
        Assert.False(combo.RefreshShot(false));
        Assert.Equal(8, combo.ArtCooldown(16, true));
        Assert.Equal(16, combo.ArtCooldown(16, false));
        var guard = stats with { Points = new(0,3,3,0) };
        Assert.True(guard.RefreshDash);
        Assert.Equal(4, guard.DodgeCost);
        Assert.Equal(12, guard.CounterHeal);
        Assert.Equal(56, guard.Health);
    }

    [Fact]
    public void LegacyCreditAndNewBuildsSurviveReload()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"Route":1,"Training":2,"Xp":30,"Progress":[0,0,0]}""");
            var j = Journey.Load(path);
            Assert.Equal(2, j.Training);
            j.RecordUse(Discipline.Arts, true);
            Assert.Equal(3, j.Training);
            for (int i=0; i<3; i++) j.Defeat();
            Assert.True(j.Awakened);
            j.Investigate();
            while (j.Level < 8)
            {
                for(int i=0; i<4; i++) j.Defeat();
                j.Defeat(true);
            }
            Assert.Equal(6, j.Focus);
            Assert.True(j.Equip(new(3,0,0,3),new(0,2,2,2),true));
            j.RecordUse(Discipline.Arts,false);
            Assert.True(j.Save(path));
            var saved = Journey.Load(path);
            Assert.True(saved.UsingB);
            Assert.Equal(j.BuildA, saved.BuildA);
            Assert.Equal(j.BuildB, saved.ActiveBuild);
            Assert.Equal(2, saved.Count(Discipline.Arts));
            Assert.Equal(0, saved.Available);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void InvalidNewFieldsDoNotEraseQuestProgress()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"Route":3,"Training":1,"Xp":15,"Uses":[50,-2],"BuildA":{"Arts":90}}""");
            var j = Journey.Load(path);
            Assert.Equal(3, j.Route);
            Assert.Equal(1, j.Training);
            Assert.Equal(0, j.Rank(Discipline.Hoho));
            Assert.Equal(1, j.Available);
        }
        finally { File.Delete(path); }
    }
}

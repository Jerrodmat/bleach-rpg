using Adventure;
using Xunit;

public sealed class CharacterArchiveTests : IDisposable
{
    readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("characters-");
    public void Dispose() => directory.Delete(true);
    record Appearance(string Name, int Hair);
    CharacterArchive<Appearance> Archive() => new(directory.FullName,
        a => string.IsNullOrWhiteSpace(a?.Name) ? null : a);
    Appearance Legacy() => new("Wanderer", 7);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void TestSessionCannotReplaceOrCreateSaves(int route)
    {
        var archive = Archive();
        var j = Journey.Begin(route);
        var opening = j.Opening;
        j.TestCoins();
        j.TestLevelUp(5);
        j.TestSkipOpening();
        Assert.Equal((opening, 1, 0, 0), (j.Opening, j.Level, j.Xp, j.Coins));
        string path = Assert.IsType<string>(archive.Create(j, Legacy()));
        var before = File.ReadAllBytes(path);

        j.StartTestRun();
        j.TestSkipOpening();
        Assert.True(j.Awakened && j.CanTravel(0));
        Assert.Equal(1, j.StoryChapter);
        Assert.Equal(3, j.Level);
        if (route == 1) Assert.True(j.ShikaiUnlocked);
        int coins = j.Coins;
        j.TestCoins();
        Assert.Equal(coins + 500, j.Coins);
        j.TestLevelUp(5);
        Assert.Equal(8, j.Level);
        j.TestLevelUp(100);
        Assert.Equal(100, j.Level);
        Assert.False(archive.Write(path, j, new("Other", 1)));
        Assert.Null(archive.Create(j, Legacy()));
        Assert.False(new JourneyArchive(directory.FullName).Save(j));
        Assert.Equal(before, File.ReadAllBytes(path));

        var resumed = Assert.Single(archive.List(Legacy)).Journey;
        Assert.False(resumed.IsTestRun);
        Assert.Equal((opening, 1, 0, 0), (resumed.Opening, resumed.Level, resumed.Xp, resumed.Coins));
        Assert.True(archive.Write(path, resumed, Legacy()));
    }

    [Fact]
    public void SameNameAndOriginKeepSeparateBodiesAndCheckpoints()
    {
        var archive = Archive();
        var first = Journey.Begin(3);
        string? a = archive.Create(first, new("Jun", 2));
        string? b = archive.Create(Journey.Begin(3), new("Jun", 3));
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.NotEqual(a, b);
        first.FinishOpeningFight();
        Assert.True(archive.Write(a, first, new("Mai", 4)));
        var slots = Archive().List(Legacy);
        Assert.Equal(2, slots.Count);
        var resumed = slots.Single(s => s.Path == a);
        Assert.Equal(OpeningStep.Echo, resumed.Journey.Opening);
        Assert.Equal(45, resumed.Journey.Xp);
        Assert.Equal(new("Mai", 4), resumed.Wardrobe);
        var other = slots.Single(s => s.Path == b);
        Assert.Equal(OpeningStep.Hunt, other.Journey.Opening);
        Assert.Equal(new("Jun", 3), other.Wardrobe);
    }

    [Fact]
    public void LegacyJourneysCopyOnceAndOriginalsStayIntact()
    {
        string original = Path.Combine(directory.FullName, "journey-v1.json");
        var old = new Journey();
        old.Choose(1);
        old.Defeat();
        Assert.True(old.Save(original));
        var bytes = File.ReadAllBytes(original);
        var archive = Archive();
        var slot = Assert.Single(archive.List(Legacy));
        Assert.True(slot.Legacy);
        Assert.False(File.Exists(slot.Path));
        Assert.True(archive.Write(slot.Path, slot.Journey, slot.Wardrobe, false));
        Assert.False(archive.Write(slot.Path, slot.Journey, new("Duplicate", 0), false));
        var copy = Assert.Single(Archive().List(Legacy));
        Assert.False(copy.Legacy);
        Assert.Equal(Legacy(), copy.Wardrobe);
        Assert.Equal(1, copy.Journey.Kills);
        Assert.Equal(bytes, File.ReadAllBytes(original));
    }

    [Fact]
    public void InvalidFilesStayUntouchedAndDoNotHideOtherCharacters()
    {
        var archive = Archive();
        string? broken = archive.Create(Journey.Begin(4), new("Akio", 1));
        Assert.NotNull(broken);
        File.WriteAllText(broken, "{");
        archive.Create(Journey.Begin(2), new("", 5));
        archive.Create(Journey.Begin(1), new("Aiko", 3));
        Assert.Equal("Aiko", Assert.Single(archive.List(Legacy)).Wardrobe.Name);
        Assert.Equal(2, archive.Unreadable);
        Assert.Equal("{", File.ReadAllText(broken));
    }
}

using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class OneMorePitchTests : IDisposable
{
    readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("pitch-");
    public void Dispose() => directory.Delete(true);

    [Theory]
    [InlineData(0,1,2)]
    [InlineData(0,2,1)]
    [InlineData(1,0,2)]
    [InlineData(1,2,0)]
    [InlineData(2,0,1)]
    [InlineData(2,1,0)]
    public void EveryOrderAndOriginPaysOnlyForTheRally(int first,int second,int third)
    {
        for (int route=1;route<=Journey.RouteCount;route++)
        {
            var j = Journey.Begin(route);
            Assert.False(j.AtPitchRally);
            Assert.False(j.CallFromStands(PitchSeat.Middle));
            if (route!=3) Assert.True(j.AcceptOpening());
            j.FinishOpeningFight();
            j.ReadStory(0);
            j.FinishOpeningFight();
            if (route==1) OpeningTests.DemonstrateBlade(j);
            Assert.NotEmpty(j.CrossOpening());
            Assert.True(j.AtPitchRally);
            var story = (j.StoryChapter,j.Kills,j.Cleared,j.Objective);
            var coins = j.Coins;
            var xp = j.Xp;
            foreach (int site in new[]{first,second,third})
            {
                Assert.False(j.CallFromStands(PitchSeat.Middle));
                Assert.Equal((coins,xp),(j.Coins,j.Xp));
                Assert.NotEmpty(j.VisitTownSite(site));
                Assert.Empty(j.VisitTownSite(site));
            }
            Assert.True(j.CanCallFromStands);
            Assert.False(j.CallFromStands((PitchSeat)42));
            Assert.False(j.CallFromStands(PitchSeat.Left));
            Assert.Contains("right",OneMorePitch.Hint(PitchSeat.Left));
            Assert.False(j.CallFromStands(PitchSeat.Right));
            Assert.Contains("left",OneMorePitch.Hint(PitchSeat.Right));
            Assert.False(j.SevenLit);
            Assert.Equal("Short, short, long",OneMorePitch.Stripes(PitchSeat.Middle));
            Assert.True(j.CallFromStands(PitchSeat.Middle));
            Assert.False(j.CanCallFromStands);
            Assert.False(j.CallFromStands(PitchSeat.Middle));
            Assert.Equal((coins+10,xp+25),(j.Coins,j.Xp));
            Assert.Equal(story,(j.StoryChapter,j.Kills,j.Cleared,j.Objective));
        }
    }

    [Fact]
    public void EveryLegacyStampCombinationResumesWithoutRepeatingEarnedActions()
    {
        var path = Path.Combine(directory.FullName,"journey.json");
        for (int mask=0;mask<8;mask++)
        {
            var old = new Journey();
            old.Choose(4);
            for (int site=0;site<3;site++)
                if ((mask & (1<<site))!=0) old.VisitTownSite(site);
            Assert.True(old.Save(path));
            var data = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            data.Remove("SevenLit");
            File.WriteAllText(path,data.ToJsonString());
            var j = Journey.Load(path);
            Assert.Equal(old.TownVisits,j.TownVisits);
            Assert.False(j.SevenLit);
            Assert.Equal(mask==7,j.CanCallFromStands);
            for (int site=0;site<3;site++)
                if (!j.VisitedTownSite(site)) Assert.NotEmpty(j.VisitTownSite(site));
            Assert.True(j.CallFromStands(PitchSeat.Middle));
            Assert.True(j.Save(path));
            var loaded = Journey.Load(path);
            Assert.True(loaded.SevenLit);
            Assert.False(loaded.CallFromStands(PitchSeat.Middle));
            for (int site=0;site<3;site++) Assert.Empty(loaded.VisitTownSite(site));
            Assert.Equal((10,25),(loaded.Coins,loaded.Xp));
        }
    }

    [Fact]
    public void TheNumberBelongsToOneCharacterEvenWhenBothShareAnOrigin()
    {
        var archive = new CharacterArchive<string>(directory.FullName, name=>name);
        var j = new Journey();
        j.Choose(2);
        for (int site=0;site<3;site++) j.VisitTownSite(site);
        var first = archive.Create(j,"One");
        var second = archive.Create(j,"Two");
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.True(j.CallFromStands(PitchSeat.Middle));
        Assert.True(archive.Write(first,j,"One"));
        var resumed = archive.List(()=>"Legacy");
        Assert.True(resumed.Single(slot=>slot.Path==first).Journey.SevenLit);
        var other = resumed.Single(slot=>slot.Path==second).Journey;
        Assert.False(other.SevenLit);
        Assert.True(other.CanCallFromStands);
    }
}

using Adventure;
using Xunit;

public sealed class ArtsTests
{
    static Journey Awaken(int route)
    {
        var journey = new Journey();
        journey.Choose(route);
        Assert.False(journey.RecordArt(1)); // Palm Bolt is a prologue drill.
        for (int i=0; i<3; i++)
        {
            journey.RecordUse((Discipline)i,true);
            journey.Defeat();
        }
        Assert.True(journey.Awakened);
        return journey;
    }

    [Fact]
    public void OnlyUnlockedArtsCanAdvance()
    {
        var j = Awaken(5);
        Assert.False(j.RecordArt(0));
        Assert.False(j.RecordArt(3));
        Assert.False(j.RecordArt(4));
        Assert.False(j.RecordArt(5));
        Assert.True(j.RecordArt(1));
        Assert.True(j.RecordArt(2));
        Assert.Equal(0,j.ArtUses(3));
        Assert.Equal(0,j.ArtUses(4));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EachArtGainsTwoIndependentPerks(int route)
    {
        var j = Awaken(route);
        for (int realm=0; realm<2; realm++)
        {
            j.Travel(realm);
            j.Investigate();
            for (int i=0;i<4;i++) j.Defeat();
            j.Defeat(true);
        }
        for (int slot=1; slot<=4; slot++)
        {
            Assert.Equal(0,j.ArtUses(slot));
            for (int count=1; count<=15; count++)
            {
                Assert.True(j.RecordArt(slot));
                Assert.Equal(count,j.ArtUses(slot));
                Assert.Equal(count<5 ? 0 : count<15 ? 1 : 2,j.ArtRank(slot));
            }
            Assert.False(j.RecordArt(slot));
            Assert.Equal(15,j.ArtUses(slot));
            Assert.NotEmpty(j.PreviewPerk(slot,1).Describe(route));
            Assert.NotEmpty(j.PreviewPerk(slot,2).Describe(route));
            Assert.NotEqual(j.PreviewPerk(slot,1),j.PreviewPerk(slot,2));
        }
    }

    [Fact]
    public void ProgressAndRouteBonusesSurviveReload()
    {
        string path = Path.GetTempFileName();
        try
        {
            var j = Awaken(3);
            for (int i=0; i<15; i++) j.RecordArt(1);
            j.RecordArt(2);
            Assert.True(j.Save(path));
            var loaded = Journey.Load(path);
            Assert.Equal(2,loaded.ArtRank(1));
            Assert.Equal(3,loaded.PreviewPerk(1,2).Heal);
            Assert.Equal(1,loaded.ArtUses(2));
            string good = File.ReadAllText(path);
            Assert.Contains("\"Casts\":[15,1,0,0]",good);
            foreach (var corrupt in new[] { "null","[]","[500,-4,0,0]" })
            {
                File.WriteAllText(path,good.Replace("[15,1,0,0]",corrupt));
                var repaired = Journey.Load(path);
                Assert.Equal(3,repaired.Route);
                Assert.Equal(0,repaired.ArtRank(1));
                Assert.True(repaired.RecordArt(1));
                Assert.Equal(1,repaired.ArtUses(1));
            }
        }
        finally { File.Delete(path); }
    }
}

using Adventure;
using Xunit;

public sealed class ReleaseProvenanceTests
{
    static ReleaseVisual Visual(int race,string key)
    {
        int index=Array.FindIndex(SchoolCatalog.Routes[race],s=>s.Name==key);
        Assert.True(index>=0);
        var school=SchoolCatalog.Routes[race][index];
        return new(race,school.Motif,school.Pattern,0,index);
    }

    [Theory]
    [InlineData("Still Mirror","fan concept")]
    [InlineData("Wild Cleaver","canon unnamed")]
    [InlineData("Twin Rivers","canon unverified")]
    [InlineData("Red Salve","Akeiro is Shikai")]
    [InlineData("Black Script","Shin’uchi")]
    [InlineData("Twin Bones","not a Bankai")]
    [InlineData("Backwards Sun","TYBW anime/novel")]
    [InlineData("Twin Harvest","novel")]
    [InlineData("Fate Shuttle","TYBW anime")]
    [InlineData("Furnace Hook","TV-only")]
    public void SoulReaperHigherPhaseQualifiesUnverifiedAndDistinctSourceForms(string key,string provenance)
    {
        var local=Visual(1,key) with {Bankai=true};
        var remote=ReleaseVisual.Read(1,local.Flags(6),out float elapsed);
        string label=ReleaseTitles.StageTitle(remote,remote.At(elapsed));
        Assert.Equal(local,remote);
        Assert.StartsWith("Bankai",label);
        Assert.Contains(provenance,label);
        Assert.EndsWith(local.Equipped!.AdvancedTitle??local.Equipped.Title,label);
    }

    [Theory]
    [InlineData("Night Arc","Bankai · Tensa Zangetsu")]
    [InlineData("Rime Crown","Bankai · Daiguren Hyōrinmaru")]
    [InlineData("Ember Compass","Bankai · Zanka no Tachi")]
    public void KnownBankaiKeepsItsEstablishedTitle(string key,string expected)
    {
        var visual=Visual(1,key) with {Bankai=true};
        Assert.Equal(expected,ReleaseTitles.StageTitle(visual,Manifestation.Bankai));
    }

    [Theory]
    [InlineData("Forked Future","game-original")]
    [InlineData("Polar Shift","form name unverified")]
    [InlineData("Cinder Finger","form unverified")]
    public void QuincyWingedPhaseDoesNotInventAConfirmedName(string key,string provenance)
    {
        var visual=Visual(2,key) with {Vollstandig=true};
        Assert.Contains(provenance,ReleaseTitles.StageTitle(visual,Manifestation.Vollstandig));
        Assert.Contains("Final Form (game progression)",ReleaseTitles.StageTitle(visual,Manifestation.FinalForm));
    }

    [Fact]
    public void ArrancarSecondReleaseDistinguishesCanonFromGameProgression()
    {
        foreach(string key in new[]{"Dark Pinion","Black Antlers"})
        {
            var visual=Visual(5,key);
            Assert.Equal("Resurrección · Murciélago",ReleaseTitles.StageTitle(visual,Manifestation.Resurreccion));
            Assert.Equal("Segunda Etapa · Murciélago",ReleaseTitles.StageTitle(visual,Manifestation.Segunda));
        }
        Assert.Equal("Segunda Etapa (game-original) · Pantera",
            ReleaseTitles.StageTitle(Visual(5,"Blue Prowler"),Manifestation.Segunda));
        Assert.Equal("Resurrección (game phase; technique) · Hierro",
            ReleaseTitles.StageTitle(Visual(5,"Steel Skin"),Manifestation.Resurreccion));
    }

    [Fact]
    public void BountEquipmentRemainsAVisiblyOriginalFullbringAdaptation()
    {
        var fullbringer=Visual(4,"Cross Pendant");
        var bount=Visual(4,"Storm Locket");
        Assert.Equal("Cross of Scaffold",ReleaseTitles.StageTitle(fullbringer,Manifestation.Fullbring));
        Assert.Equal("Fullbring (game adaptation; TV-only Bount) · Messer",
            ReleaseTitles.StageTitle(bount,Manifestation.Fullbring));
    }
}

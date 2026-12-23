using Adventure;
using Xunit;
using System.IO;

public sealed class CoreArtDiscoveryTests
{
    static Journey Load(string json)
    {
        string path=Path.GetTempFileName();
        try{File.WriteAllText(path,json);return Journey.Load(path);}
        finally{File.Delete(path);}
    }
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void GenuineLevel4RewardAdvertisesCoreAndExplicitReviewNeverEquips(int route)
    {
        var j=Load($$"""{"Route":{{route}},"Awakened":true,"Level":3,"Xp":99,"Training":3,"OriginStep":3,"Pages":1,"Realm":0}""");
        Assert.Equal(3,j.Level);var d=new CoreArtDiscoveries();d.Observe(j);Assert.Equal(0,d.Next(j));
        Assert.Contains(j.Skill(3),j.Defeat());Assert.Equal(4,j.Level);
        d.Observe(j);Assert.Equal(3,d.Next(j));Assert.Equal("New core · 3",d.Label(j));
        Assert.True(j.BindSkill(2,0));Assert.Equal("New core · Unbound",d.Label(j));
        var before=j.EquippedSkills();Assert.False(d.Review(j,4));Assert.True(d.Review(j,3));
        Assert.Equal(before,j.EquippedSkills());Assert.Equal(0,d.Next(j));d.Observe(j);Assert.Equal("",d.Label(j));
    }
    [Fact]
    public void ExistingAdvancedSaveIsQuietAndCrossingMakesPreviouslyUnusableCoreAvailable()
    {
        var old=Load("""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":1,"Realm":0}""");
        var d=new CoreArtDiscoveries();d.Observe(old);Assert.Equal(0,d.Next(old));
        var opening=Load("""{"Route":2,"Awakened":true,"Level":4,"Opening":5,"Training":0,"Pages":1,"Realm":0}""");
        Assert.True(opening.OpeningActive&&opening.LearnedSkill(3));
        d.Observe(opening);Assert.Equal(0,d.Next(opening));Assert.NotEmpty(opening.CrossOpening());
        d.Observe(opening);Assert.Equal(3,d.Next(opening));Assert.True(d.Review(opening,3));
        d.Observe(opening);Assert.Equal(0,d.Next(opening));d.Observe(old);Assert.Equal(0,d.Next(old));
    }
    [Fact]
    public void FullExistingBarDoesNotAutoReplaceOnActualLevel6Award()
    {
        var j=Load("""{"Route":5,"Awakened":true,"Level":5,"Xp":139,"Training":3,"OriginStep":3,"Pages":1,"Cleared":2,"Realm":0,"RoostFlags":63,"Hotbar":[1,2,3,5,6,7,8,9,10,11]}""");
        Assert.Equal(5,j.Level);var before=j.EquippedSkills();Assert.DoesNotContain(0,before);
        var d=new CoreArtDiscoveries();d.Observe(j);Assert.Equal(0,d.Next(j));
        Assert.Contains(j.Skill(4),j.Defeat());d.Observe(j);Assert.Equal(4,d.Next(j));
        Assert.Equal("New core · Unbound",d.Label(j));Assert.Equal(before,j.EquippedSkills());
        Assert.True(d.Review(j,4));Assert.Equal(before,j.EquippedSkills());
        Assert.True(j.BindSkill(4,4));Assert.Equal("5",j.KeyForArt(4));d.Observe(j);Assert.Equal(0,d.Next(j));
    }
}

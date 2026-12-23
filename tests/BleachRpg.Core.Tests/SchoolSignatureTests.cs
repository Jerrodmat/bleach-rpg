using Adventure;
using Xunit;

public class SchoolSignatureTests
{
    [Theory]
    [InlineData("Night Arc")]
    [InlineData("Orchid Rain")]
    [InlineData("Winter Veil")]
    [InlineData("Spine Whip")]
    [InlineData("Rime Crown")]
    [InlineData("Viper Reed")]
    [InlineData("Red Loom")]
    [InlineData("Still Mirror")]
    [InlineData("Ember Compass")]
    public void FeaturedSchoolsRetainTwoRealTechniquesWithStageSpecificNames(string school)
    {
        var equipped=System.Linq.Enumerable.Single(SchoolCatalog.Routes[1],s=>s.Name==school);
        Assert.True(equipped.Starter.Attack);
        Assert.True(equipped.Finale.Attack);
        Assert.NotEqual(SchoolSignatureTitles.Name(school,11,false),SchoolSignatureTitles.Name(school,11,true));
        Assert.NotEqual(SchoolSignatureTitles.Name(school,12,false),SchoolSignatureTitles.Name(school,12,true));
        Assert.NotEqual(SchoolSignatureTitles.Name(school,11,false),SchoolSignatureTitles.Name(school,12,false));
        Assert.NotEqual(SchoolSignatureTitles.Name(school,11,true),SchoolSignatureTitles.Name(school,12,true));
        Assert.True(equipped.Starter.Percent>0);
        Assert.True(equipped.Finale.Percent>0);
    }
    [Fact]
    public void AizenPeakIsLabeledFanConcept()
    {
        Assert.Contains("fan-concept",ReleaseTitles.Blades["Still Mirror"].Advanced);
        Assert.StartsWith("Fan Bankai",SchoolSignatureTitles.Name("Still Mirror",12,true));
        Assert.Null(SchoolSignatureTitles.Name("Unrelated",12,true));
        Assert.Null(SchoolSignatureTitles.Name("Night Arc",14,true));
    }
}

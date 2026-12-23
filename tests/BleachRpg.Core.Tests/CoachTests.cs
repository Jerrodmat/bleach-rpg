using Adventure;
using Xunit;

public class CoachTests
{
    [Theory]
    [InlineData(Discipline.Zanjutsu)]
    [InlineData(Discipline.Hoho)]
    [InlineData(Discipline.Hakuda)]
    [InlineData(Discipline.Arts)]
    public void NeverRepeatsCompletedDrills(Discipline opening)
    {
        var j = new Journey();
        Assert.Null(j.SuggestedDrill);
        j.Choose(2);
        Assert.Equal(Discipline.Zanjutsu,j.SuggestedDrill);
        j.RecordUse(opening,true);
        Assert.NotEqual(opening,j.SuggestedDrill);
        for (int i=0;i<2;i++)
        {
            var next = j.SuggestedDrill!.Value;
            Assert.Equal(0,j.Count(next));
            Assert.Contains(j.DrillAction,j.FieldLesson);
            j.RecordUse(next,true);
        }
        Assert.Null(j.SuggestedDrill);
        Assert.Contains("Hold Q",j.FieldLesson);
        Assert.Contains("Star Arrow",j.UnlockLesson);
        Assert.Equal(0,j.SuggestedArt);
        j.Defeat();
        Assert.Contains("LMB",j.FieldLesson);
        j.Defeat();
        Assert.Contains("Shift",j.FieldLesson);
        j.Defeat();
        Assert.Equal(j.Objective,j.FieldLesson);
        Assert.Contains(j.Skill(3),j.UnlockLesson);
        Assert.Contains("chapter 1",j.NextLesson);
        j.ReadStory(0);
        Assert.Contains("chapter 2",j.NextLesson);
        j.ReadStory(1);
        Assert.Contains(j.OriginHint,j.NextLesson);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OnlyRecommendsReachablePerks(int route)
    {
        var j = new Journey();
        j.Choose(route);
        for (int i=0;i<3;i++) { j.Defeat(); j.RecordUse((Discipline)i,true); }
        Assert.Equal(1,j.SuggestedArt);
        j.RecordArt(2);
        Assert.Equal(2,j.SuggestedArt);
        Assert.Contains(j.PreviewPerk(2,1).Describe(route),j.ArtLesson);
        for (int n=1;n<Journey.ArtTrained;n++) j.RecordArt(2);
        Assert.Equal(1,j.SuggestedArt);
        for (int n=0;n<Journey.ArtMastered;n++) j.RecordArt(1);
        Assert.Equal(2,j.SuggestedArt);
        Assert.Contains(j.PreviewPerk(2,2).Describe(route),j.ArtLesson);
        for (int n=0;n<Journey.ArtMastered;n++) j.RecordArt(2);
        Assert.Equal(0,j.SuggestedArt);
        Assert.False(j.Unlocked(3));
        Assert.DoesNotContain("All four arts mastered",j.ArtLesson);
    }
}

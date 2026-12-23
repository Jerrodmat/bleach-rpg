using Adventure;
using Xunit;

public sealed class OpeningTests
{
    internal static void DemonstrateBlade(Journey j)
    {
        Assert.Empty(j.CrossOpening());
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(1,1,false,false,2);
        j.OriginHit(0,3,false,false,1);
        Assert.True(j.AcademyLesson);
        var lesson=new BellflowerTrial(1);
        while(!lesson.Won){lesson.Tick(lesson.Impact);Assert.True(lesson.Answer());}
        Assert.True(j.AcceptBellflower(lesson));
        var release=new ReleaseState();
        release.Land(true,false,false,false);
        Assert.True(release.Start());
        Assert.True(j.DemonstrateShikai(release));
        Assert.Equal(5,j.GuideStep().Done);
    }

    [Theory]
    [InlineData(1,1,1)]
    [InlineData(2,0,0)]
    [InlineData(3,2,3)]
    [InlineData(4,0,0)]
    [InlineData(5,2,5)]
    public void EveryCheckpointReloadsAndHandsOffToTheMainStory(int route, int realm, int form)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".json");
        try
        {
            foreach (bool power in new[] { false, true })
            {
                var j = Journey.Begin(route);
                void Reload(OpeningStep expected)
                {
                    Assert.True(j.Save(path));
                    j = Journey.Load(path);
                    Assert.Equal(route, j.Route);
                    Assert.Equal(expected, j.Opening);
                    Assert.Equal(expected == OpeningStep.None ? 0 : realm,j.Realm);
                    Assert.False(j.InTraining);
                    Assert.Equal(0, j.Kills);
                    Assert.Equal(0, j.Cleared);
                }

                Assert.Equal(form, Journey.StartForm(route));
                Assert.Equal(Journey.RouteName(form), j.Race);
                Assert.False(j.StoryReady);
                Assert.False(j.NeedsClue);
                Assert.Empty(j.CrossOpening());
                j.Travel(0);
                Assert.Equal(realm, j.Realm);
                if (route != 3)
                {
                    Reload(OpeningStep.Briefing);
                    Assert.Empty(j.FinishOpeningFight());
                    Assert.True(j.AcceptOpening());
                }
                else Assert.Contains("Kill", j.OpeningGoal);
                Reload(OpeningStep.Hunt);
                Assert.False(j.AcceptOpening());
                Assert.Empty(j.ReadStory(0));
                j.RecordUse(Discipline.Zanjutsu,false);
                Assert.NotEmpty(j.FinishOpeningFight());
                Reload(OpeningStep.Echo);
                Assert.Empty(j.FinishOpeningFight());
                Assert.Equal(45, j.Xp);
                Assert.True(j.StoryReady);
                Assert.NotEmpty(j.ReadStory(0,power));
                Reload(OpeningStep.Ambush);
                Assert.Equal(power,j.SecondAnswer(0));
                Assert.True(j.Awakened);
                Assert.True(j.Unlocked(2));
                Assert.Empty(j.ReadStory(0,!power));
                Assert.Empty(j.ReadStory(1));
                Assert.NotEmpty(j.FinishOpeningFight());
                Reload(OpeningStep.Crossing);
                Assert.Empty(j.FinishOpeningFight());
                Assert.False(j.StoryReady);
                if(route==1)DemonstrateBlade(j);
                Assert.NotEmpty(j.CrossOpening());
                Reload(OpeningStep.None);
                Assert.Empty(j.CrossOpening());
                Assert.True(j.CanTravel(0));
                Assert.False(j.CanTravel(1));
                Assert.True(j.NeedsClue);
                Assert.Equal(3,j.Level);
                Assert.NotEmpty(j.ReadStory(1));
                Assert.Equal(route!=1 ? StoryTarget.Enemy : power ? StoryTarget.Clue : StoryTarget.Courier,j.GuideStep().Target);
                Assert.Equal(2,j.StoryChapter);
                Reload(OpeningStep.None);
                Assert.Equal(2,j.StoryChapter);
            }
        }
        finally { File.Delete(path); }
    }
}

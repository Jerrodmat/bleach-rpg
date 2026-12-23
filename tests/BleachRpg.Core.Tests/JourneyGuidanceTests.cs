using Adventure;
using Xunit;

public sealed class JourneyGuidanceTests
{
    static void CheckSavedGuidance(Journey journey)
    {
        var path = Path.GetTempFileName();
        try
        {
            Assert.True(journey.Save(path));
            var loaded = Journey.Load(path);
            Assert.Equal(journey.ChapterHeading, loaded.ChapterHeading);
            Assert.Equal(journey.GuideStep(), loaded.GuideStep());
            Assert.Equal(journey.NextUnlock(), loaded.NextUnlock());
            Assert.Equal(journey.ReleasePath, loaded.ReleasePath);
            Assert.Equal(journey.PendingReleaseQuest, loaded.PendingReleaseQuest);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 5)]
    [InlineData(3, 4)]
    [InlineData(4, 5)]
    [InlineData(5, 5)]
    public void OpeningTracksEveryCheckpointUntilTheCrossing(int route, int total)
    {
        var j = Journey.Begin(route);
        for (int done = 0; done < total; done++)
        {
            Assert.Equal(1, j.CurrentChapter);
            Assert.Empty(j.PendingReleaseQuest);
            var step = j.GuideStep();
            var expected = j.AcademyExam ? (0,6) : (done,route==1?4:total);
            Assert.Equal(StoryTarget.Opening,step.Target);
            Assert.Equal(expected,(step.Done,step.Total));
            Assert.Equal(j.OpeningGoal, step.Instruction);
            CheckSavedGuidance(j);
            switch (j.Opening)
            {
                case OpeningStep.Briefing:
                    Assert.True(j.AcceptOpening());
                    break;
                case OpeningStep.Hunt:
                case OpeningStep.Ambush:
                    if (route == 3) Assert.True(j.ConsumeHollow(false));
                    Assert.NotEmpty(j.SoloKillReward());
                    break;
                case OpeningStep.Echo:
                    if (route is 2 or 4)
                    {
                        Assert.Contains(j.OpeningRelic, j.NextUnlock().Requirement);
                        Assert.Empty(j.ReleasePath);
                    }
                    j.ReadStory(0, true);
                    Assert.True(j.Awakened);
                    break;
                case OpeningStep.Crossing:
                    if(route==1)OpeningTests.DemonstrateBlade(j);
                    Assert.NotEmpty(j.CrossOpening());
                    break;
            }
        }
        Assert.False(j.OpeningActive);
        Assert.Equal(route==1?"Bankai":"",j.PendingReleaseQuest);
        Assert.Equal(2, j.CurrentChapter);
        Assert.Equal("Chapter 2", j.GuideStep().Heading);
        j.ReadStory(1);
        Assert.Equal(2, j.CurrentChapter);
        Assert.Equal((0, route==1?1:3), (j.GuideStep().Done, j.GuideStep().Total));
        CheckSavedGuidance(j);
    }

    [Fact]
    public void ShikaiChecklistAndHudFollowRemappedKeysAndLeadToBankaiQuest()
    {
        var j = Journey.Begin(1);
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        j.OriginHit(0, 1, false, false, 1);
        Assert.True(j.BindSkill(7, 1));
        Assert.Equal("Shikai", j.NextUnlock().Title);
        Assert.Equal(1, j.GuideStep().Done);
        Assert.StartsWith("8 ·", j.GuideStep().Instruction);
        Assert.Contains(j.GuideStep().Instruction, j.NextUnlock().Requirement);
        CheckSavedGuidance(j);

        j.OriginHit(1, 1, false, false, 1);
        j.OriginHit(0, 3, false, false, 1);
        Assert.True(j.AcademyLesson);
        OpeningTests.DemonstrateBlade(j);
        Assert.NotEmpty(j.CrossOpening());
        j.ReadStory(1);
        Assert.Equal(StoryTarget.Courier, j.GuideStep().Target);
        Assert.Contains("Bankai",j.NextUnlock().Title);
        Assert.Contains("Warden Shino",j.NextUnlock().Requirement);
        Assert.DoesNotContain("seconds",j.ReleasePath);
        Assert.Equal("Bankai",j.PendingReleaseQuest);
        Assert.True(j.BeginBankaiQuest());
        Assert.Empty(j.PendingReleaseQuest);
    }

    [Fact]
    public void HollowUnlockDistinguishesEarnedKillsFromAvailableEvolution()
    {
        var j = Journey.Begin(3);
        j.ConsumeHollow(false);
        j.FinishOpeningFight();
        Assert.Equal("Medium Hollow", j.NextUnlock().Title);
        Assert.Contains("Cross into Karakura", j.NextUnlock().Requirement);
        Assert.False(j.CanEvolve);
        j.ReadStory(0);
        j.ConsumeHollow(false);
        j.FinishOpeningFight();
        j.CrossOpening();
        j.ReadStory(1);
        foreach (string stage in new[] { "Medium Hollow", "Large Hollow" })
        {
            Assert.Equal(stage, j.NextUnlock().Title);
            if(stage=="Large Hollow") Assert.False(j.CanEvolve);
            HollowEvolutionTests.CompleteCurrentQuest(j);
            Assert.Contains("Requirements met", j.NextUnlock().Requirement);
            Assert.True(j.EvolveHollow());
        }
        Assert.Equal("Menos Grande", j.NextUnlock().Title);
        Assert.Contains("2/3", j.NextUnlock().Requirement);
        Assert.False(j.CanEvolve);
        CheckSavedGuidance(j);
        j.ConsumeHollow(false);
        Assert.False(j.CanEvolve);
        HollowEvolutionTests.CompleteCurrentQuest(j);
        Assert.True(j.EvolveHollow());
        Assert.Equal("Adjuchas", j.NextUnlock().Title);
        Assert.Contains("Tollkeeper", j.NextUnlock().Requirement);
        Assert.Contains("Release trial", j.NextUnlock().Requirement);
    }
}

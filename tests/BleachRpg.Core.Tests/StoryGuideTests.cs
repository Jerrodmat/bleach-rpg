using Adventure;
using Xunit;

public sealed class StoryGuideTests
{
    static Journey Start(int route, bool power)
    {
        var j = new Journey();
        j.Choose(route);
        j.ReadStory(0, power);
        for (int i = 0; i < 3; i++) { j.RecordUse((Discipline)i, true); j.Defeat(); }
        Assert.Contains("Chapter 2", j.GuideStep().Title);
        j.ReadStory(1);
        Assert.Equal(StoryTarget.Enemy, j.GuideStep().Target);
        return j;
    }

    static Journey CourierPath()
    {
        var j = Start(1, false);
        j.OriginHit(0,1,false,false,1);
        Assert.Contains("Wind Cut", j.GuideStep().Instruction);
        j.OriginHit(1,1,false,false,1);
        j.OriginHit(0,3,false,false,1);
        Assert.Equal(StoryTarget.Courier, j.GuideStep().Target);
        j.Errands[0] = 1;
        Assert.Equal(StoryTarget.Relic, j.GuideStep().Target);
        j.Errands[0] = 2;
        Assert.Equal(StoryTarget.Courier, j.GuideStep().Target);
        j.Collect(false);
        Assert.Equal(StoryTarget.Clue, j.GuideStep().Target);
        j.Investigate();
        Assert.Equal(StoryTarget.Enemy, j.GuideStep().Target);
        for (int i = 0; i < 4; i++) j.Defeat();
        Assert.Equal(StoryTarget.Guardian, j.GuideStep().Target);
        j.Defeat(true);
        Assert.Contains("Chapter 3", j.GuideStep().Title);
        return j;
    }

    [Fact]
    public void CourierPathAlwaysPointsToNextInteractionInTheCorrectRealm()
    {
        var j = CourierPath();
        j.ReadStory(2);
        Assert.Equal(StoryTarget.Gate, j.GuideStep().Target);
        j.Travel(1);
        Assert.Equal(StoryTarget.Courier, j.GuideStep().Target);
        Assert.Contains("Ren", j.GuideStep().Instruction);
        j.Errands[1] = 1;
        j.Travel(0);
        Assert.Equal(StoryTarget.Gate, j.GuideStep().Target);
        j.Travel(1);
        Assert.Equal(StoryTarget.Relic, j.GuideStep().Target);
    }

    [Fact]
    public void PatrolBranchFollowsTheTimedFightAndReturnsToItsOriginalHunt()
    {
        var j = CourierPath();
        j.ReadStory(2,true);
        Assert.Contains("Join a faction", j.GuideStep().Instruction);
        Assert.Equal(StoryTarget.Enemy, j.GuideStep(guest:true).Target);
        j.JoinFaction(Banner.Home);
        Assert.Equal(StoryTarget.Enemy, j.GuideStep().Target);
        for (int i = 0; i < 3; i++) j.PatrolKill();
        Assert.Equal(StoryTarget.Invader, j.GuideStep().Target);
        j.Travel(1);
        Assert.Equal(StoryTarget.Gate, j.GuideStep().Target);
        Assert.Contains("Karakura", j.GuideStep().Instruction);
        j.Travel(0);
        j.DefeatInvader(RiftPhase.Herald,0);
        Assert.Contains(Journey.RivalName, j.GuideStep().Instruction);
        j.DefeatInvader(RiftPhase.Rival,0);
        Assert.Equal(StoryTarget.Gate, j.GuideStep().Target);
        Assert.Contains("Seireitei", j.GuideStep().Instruction);
    }

    [Fact]
    public void HollowMasterySwitchesFromHuntingToEvolutionWhenReady()
    {
        var j = Start(3, true);
        j.OriginHit(0,1,true,false,1);
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(2,1,false,false,1);
        Assert.Equal(StoryTarget.Enemy, j.GuideStep().Target);
        foreach (string form in new[] { "Medium Hollow", "Large Hollow", "Menos Grande" })
        {
            j.ConsumeHollow(false);
            HollowEvolutionTests.CompleteCurrentQuest(j);
            Assert.Equal(StoryTarget.None, j.GuideStep().Target);
            Assert.Contains(form, j.GuideStep().Instruction);
            Assert.True(j.EvolveHollow());
            if (form != "Menos Grande") Assert.Equal(StoryTarget.Enemy, j.GuideStep().Target);
        }
        Assert.Equal(StoryTarget.Clue, j.GuideStep().Target);
    }

    [Fact]
    public void QuincyGuidanceTracksReboundArtsAndClosestSchrift()
    {
        var j = Start(2, true);
        j.BindSkill(8,1);
        Assert.StartsWith("9", j.GuideStep().Instruction);
        j.OriginHit(1,1,false,false,14);
        j.OriginHit(0,1,true,false,4);
        j.OriginHit(2,1,false,false,4);
        j.RecordSchriftHit(2,false,4);
        Assert.Contains("Arrow Rain", j.GuideStep().Instruction);
        j.RecordSchriftHit(0,true,4);
        j.RecordSchriftHit(0,true,4);
        Assert.Contains("midair", j.GuideStep().Instruction);
        Assert.Contains("2/3", j.GuideStep().Title);
    }
}

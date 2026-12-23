using Adventure;
using Xunit;

public sealed class StoryTests
{
    static void Awaken(Journey j)
    {
        for (int i=0; i<3; i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        Assert.True(j.Awakened);
    }

    static void Clear(Journey j, int realm)
    {
        j.Travel(realm);
        j.Investigate();
        for (int i=0; i<4; i++) j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
    }

    static void Trial(Journey j)
    {
        void Hit(int slot, bool air=false) => j.OriginHit(slot,3,air,false,j.Route == 2 ? 12 : 2);
        switch (j.Route)
        {
            case 1: Hit(0); Hit(1); Hit(0); break;
            case 2: Hit(1); Hit(0,true); Hit(2); break;
            case 3: Hit(0,true); Hit(0); Hit(2); break;
            case 4: Hit(1); Hit(0); Hit(2); break;
            case 5: Hit(1); Hit(2); Hit(0,true); break;
        }
        Assert.True(j.OriginComplete);
        if(j.Route==5) ArrancarQuestTests.EarnRelease(j);
    }

    static void Master(Journey j)
    {
        switch (j.Route)
        {
            case 1:
                var trial = new BellflowerTrial(1);
                for (int n=0; n<trial.Goal; n++) { trial.Tick(trial.Impact); trial.Answer(); }
                j.AcceptBellflower(trial);
                break;
            case 2:
                for (int n=0; n<3; n++) j.RecordSchriftHit(2,false,5);
                break;
            case 3:
                for (int n=0; n<3; n++) j.ConsumeHollow(false);
                for (int form=0; form<3; form++)
                {
                    HollowEvolutionTests.CompleteCurrentQuest(j);
                    Assert.True(j.EvolveHollow());
                }
                break;
            case 4:
                for (int n=0; n<5; n++) j.TouchKeepsake(2,1,false,false);
                break;
            case 5:
                j.RecallAspect(0,true);
                j.RecallAspect(1,false);
                j.RecallAspect(2,false);
                break;
        }
        Assert.True(j.StoryMastery);
    }

    [Theory]
    [InlineData(true,true)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(false,false)]
    public void EveryOriginAndChoiceCanFinishOnce(bool power, bool patrol)
    {
        var titles = new HashSet<string>();
        var dir = Directory.CreateTempSubdirectory("story-");
        try
        {
            var saves = new JourneyArchive(dir.FullName);
            for (int route=1; route<=Journey.RouteCount; route++)
            {
                var j = saves.Read(route)!;
                void Claim(int page, bool second=false)
                {
                    Assert.True(j.StoryReady);
                    Assert.True(titles.Add(j.SceneAt(page).Title));
                    Assert.NotEmpty(j.StoryHint);
                    int before = j.Coins;
                    Assert.NotEmpty(j.ReadStory(page,second));
                    Assert.Empty(j.ReadStory(page,second));
                    Assert.Equal(before+j.GiftAt(page).Coins,j.Coins);
                    Assert.True(saves.Save(j));
                    j = saves.Resume();
                    Assert.Equal(page+1,j.StoryChapter);
                    Assert.Equal(second,j.SecondAnswer(page));
                }
                Claim(0,power);
                Assert.Empty(j.ReadStory(1));
                Awaken(j);
                Assert.Empty(j.ReadStory(1,true));
                Claim(1);
                Clear(j,0);
                Assert.False(j.StoryReady);
                Trial(j);
                Assert.False(j.StoryReady);
                if (power) Master(j);
                else { Assert.Contains("Aya",j.StoryGoal); j.Errands[0]=2; j.Collect(false); }
                Claim(2,patrol);
                Clear(j,1);
                Assert.False(j.StoryReady);
                if (patrol)
                {
                    j.JoinFaction(Banner.Home);
                    for (int n=0; n<3; n++) j.PatrolKill();
                    j.DefeatInvader(RiftPhase.Herald,0);
                    Assert.False(j.StoryReady);
                    j.DefeatInvader(RiftPhase.Rival,1);
                }
                else { Assert.Contains("Ren",j.StoryGoal); j.Errands[1]=2; j.Collect(false); }
                Claim(3);
                Clear(j,2);
                if (!power) { Assert.False(j.StoryReady); Master(j); }
                Claim(4);
                Assert.False(j.StoryReady);
                Assert.Empty(j.StoryHint);
                Assert.Empty(j.ReadStory(5));
                Assert.Equal(power,j.SecondAnswer(0));
                Assert.Equal(patrol,j.SecondAnswer(2));
            }
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void ExistingCharacterCanCatchUpFromExistingProgress()
    {
        var j = new Journey();
        Assert.False(j.StoryReady);
        Assert.Empty(j.ReadStory(0));
        j.Choose(1);
        Awaken(j);
        Trial(j);
        Master(j);
        for(int n=0;n<3;n++) Clear(j,n);
        j.Errands[1] = 3;
        for(int page=0;page<Journey.StoryLength;page++)
            Assert.NotEmpty(j.ReadStory(page,page==0));
    }
}

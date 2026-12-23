using Adventure;
using Xunit;

public sealed class PathTests
{
    [Fact]
    public void StoryPrioritySurvivesReloadAndKeepsRequiredFormGoals()
    {
        var j=Journey.Begin(2);
        j.AcceptOpening();j.FinishOpeningFight();j.ReadStory(0);j.FinishOpeningFight();
        j.CrossOpening();
        j.ReadStory(1);
        j.ToggleStoryFirst();
        var replay=Reload(j);
        Assert.True(replay.StoryFirst);
        Assert.True(replay.FollowForms);
        replay.OriginHit(1,1,false,false,12);
        replay.OriginHit(0,1,true,false,1);
        replay.OriginHit(2,1,false,false,3);
        Assert.False(replay.FollowForms);
        Assert.Equal(StoryTarget.Courier,replay.GuideStep().Target);
        replay.ToggleStoryFirst();
        Assert.True(replay.FollowForms);
    }

    [Fact]
    public void LockOnFavorsImmediateThreatsButRespectsNearbyAim()
    {
        Assert.True(EnemyProgress.PreferClose(2.8f,22));
        Assert.False(EnemyProgress.PreferClose(2,7));
        Assert.False(EnemyProgress.PreferClose(5,22));
    }

    static Journey Reload(Journey j)
    {
        string path=Path.GetTempFileName();
        try{Assert.True(j.Save(path));return Journey.Load(path);}
        finally{File.Delete(path);}
    }

    [Fact]
    public void RehearsalsExerciseTheRealCatalogWithoutTouchingAnyOrigin()
    {
        int count=0;
        for(int route=1;route<=5;route++)
        {
            var j=Journey.Begin(route);
            Assert.NotEmpty(j.Stakes);
            Assert.NotEmpty(j.NextReward);
            Assert.Equal(3,j.FirstSchools.Distinct().Count());
            foreach(int n in j.FirstSchools)
            {
                Assert.Equal(0,j.Schools[n].Gate);
                Assert.NotEqual("Precision",Journey.PlayStyle(j.Schools[n].Pattern));
            }
            for(int i=0;i<j.Schools.Length;i++)
            {
                var school=j.Schools[i];
                Assert.True(j.PinSchool(i));
                Assert.False(j.Study(i));
                var demo=j.Rehearsal(i);
                Assert.Same(school,demo.ActiveSchool);
                Assert.True(demo.IsTestRun);
                Assert.True(demo.Stats.Technique(school.Stat));
                Assert.Contains(11,demo.EquippedSkills());
                Assert.Contains(12,demo.EquippedSkills());
                Assert.Empty(demo.ProveSchool(school,12,school.Bonus));
                Assert.False(demo.Save(Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json")));
                Assert.Equal(1,j.Level);
                Assert.Null(j.ActiveSchool);
                Assert.Same(school,j.PinnedSchool);
                count++;
            }
            var saved=Reload(j);
            Assert.Equal(j.PinIndex,saved.PinIndex);
            Assert.True(saved.PinSchool(-1));
            Assert.Null(Reload(saved).PinnedSchool);
        }
        Assert.Equal(209,count);
    }

    [Fact]
    public void SearchFindsUnaccentedTitlesMovesAndAdvancedFormsWithoutUnlockingThem()
    {
        var j=Journey.Begin(1);
        int index=Assert.Single(j.FindSchools("daiguren hyorinmaru",null,false));
        var s=j.Schools[index];
        Assert.Equal("Hyōrinmaru",s.Title);
        Assert.Contains(index,j.FindSchools("ICE DRAGON",s.Stat,false));
        Assert.Empty(j.FindSchools("hyorinmaru",null,true));
        Assert.DoesNotContain(index,j.FindSchools("",Discipline.Hakuda,false));
        Assert.Contains(index,j.FindSchools("Frost",null,false));
        Assert.False(j.PinSchool(1000));
        Assert.False(j.Study(index));
    }

    [Fact]
    public void ProofPaysOnlyForAnEquippedBoostedFinaleOnceEvenAfterReload()
    {
        var j=Journey.Begin(1);
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        OpeningTests.DemonstrateBlade(j);
        j.CrossOpening();
        Assert.True(j.PinSchool(1));
        Assert.True(j.Study(1));
        Assert.Null(j.PinnedSchool);
        Assert.True(j.BindSkill(9,12));
        var demo=j.Rehearsal(0);
        Assert.Equal("0",demo.KeyForArt(12));
        Assert.True(demo.BindSkill(2,12));
        Assert.Equal("0",j.KeyForArt(12));
        var s=j.Schools[1];
        int coins=j.Coins,xp=j.Xp;
        Assert.Empty(j.ProveSchool(s,11,s.Bonus));
        Assert.Empty(j.ProveSchool(s,12,0));
        Assert.Empty(j.ProveSchool(j.Schools[3],12,j.Schools[3].Bonus));
        Assert.NotEmpty(j.ProveSchool(s,12,s.Bonus));
        Assert.Equal(xp+Journey.ProofXp,j.Xp);
        Assert.Equal(coins+Journey.ProofCoins,j.Coins);
        var saved=Reload(j);
        Assert.True(saved.Proven(s));
        Assert.True(saved.Study(2));
        Assert.True(saved.Study(1));
        Assert.Equal("0",saved.KeyForArt(12));
        Assert.Empty(saved.ProveSchool(s,12,s.Bonus));
        Assert.Equal(j.Coins,saved.Coins);
    }

    [Fact]
    public void QuickFocusIsReversibleAndOnlyAffectsTheSelectedBuild()
    {
        var j=Journey.Begin(1);
        Assert.True(j.ShiftFocus(Discipline.Hakuda,1));
        Assert.False(j.ShiftFocus(Discipline.Arts,1));
        Assert.False(j.ShiftFocus(Discipline.Hakuda,2));
        Assert.True(j.Equip(j.BuildA,default,true));
        Assert.True(j.ShiftFocus(Discipline.Arts,1));
        Assert.True(j.ShiftFocus(Discipline.Arts,-1));
        Assert.False(j.ShiftFocus(Discipline.Arts,-1));
        Assert.Equal(1,j.BuildA.Hakuda);
        Assert.Equal(default,j.BuildB);
        Assert.True(Reload(j).UsingB);
    }

    [Theory]
    [InlineData(false,2)]
    [InlineData(true,1)]
    public void AmbushUsesTheChosenArtAndCannotPayTwice(bool power,int art)
    {
        var j=Journey.Begin(2);
        j.AcceptOpening();j.FinishOpeningFight();j.ReadStory(0,power);
        int coins=j.Coins;
        var drain=new RelicDrain(power);
        Assert.Equal(art,drain.BreakArt);
        Assert.Equal(135,drain.Hit(136,136,200,art,false));
        Assert.True(drain.Active);
        Assert.Equal(0,drain.Hit(1,136,50,3-art,false));
        Assert.True(drain.Hit(1,136,50,art,false)>50);
        Assert.Equal(DrainStage.Broken,drain.Stage);
        Assert.False(drain.Tick(10));
        Assert.NotEmpty(j.FinishAmbush(drain));
        Assert.Empty(j.FinishAmbush(drain));
        Assert.Equal(coins+15+RelicDrain.Prize,j.Coins);
        Assert.Equal(OpeningStep.Crossing,Reload(j).Opening);
    }

    [Fact]
    public void MissingTheDrainHealsOnceAndStillOpensTheCrossing()
    {
        var j=Journey.Begin(3);
        j.FinishOpeningFight();j.ReadStory(0);
        int before=j.Coins;
        var drain=new RelicDrain(false);
        drain.Hit(80,136,10,0,false);
        Assert.True(drain.Tick(RelicDrain.Window));
        Assert.False(drain.Tick(1));
        Assert.Equal(DrainStage.Fed,drain.Stage);
        Assert.Equal(20,drain.Hit(40,136,20,0,true));
        j.FinishAmbush(drain);
        Assert.Equal(before+15,j.Coins);
        Assert.NotEmpty(j.CrossOpening());
        var other=new RelicDrain(true);
        other.Hit(80,136,10,0,false);
        other.Hit(70,136,10,0,true);
        Assert.Equal(DrainStage.Broken,other.Stage);
    }
}

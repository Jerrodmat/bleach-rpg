using Adventure;
using Xunit;

public sealed class BladeQuestTests
{
    static Journey Reload(Journey journey)
    {
        string path = Path.GetTempFileName();
        try
        {
            Assert.True(journey.Save(path));
            var loaded = Journey.Load(path);
            Assert.Equal(journey.Route, loaded.Route);
            Assert.Equal(journey.Opening, loaded.Opening);
            Assert.Equal(journey.SpiritBond, loaded.SpiritBond);
            Assert.Equal(journey.ShikaiUnlocked, loaded.ShikaiUnlocked);
            Assert.Equal(journey.BankaiProofCount, loaded.BankaiProofCount);
            Assert.Equal(journey.BankaiUnlocked, loaded.BankaiUnlocked);
            return loaded;
        }
        finally { File.Delete(path); }
    }

    static BellflowerTrial Win(int rank)
    {
        var lesson = new BellflowerTrial(rank);
        for (int i = 0; i < lesson.Goal; i++)
        {
            lesson.Tick(lesson.Impact);
            Assert.True(lesson.Answer());
        }
        Assert.True(lesson.Won);
        return lesson;
    }

    static ReleaseState Shikai()
    {
        var release = new ReleaseState();
        release.Land(true, false, false, false);
        Assert.True(release.Start());
        Assert.False(release.Bankai);
        return release;
    }

    static Journey Cadet()
    {
        var j = Journey.Begin(1);
        Assert.True(j.AcceptOpening());
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.ReadStory(0));
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.Equal(OpeningStep.Crossing, j.Opening);
        return j;
    }

    static void SwordDrills(Journey j)
    {
        j.OriginHit(0, 1, false, false, 1);
        j.OriginHit(1, 1, false, false, 2);
        j.OriginHit(0, 3, false, false, 1);
        Assert.True(j.TrialMovesComplete);
    }

    static Journey Graduate()
    {
        var j = Cadet();
        SwordDrills(j);
        Assert.True(j.AcceptBellflower(Win(1)));
        Assert.True(j.DemonstrateShikai(Shikai()));
        Assert.NotEmpty(j.CrossOpening());
        Assert.NotEmpty(j.ReadStory(1));
        return j;
    }

    static void DefeatGuardian(Journey j, int realm)
    {
        j.Travel(realm);
        Assert.Equal(realm, j.Realm);
        j.Investigate();
        for (int i = 0; i < j.Goal; i++) j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
        Assert.Equal(realm + 1, j.Cleared);
    }

    [Fact]
    public void AcademyRequiresDrillsFirstLessonAndAnActualShikaiDemonstration()
    {
        var j = Cadet();
        Assert.Empty(j.CrossOpening());
        Assert.False(j.DemonstrateShikai(Shikai()));
        SwordDrills(j);
        j = Reload(j);
        Assert.False(j.ShikaiUnlocked);
        Assert.Empty(j.CrossOpening());
        Assert.False(j.AcceptBellflower(new BellflowerTrial(1)));
        Assert.True(j.AcceptBellflower(Win(1)));
        Assert.True(j.ShikaiUnlocked);
        Assert.False(j.BeginBankaiQuest());
        Assert.False(j.DemonstrateShikai(new ReleaseState()));
        j = Reload(j);
        Assert.Empty(j.CrossOpening());
        Assert.True(j.DemonstrateShikai(Shikai()));
        j = Reload(j);
        Assert.NotEmpty(j.CrossOpening());
        Assert.Empty(j.CrossOpening());
        Assert.False(j.BankaiUnlocked);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnlyDistinctHitsDuringTheQuestAndActiveShikaiCount(bool finisher, bool counter)
    {
        var j = Graduate();
        var release = Shikai();
        Assert.False(j.RecordShikaiHit(1, false, false, release));
        Assert.True(j.BeginBankaiQuest());
        Assert.False(j.BeginBankaiQuest());
        Assert.False(j.RecordShikaiHit(0, false, false, release));
        Assert.False(j.RecordShikaiHit(4, false, false, release));
        Assert.True(j.RecordShikaiHit(1, false, false, release));
        Assert.False(j.RecordShikaiHit(1, false, false, release));
        release.Tick(ReleaseState.Duration);
        Assert.False(j.RecordShikaiHit(2, false, false, release));
        j = Reload(j);
        Assert.Equal(1, j.BankaiProofCount);
        Assert.False(j.BeginBankaiQuest());
        release = Shikai();
        Assert.False(j.RecordShikaiHit(1, false, false, release));
        Assert.True(j.RecordShikaiHit(2, false, false, release));
        Assert.True(j.RecordShikaiHit(0, finisher, counter, release));
        Assert.False(j.RecordShikaiHit(0, counter, finisher, release));
        Assert.Equal(3, j.BankaiProofCount);
        Assert.False(j.BankaiTrialReady);
        Assert.False(j.CompleteBankai(Win(3)));
        DefeatGuardian(j, 0);
        DefeatGuardian(j, 1);
        Assert.False(j.BankaiTrialReady);
        Assert.True(j.AcceptBellflower(Win(2)));
        Assert.True(j.BankaiTrialReady);
    }

    [Fact]
    public void AllThreeProofsAndSecondBondStillRequireWardenShino()
    {
        var j = Graduate();
        Assert.True(j.BeginBankaiQuest());
        Assert.True(j.AcceptBellflower(Win(2)));
        var release = Shikai();
        Assert.True(j.RecordShikaiHit(0, false, true, release));
        Assert.True(j.RecordShikaiHit(2, false, false, release));
        Assert.True(j.RecordShikaiHit(1, false, false, release));
        DefeatGuardian(j, 0);
        j = Reload(j);
        Assert.False(j.BankaiTrialReady);
        Assert.False(j.CompleteBankai(Win(3)));
        DefeatGuardian(j, 1);
        Assert.True(j.BankaiTrialReady);
    }

    [Fact]
    public void BankaiRequiresShinoAllThreeProofsAndASeparateFinalTrial()
    {
        var j = Graduate();
        Assert.True(j.BeginBankaiQuest());
        Assert.True(j.AcceptBellflower(Win(2)));
        var release = Shikai();
        release.Tick(5);
        Assert.False(release.Bankai);
        Assert.False(release.InvokeBankai(j));
        Assert.True(j.RecordShikaiHit(1, false, false, release));
        Assert.True(j.RecordShikaiHit(2, false, false, release));
        DefeatGuardian(j, 0);
        Assert.False(j.BankaiTrialReady);
        DefeatGuardian(j, 1);
        Assert.False(j.BankaiTrialReady);
        Assert.False(j.CompleteBankai(Win(3)));
        Assert.True(j.RecordShikaiHit(0, true, false, Shikai()));
        j = Reload(j);
        Assert.True(j.BankaiTrialReady);
        Assert.False(j.CompleteBankai(Win(2)));
        Assert.False(j.CompleteBankai(new BellflowerTrial(3)));
        Assert.False(j.BankaiUnlocked);
        Assert.True(j.CompleteBankai(Win(3)));
        j = Reload(j);
        Assert.True(j.BankaiUnlocked);
        Assert.False(j.CompleteBankai(Win(3)));
        Assert.False(new ReleaseState().InvokeBankai(j));
        release = Shikai();
        release.Tick(5);
        Assert.False(release.Bankai);
        Assert.True(release.InvokeBankai(j));
        Assert.True(release.Bankai);
        Assert.False(release.InvokeBankai(j));
        release.Tick(ReleaseState.Duration);
        Assert.False(release.Active);
        Assert.False(release.Bankai);
        Assert.False(release.InvokeBankai(j));
    }

    [Fact]
    public void LegacyGraduateKeepsEarnedShikaiWithoutReceivingBankai()
    {
        var j = new Journey();
        j.Choose(1);
        for (int i = 0; i < 3; i++)
        {
            j.RecordUse((Discipline)i, true);
            j.Defeat();
        }
        SwordDrills(j);
        j = Reload(j);
        Assert.True(j.ShikaiUnlocked);
        Assert.False(j.BankaiUnlocked);
        Assert.False(Shikai().InvokeBankai(j));
        Assert.True(j.BeginBankaiQuest());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OtherOriginsCannotClaimBladeQuests(int route)
    {
        var j = Journey.Begin(route);
        var release = Shikai();
        Assert.False(j.DemonstrateShikai(release));
        Assert.False(j.BeginBankaiQuest());
        Assert.False(j.RecordShikaiHit(1, false, false, release));
        Assert.False(j.CompleteBankai(Win(3)));
        Assert.False(release.InvokeBankai(j));
    }
}

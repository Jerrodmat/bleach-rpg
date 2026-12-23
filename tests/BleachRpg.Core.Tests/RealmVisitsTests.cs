using Adventure;
using Xunit;

public sealed class RealmVisitsTests
{
    static Journey Arrive(int realm)
    {
        var j = new Journey();
        j.Choose(1);
        for (int i=0;i<3;i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        for (int i=1;i<=realm;i++)
        {
            j.Investigate();
            for (int k=0;k<4;k++) j.Defeat();
            j.Defeat(true);
            j.Travel(i);
        }
        Assert.Equal(realm,j.Realm);
        return j;
    }

    [Fact]
    public void BothTrailsAreIndependentAndRequireTheirOwnRealm()
    {
        var j = Arrive(2);
        Assert.Empty(j.AdvanceVisit(1,0));
        Assert.Empty(j.AdvanceVisit(0,0));
        Assert.Empty(j.AdvanceVisit(2,-1));
        Assert.Empty(j.AdvanceVisit(2,2));
        Assert.NotEmpty(j.AdvanceVisit(2,0));
        j.Travel(1);
        Assert.Equal(0,j.RealmVisitStep(1));
        Assert.NotEmpty(j.AdvanceVisit(1,0));
        Assert.NotEmpty(j.AdvanceVisit(1,1));
        Assert.Empty(j.AdvanceVisit(2,1));
        Assert.Equal(1,j.RealmVisitStep(2));
        Assert.Equal(2,j.RealmVisitStep(1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void RevisitingRewardsOnlyOnceAfterReload(int realm)
    {
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var j=Arrive(realm);
            int coins=j.Coins;
            for(int i=0;i<3;i++)
            {
                Assert.Equal(coins,j.Coins);
                Assert.NotEmpty(j.AdvanceVisit(realm,i));
                Assert.True(j.Save(file));
                j=Journey.Load(file);
                Assert.Equal(i+1,j.RealmVisitStep(realm));
                Assert.Empty(j.AdvanceVisit(realm,i));
            }
            Assert.Empty(j.AdvanceVisit(realm,3));
            Assert.Equal(coins+15,j.Coins);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void DuneSongMovesFromLongestCrystalToShortestToMiddle()
    {
        Assert.Equal(new[] {0,2,1,-1,-1},Enumerable.Range(0,5).Select(DuneMelody.Note));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void EitherPathCanCallTheFirstGuardianWithoutGivingFakeKills(int realm)
    {
        var control = Arrive(realm);
        control.Investigate();
        for (int site=0;site<3;site++) control.AdvanceVisit(realm,site);
        for (int k=0;k<4;k++) control.Defeat();
        control.Defeat(true);
        for(int kills=0;kills<=4;kills++)
        foreach(bool clueFirst in new[]{false,true})
        {
            var j=Arrive(realm);
            j.Jobs[realm]=0;
            for(int k=0;k<kills;k++) j.Defeat();
            if(clueFirst) j.Investigate();
            for(int site=0;site<3;site++)
            {
                Assert.Equal(clueFirst && kills==4,j.BossReady);
                j.AdvanceVisit(realm,site);
            }
            Assert.Equal(clueFirst,j.BossReady);
            Assert.Equal(kills,j.Kills);
            if(!clueFirst) j.Investigate();
            Assert.True(j.BossReady);
            Assert.Equal(0,j.Jobs[realm]);
            j.Defeat(true);
            Assert.Equal((control.Coins,control.Level,control.Xp),(j.Coins,j.Level,j.Xp));
            Assert.Equal(realm+1,j.Cleared);
            Assert.False(j.BossReady);
            Assert.Empty(j.AdvanceVisit(realm,2));
            for(int k=0;k<4;k++){Assert.False(j.BossReady);j.Defeat();}
            Assert.True(j.BossReady);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TrailEarnsPersonalCreditOnceAcrossReloadAndPartyDeeds(int realm)
    {
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var j=Arrive(realm);
            var ally=Arrive(realm);
            ally.Investigate();
            for(int site=0;site<3;site++)j.AdvanceVisit(realm,site);
            Assert.True(j.Save(file));
            j=Journey.Load(file);
            Assert.False(j.BossReady);
            var share=new SharedStoryProgress();
            share.Receive(j,1,realm,SharedDeed.Clue,true,false);
            Assert.True(j.BossReady);
            share.Receive(j,2,realm,SharedDeed.Guardian,true,false);
            new SharedStoryProgress().Receive(ally,2,realm,SharedDeed.Guardian,true,false);
            Assert.Equal(realm,ally.Cleared);
            Assert.Equal(realm+1,j.Cleared);
            Assert.Equal(1,j.PartyHunts);
            Assert.Empty(share.Receive(j,2,realm,SharedDeed.Guardian,true,false));
            Assert.True(j.Save(file));
            j=Journey.Load(file);
            Assert.False(j.BossReady);
            Assert.False(j.TrailAvailable);
        }
        finally { File.Delete(file); }
    }
}

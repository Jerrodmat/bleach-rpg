using Adventure;
using Xunit;

public sealed class RealmAftermathTests
{
    static Journey Arrive(int realm)
    {
        var j=new Journey();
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

    [Theory]
    [InlineData(true,true)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(false,false)]
    public void BothPersonalChoicesSurviveRealmChangesWithoutPayingOrChangingHunts(bool posted,bool decoy)
    {
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var j=Arrive(1);
            void Reload()
            {
                Assert.True(j.Save(file));
                j=Journey.Load(file);
            }
            var dispatch=posted ? DispatchCase.Posted : DispatchCase.Confidential;
            var shelter=decoy ? ScoutPack.Decoy : ScoutPack.Defended;
            for (int i=0;i<3;i++)
            {
                Assert.False(j.TraceOrder(DispatchCase.Copied));
                Assert.NotEmpty(j.AdvanceVisit(1,i));
            }
            Reload();
            Assert.True(j.HasRealmAftermath);
            Assert.False(j.BossReady);
            Assert.False(j.TraceOrder(dispatch));
            Assert.False(j.GuidePack(ScoutPack.Tracked));
            Assert.True(j.TraceOrder(DispatchCase.Copied));
            Assert.False(j.BossReady);
            j.Investigate();
            Assert.True(j.BossReady);
            j.Defeat(true);
            Assert.False(j.TrailAvailable);
            Reload();
            var before=(j.Xp,j.Coins,j.Kills,j.Cleared,j.BossReady);
            Assert.False(j.TraceOrder(DispatchCase.Copied));
            Assert.True(j.TraceOrder(DispatchCase.Forgery));
            Assert.True(j.TraceOrder(dispatch));
            Assert.False(j.TraceOrder(DispatchCase.Posted));
            Assert.False(j.TraceOrder(DispatchCase.Confidential));
            Assert.Equal(before,(j.Xp,j.Coins,j.Kills,j.Cleared,j.BossReady));
            j.Travel(2);
            j.Investigate();
            for (int i=0;i<3;i++)
            {
                Assert.False(j.GuidePack(ScoutPack.Tracked));
                Assert.NotEmpty(j.AdvanceVisit(2,i));
            }
            Assert.True(j.BossReady);
            before=(j.Xp,j.Coins,j.Kills,j.Cleared,j.BossReady);
            Assert.False(j.GuidePack(ScoutPack.Sheltered));
            Assert.True(j.GuidePack(ScoutPack.Tracked));
            Assert.False(j.GuidePack(shelter));
            Assert.True(j.GuidePack(ScoutPack.Sheltered));
            Reload();
            Assert.True(j.GuidePack(shelter));
            Assert.False(j.GuidePack(ScoutPack.Defended));
            Assert.False(j.GuidePack(ScoutPack.Decoy));
            Assert.Equal(before,(j.Xp,j.Coins,j.Kills,j.Cleared,j.BossReady));
            j.Travel(1);
            Reload();
            Assert.Equal(dispatch,j.Dispatch);
            Assert.Equal(shelter,j.Scouts);
            Assert.True(j.HasRealmAftermath);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void TheTeamBusNeedsBothTheCheerAndASafeCrossing()
    {
        var j=new Journey();
        j.Choose(1);
        for (int i=0;i<3;i++) { j.RecordUse((Discipline)i,true); j.Defeat(); j.VisitTownSite(i); }
        Assert.True(j.CallFromStands(PitchSeat.Middle));
        Assert.Equal(Passage.None,j.LocalPassage);
        j.Investigate();
        for(int i=0;i<4;i++)j.Defeat();
        j.Defeat(true);
        Assert.Equal(Passage.Ballpark,j.LocalPassage);
        j.Travel(1);
        Assert.Equal(Passage.None,j.LocalPassage);
        j.Travel(0);
        Assert.Equal(Passage.Ballpark,j.LocalPassage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyTheChosenAlliesUnlockTheirRoutesAfterVictory(bool publicOrder)
    {
        var j=Arrive(1);
        j.Investigate();
        for(int i=0;i<3;i++)j.AdvanceVisit(1,i);
        j.TraceOrder(DispatchCase.Copied);
        j.TraceOrder(DispatchCase.Forgery);
        j.TraceOrder(publicOrder?DispatchCase.Posted:DispatchCase.Confidential);
        Assert.Equal(Passage.None,j.LocalPassage);
        j.Defeat(true);
        Assert.Equal(publicOrder?Passage.NorthGate:Passage.Approach,j.LocalPassage);
        j.Travel(2);
        j.Investigate();
        for(int i=0;i<3;i++)j.AdvanceVisit(2,i);
        j.Defeat(true);
        Assert.Equal(Passage.None,j.LocalPassage);
        j.GuidePack(ScoutPack.Tracked);
        j.GuidePack(ScoutPack.Sheltered);
        Assert.Equal(Passage.None,j.LocalPassage);
        j.GuidePack(publicOrder?ScoutPack.Decoy:ScoutPack.Defended);
        Assert.Equal(publicOrder?Passage.Moonwell:Passage.Ribs,j.LocalPassage);
        j.Travel(0);
        Assert.Equal(Passage.None,j.LocalPassage);
    }

    [Fact]
    public void OnlyTheCurrentPairOfShadowsRespondsAtGroundLevel()
    {
        for (int row=0;row<3;row++)
        {
            float x=row==1 ? 42 : 34;
            float z=-88+row*5;
            Assert.Equal(1,RibShadows.Step(row,x,0,z));
            Assert.Equal(-1,RibShadows.Step(row,76-x,0,z));
            Assert.Equal(0,RibShadows.Step(row,x,4,z));
            Assert.Equal(0,RibShadows.Step(row,x,0,z+5));
            Assert.Equal(0,RibShadows.Step(row,38,0,z));
            Assert.Equal(1,RibShadows.Step(row,x,0,z));
        }
        Assert.Equal(0,RibShadows.Step(-1,34,0,-93));
        Assert.Equal(0,RibShadows.Step(3,34,0,-73));
    }
}

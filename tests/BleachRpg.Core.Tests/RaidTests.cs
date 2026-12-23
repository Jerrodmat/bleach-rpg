using Adventure;
using Xunit;

public class RaidTests
{
    [Fact]
    public void SoloCanWalkBothSealsAndFinishEveryDamageGate()
    {
        var raid=new RaidProgress();
        Assert.Equal(0,raid.Damage(460,460,800));
        raid.Tick(0,1,1);
        raid.Tick(2,1,0);
        raid.Tick(4,1,2);
        Assert.Equal(RaidPhase.Retreat,raid.Phase);
        Assert.Equal(0,raid.Damage(460,460,800));
        Assert.Equal(RaidPhase.Retreat,raid.Tick(6,1,0));
        Assert.Equal(230,raid.Damage(460,460,800));
        raid.BeginSeals(6,true);
        Assert.Equal(0,raid.Lights);
        Assert.Equal(0,raid.Damage(230,460,800));
        raid.Tick(7,1,2);
        raid.Tick(8,1,1);
        Assert.Equal(RaidPhase.Gather,raid.Tick(10,1,0));
        Assert.Equal(230,raid.Damage(230,460,800));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void PartyMustSplitButOnePlayerCanRecoverAfterAMiss(int size)
    {
        var raid=new RaidProgress();
        raid.Tick(0,size,1);
        raid.Tick(3,size,2);
        Assert.Equal(2,raid.Lights);
        Assert.Equal(RaidPhase.Seals,raid.Phase);
        Assert.Equal(RaidPhase.Seals,raid.Tick(9,size,0));
        raid.Tick(10,size,1);
        raid.Tick(11,size,2);
        Assert.Equal(RaidPhase.Retreat,raid.Tick(13,size,0));
        Assert.InRange(raid.Damage(460,460,100),35,63);
        raid.Tick(14,1,0);
        Assert.Equal(100,raid.Damage(460,460,100));
        raid.Tick(18,size,0);
        Assert.Equal(RaidPhase.Gather,raid.Phase);
    }

    [Fact]
    public void SplitWorksImmediatelyAndLosingATeammateUnlocksSolo()
    {
        var raid=new RaidProgress();
        raid.Tick(1,4,3);
        Assert.Equal(RaidPhase.Retreat,raid.Phase);
        raid.BeginSeals(5,true);
        raid.Tick(6,2,1);
        raid.Tick(7,1,0);
        raid.Tick(8,1,2);
        Assert.Equal(RaidPhase.Gather,raid.Phase);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ClearsPersistPerRealmWithoutProgressingOrdinaryHunts(int route)
    {
        var j=new Journey();
        j.Choose(route);
        Assert.Empty(j.WinRaid());
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            for(int realm=0;realm<3;realm++)
            {
                j.Travel(realm);
                j.Investigate();
                for(int i=0;i<4;i++)j.Defeat();
                j.Defeat(true);
                Assert.False(j.RaidCleared);
                int before=j.Coins;
                Assert.NotEmpty(j.WinRaid());
                Assert.Equal(before+30,j.Coins);
                Assert.True(j.Save(path));
                j=Journey.Load(path);
                Assert.True(j.RaidCleared);
                Assert.Contains("Encore",j.WinRaid());
                Assert.Equal(before+38,j.Coins);
                Assert.Equal(0,j.Kills);
                Assert.Equal(realm+1,j.Cleared);
                Assert.Equal((realm+1)*2,j.RaidWins);
            }
            j.Travel(0);
            Assert.True(j.RaidCleared);
        }
        finally { File.Delete(path); }
    }
}

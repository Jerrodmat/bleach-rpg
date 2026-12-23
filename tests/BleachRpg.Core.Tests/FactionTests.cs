using Adventure;
using Xunit;

public class FactionTests
{
    static Journey Awaken(int route)
    {
        var j=new Journey();
        j.Choose(route);
        Assert.False(j.JoinFaction(Banner.Home));
        for (int i=0;i<3;i++)
        {
            j.RecordUse((Discipline)i,true);
            j.Defeat();
        }
        Assert.True(j.Awakened);
        return j;
    }

    static void Trigger(Journey j)
    {
        Assert.True(j.PatrolKill());
        Assert.True(j.PatrolKill());
        Assert.Equal(2,j.PatrolCount);
        Assert.Equal(RiftPhase.Quiet,j.Invasion);
        Assert.True(j.PatrolKill());
        Assert.Equal(RiftPhase.Herald,j.Invasion);
        Assert.Equal(0,j.PatrolCount);
        Assert.False(j.PatrolKill());
        Assert.False(j.JoinFaction(Banner.None));
        Assert.Empty(j.DefeatInvader(RiftPhase.Rival,0));
        Assert.NotEmpty(j.DefeatInvader(RiftPhase.Herald,1));
        Assert.Equal(RiftPhase.Rival,j.Invasion);
        Assert.Empty(j.DefeatInvader(RiftPhase.Herald,0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EachOriginCanEarnAndChangeFactionBenefits(int route)
    {
        var j=Awaken(route);
        Assert.False(j.JoinFaction((Banner)77));
        Assert.False(j.PatrolKill());
        Assert.True(j.JoinFaction(Banner.Home));
        Assert.Equal(j.HomeFaction,j.FactionName);
        Assert.Equal(106,j.FactionStrike(0,100,false));
        Assert.Equal(100,j.FactionStrike(1,100,false));
        int coins=j.Coins;
        int firstHp=j.RivalHp;
        for(int n=0;n<2;n++)
        {
            Trigger(j);
            Assert.NotEmpty(j.DefeatInvader(RiftPhase.Rival,1));
            Assert.Equal(RiftPhase.Quiet,j.Invasion);
            Assert.Empty(j.DefeatInvader(RiftPhase.Rival,1));
        }
        Assert.Equal(coins+60,j.Coins);
        Assert.Equal(0,j.Kills);
        Assert.True(j.RivalHp>firstHp);
        Assert.Equal("Scout",j.Standing);
        Assert.Equal(109,j.FactionStrike(0,100,false));
        Assert.True(j.JoinFaction(Banner.Lantern));
        Assert.Equal(106,j.FactionStrike(1,100,false));
        Assert.Equal(100,j.FactionStrike(0,100,false));
        Assert.Equal(2,j.Reputation(Banner.Home));
        Assert.True(j.JoinFaction(Banner.None));
        Assert.False(j.PatrolKill());
    }

    [Theory]
    [InlineData(0,6,"Recruit")]
    [InlineData(1,6,"Recruit")]
    [InlineData(2,9,"Scout")]
    [InlineData(3,9,"Scout")]
    [InlineData(4,12,"Sentinel")]
    [InlineData(5,12,"Sentinel")]
    [InlineData(6,15,"Warden")]
    public void FactionChoiceRankPreviewUsesActualDamageTier(int renown,int bonus,string rank)
    {
        var j=Awaken(4);
        Assert.True(j.JoinFaction(Banner.Home));
        for(int n=0;n<renown;n++){Trigger(j);Assert.NotEmpty(j.DefeatInvader(RiftPhase.Rival,1));}
        Assert.Equal(bonus,Journey.FactionBonusAt(renown));
        Assert.Equal(rank,Journey.FactionRankAt(renown));
        Assert.Equal(rank,j.Standing);
        Assert.Equal(bonus,j.FactionBonus(Banner.Home));
        Assert.Equal(100+bonus,j.FactionStrike(0,100,false));
        Assert.True(j.JoinFaction(Banner.Lantern));
        Assert.Equal(renown,j.Reputation(Banner.Home));
        Assert.Equal(bonus,j.FactionBonus(Banner.Home));
        Assert.Equal(106,j.FactionStrike(1,100,false));
        Assert.Equal("Recruit",j.Standing);
    }

    [Fact]
    public void TravelingPausesInvasionAndReloadKeepsRivalMemory()
    {
        var j=Awaken(4);
        j.Investigate();
        for (int i=0;i<4;i++) j.Defeat();
        j.Defeat(true);
        j.JoinFaction(Banner.Lantern);
        Trigger(j);
        j.DefeatInvader(RiftPhase.Rival,0);
        Trigger(j);
        j.AdvanceRift(10);
        j.Travel(1);
        Assert.False(j.LocalRift);
        Assert.Empty(j.AdvanceRift(100));
        Assert.Empty(j.DefeatInvader(RiftPhase.Rival,4));
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var resumed=Journey.Load(path);
            Assert.Equal(80,resumed.RiftSeconds);
            Assert.Equal("Karakura Town",resumed.RiftRealm);
            resumed.Travel(0);
            Assert.True(resumed.LocalRift);
            Assert.Equal(55,resumed.FactionStrike(0,100,true));
            Assert.Equal(100,resumed.FactionStrike(0,100,false));
            Assert.Equal(106,resumed.FactionStrike(1,100,true));
            Assert.NotEmpty(resumed.AdvanceRift(80));
            Assert.Empty(resumed.AdvanceRift(80));
            Assert.Equal(1,resumed.RiftLosses);
            Assert.Equal(1,resumed.RiftWins);
            Assert.Equal(0,resumed.Reputation(Banner.Lantern));
            Assert.Equal(0,resumed.RivalResistance);
            Assert.Equal(RiftPhase.Quiet,resumed.Invasion);
            Trigger(resumed);
            resumed.DefeatInvader(RiftPhase.Rival,2);
            Assert.Equal(2,resumed.RivalResistance);
        }
        finally { File.Delete(path); }
    }
}

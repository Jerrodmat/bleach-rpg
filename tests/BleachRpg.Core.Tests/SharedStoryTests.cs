using Adventure;
using Xunit;

public class SharedStoryTests
{
    [Fact]
    public void ShareWithNearbyLivingOriginsAndTheFinisher()
    {
        Assert.True(SharedStoryProgress.Eligible(1,100,32,false));
        Assert.False(SharedStoryProgress.Eligible(2,100,32.01f,false));
        Assert.True(SharedStoryProgress.Eligible(5,100,33,true));
        Assert.False(SharedStoryProgress.Eligible(5,0,1,false));
        Assert.False(SharedStoryProgress.Eligible(0,100,1,false));
    }

    static Journey Begin(int route, bool mastery)
    {
        var journey = new Journey();
        journey.Choose(route);
        journey.ReadStory(0,mastery);
        journey.Jobs[0] = 0;
        for (int i = 0; i < 3; i++) journey.RecordUse((Discipline)i,true);
        return journey;
    }

    [Fact]
    public void SharedKillAdvancesDifferentStoriesWithoutDecidingForEitherPlayer()
    {
        var holder = Begin(1,true);
        var archer = Begin(2,false);
        foreach (var j in new[]{holder,archer})
        {
            var party = new SharedStoryProgress();
            Assert.Empty(party.Receive(j,1,0,SharedDeed.Clue,true,false));
            for (int serial=2;serial<=4;serial++)
            {
                Assert.NotEmpty(party.Receive(j,serial,0,SharedDeed.Hunt,true,false));
                Assert.Empty(party.Receive(j,serial,0,SharedDeed.Hunt,true,false));
            }
            Assert.True(j.Awakened);
            Assert.Equal(3,j.Jobs[0]);
            Assert.Equal(1,j.StoryChapter);
            Assert.Equal(PartyTask.Read,j.SharedTask);
            Assert.Equal(0,j.OriginStep);
            j.ReadStory(1);
            Assert.NotEmpty(party.Receive(j,5,0,SharedDeed.Clue,true,false));
            Assert.Empty(party.Receive(j,6,0,SharedDeed.Clue,true,false));
            Assert.Empty(party.Receive(j,7,0,SharedDeed.Relic,true,false));
            j.Errands[0]=1;
            Assert.NotEmpty(party.Receive(j,8,0,SharedDeed.Relic,true,false));
            Assert.Empty(party.Receive(j,9,0,SharedDeed.Relic,true,false));
            Assert.Equal(2,j.Errands[0]);
            Assert.Equal(PartyTask.Release,j.SharedTask);
            for(int serial=10;serial<=13;serial++)party.Receive(j,serial,0,SharedDeed.Hunt,true,false);
            Assert.True(j.BossReady);
            party.Receive(j,14,0,SharedDeed.Guardian,true,false);
            Assert.True(j.CanTravel(1));
            Assert.False(j.StoryReady);
            Assert.Equal(2,j.StoryChapter);
        }
        Assert.True(holder.SecondAnswer(0));
        Assert.False(archer.SecondAnswer(0));
        Assert.NotEqual(holder.PartyMemory,archer.PartyMemory);
    }

    [Fact]
    public void WrongRealmAndStaleEventCannotCompleteGuardianOrBounty()
    {
        var j = Begin(3,false);
        var party = new SharedStoryProgress();
        Assert.Empty(party.Receive(j,10,1,SharedDeed.Hunt,true,false));
        Assert.Empty(party.Receive(j,9,0,SharedDeed.Hunt,true,false));
        Assert.Equal(0,j.Jobs[0]);
        party.Receive(j,11,0,SharedDeed.Guardian,true,false);
        Assert.False(j.CanTravel(1));
        Assert.Equal(0,j.Kills);
        Assert.Equal(0,j.Jobs[0]);
        Assert.Equal(0,j.HollowKills);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EachRealmMemoryPaysOnceAcrossReconnectsAndSaves(int route)
    {
        var j = Begin(route,false);
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var memories = new HashSet<string>();
            for (int realm=0;realm<3;realm++)
            {
                j.Travel(realm);
                Assert.Equal(realm,j.Realm);
                var party=new SharedStoryProgress();
                Assert.Empty(j.PartyMemory);
                party.Receive(j,1,realm,SharedDeed.Hunt,false,false);
                Assert.Equal(0,j.PartyHunts);
                for(int serial=2;serial<=3;serial++)
                    party.Receive(j,serial,realm,SharedDeed.Hunt,true,false);
                int coins=j.Coins;
                Assert.Contains("Party memory",party.Receive(j,4,realm,SharedDeed.Hunt,true,false));
                Assert.Equal(coins+5+5+realm*3,j.Coins);
                Assert.Equal(3,j.PartyHunts);
                Assert.NotEmpty(j.PartyMemory);
                Assert.True(memories.Add(j.PartyMemory));
                Assert.True(j.Save(path));
                j=Journey.Load(path);
                Assert.Equal(3,j.PartyHunts);
                Assert.Contains(j.PartyMemory,memories);
                party=new SharedStoryProgress();
                for(int serial=1;serial<=4;serial++)
                    Assert.DoesNotContain("Party memory",party.Receive(j,serial,realm,SharedDeed.Hunt,true,false));
                party.Receive(j,5,realm,SharedDeed.Clue,true,false);
                party.Receive(j,6,realm,SharedDeed.Guardian,true,false);
                Assert.Equal(realm+1,j.Cleared);
            }
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RiftAssistNeverSettlesAnExistingPersonalInvasion()
    {
        var j = Begin(5,false);
        Assert.Empty(j.SharedRiftWin());
        for (int i=0;i<3;i++) j.Defeat();
        j.JoinFaction(Banner.Home);
        for(int i=0;i<3;i++) j.PatrolKill();
        int coins=j.Coins;
        Assert.NotEmpty(j.SharedRiftWin());
        Assert.Empty(j.SharedRiftWin());
        Assert.Equal(1,j.RiftWins);
        Assert.Equal(RiftPhase.Herald,j.Invasion);
        Assert.Equal(coins,j.Coins);
        Assert.Equal(0,j.Reputation(Banner.Home));
        Assert.Equal(-1,j.RivalResistance);
    }
}

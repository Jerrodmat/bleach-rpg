using Adventure;
using Xunit;

public sealed class DistrictTests
{
    [Fact]
    public void EveryCrossingHasADistinctResponseAndRestoresOnlyLocalChanges()
    {
        var stories = new HashSet<string>();
        for (int origin=1; origin<=Journey.RouteCount; origin++)
        {
            var j = new Journey();
            j.Choose(origin);
            for (int i=0; i<3; i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
            j.JoinFaction(Banner.Home);
            for (int realm=0; realm<3; realm++)
            {
                j.Travel(realm);
                Assert.False(j.RaidCleared);
                Assert.False(j.WestHeld);
                Assert.All(Settlement.All.Where(s=>s.Realm==realm),s=>Assert.False(j.Settled(s.Origin)));
                j.Investigate();
                for (int i=0; i<4; i++) j.Defeat();
                j.Defeat(true);
                // Every gate opens without joining a party or completing any side activity.
                Assert.Equal(realm+1,j.Cleared);
                if (realm==0) {
                    var post=Settlement.All.First(s=>s.Realm==0);
                    Assert.True(j.RestorePost(post,post.Correct));
                }
                if (realm!=1) {
                    j.ClaimWest();
                    Assert.Contains(j.HomeFaction,j.DistrictReport);
                }
                j.WinRaid();
                Assert.NotEmpty(j.DistrictReport);
                Assert.True(stories.Add(j.DistrictReport));
            }
            Assert.Equal(1,j.SettlementCount);
            j.Travel(0);
            Assert.True(j.RaidCleared && j.WestHeld && j.SupplyPacked);
            j.Travel(1);
            Assert.True(j.RaidCleared);
            Assert.False(j.WestHeld);
        }
        Assert.Equal(15,stories.Count);
    }
}

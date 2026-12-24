using Adventure;
using Xunit;
using Pair=Adventure.Journey.InstinctPair;

public sealed class LastInstinctTests
{
    // Build only through Adjuchas using the same ordered Journey actions.
    static Journey InstinctHunter()
    {
        var q=Journey.Begin(3);
        q.ConsumeHollow(false);q.FinishOpeningFight();q.ReadStory(0,true);
        q.ConsumeHollow(false);q.FinishOpeningFight();q.CrossOpening();q.ReadStory(1);
        q.EvolveHollow();q.RecordHollowHit(1,false,false,false,false);q.EvolveHollow();
        q.OriginHit(0,1,true,false,2);q.OriginHit(0,1,false,false,2);q.OriginHit(2,0,false,false,2);
        q.Investigate();
        for(int i=0;i<q.Goal;i++){q.ConsumeHollow(false);q.Defeat();}
        q.RecordHollowHit(0,false,true,false,false);q.EvolveHollow();
        q.ToggleMutation(HollowMutation.Talons);
        q.RecordHollowHit(2,false,false,false,true);q.RecordHollowHit(0,true,false,false,true);
        q.ConsumeHollow(true);q.Defeat(true);q.EvolveHollow();
        q.ToggleMutation(HollowMutation.Marrow);
        for(int realm=1;realm<=2;realm++)
        {
            q.Travel(realm);q.Investigate();
            for(int i=0;i<q.Goal;i++){q.ConsumeHollow(false);q.Defeat();}
            q.ConsumeHollow(false);q.Defeat(true);
        }
        q.Travel(0);
        return q;
    }

    [Fact]
    public void OlderReleasedKillAndTwelveHuntsDoNotSubstituteForEitherAdjuchasProof()
    {
        var j=InstinctHunter();
        Assert.True(j.HuntedInRelease);
        Assert.Equal(12,j.HollowKills);
        Assert.Equal(4,j.HollowEvolutionStage);
        Assert.False(j.CanCompareInstincts);
        Assert.Null(Pair.Plan(j,HollowMutation.Talons));
        Assert.False(j.EvolveHollow());
        Assert.False(j.RecordHollowHit(1,false,false,false,false));
        Assert.True(j.RecordHollowHit(1,false,false,false,true));
        Assert.False(j.EvolveHollow());
        Assert.True(j.ConsumeHollow(true));
        Assert.True(j.EvolveHollow());
        Assert.False(j.CanCompareInstincts);
        Assert.True(j.ToggleMutation(HollowMutation.Glands));
        Assert.True(j.CanCompareInstincts);
        Assert.Null(Pair.Plan(j,HollowMutation.Siphon));
        Assert.Null(Pair.Plan(j,(HollowMutation)99));
    }

    [Fact]
    public void TwelveOrderedExchangesKeepThreeSlotsAndAllProgressReceipts()
    {
        static bool Hit(Pair p,Journey j,HollowMutation m)=>m switch
        {
            HollowMutation.Marrow=>p.Contact(j,0,3,false,false),
            HollowMutation.Talons=>p.Contact(j,0,1,false,false),
            HollowMutation.Glands=>p.Contact(j,2,0,false,false),
            _=>p.Contact(j,0,1,true,false)
        };
        foreach(var give in Enum.GetValues<HollowMutation>())
        foreach(var take in Enum.GetValues<HollowMutation>())
        {
            if(take==give)continue;
            Journey Full()
            {
                var j=InstinctHunter();j.ConsumeHollow(true);j.RecordHollowHit(1,false,false,false,true);
                Assert.True(j.EvolveHollow());
                foreach(var m in Enum.GetValues<HollowMutation>())
                    if(j.HasMutation(m)!=(m!=take))Assert.True(j.ToggleMutation(m));
                return j;
            }
            var a=Full();var clone=Full();
            var saved=(a.Coins,a.Xp,a.Level,a.Cleared,a.HollowKills,a.HollowEvolutionStage);
            var prior=a.CurrentOriginGear();
            var pair=Assert.IsType<Pair>(Pair.Plan(a,give));
            Assert.Equal(take,pair.Take);
            Assert.False(Hit(pair,a,take));
            Assert.False(Hit(pair,clone,give));
            Assert.True(Hit(pair,a,give));
            Assert.False(pair.Exchange(a));
            Assert.False(pair.Contact(a,3,3,true,true));
            Assert.True(Hit(pair,a,take));
            Assert.Equal(prior,a.CurrentOriginGear());
            Assert.False(pair.Exchange(clone));
            Assert.True(a.ToggleMutation(give));
            Assert.False(pair.Exchange(a));
            var clean=Assert.IsType<Pair>(Pair.Plan(clone,give));
            Assert.True(Hit(clean,clone,give));Assert.True(Hit(clean,clone,take));
            Assert.True(clean.Exchange(clone));Assert.False(clean.Exchange(clone));
            Assert.True(clone.HasMutation(take));Assert.False(clone.HasMutation(give));
            Assert.Equal(3,clone.EquippedMutations);
            Assert.Equal(clean.WouldBe,Pair.Plan(clone,take)!.Was);
            Assert.Equal(saved,(clone.Coins,clone.Xp,clone.Level,clone.Cleared,clone.HollowKills,clone.HollowEvolutionStage));
        }
    }
}

using Adventure;
using Xunit;

public class PartyTests
{
    [Fact]
    public void LeaderAlwaysOccupiesSeatZeroAndThereAreOnlyThreeGuestSpots()
    {
        var roster=new PartyProgress();
        Assert.False(roster.Add(7));
        Assert.True(roster.Add(1));
        Assert.Equal(0,roster.Number(1));
        Assert.False(roster.Remove(1));
        Assert.False(roster.Add(0));
        Assert.True(roster.Add(13));
        Assert.True(roster.Add(22));
        Assert.True(roster.Add(5));
        Assert.False(roster.Add(11));
        Assert.True(roster.Remove(22));
        Assert.True(roster.Add(11));
        Assert.Equal(2,roster.Number(11));
        Assert.Equal(3,roster.Number(5));
    }

    [Fact]
    public void LateJoinerReceivesSparseSeatsWithoutColliding()
    {
        var roster=new PartyProgress();
        Assert.True(roster.Add(1,0));
        Assert.True(roster.Add(45,3));
        Assert.False(roster.Add(45,2));
        Assert.False(roster.Add(31,3));
        Assert.False(roster.Add(31,4));
        Assert.True(roster.Add(31,1));
    }

    [Fact]
    public void EveryoneIncludingTheLeaderMustReadyUpAgainAfterRejoining()
    {
        var roster=new PartyProgress();
        roster.Add(1);
        Assert.True(roster.SetReady(1,true));
        Assert.False(roster.AllReady);
        roster.Add(31);
        Assert.False(roster.SetReady(21,true));
        Assert.True(roster.SetReady(31,true));
        Assert.True(roster.AllReady);
        Assert.False(roster.SetReady(31,true));
        Assert.True(roster.SetReady(1,false));
        Assert.False(roster.AllReady);
        roster.SetReady(1,true);
        roster.Remove(31);
        roster.Add(31);
        Assert.False(roster.IsReady(31));
        Assert.False(roster.AllReady);
    }

    [Fact]
    public void AidNeedsALivingWoundedAllyInRangeAndHasASeparateCooldown()
    {
        var roster=new PartyProgress();
        roster.Add(1);roster.Add(31);
        Assert.False(roster.TryAid(1,1,0,10,100,0));
        Assert.False(roster.TryAid(3,1,0,10,100,0));
        Assert.False(roster.TryAid(1,3,0,10,100,0));
        Assert.False(roster.TryAid(1,31,13,10,100,0));
        Assert.False(roster.TryAid(1,31,0,100,100,0));
        Assert.False(roster.TryAid(1,31,0,0,100,0));
        Assert.False(roster.TryAid(1,31,float.NaN,10,100,0));
        Assert.True(roster.TryAid(1,31,12,10,100,0));
        Assert.True(roster.TryRally(1,0));
        Assert.False(roster.TryRally(1,4));
        Assert.True(roster.TryRally(1,5));
        Assert.True(roster.TryAid(31,1,12,10,100,10));
        Assert.False(roster.TryAid(1,31,12,10,100,19));
        Assert.True(roster.TryAid(1,31,12,10,100,20));
    }
}

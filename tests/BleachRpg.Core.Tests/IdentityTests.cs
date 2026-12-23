using Adventure;
using Xunit;

public class IdentityTests
{
    // Pair each opener with a plausible but unsuccessful follow-up first.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EachOriginHasItsOwnFollowUpAndRecovery(int form)
    {
        var track=new IdentityProgress();
        void Open(float t)=>track.Connect(form,t,form is 2 or 4?1:0,3,form==3,false,false,form==2?8:2,0,0);
        IdentityProgress.Bonus Finish(float t,bool correct)=>track.Connect(form,t,
            form==1?(correct?2:0):form==5?1:0,1,form==3&&!correct,false,true,
            form==4?(correct?3.5f:4):form==5&&!correct?5:6,correct?3:2,0);

        Assert.Equal(default,Finish(0,true));
        Open(1);
        Assert.True(track.Prepared(1));
        Assert.Equal(default,Finish(2,false));
        var bonus=Finish(3,true);
        Assert.True(bonus.Spirit>0);
        switch(form){
            case 1: Assert.Equal(2,bonus.Ward);break;
            case 2: Assert.Equal(1.5f,bonus.First);break;
            case 3: Assert.Equal(14,bonus.Heal);break;
            case 4: Assert.Equal(1,bonus.Second);break;
            case 5: Assert.True(bonus.Step);break;
        }
        Open(4);
        Assert.False(track.Prepared(4));
        Assert.True(track.Resting(8.99f));
        Open(9);
        Assert.True(track.Prepared(9));
        Assert.False(track.Prepared(12));
        Assert.Equal(default,Finish(12,true));
    }

    [Fact]
    public void WardRewardsCounterAndTracksQuickLinks()
    {
        var track=new IdentityProgress();
        track.Connect(1,0,0,1,false,false,false,3,0,0);
        Assert.False(track.Prepared(0));
        track.Connect(1,1,0,3,true,true,false,4,0,0);
        Assert.Equal(1.5f,track.Connect(1,2,1,0,false,false,false,7,0,0).Ward);
    }

    [Fact]
    public void RepositionUsesHorizontalMotionAndRequiresLongOpener()
    {
        var track=new IdentityProgress();
        track.Connect(2,0,1,0,false,false,false,7.99f,8,3);
        Assert.False(track.Prepared(0));
        track.Connect(2,1,1,0,false,false,false,8,8,3);
        Assert.False(track.Repositioned(8,3));
        Assert.True(track.Repositioned(8,0));
        Assert.Equal(default,track.Connect(2,2,0,1,false,false,false,5.9f,8,0));
        Assert.Equal(default,track.Connect(2,2,0,1,false,false,false,float.NaN,8,0));
        Assert.NotEqual(default,track.Connect(2,2,0,1,false,false,false,6,8,0));
    }
}

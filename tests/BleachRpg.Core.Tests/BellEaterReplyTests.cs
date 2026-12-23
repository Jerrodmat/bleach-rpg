using Adventure;
using Xunit;

public sealed class BellEaterReplyTests
{
    [Theory]
    [InlineData(0,1f,2)]
    [InlineData(0,6f,3)]
    [InlineData(1,1f,2)]
    [InlineData(1,6f,3)]
    [InlineData(2,1f,2)]
    [InlineData(2,6f,3)]
    public void OneResponseReadsFirstImpactPositionAndSharesPriorBudget(int realm,float radial,int replyId)
    {
        var reply=(RaidPhase)replyId;
        var r=new RaidProgress(realm,false,true);
        r.BeginSeals(0,true);
        r.Tick(.5f,1,1);r.Tick(1,1,2);
        Assert.True(r.ReplyFirst);Assert.Equal(RaidPhase.Gather,r.Phase);
        Assert.Null(r.Tick(2.9f,1,0,radial<=5?6:1)); // not committed yet
        Assert.Equal(RaidPhase.Gather,r.Tick(3,1,0,radial));
        Assert.True(r.ReplyActive);Assert.Equal(reply,r.Phase);
        Assert.Equal(3+RaidProgress.ReplyWarning,r.Until);
        Assert.Equal(0,r.Damage(200,400,1000));
        int first=r.Impact(RaidPhase.Gather,true,false);
        float until=r.Until;
        Assert.Null(r.Tick(until-.01f,1,0,radial<=5?6:1));
        Assert.Equal(reply,r.Phase);
        Assert.Equal(reply,r.Tick(until,1,0,radial<=5?6:1)); // new positions cannot change the lock
        Assert.False(r.ReplyActive);Assert.Equal(0,r.Echo);
        Assert.Equal(RaidPhase.Exposed,r.Phase);
        Assert.Equal(until+RaidProgress.Opening,r.Until);
        Assert.Equal(r.Impact(RaidPhase.Gather),first+r.Impact(reply,true,true));
        Assert.Equal(200,r.Damage(200,400,1000));
        r.Tick(r.Until,1,0,radial);
        var next=reply==RaidPhase.Retreat?RaidPhase.Gather:RaidPhase.Retreat;
        Assert.Equal(next,r.Phase);Assert.False(r.ReplyFirst);
        Assert.Equal(next,r.Tick(r.Until,1,0,radial));
        Assert.Equal(RaidPhase.Exposed,r.Phase);
        Assert.Equal(0,r.Echo);
    }

    [Fact]
    public void AbsentParticipantAndLegacyModesDoNotChangeCadence()
    {
        var solo=new RaidProgress(0,false,true);
        solo.BeginSeals(0,true);solo.Tick(1,1,1);solo.Tick(2,1,2);
        // Existing solo simulation pauses with no participant. On return with no valid radial, preserve the one-wave opening.
        Assert.Null(solo.Tick(4,0,0));
        Assert.Equal(RaidPhase.Gather,solo.Phase);
        Assert.Equal(RaidPhase.Gather,solo.Tick(4,1,0));
        Assert.Equal(RaidPhase.Exposed,solo.Phase);
        Assert.False(solo.ReplyActive);
        var old=new RaidProgress(0,false,false);
        old.BeginSeals(0,true);old.Tick(1,1,1);old.Tick(2,1,2);
        Assert.Equal(RaidPhase.Gather,old.Tick(4,1,0,1));
        Assert.Equal(RaidPhase.Exposed,old.Phase);
        Assert.Equal(30,old.Impact(RaidPhase.Gather,true,true));
        var dread=new RaidProgress(0,true,true);
        dread.BeginSeals(0,true);dread.Tick(1,1,1);dread.Tick(2,1,2);
        Assert.Equal(RaidPhase.Gather,dread.Tick(4,1,0,1));
        Assert.Equal(RaidPhase.Echo,dread.Phase);
        Assert.Equal(RaidProgress.DreadWaveDamage(0),dread.Impact(RaidPhase.Gather,true,true));
    }
}

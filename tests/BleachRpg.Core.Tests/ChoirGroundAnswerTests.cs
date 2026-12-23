using Adventure;
using Xunit;

public class ChoirGroundAnswerTests
{
    static GuardianMind AfterLeap(bool late,bool clean)
    {
        var mind=new GuardianMind();
        Assert.Equal(GuardianMove.Pounce,mind.Commit(2,6,false,postSignature:late).Move);
        mind.ObserveChoirLeap(late,clean);
        return mind;
    }

    [Fact]
    public void AResolvedLateLeapEscapeChangesOnlyTheNextCloseTurn()
    {
        var late=AfterLeap(true,true);
        Assert.True(late.CanCommitAt(2,2.5f,false));
        var attack=late.Commit(2,2.5f,false,postSignature:true);
        Assert.True(late.ChoirGroundAnswer);
        Assert.Equal(GuardianAttack.For(GuardianMove.Tremor),attack);
        Assert.Equal("Jump the shock",attack.Cue);
        Assert.True(attack.Hits(4.99f,0,.69f));
        Assert.False(attack.Hits(5.01f,0,0));
        Assert.False(attack.Hits(0,0,.71f));
        Assert.Equal(GuardianMove.Bite,late.Commit(2,2.5f,false,postSignature:true).Move);
        Assert.False(late.ChoirGroundAnswer);
    }

    [Fact]
    public void OrdinaryHitGuardPhaseAndDistanceDoNotArmTheResponse()
    {
        foreach(var mind0 in new[]{AfterLeap(false,true),AfterLeap(true,false)})
        {
            var mind=mind0;
            Assert.Equal(GuardianMove.Bite,mind.Commit(2,2.5f,false,postSignature:true).Move);
            Assert.False(mind.ChoirGroundAnswer);
        }
        var far=AfterLeap(true,true);
        Assert.Equal(GuardianMove.Cero,far.Commit(2,6,false,postSignature:true).Move);
        Assert.False(far.ChoirGroundAnswer);
        Assert.Equal(GuardianMove.Bite,far.Commit(2,2.5f,false,postSignature:true).Move);
        Assert.False(far.ChoirGroundAnswer);
        var air=AfterLeap(true,true);
        Assert.Equal(GuardianMove.Bite,air.Commit(2,2.5f,false,postSignature:false).Move);
        Assert.False(air.ChoirGroundAnswer);
    }

    [Fact]
    public void GuardReleaseDiveAndResetKeepOriginalPriorities()
    {
        var guard=AfterLeap(true,true);
        guard.Observe(true,false,.5f);
        Assert.Equal(GuardianMove.Tremor,guard.Commit(2,2.5f,false,postSignature:true).Move);
        Assert.False(guard.ChoirGroundAnswer);
        var release=AfterLeap(true,true);
        Assert.Equal(GuardianMove.Cero,release.Commit(2,2.5f,true,postSignature:true).Move);
        Assert.False(release.ChoirGroundAnswer);
        var dive=AfterLeap(true,true);
        Assert.Equal(GuardianMove.Skyfall,dive.Commit(2,2.5f,false,dive:true,postSignature:true).Move);
        Assert.False(dive.ChoirGroundAnswer);
        var reset=AfterLeap(true,true);
        Assert.True(reset.Reset());
        Assert.Equal(GuardianMove.Bite,reset.Commit(2,2.5f,false,postSignature:true).Move);
        Assert.False(reset.ChoirGroundAnswer);
    }
}

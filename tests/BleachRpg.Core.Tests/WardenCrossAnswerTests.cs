using Adventure;
using Xunit;

public class WardenCrossAnswerTests
{
    static GuardianMind Learned()
    {
        var mind=new GuardianMind();
        Assert.Equal(GuardianMove.FlashCut,mind.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        mind.ObserveWardenFlashCut(true);
        return mind;
    }

    [Fact]
    public void CleanMidrangeLaneEarnsExactlyOneAuthoredCrosscut()
    {
        var mind=Learned();
        var answer=mind.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true);
        Assert.Equal(GuardianAttack.For(GuardianMove.CrossCut),answer);
        Assert.Equal("Step diagonally",answer.Cue);
        Assert.True(answer.Hits(2.4f,0,0));
        Assert.False(answer.Hits(2.4f,2.4f,0));
        Assert.Equal(GuardianMove.FlashCut,mind.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
    }

    [Fact]
    public void PriorPhaseRangeAndFailedGeometricWitnessCannotTeachTheReply()
    {
        foreach(var spec in new[]{(late:false,allowed:true,gap:4.7f,witness:true),
            (late:true,allowed:false,gap:4.7f,witness:true),(late:true,allowed:true,gap:6.1f,witness:true),
            (late:true,allowed:true,gap:4.7f,witness:false)})
        {
            var mind=new GuardianMind();
            Assert.Equal(GuardianMove.FlashCut,mind.Commit(1,spec.gap,false,postSignature:spec.late,allowWardenCrossAnswer:spec.allowed).Move);
            mind.ObserveWardenFlashCut(spec.witness);
            Assert.Equal(GuardianMove.FlashCut,mind.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        }
    }

    [Fact]
    public void HigherPriorityAndOutOfBandTurnsConsumeObservation()
    {
        var guard=Learned();guard.Observe(true,false,.6f);
        Assert.Equal(GuardianMove.Binding,guard.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        guard.Observe(false,false,.016f);
        Assert.Equal(GuardianMove.FlashCut,guard.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        var release=Learned();
        Assert.Equal(GuardianMove.CrossCut,release.Commit(1,4.7f,true,postSignature:true,allowWardenCrossAnswer:true).Move);
        release.Observe(false,false,.016f);
        Assert.Equal(GuardianMove.FlashCut,release.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        var dive=Learned();
        Assert.Equal(GuardianMove.Skyfall,dive.Commit(1,4.7f,false,dive:true,postSignature:true,allowWardenCrossAnswer:true).Move);
        Assert.Equal(GuardianMove.FlashCut,dive.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        var far=Learned();
        Assert.Equal(GuardianMove.Binding,far.Commit(1,8,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        Assert.Equal(GuardianMove.FlashCut,far.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        var close=Learned();
        Assert.Equal(GuardianMove.DrawCut,close.Commit(1,2.4f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        Assert.Equal(GuardianMove.FlashCut,close.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
        var reset=Learned();reset.Reset();
        Assert.Equal(GuardianMove.FlashCut,reset.Commit(1,4.7f,false,postSignature:true,allowWardenCrossAnswer:true).Move);
    }
}

using Adventure;
using Xunit;

public class TollCloseAnswerTests
{
    static GuardianMind AfterBurst(bool parried)
    {
        var mind=new GuardianMind();
        Assert.Equal(GuardianMove.Repulse,mind.Commit(0,2.4f,false).Move);
        mind.ObserveTollRepulse(parried);
        return mind;
    }

    [Fact]
    public void OnlyAnObservedParryChangesOneCloseCommitment()
    {
        var parried=AfterBurst(true);
        Assert.True(parried.CanCommitAt(0,2.4f,false));
        Assert.Equal(GuardianAttack.For(GuardianMove.Arrow),parried.Commit(0,2.4f,false));
        Assert.True(parried.TollCloseAnswer);
        Assert.Equal(GuardianMove.Repulse,parried.Commit(0,2.4f,false).Move);
        Assert.False(parried.TollCloseAnswer);
        var ordinary=AfterBurst(false);
        Assert.Equal(GuardianMove.Repulse,ordinary.Commit(0,2.4f,false).Move);
        Assert.False(ordinary.TollCloseAnswer);
    }

    [Fact]
    public void GuardPressureReleaseDistanceDiveAndResetRetainOriginalPriority()
    {
        var guard=AfterBurst(true);guard.Observe(true,false,.5f);
        Assert.Equal(GuardianMove.Rain,guard.Commit(0,2.4f,false).Move);
        Assert.False(guard.TollCloseAnswer);
        guard.Observe(false,false,.1f);
        Assert.Equal(GuardianMove.Repulse,guard.Commit(0,2.4f,false).Move);
        var release=AfterBurst(true);
        Assert.Equal(GuardianMove.Volley,release.Commit(0,2.4f,true).Move);
        Assert.False(release.TollCloseAnswer);
        var distant=AfterBurst(true);
        Assert.Equal(GuardianMove.Arrow,distant.Commit(0,8,false).Move);
        Assert.False(distant.TollCloseAnswer);
        Assert.Equal(GuardianMove.Repulse,distant.Commit(0,2.4f,false).Move);
        var dive=AfterBurst(true);
        Assert.Equal(GuardianMove.Skyfall,dive.Commit(0,2.4f,false,dive:true).Move);
        Assert.False(dive.TollCloseAnswer);
        var party=AfterBurst(true);
        Assert.Equal(GuardianMove.Repulse,party.Commit(0,2.4f,false,allowTollCloseAnswer:false).Move);
        Assert.False(party.TollCloseAnswer);
        Assert.Equal(GuardianMove.Repulse,party.Commit(0,2.4f,false).Move);
        var reset=AfterBurst(true);Assert.True(reset.Reset());
        Assert.Equal(GuardianMove.Repulse,reset.Commit(0,2.4f,false).Move);
        Assert.False(reset.TollCloseAnswer);
    }
}

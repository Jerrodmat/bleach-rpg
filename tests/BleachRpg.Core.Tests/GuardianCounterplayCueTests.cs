using Adventure;
using Xunit;

namespace BleachRpg.Core.Tests;

public sealed class GuardianCounterplayCueTests
{
    [Fact]
    public void EveryDangerCueKeepsItsAuthoredCounterplayAndOnlyApplicableHazards()
    {
        foreach (var move in Enum.GetValues<GuardianMove>())
        {
            var attack = GuardianAttack.For(move);
            var ready = attack.CounterplayCue(true, true);
            var notReady = attack.CounterplayCue(true, false);
            Assert.StartsWith(attack.Cue, ready);
            Assert.StartsWith(attack.Cue, notReady);
            Assert.Equal(attack.Launcher, ready.Contains("Launcher"));
            Assert.DoesNotContain("Launcher", notReady);
            Assert.Equal(attack.GuardPressure, ready.Contains("Guard hit −35 SP"));
            Assert.Equal(attack.GuardPressure, notReady.Contains("Guard hit −35 SP"));

            // Safe is a current geometry state, not a promise about future movement.
            Assert.Equal("Safe", attack.CounterplayCue(false, true));
            Assert.Equal("Safe", attack.CounterplayCue(false, false));
        }
    }

    [Fact]
    public void FlashCutTellsPlayerToSidestepEvenWhenLauncherIsReady()
    {
        var cut = GuardianAttack.For(GuardianMove.FlashCut);
        Assert.True(cut.Hits(0, 5, 0));
        Assert.Equal("Sidestep the blade · Launcher", cut.CounterplayCue(cut.Hits(0, 5, 0), true));
        Assert.Equal("Sidestep the blade", cut.CounterplayCue(cut.Hits(0, 5, 0), false));
        Assert.False(cut.Hits(cut.Width + .01f, 5, 0));
        Assert.Equal("Safe", cut.CounterplayCue(cut.Hits(cut.Width + .01f, 5, 0), true));
    }

    [Fact]
    public void PounceTellsPlayerToLeaveLandingAndTremorTellsPlayerToJumpInsteadOfGuard()
    {
        var pounce = GuardianAttack.For(GuardianMove.Pounce);
        Assert.Equal("Leave the landing · Launcher", pounce.CounterplayCue(pounce.Hits(0, 0, 0), true));
        Assert.Equal("Safe", pounce.CounterplayCue(pounce.Hits(pounce.Width + .01f, 0, 0), true));

        var tremor = GuardianAttack.For(GuardianMove.Tremor);
        Assert.Equal("Jump the shock · Guard hit −35 SP", tremor.CounterplayCue(tremor.Hits(0, 0, 0), false));
        Assert.Equal("Safe", tremor.CounterplayCue(tremor.Hits(0, 0, tremor.Height + .01f), false));
    }

    [Fact]
    public void CommittedVolleyStillUsesAuthoredLaneGapAndOriginalCue()
    {
        var volley = GuardianAttack.For(GuardianMove.Volley);
        Assert.Equal("Stand between lanes", volley.CounterplayCue(volley.Hits(0, 5, 0), true));
        Assert.Equal("Safe", volley.CounterplayCue(volley.Hits(GuardianAttack.Spacing / 2, 5, 0), true));
        Assert.Equal(1.35f, volley.Tell);
        Assert.Equal(28, volley.Damage);
        Assert.Equal(1.65f, volley.Recovery);
    }
}

using Adventure;
using Xunit;

namespace BleachRpg.Core.Tests;

public sealed class ResponsiveCombatBufferTests
{
    const float Tick = 1f / 60f;
    const float ExistingWindow = .16f;

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void AcceptedOuterEdgeInputSurvivesFirstLegalPhysicsTick(int slot)
    {
        // Expedition accepts input at <= .16 seconds of recovery and
        // decrements recovery before FollowUp, once per 60 Hz tick.
        // Model precisely that boundary, not a larger input window.
        var remaining = ExistingWindow;
        var now = 0f;
        var frames = 0;
        while (remaining >= AttackBeat.KeyTolerance)
        {
            remaining -= Tick;
            now += Tick;
            frames++;
        }
        Assert.Equal(10, frames);
        Assert.True(now > ExistingWindow);
        Assert.True(now <= ExistingWindow + Tick);

        var strict = new CombatFlow();
        strict.Queue(slot, 0f);
        Assert.Equal(-1, strict.Take(now)); // original dispatch would lose it

        var physics = new CombatFlow();
        physics.Queue(slot, 0f);
        Assert.Equal(slot, physics.TakeOnPhysicsTick(now));
        Assert.Equal(-1, physics.TakeOnPhysicsTick(now)); // exactly once
    }

    [Fact]
    public void PhysicsDispatchDoesNotExtendTheBufferByMoreThanOneTick()
    {
        var flow = new CombatFlow();
        flow.Queue(2, 0f);
        // Eleven 60 Hz ticks are already beyond 160 ms + one tick.
        Assert.Equal(-1, flow.TakeOnPhysicsTick(11 * Tick));
        Assert.Equal(-1, flow.BufferedSlot);
    }

    [Fact]
    public void DirectConsumersKeepTheOriginalDeadline()
    {
        var flow = new CombatFlow();
        flow.Queue(1, 0f);
        Assert.Equal(1, flow.Take(ExistingWindow));
        flow.Queue(1, 0f);
        Assert.Equal(-1, flow.Take(10 * Tick));
    }

    [Fact]
    public void CancelStillClearsPendingInputWithinTheGraceTick()
    {
        var flow = new CombatFlow();
        flow.Queue(3, 0f);
        flow.Cancel();
        Assert.Equal(-1, flow.TakeOnPhysicsTick(10 * Tick));
    }

    [Fact]
    public void DroppingOptionalIntentPreservesCoreAndCurrentBeat()
    {
        var flow = new CombatFlow();
        flow.Strike(1f, 1);
        flow.Confirm();
        flow.Queue(2, 1.2f);
        flow.DropTechnique();
        Assert.Equal(2, flow.BufferedSlot);
        flow.Queue(11, 1.21f);
        flow.DropTechnique();
        Assert.Equal(-1, flow.BufferedSlot);
        Assert.True(flow.Attacking && flow.Confirmed);
        Assert.Equal(1f, flow.Started);
    }

    [Fact]
    public void OptionalUsesTheSameOneActionDeadlineAndLatestIntent()
    {
        var flow = new CombatFlow();
        flow.Queue(11, 0f);
        flow.Queue(14, Tick);
        Assert.Equal(14, flow.TakeOnPhysicsTick(11 * Tick));
        Assert.Equal(-1, flow.TakeOnPhysicsTick(11 * Tick));
        flow.Queue(12, 0f);
        Assert.Equal(-1, flow.TakeOnPhysicsTick(11 * Tick));
        flow.Queue(13, 0f);
        flow.ClearBuffered();
        Assert.Equal(-1, flow.Take(0f));
    }
}

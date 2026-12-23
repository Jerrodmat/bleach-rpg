using Adventure;
using Xunit;

public class GuardianPresentationTests
{
    [Theory]
    [InlineData(0,.16f)]
    [InlineData(1,.22f)]
    [InlineData(2,.16f)]
    public void FinalBeatUsesTheActualStrikeAnimationLead(int realm,float authoredLead)
    {
        float lead=GuardianPresentationProgress.ReleaseLead(realm);
        Assert.Equal(authoredLead,lead);
        Assert.Equal(0f,GuardianPresentationProgress.FinalBeat(lead+.01f,lead));
        Assert.Equal(0f,GuardianPresentationProgress.FinalBeat(lead,lead));
        Assert.Equal(.5f,GuardianPresentationProgress.FinalBeat(lead*.5f,lead));
        Assert.Equal(1f,GuardianPresentationProgress.FinalBeat(0f,lead));
    }

    [Fact]
    public void FinalBeatMonotonicAcrossAllAuthoredTellsAt60Hz()
    {
        foreach(var move in Enum.GetValues<GuardianMove>())
        {
            var attack=GuardianAttack.For(move);
            foreach(int realm in new[]{0,1,2})
            {
                float lead=GuardianPresentationProgress.ReleaseLead(realm);
                float remaining=attack.Tell;
                float previous=0;
                int frames=0;
                int marked=0;
                while(remaining>0)
                {
                    remaining=Math.Max(0,remaining-1f/60f);
                    float phase=GuardianPresentationProgress.FinalBeat(remaining,lead);
                    Assert.InRange(phase,previous,1f);
                    if(phase>0 && remaining>0)
                    {
                        Assert.True(remaining<lead);
                        marked++;
                    }
                    previous=phase;
                    frames++;
                    Assert.True(frames<100);
                }
                // Impact removes the warning on the zero frame.
                Assert.InRange(marked,(int)(lead*60)-1,(int)(lead*60)+1);
                Assert.Equal(1f,previous);
            }
        }
    }

    [Fact]
    public void TheOpeningStampIsShorterThanEvenTheQuickenedAirRecovery()
    {
        foreach(var move in Enum.GetValues<GuardianMove>())
        {
            float recovery=GuardianAttack.For(move).Recovery*(move==GuardianMove.Skyfall?1f:.76f);
            Assert.True(GuardianPresentationProgress.OpeningFlashDuration<recovery);
        }
    }

    [Fact]
    public void FinalBeatClampsWithoutASeparateClock()
    {
        Assert.Equal(0f,GuardianPresentationProgress.FinalBeat(2f,.16f));
        Assert.Equal(1f,GuardianPresentationProgress.FinalBeat(-.01f,.16f));
        Assert.Equal(0f,GuardianPresentationProgress.FinalBeat(.1f,0f));
    }
}

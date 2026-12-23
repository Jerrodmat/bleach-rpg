using Adventure;
using Xunit;

public class GuardianTacticsTests
{
    [Theory]
    [InlineData(0,"Arrow","Repulse","Rain","Volley")]
    [InlineData(1,"FlashCut","DrawCut","Binding","CrossCut")]
    [InlineData(2,"Pounce","Bite","Tremor","Cero")]
    public void EachGuardianReadsDistanceBlockAndRelease(int realm,string far,string near,string pressure,string release)
    {
        var mind = new GuardianMind();
        mind.Observe(true,false,.15f);
        Assert.Equal(far,mind.Commit(realm,12,false).Move.ToString());
        Assert.Equal(near,mind.Commit(realm,2,false).Move.ToString());
        mind.Observe(true,false,.4f);
        Assert.Equal(pressure,mind.Commit(realm,5,false).Move.ToString());
        Assert.False(mind.Commit(realm,5,false).GuardPressure);
        mind.Observe(false,true,.1f);
        Assert.Equal(release,mind.Commit(realm,2,true).Move.ToString());
        Assert.True(mind.Answered);
        Assert.True(mind.Commit(realm,2,true).Melee);
        mind.Observe(false,false,.1f);
        Assert.False(mind.Answered);
        Assert.Equal(release,mind.Commit(realm,2,true).Move.ToString());
    }

    [Fact]
    public void EveryTellAllowsAnUnaidedEscapeBeforeContact()
    {
        foreach(var move in Enum.GetValues<GuardianMove>())
        {
            var a = GuardianAttack.For(move);
            Assert.True(a.Hits(0,0,0));
            Assert.False(a.Hits(0,0,2.26f));
            Assert.False(a.Hits(0,21,0));
            Assert.InRange(a.Tell,.8f,1.5f);
            Assert.InRange(a.Recovery,1f,2f);
            Assert.NotEmpty(a.Cue);
            // A short reaction delay and acceleration, then walking at 6.4 m/s.
            float walk = (a.Tell-.3f)*6.4f;
            bool escape = a.Shape switch
            {
                GuardianShape.Cross => !a.Hits(walk*.707f,walk*.707f,0),
                GuardianShape.Parallel => !a.Hits(Math.Min(walk,GuardianAttack.Spacing/2),0,0),
                _ => !a.Hits(walk,0,0) || !a.Hits(0,0,1)
            };
            Assert.True(escape,move.ToString());
        }
    }

    [Fact]
    public void VolleyLeavesTwoGapsAndCrosscutLeavesFourCorners()
    {
        var volley = GuardianAttack.For(GuardianMove.Volley);
        var cross = GuardianAttack.For(GuardianMove.CrossCut);
        foreach (int sign in new[]{-1,1})
        {
            Assert.True(volley.Hits(sign*GuardianAttack.Spacing,8,0));
            Assert.False(volley.Hits(sign*GuardianAttack.Spacing/2,8,0));
            Assert.True(cross.Hits(0,sign*5,0));
            Assert.True(cross.Hits(sign*5,0,0));
            Assert.False(cross.Hits(sign*2,2,0));
            Assert.False(cross.Hits(sign*2,-2,0));
        }
    }

    [Fact]
    public void JumpAvoidsTheTremorButNotThePounce()
    {
        Assert.False(GuardianAttack.For(GuardianMove.Tremor).Hits(0,0,.8f));
        Assert.True(GuardianAttack.For(GuardianMove.Pounce).Hits(0,0,.8f));
        Assert.False(GuardianAttack.For(GuardianMove.Pounce).Hits(2.5f,2.5f,0));
    }

    [Theory]
    [InlineData(0,"Volley")]
    [InlineData(1,"CrossCut")]
    [InlineData(2,"Cero")]
    public void OnlyAnUndefendedOpenerCanSetUpASecondAttack(int realm,string followUp)
    {
        var mind = new GuardianMind();
        Assert.False(mind.ShouldRegroup(false,false,false));
        var opener = mind.Commit(realm,11,false);
        Assert.True(mind.ShouldRegroup(false,false,false));
        Assert.False(mind.ShouldRegroup(false,true,false)); // ordinary block
        Assert.False(mind.ShouldRegroup(true,true,false)); // timed counter
        Assert.False(mind.ShouldRegroup(false,false,true)); // release during tell
        Assert.Equal(realm==2,mind.ShouldRegroup(true,false,false)); // missed leap
        var answer = mind.Commit(realm,14,false,followUp:true);
        Assert.Equal(followUp,answer.Move.ToString());
        Assert.NotEqual(opener.Move,answer.Move);
        Assert.True(answer.Tell>=1.3f);
        Assert.False(mind.ShouldRegroup(false,false,false));
        Assert.False(mind.Answered);
    }

    [Fact]
    public void AnOpeningResponseToReleaseCannotChainIntoTheSameAttack()
    {
        var mind = new GuardianMind();
        Assert.Equal(GuardianMove.Volley,mind.Commit(0,12,true).Move);
        Assert.False(mind.ShouldRegroup(false,false,false));
    }

    [Fact]
    public void LastTollReplyOverridesGuardPressureWithTheFullVolleyTell()
    {
        var mind = new GuardianMind { Toll = TollOutcome.Hit };
        mind.Observe(true,false,.8f);
        Assert.True(mind.KeepVolley(true,true));
        var response = mind.Commit(0,2,false);
        Assert.Equal(GuardianMove.Volley,response.Move);
        Assert.Equal(1.35f,response.Tell);
        Assert.Equal(28,response.Damage);
        Assert.True(response.Hits(0,0,0));
        Assert.False(response.Hits(GuardianAttack.Spacing/2,0,0));
        mind.Toll = default;
        Assert.Equal(GuardianMove.Rain,mind.Commit(0,2,false).Move);
    }

    [Theory]
    [InlineData(false,true)]
    [InlineData(true,false)]
    [InlineData(false,false)]
    public void CoverOrDisengagementCancelsTheReplyForGood(bool engaged,bool visible)
    {
        var mind = new GuardianMind { Toll = TollOutcome.Hit };
        Assert.False(mind.KeepVolley(engaged,visible));
        Assert.Equal(TollOutcome.Interrupted,mind.Toll);
        Assert.Equal(.8f,SignatureProgress.Stagger(mind.Toll));
        Assert.False(mind.KeepVolley(true,true));
        Assert.Equal(GuardianMove.Repulse,mind.Commit(0,2,false).Move);
    }

    [Fact]
    public void NoVolleySurvivesAnEncounterResetOrAFullyDefendedToll()
    {
        foreach(var outcome in new[]{TollOutcome.Avoided,TollOutcome.Guarded,TollOutcome.Standard})
        {
            var mind = new GuardianMind { Toll = outcome };
            Assert.False(mind.KeepVolley(true,true));
            Assert.Equal(GuardianMove.Repulse,mind.Commit(0,2,false).Move);
        }
        foreach(bool committed in new[]{false,true})
        {
            var reset = new GuardianMind { Toll = TollOutcome.Hit };
            if(committed)reset.Commit(0,2,false);
            Assert.Equal(committed,reset.Reset());
            Assert.Null(reset.Last);
            Assert.False(reset.KeepVolley(true,true));
            Assert.Equal(GuardianMove.Repulse,reset.Commit(0,2,false).Move);
        }
    }

    [Fact]
    public void FarArcherUsesOnlyExistingLaneRangeAndPreviewNeverSpendsTurn()
    {
        var mind=new GuardianMind();
        Assert.True(mind.CanCommitAt(0,19.5f,false));
        Assert.False(mind.CanCommitAt(0,19.51f,false));
        Assert.False(mind.CanCommitAt(1,18f,false));
        Assert.False(mind.CanCommitAt(2,18f,false));
        Assert.Equal(0,mind.Turns);
        Assert.Null(mind.Last);
        Assert.False(mind.Answered);
        mind.Observe(true,false,.6f);
        Assert.False(mind.CanCommitAt(0,18f,false)); // Rain: no extended disc.
        Assert.True(mind.CanCommitAt(0,18f,true)); // Existing release answer Volley.
        Assert.Equal(0,mind.Turns);
        Assert.False(mind.Answered);
        Assert.Equal(GuardianMove.Volley,mind.Commit(0,18f,true).Move);
        Assert.Equal(1,mind.Turns);
        Assert.True(mind.Answered);
    }
}

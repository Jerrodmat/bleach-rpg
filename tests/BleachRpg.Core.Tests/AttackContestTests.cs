using Adventure;
using Xunit;

public class AttackContestTests
{
    [Theory]
    [InlineData(79,false)]
    [InlineData(80,true)]
    [InlineData(100,true)]
    [InlineData(125,true)]
    [InlineData(126,false)]
    public void InclusiveStrengthWindowIsSymmetric(int strength,bool close)
    {
        var first=AttackContest.Compare(strength,100);
        var second=AttackContest.Compare(100,strength);
        Assert.Equal(close,first.Close);
        Assert.Equal(close,second.Close);
        Assert.Equal(first.Remaining,second.Remaining);
        if(!close)Assert.NotEqual(first.FirstWins,second.FirstWins);
    }

    [Theory]
    [InlineData(100,25,36)]
    [InlineData(200,50,24)]
    [InlineData(300,75,12)]
    public void StrongerBalaReducesGranReyEvenFromWeakerOpponent(int balaStrength,int blocked,int damage)
    {
        int bala=AttackContest.Rating(balaStrength,AttackTier.Bala);
        int granRey=AttackContest.Rating(100,AttackTier.GranRey);
        var result=AttackContest.Compare(bala,granRey);
        Assert.False(result.Close);
        Assert.False(result.FirstWins);
        Assert.True(AttackContest.Compare(granRey,bala).FirstWins);
        Assert.Equal(blocked,result.BlockedPercent);
        Assert.Equal(damage,48*result.Remaining);
    }

    [Fact]
    public void AHighEnoughStatCanMatchOrOvercomeATechniqueAdvantage()
    {
        int granRey=AttackContest.Rating(100,AttackTier.GranRey);
        Assert.True(AttackContest.Compare(AttackContest.Rating(400,AttackTier.Bala),granRey).Close);
        Assert.True(AttackContest.Compare(AttackContest.Rating(600,AttackTier.Bala),granRey).FirstWins);
        Assert.Throws<ArgumentOutOfRangeException>(()=>AttackContest.Compare(0,granRey));
    }
}

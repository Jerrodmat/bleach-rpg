using Adventure;
using Xunit;
public class HadoSentryTests
{
    [Theory]
    [InlineData(3,1,false,false,false,true,true)]
    [InlineData(6,1,false,false,false,true,true)]
    [InlineData(4,1,false,false,false,true,false)]
    [InlineData(3,0,false,false,false,true,false)]
    [InlineData(3,2,false,false,false,true,false)]
    [InlineData(3,1,true,false,false,true,false)]
    [InlineData(3,1,false,true,false,true,false)]
    [InlineData(3,1,false,false,true,true,false)]
    [InlineData(3,1,false,false,false,false,false)]
    public void OnlyRealSoloAwakenedSeireiteiSentriesTeachHado(int id,int realm,bool opening,bool online,bool duel,bool awakened,bool expected)=>
        Assert.Equal(expected,EnemyProgress.TeachesHado(id,realm,opening,online,duel,awakened));
    [Fact]
    public void ActualLaneHasBoundedSideLengthAndVertical()
    {
        Assert.True(EnemyProgress.HadoHits(.9f,7f,2.25f,9f));
        Assert.False(EnemyProgress.HadoHits(.901f,7f,0f,9f));
        Assert.False(EnemyProgress.HadoHits(0f,9.01f,0f,9f));
        Assert.False(EnemyProgress.HadoHits(0f,7f,2.26f,9f));
        Assert.False(EnemyProgress.HadoHits(float.NaN,7f,0f,9f));
        Assert.Equal(19f,EnemyProgress.HadoLength(30f));
    }
}

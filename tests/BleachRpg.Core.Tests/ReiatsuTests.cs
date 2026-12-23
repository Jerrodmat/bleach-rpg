using Adventure;
using Xunit;

public sealed class ReiatsuTests
{
    [Fact]
    public void SuppressionChangesOnlyOrdinaryDetectionAndExpiresWithoutRefresh()
    {
        var p=new ReiatsuProgress();
        Assert.Equal(9,p.Radius(false,false));
        Assert.Equal(ReiatsuProgress.Action.LowSpirit,p.Press(9));
        Assert.Equal(0,p.Hidden);
        Assert.Equal(ReiatsuProgress.Action.Suppress,p.Press(10));
        Assert.Equal(2.5f,p.Radius(false,false));
        Assert.Equal(16,p.Radius(true,false));
        Assert.Equal(9,p.Radius(false,true));
        p.Tick(7);
        Assert.Equal(ReiatsuProgress.Action.LowSpirit,p.Press(14));
        Assert.Equal(1,p.Hidden);
        p.Tick(2);
        Assert.Equal(0,p.Hidden);
        Assert.Equal(5,p.Recovery);
        Assert.Equal(9,p.Radius(false,false));
        Assert.Equal(ReiatsuProgress.Action.Recovering,p.Press(100));
        p.Tick(5);
        Assert.Equal(ReiatsuProgress.Action.Suppress,p.Press(10));
    }

    [Theory]
    [InlineData(true,135)]
    [InlineData(false,100)]
    public void AmbushConsumesSuppressionOnlyOnce(bool unaware,int expected)
    {
        var p=new ReiatsuProgress();
        p.Press(10);
        Assert.Equal(expected,p.BreakCover(100,unaware));
        Assert.Equal(100,p.BreakCover(100,true));
        Assert.Equal(0,p.Hidden);
        Assert.Equal(6,p.Recovery);
        Assert.Equal(0,p.Loud);
    }

    [Fact]
    public void ReleasingPressureAttractsOrdinaryFoesWithoutEnablingAmbush()
    {
        var p=new ReiatsuProgress();
        p.Press(10);
        Assert.Equal(ReiatsuProgress.Action.Burst,p.Press(15));
        Assert.Equal(0,p.Hidden);
        Assert.Equal(100,p.BreakCover(100,true));
        Assert.Equal(16,p.Radius(false,false));
        Assert.Equal(9,p.Radius(false,true));
        Assert.Equal(10,p.Recovery);
        p.Tick(4);
        Assert.Equal(9,p.Radius(false,false));
        Assert.Equal(6,p.Recovery);
        Assert.Equal(ReiatsuProgress.Action.Recovering,p.Press(15));
        p.Tick(6);
        Assert.Equal(0,p.Recovery);
    }
}

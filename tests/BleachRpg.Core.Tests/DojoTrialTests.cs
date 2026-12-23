using Adventure;
using Xunit;

public sealed class DojoTrialTests
{
    [Fact]
    public void CounterRequiresActualDefenseSameRivalCounterAndConfirmedFinaleInOrder()
    {
        var run=new DojoTrialProgress();
        Assert.False(run.Defense(true,true,"Perfect parry"));
        run.Cycle();Assert.Equal(DojoTrialMode.Counter,run.Mode);
        bool Basic(bool active,bool same,bool hit,bool counter)=>run.Contact(active,same,hit,true,counter,true,false,3,false);
        bool Pair(bool active,bool same,bool hit,bool qualified)=>run.Contact(active,same,hit,false,false,false,false,0,qualified);
        Assert.False(Basic(true,true,true,true));
        Assert.False(Pair(true,true,true,true));
        Assert.False(run.Defense(false,true,"Perfect parry"));
        Assert.False(run.Defense(true,false,"Perfect dodge"));
        Assert.False(run.Defense(true,true,"Guard held"));
        Assert.True(run.Defense(true,true,"Perfect dodge"));
        Assert.False(Basic(false,true,true,true));
        Assert.False(Basic(true,false,true,true));
        Assert.False(Basic(true,true,false,true));
        Assert.False(Basic(true,true,true,false));
        Assert.False(run.Contact(true,true,true,true,true,false,false,3,false)); // real counter from different source
        Assert.False(Pair(true,true,true,true));
        Assert.True(Basic(true,true,true,true));
        Assert.False(Pair(true,true,false,true));
        Assert.False(Pair(true,true,true,false));
        Assert.True(Pair(true,true,true,true));Assert.True(run.Complete);
        Assert.False(Pair(true,true,true,true));
        run.Reset();Assert.Equal(0,run.Step);Assert.Equal(DojoTrialMode.Counter,run.Mode);
    }
    [Fact]
    public void AirRequiresActualGroundOpenerLinkedLiftAndAirFinisher()
    {
        var run=new DojoTrialProgress();run.Cycle();run.Cycle();
        Assert.Equal(DojoTrialMode.Air,run.Mode);
        bool Basic(bool active,bool same,bool hit,bool counter,bool air,int step)=>
            run.Contact(active,same,hit,true,counter,true,air,step,false);
        Assert.False(run.Launch(true,true,true));
        Assert.False(Basic(false,true,true,false,false,1));
        Assert.False(Basic(true,true,true,true,false,3));
        Assert.False(Basic(true,true,true,false,true,1));
        Assert.True(Basic(true,true,true,false,false,1));
        Assert.False(run.Launch(true,true,false));
        Assert.False(run.Launch(false,true,true));
        Assert.False(run.Launch(true,false,true));
        Assert.True(run.Launch(true,true,true));
        Assert.False(Basic(true,true,true,false,false,3));
        Assert.False(Basic(true,true,true,false,true,2));
        Assert.False(Basic(true,true,false,false,true,3));
        Assert.True(Basic(true,true,true,false,true,3));Assert.True(run.Complete);
        run.Cycle();Assert.Equal(DojoTrialMode.Free,run.Mode);Assert.Equal(0,run.Step);
    }
}

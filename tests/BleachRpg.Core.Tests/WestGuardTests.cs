using Adventure;
using Xunit;

public class WestGuardTests
{
    [Fact]
    public void UsesActualOccupationAndCommitsAtMostTwoHoldWindows()
    {
        var plan=new WestGuardPlan();
        plan.Observe(1,0,0,0);Assert.Equal(-1,plan.Ring);
        plan.Observe(2,1,0,0);Assert.Equal(0,plan.Ring);Assert.Equal(8f,plan.Until);
        plan.Observe(7.9f,2,0,50);Assert.Equal(0,plan.Ring);
        plan.Observe(8,2,0,50);Assert.Equal(1,plan.Ring);Assert.Equal(14f,plan.Until);
        plan.Observe(10,2,0,100);Assert.Equal(0,plan.Ring);
        plan.Observe(11,1,100,100);Assert.Equal(-1,plan.Ring);
    }
}

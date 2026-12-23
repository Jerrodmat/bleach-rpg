using Adventure;
using Xunit;

public class WritDutyTests
{
    [Fact] public void GatesAndWritResetOnlyAtRealRoomStart()
    {
        var duty=new WritDutyProgress();
        duty.Begin(0);Assert.True(duty.CanClear);Assert.False(duty.Hit());
        duty.Begin(1);Assert.False(duty.CanClear);Assert.False(duty.Hit());
        Assert.False(duty.Enter(3.6f));Assert.False(duty.Enter(float.NaN));Assert.False(duty.Enter(-1));
        Assert.True(duty.Enter(3.5f));Assert.False(duty.Enter(0));
        Assert.True(duty.Defending);Assert.True(duty.Hit());Assert.Equal(2,duty.Integrity);
        Assert.True(duty.Hit());Assert.True(duty.Hit());Assert.True(duty.Failed);
        Assert.False(duty.CanClear);Assert.False(duty.Hit());
        duty.Begin(1);Assert.Equal(3,duty.Integrity);Assert.False(duty.Entered);
        duty.Begin(2);Assert.True(duty.Enter(0));Assert.True(duty.CanClear);Assert.False(duty.Hit());
    }
}

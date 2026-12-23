using Adventure;
using Xunit;

public sealed class WardenSealTests
{
    [Fact]
    public void PrimingIsWithinOriginalAbsoluteLeaseAndKeepsKeyUsable()
    {
        float start=10,until=start+WardenSealProgress.Lease,prime=start+WardenSealProgress.Prime;
        Assert.Equal(17f,until);
        Assert.Equal(20f,start+WardenSealProgress.Cooldown);
        Assert.True(WardenSealProgress.Priming(start,until,prime));
        Assert.Equal(0,WardenSealProgress.ActiveSlot(1,start,until,prime));
        Assert.Equal(0,WardenSealProgress.ActiveSlot(1,prime-.01f,until,prime));
        Assert.Equal(1,WardenSealProgress.ActiveSlot(1,prime,until,prime));
        Assert.Equal(1,WardenSealProgress.ActiveSlot(1,until-.01f,until,prime));
        Assert.Equal(0,WardenSealProgress.ActiveSlot(1,until,until,prime));
        Assert.Equal(1,WardenSealProgress.ActiveSlot(1,start,until,0)); // original online lease
        Assert.Equal(0,WardenSealProgress.ActiveSlot(1,start,0,0)); // existing break
    }
}

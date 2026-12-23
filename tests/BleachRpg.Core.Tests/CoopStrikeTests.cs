using Adventure;
using Xunit;

public class CoopStrikeTests
{
    [Fact]
    public void OnlyLegalHitsConsumeTheGuestsAttackWindow()
    {
        var guest = new CoopStrikeProgress();
        Assert.False(guest.Accept(1, 1, 2, 3, 32));
        Assert.False(guest.Accept(1, 3, 2, 3, 0));
        Assert.False(guest.Accept(1, 4, 2, 5, 2));
        Assert.False(guest.Accept(1, 2, 0, 3, 2));
        Assert.False(guest.Accept(1, 1, 2, 3, float.NaN));
        Assert.True(guest.Accept(1, 1, 2, 3, 25));
        Assert.False(guest.Accept(1, 0, 2, 3, 2));
        Assert.False(guest.Accept(1.1f, 1, 2, 3, 25));
        Assert.True(guest.Accept(1.2f, 1, 2, 3, 25));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void HostBoundsReportedDamageForEveryOrigin(int form)
    {
        int Cap(int damage) => CoopStrikeProgress.Limit(damage, 6, form, 1, 0, 1, false);
        Assert.Equal(0, Cap(-1));
        Assert.Equal(25, Cap(25));
        Assert.InRange(Cap(int.MaxValue), 26, 156);
    }
}

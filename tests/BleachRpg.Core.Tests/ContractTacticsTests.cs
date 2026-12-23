using Adventure;
using Xunit;

public class ContractTacticsTests
{
    [Fact]
    public void EveryPrimaryHitsAtItsCommitDistanceAndHasAnEscape()
    {
        for (int kind = 0; kind < 12; kind++)
        {
            var a = ContractAttack.For(kind);
            float z = a.Lane ? a.Reach - a.Depth + .5f : kind is 6 or 9 or 10 ? 0 : a.Reach;
            Assert.True(a.Contains(kind,0,z,0,false), $"Kind {kind} cannot hit at its own reach");
            Assert.False(a.Contains(kind,a.Width + .01f,z,0,false));
            Assert.False(a.Contains(kind,0,z,2.26f,false));
            if (a.Lane)
            {
                Assert.True(a.Contains(kind,a.Width,a.Depth,0,false));
                Assert.False(a.Contains(kind,0,-a.Depth-.01f,0,false));
            }
            else Assert.False(a.Contains(kind,a.Width,a.Width,0,false));
        }
    }

    [Fact]
    public void AHeavyHitOpensOnlyTheFacingSectorOfTheSaltCrown()
    {
        var crown = ContractAttack.For(11);
        Assert.True(crown.Contains(11,1,5,0,false));
        Assert.False(crown.Contains(11,1,5,0,true));
        Assert.True(crown.Contains(11,1,-5,0,true));
        Assert.True(crown.Contains(11,3,5,0,true));
        Assert.False(crown.Contains(11,0,-5,1,false));
        Assert.False(ContractAttack.For(10).Contains(10,0,0,1,false));
        Assert.True(ContractAttack.For(9).Contains(9,0,0,1,false));
    }

    [Fact]
    public void SecondBeatDividesTheDamageExactlyEvenForOddValues()
    {
        for (int tier = 8; tier <= 100; tier += 2)
        {
            foreach (int kind in new[] {3,7})
            {
                int total = Contracts.Enemy(tier,kind).Damage;
                int first = ContractAttack.Damage(kind,total,false);
                Assert.InRange(first,1,total-1);
                Assert.Equal(total,first + ContractAttack.Damage(kind,total,true));
            }
        }
        Assert.Equal(127,ContractAttack.Damage(11,127,false));
    }

    [Fact]
    public void ASecondTellWaitsForAReadableGapAndForHeavyDamageToPass()
    {
        Assert.False(ContractAttack.CanOverlap(.64f,20,20,8));
        Assert.True(ContractAttack.CanOverlap(.7f,20,20,8));
        // At level 8 the solo reference has 204 HP, with a 71.4 damage cap.
        Assert.True(ContractAttack.CanOverlap(.9f,40,31,8));
        Assert.False(ContractAttack.CanOverlap(.9f,40,32,8));
        Assert.True(ContractAttack.CanOverlap(1.1f,40,32,8));
    }
}

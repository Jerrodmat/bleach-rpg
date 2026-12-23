using Adventure;
using Xunit;

public class WardenLateLatticeTests
{
    [Fact]
    public void WardenChangesOnlyRepeatedStandOffAfterLattice()
    {
        var early=new GuardianMind();
        Assert.Equal(GuardianMove.FlashCut,early.Commit(1,8,false).Move);
        Assert.Equal(GuardianMove.FlashCut,early.Commit(1,8,false).Move);
        var late=new GuardianMind();
        Assert.Equal(GuardianMove.FlashCut,late.Commit(1,8,false,postSignature:true).Move);
        var binding=late.Commit(1,8,false,postSignature:true);
        Assert.Equal(GuardianAttack.For(GuardianMove.Binding),binding);
        Assert.False(binding.Hits(3.6f,0,0));
        Assert.True(binding.Hits(0,0,0));
        Assert.Equal(GuardianMove.FlashCut,late.Commit(1,8,false,postSignature:true).Move);
    }

    [Fact]
    public void CloseCombatAndEstablishedPrioritiesStayAuthored()
    {
        var late=new GuardianMind();
        Assert.Equal(GuardianMove.DrawCut,late.Commit(1,2,false,postSignature:true).Move);
        Assert.Equal(GuardianMove.FlashCut,late.Commit(1,2,false,postSignature:true).Move);
        Assert.Equal(GuardianMove.DrawCut,late.Commit(1,2,false,postSignature:true).Move);
        late=new GuardianMind();
        late.Commit(1,8,false,postSignature:true);
        Assert.Equal(GuardianMove.CrossCut,late.Commit(1,8,true,postSignature:true).Move);
        late=new GuardianMind();
        late.Commit(1,8,false,postSignature:true);
        Assert.Equal(GuardianMove.Skyfall,late.Commit(1,8,false,dive:true,postSignature:true).Move);
        late=new GuardianMind();
        late.Commit(1,8,false,postSignature:true);
        late.Observe(true,false,.5f);
        Assert.Equal(GuardianMove.Binding,late.Commit(1,8,false,postSignature:true).Move);
        Assert.False(late.Commit(1,8,false,postSignature:true).GuardPressure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void OtherGuardianMindSequencesDoNotChange(int realm)
    {
        var original=new GuardianMind();var later=new GuardianMind();
        for(int i=0;i<12;i++)
        {
            float gap=i%2==0?8:2;
            bool release=i is 2 or 3,guard=i%4==1;
            original.Observe(guard,release,.5f);later.Observe(guard,release,.5f);
            Assert.Equal(original.Commit(realm,gap,release),later.Commit(realm,gap,release,postSignature:true));
        }
    }
}

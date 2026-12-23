using Adventure;
using Xunit;

namespace BleachRpg.Core.Tests;

public sealed class AntithesisBudgetTests
{
    [Theory]
    [InlineData(16f,32f,16,100,30,8,8f,16f)]
    [InlineData(16f,9f,16,100,30,4,5f,9f)]
    [InlineData(2.4f,2.4f,16,100,30,1,1.4f,2.4f)]
    [InlineData(3f,40f,16,100,30,3,13f,16f)]
    [InlineData(16f,40f,16,34,30,4,12f,16f)]
    public void ConservesEffectiveRecoveryAndDoesNotOverkill(float wound,float missing,int authored,int hp,int dealt,
        int returned,float heal,float oldHeal)
    {
        var budget=AntithesisBudget.Allocate(wound,missing,authored,hp,dealt);
        Assert.True(budget.Applied);
        Assert.Equal(returned,budget.ReturnDamage);
        Assert.Equal(heal,budget.Heal,4);
        Assert.Equal(oldHeal,budget.OriginalHeal,4);
        Assert.Equal(oldHeal,budget.Heal+budget.ReturnDamage,4);
        Assert.True(budget.ReturnDamage<=wound&&budget.Heal>=budget.ReturnDamage&&
            budget.Heal<=missing&&dealt+budget.ReturnDamage<=hp);
    }

    [Fact]
    public void InvalidOrAlreadyLethalUseKeepsOriginalSkill()
    {
        Assert.False(AntithesisBudget.Allocate(25,0,16,100,30).Applied);
        Assert.False(AntithesisBudget.Allocate(25,20,16,30,30).Applied);
        Assert.False(AntithesisBudget.Allocate(25,20,16,29,30).Applied);
        Assert.False(AntithesisBudget.Allocate(.9f,20,16,100,30).Applied);
        Assert.False(AntithesisBudget.Allocate(float.NaN,20,16,100,30).Applied);
        Assert.False(AntithesisBudget.Allocate(5,float.PositiveInfinity,16,100,30).Applied);
        Assert.False(AntithesisBudget.Allocate(5,20,16,100,0).Applied);
    }

    [Fact]
    public void AHealAndCostThatReturnToTheSameHpAreStillDifferentRevisions()
    {
        var wound=new AntithesisInjury(9.25f,14ul);
        Assert.Equal(9.25f,wound.At(14));
        Assert.Equal(0f,wound.At(15));
        Assert.Equal(0f,wound.At(16));
        Assert.Equal(0f,default(AntithesisInjury).At(0));
    }
}

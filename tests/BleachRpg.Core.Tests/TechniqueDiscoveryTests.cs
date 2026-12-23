using Adventure;
using System.Text.Json;
using Xunit;

public sealed class TechniqueDiscoveryTests
{
    static Journey Ready(int route=1)=>JsonSerializer.Deserialize<Journey>($$"""
        {"Route":{{route}},"Awakened":true,"Level":6,"Training":3,"OriginStep":3}
        """)!;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void RealArtsRankUnlocksAreDiscoveredAndNotAutoEquipped(int route)
    {
        var j=Ready(route);
        var state=new TechniqueDiscoveries();
        var learned=Enumerable.Range(0,j.Disciplines.Length).Where(i=>j.Disciplines[i].Learned(j)).ToHashSet();
        var initialBar=j.EquippedSkills();
        int initialIndex=j.DisciplineIndex;
        state.Observe(j);
        Assert.Equal(0,state.Count);
        Assert.Equal(-1,state.Next(j));
        Assert.True(j.RecordUse(Discipline.Arts,false).Changed);
        var justLearned=Enumerable.Range(0,j.Disciplines.Length)
            .Where(i=>!learned.Contains(i)&&j.Disciplines[i].Learned(j)).ToArray();
        Assert.NotEmpty(justLearned);
        state.Observe(j);
        Assert.Equal(justLearned.Length,state.Count);
        state.Observe(j);
        Assert.Equal(justLearned.Length,state.Count);
        foreach(int index in justLearned)
        {
            Assert.Equal(index,state.Next(j));
            Assert.True(state.IsNew(j,index));
            Assert.True(state.Review(j,index));
            Assert.False(state.Review(j,index));
            state.Observe(j);
        }
        Assert.Equal(0,state.Count);
        Assert.Equal(-1,state.Next(j));
        Assert.Equal(initialIndex,j.DisciplineIndex);
        Assert.Equal(initialBar,j.EquippedSkills());
    }

    [Fact]
    public void OneArtViewedLeavesOtherEarnedChoices()
    {
        var j=Ready(1);var state=new TechniqueDiscoveries();
        state.Observe(j);
        j.RecordUse(Discipline.Arts,false);
        state.Observe(j);
        Assert.True(state.Count>=2);
        int first=state.Next(j), count=state.Count;
        Assert.True(state.Review(j,first));
        Assert.Equal(count-1,state.Count);
        Assert.NotEqual(first,state.Next(j));
        for(int i=0;i<4;i++)j.RecordUse(Discipline.Arts,false);
        state.Observe(j);
        Assert.True(state.Count>count-1);
        Assert.False(state.IsNew(j,first));
        int remaining=state.Count;
        state.Observe(j);Assert.Equal(remaining,state.Count);
    }

    [Fact]
    public void OpeningDoesNotAdvertiseUnlocksInLesson()
    {
        var j=Journey.Begin(2);var state=new TechniqueDiscoveries();
        state.Observe(j);
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.RecordUse(Discipline.Arts,false);
        state.Observe(j);
        Assert.Equal(0,state.Count);
    }

    [Fact]
    public void DifferentCharacterAndReloadHaveNoFalseNewArts()
    {
        var first=Ready(1);var state=new TechniqueDiscoveries();
        state.Observe(first);first.RecordUse(Discipline.Arts,false);state.Observe(first);
        Assert.True(state.Count>0);
        var other=Ready(1);
        state.Observe(other);
        Assert.Equal(0,state.Count);
        Assert.Equal(-1,state.Next(first));
        first.RecordUse(Discipline.Arts,false);
        state.Observe(first);
        Assert.Equal(0,state.Count);
        var rehearsal=first.Rehearsal(0);
        state.Observe(rehearsal);
        Assert.Equal(0,state.Count);
        Assert.Equal(-1,state.Next(first));
    }
}

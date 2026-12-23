using Adventure;
using Xunit;

public sealed class RoostTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void EveryRouteCanFindEveryArtAndSpiritSolo(int route)
    {
        var j=new Journey();
        j.Choose(route);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        for(int realm=0;realm<3;realm++){
            if(realm>0){
                Assert.False(j.DiscoverRoost(2*realm));
                j.Investigate();
                for(int i=0;i<4;i++)j.Defeat();
                j.Defeat(true);
                j.Travel(realm);
            }
            int first=2*realm+1,second=first-1;
            Assert.False(j.ChooseCompanion(realm+1));
            Assert.True(j.DiscoverRoost(first));
            Assert.Equal(realm+1,j.Companion);
            Assert.True(j.LearnedSkill(5+first));
            Assert.False(j.LearnedSkill(5+second));
            Assert.True(j.ChooseCompanion(0));
            Assert.False(j.DiscoverRoost(first));
            Assert.True(j.DiscoverRoost(second));
            Assert.Equal(0,j.Companion);
        }
        for(int i=0;i<6;i++)Assert.True(j.LearnedSkill(5+i));
        for(int id=1;id<=3;id++)Assert.True(j.ChooseCompanion(id));
    }

    [Fact]
    public void DiscoveryAndDismissalPersistAcrossReloads()
    {
        var j=new Journey();
        Assert.False(j.DiscoverRoost(0));
        j.Choose(1);
        foreach(int invalid in new[]{-1,6,32,int.MaxValue}){
            Assert.False(j.DiscoverRoost(invalid));
            Assert.False(j.FoundRoost(invalid));
            Assert.False(j.ChooseCompanion(invalid));
        }
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try{
            Assert.True(j.DiscoverRoost(0));
            Assert.True(j.Save(path));
            j=Journey.Load(path);
            Assert.True(j.FoundRoost(0));
            Assert.False(j.FoundRoost(1));
            Assert.Equal(1,j.Companion);
            Assert.True(j.ChooseCompanion(0));
            Assert.True(j.Save(path));
            j=Journey.Load(path);
            Assert.Equal(0,j.Companion);
            Assert.True(j.ChooseCompanion(1));
        }
        finally{File.Delete(path);}
    }
}

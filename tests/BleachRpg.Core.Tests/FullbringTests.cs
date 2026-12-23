using Adventure;
using Xunit;

public class FullbringTests
{
    private static Journey Awake(int route=4)
    {
        var j=new Journey();
        j.Choose(route);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        return j;
    }

    [Fact]
    public void BraceletUnlocksWithAwakeningAndGainsLinkBonus()
    {
        var j=Awake();
        Assert.Equal(Keepsake.Bracelet,j.Treasure);
        Assert.Equal(default,j.TouchKeepsake(1,0,false,false));
        Assert.Equal(1,j.TouchKeepsake(2,0,false,false).Ward);
        Assert.Equal(1.5f,j.TouchKeepsake(2,0,false,true).Ward);
        Assert.Equal(2,j.Attunement(Keepsake.Bracelet));
    }

    [Theory]
    [InlineData(Keepsake.Bracelet,2,0,false)]
    [InlineData(Keepsake.Watch,0,3,false)]
    [InlineData(Keepsake.Wings,0,1,true)]
    public void EachObjectHasPersistentIndependentMastery(Keepsake item,int slot,int step,bool air)
    {
        var j=Awake();
        Assert.True(j.EquipKeepsake(item));
        Assert.Equal(default,j.TouchKeepsake(0,1,false,false));
        for(int hit=1;hit<=5;hit++)
            Assert.Equal(hit==5,j.TouchKeepsake(slot,step,air,false).Mastered);
        var result=j.TouchKeepsake(slot,step,air,false);
        Assert.False(result.Mastered);
        Assert.Equal(item==Keepsake.Bracelet?1.5f:0,result.Bind);
        Assert.Equal(item==Keepsake.Watch?1.5f:0,result.Rewind);
        Assert.Equal(item==Keepsake.Wings?20:0,result.Spirit);
        var path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.Equal(item,loaded.Treasure);
            foreach(var key in Enum.GetValues<Keepsake>())
                Assert.Equal(key==item?5:0,loaded.Attunement(key));
            Assert.True(loaded.EquipKeepsake(Keepsake.Watch));
            Assert.Equal(5,loaded.Attunement(item));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void NoPowerLeaksAcrossOriginsOrBeforeAwakening()
    {
        var human=new Journey();
        human.Choose(4);
        foreach(var j in new[]{human,Awake(5)})
        {
            Assert.False(j.EquipKeepsake(Keepsake.Wings));
            Assert.Equal(default,j.TouchKeepsake(2,1,false,false));
            Assert.Equal(0,j.Attunement(Keepsake.Bracelet));
        }
        Assert.False(Awake().EquipKeepsake((Keepsake)18));
    }
}

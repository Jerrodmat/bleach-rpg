using Adventure;
using Xunit;

public class ArrancarTests
{
    static Journey Ready()
    {
        var j=new Journey();
        j.Choose(5);
        for (int i=0;i<3;i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        Assert.False(j.EquipAspect(ArrancarAspect.Toro));
        j.OriginHit(1,0,false,false,2);
        j.OriginHit(2,0,false,false,2);
        j.OriginHit(0,1,true,false,2);
        Assert.False(j.ResurreccionUnlocked);
        ArrancarQuestTests.EarnRelease(j);
        return j;
    }

    [Fact]
    public void AspectsChangeDifferentAttacks()
    {
        var j=Ready();
        Assert.Equal(ArrancarAspect.Halcon,j.Aspect);
        Assert.Equal(130,j.AspectStrike(100,0,true,true,false,false).Damage);
        Assert.True(j.AspectStrike(100,0,true,true,false,false).Refresh);
        Assert.False(j.AspectStrike(100,0,true,false,false,false).Refresh);
        Assert.True(j.EquipAspect(ArrancarAspect.Escorpion));
        Assert.True(j.AspectStrike(100,1,false,false,false,false).Mark);
        Assert.Equal(8,j.AspectStrike(100,0,false,false,true,false).Heal);
        Assert.Equal(160,j.AspectStrike(100,0,false,false,true,false).Damage);
        Assert.Equal(100,j.AspectStrike(100,0,false,false,false,false).Damage);
        Assert.True(j.EquipAspect(ArrancarAspect.Toro));
        Assert.Equal(2,j.AspectStrike(100,2,false,false,false,false).Ward);
        Assert.Equal(125,j.AspectStrike(100,0,false,false,false,true).Damage);
        Assert.False(j.EquipAspect((ArrancarAspect)50));
    }

    [Fact]
    public void LegacyEarnedSegundaSurvivesMigrationButBonusesRequireActivation()
    {
        var j=Ready();
        j.EquipAspect(ArrancarAspect.Toro);
        Assert.Equal(Journey.Memory.None,j.RecallAspect(0,false));
        Assert.Equal(Journey.Memory.Sky,j.RecallAspect(0,true));
        Assert.Equal(Journey.Memory.None,j.RecallAspect(0,true));
        j.RecallAspect(1,false);
        j.RecallAspect(2,false);
        for(int r=0;r<3;r++)
        {
            Assert.False(j.SegundaEtapa);
            j.Travel(r);
            j.Investigate();
            for(int i=0;i<4;i++) j.Defeat();
            j.Defeat(true);
        }
        Assert.False(j.SegundaEtapa);
        var file=Path.GetTempFileName();
        try
        {
            // Load a character written before the two quests existed.
            File.WriteAllText(file,"""{"Route":5,"Level":8,"Training":3,"Awakened":true,"OriginStep":3,"Cleared":3,"Remembered":7,"Beast":2}""");
            var copy=Journey.Load(file);
            Assert.True(copy.SegundaEtapa);
            Assert.True(copy.Save(file));
            copy=Journey.Load(file);
            Assert.True(copy.SegundaEtapa);
            Assert.Equal(ArrancarAspect.Toro,copy.Aspect);
            Assert.Equal(125,copy.AspectStrike(100,0,false,false,false,true).Damage);
            Assert.Equal(140,copy.AspectStrike(100,0,false,false,false,true,segunda:true).Damage);
            copy.EquipAspect(ArrancarAspect.Halcon);
            Assert.False(copy.AspectStrike(100,0,true,false,false,false).Refresh);
            Assert.True(copy.AspectStrike(100,0,true,false,false,false,segunda:true).Refresh);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void OtherJourneysCannotUseAspects()
    {
        var j=new Journey();
        j.Choose(2);
        for(int i=0;i<3;i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        Assert.False(j.EquipAspect(ArrancarAspect.Escorpion));
        Assert.Equal(Journey.Memory.None,j.RecallAspect(0,true));
        Assert.Equal(100,j.AspectStrike(100,0,true,true,true,true).Damage);
    }
}

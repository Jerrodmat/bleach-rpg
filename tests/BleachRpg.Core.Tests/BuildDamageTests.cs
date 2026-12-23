using Adventure;
using Xunit;
using System;
using System.Linq;
using System.IO;

public sealed class BuildDamageTests
{
    static Journey Load(int route)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$$"""{"Route":{{route}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    [Fact]
    public void SchoolProjectionUsesActualStatAndDoesNotCommitDraft()
    {
        var j=Load(1);var s=j.Schools.Single(x=>x.Name=="Winter Veil");Assert.True(j.Study(Array.IndexOf(j.Schools,s)));
        var a=new Build(3,0,3,0);var b=new Build(3,0,0,3);
        var planA=new TrainingPlan(new(17,0,0,0));var planB=new TrainingPlan(new(0,0,0,17));
        Assert.True(j.EquipPlans(a,b,false,planA,planB));var before=j.Stats;
        var draft=before with {Points=b,Training=planB.Points};
        var rows=j.BuildDamageComparison(draft);
        var finale=rows.Single(x=>x.Key=="Finale");var pair=rows.Single(x=>x.Key=="Pair");
        Assert.Equal(Discipline.Arts,finale.Stat);Assert.Equal(s.Finale.Cost,finale.Cost);
        Assert.Equal(before.Damage(s.Finale.Damage(j.Power),Discipline.Arts),finale.Equipped);
        Assert.Equal(draft.Damage(s.Finale.Damage(j.Power),Discipline.Arts),finale.Draft);
        Assert.Equal(draft.Damage(SchoolSequence.Damage(s,12,j.Power,new(0,0,false,false,1,1,100,draft),s.Bonus),Discipline.Arts),pair.Draft);
        Assert.True(pair.Draft>finale.Draft&&finale.Draft>finale.Equipped);
        Assert.Equal(before,j.Stats);Assert.False(j.UsingB);Assert.Equal(planB,j.TrainingB);
    }
    [Fact]
    public void StingArmorSuppressesTheQualifiedProjectionForOnlyAffectedBuild()
    {
        var j=Load(1);var s=j.Schools.Single(x=>x.Name=="Hornet Moon");Assert.True(j.Study(Array.IndexOf(j.Schools,s)));
        var a=new Build(0,3,0,0);var b=new Build(0,3,3,0);
        Assert.True(j.EquipPlans(a,b,false,default,default));var draft=j.Stats with {Points=b};
        var rows=j.BuildDamageComparison(draft);var pair=rows.Single(x=>x.Key=="Pair");var normal=rows.Single(x=>x.Key=="Finale");
        Assert.True(pair.Equipped>normal.Equipped);Assert.Equal(pair.Draft,normal.Draft);Assert.Contains("Armor ≥30",pair.Note);
    }
    [Fact]
    public void ActualToroStagesUseDifferentArtAndStatAndOnlySegundaGetsMultiplier()
    {
        var j=Load(5);Assert.True(j.SegundaEtapa&&j.EquipAspect(ArrancarAspect.Toro));
        var a=new Build(3,0,0,3);var b=new Build(0,0,3,3);
        Assert.True(j.EquipPlans(a,b,false,default,default));var draft=j.Stats with {Points=b};
        var rows=j.BuildDamageComparison(draft);var first=rows.Single(x=>x.Key=="Finale");var second=rows.Single(x=>x.Key=="SecondFinale");
        Assert.Equal(Discipline.Hakuda,first.Stat);Assert.Equal(Discipline.Zanjutsu,second.Stat);
        Assert.Equal(draft.Damage(j.TechniqueFor(12,false).Damage(j.Power),first.Stat),first.Draft);
        int d=draft.Damage(j.TechniqueFor(12,true).Damage(j.Power),second.Stat);
        Assert.Equal(d+d/5,second.Draft);
        Assert.NotEqual(first.Name,second.Name);
        var black=j.Schools.Single(x=>x.Name=="Black Antlers");Assert.True(j.Study(Array.IndexOf(j.Schools,black)));
        rows=j.BuildDamageComparison(draft);Assert.DoesNotContain(rows,x=>x.Key=="Finale");Assert.Contains(rows,x=>x.Key=="SecondFinale");
    }
}

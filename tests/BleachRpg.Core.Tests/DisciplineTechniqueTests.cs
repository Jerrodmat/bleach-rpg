using Adventure;
using Xunit;

public sealed class DisciplineTechniqueTests
{
    static Journey Awake(int route)
    {
        var j=new Journey();
        j.Choose(route);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        return j;
    }

    [Fact]
    public void EveryRaceHasAnEntryPointAndACompletePlayableCatalog()
    {
        Assert.Empty(new Journey().Disciplines);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var school in SchoolCatalog.Routes.SelectMany(r=>r))
        {
            names.Add(school.Name);
            names.Add(school.Starter.Name);
            names.Add(school.Finale.Name);
        }
        for(int route=1;route<=5;route++)
        {
            var trial=new Journey();
            trial.Choose(route);
            Assert.False(trial.ChooseDiscipline(0));
            var j=Awake(route);
            Assert.True(j.Disciplines.Length>=15);
            Assert.True(j.ChooseDiscipline(0));
            Assert.False(j.ChooseDiscipline(j.Disciplines.Length));
            Assert.False(j.ChooseDiscipline(-1));
            Assert.Equal(0,j.DisciplineIndex);
            Assert.Contains(j.Disciplines,a=>!a.Learned(j));
            Assert.Contains(j.Disciplines,a=>a.Bind>0);
            Assert.Contains(j.Disciplines,a=>a.Move.Heal>0);
            var wrong=Awake(route%5+1);
            foreach(var art in j.Disciplines)
            {
                var move=art.Move;
                Assert.True(names.Add(art.Name),art.Name);
                Assert.Equal(art.Name,move.Name);
                Assert.False(art.Learned(trial));
                Assert.False(art.Learned(wrong));
                Assert.InRange(move.Cost,1,45);
                Assert.InRange(move.Cooldown,3f,15f);
                Assert.InRange(art.Bind,0f,Math.Min(2f,move.Cooldown/4));
                if(!move.Attack)
                {
                    Assert.True(move.Ward>0 || move.Heal>0 || move.Step);
                    Assert.Equal(0f,art.Bind);
                    continue;
                }
                Assert.InRange(move.Range,1,move.Shape==TechniqueShape.Wave?6:20);
                Assert.InRange(move.Percent,80,move.Shape==TechniqueShape.Wave?335:420);
                if(art.Bind>0)Assert.Contains("bind ordinary foes",j.DisciplineGuide(art));
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void CompletedCharacterCanSelectEveryMoveAndKeepOneKey(int route)
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$$"""
                {"Route":{{route}},"Level":100,"Training":3,"Awakened":true,"OriginStep":3,
                 "Cleared":3,"Uses":[50,50,50,50],"BellflowerRank":3,
                 "LongShots":3,"AirShots":3,"RainHits":3,"SurveyRank":2,"Consumed":12,"ReleasedKill":true,
                 "Evolved":3,"Remembered":7,"MemoriesOfHome":[5,5,5]}
                """);
            var j=Journey.Load(path);
            Assert.Equal(route,j.Route);
            Assert.True(j.ChooseDiscipline(0));
            Assert.True(j.BindSkill(9,14));
            for(int i=0;i<j.Disciplines.Length;i++)
            {
                var a=j.Disciplines[i];
                Assert.True(j.ChooseDiscipline(i),a.Name);
                Assert.Equal(a.Move.AtHealth(j.BaseHp),j.TechniqueFor(14));
                Assert.Equal(i+1,j.TechniqueVariant(14));
                Assert.Equal("0",j.KeyForArt(14));
                Assert.Single(j.EquippedSkills(),id=>id==14);
                var host=new CoopStrikeProgress();
                if(a.MinLevel>1)
                    Assert.False(host.AcceptTechnique(1,14,i+1,route,a.MinLevel-1,3,false,a.Move.Range,out _));
                if(a.MinCleared>0)
                    Assert.False(host.AcceptTechnique(1,14,i+1,route,100,a.MinCleared-1,false,a.Move.Range,out _));
                Assert.Equal(a.Move.Attack,host.AcceptTechnique(1,14,i+1,route,100,3,false,a.Move.Range,out _));
            }
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.Equal(j.DisciplineIndex,loaded.DisciplineIndex);
            Assert.Equal("0",loaded.KeyForArt(14));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void KeepsakeMasteryUnlocksItsArtAndSurvivesChangingKeepsakes()
    {
        var j=Awake(4);
        int index=Array.FindIndex(j.Disciplines,d=>d.Name=="Margin Note");
        Assert.True(j.EquipKeepsake(Keepsake.Watch));
        for(int i=0;i<Journey.AttunementGoal;i++)
        {
            Assert.False(j.ChooseDiscipline(index));
            j.TouchKeepsake(0,3,false,false);
        }
        Assert.True(j.ChooseDiscipline(index));
        Assert.True(j.EquipKeepsake(Keepsake.Bracelet));
        Assert.Equal("Margin Note",j.TechniqueName(14));
    }
}

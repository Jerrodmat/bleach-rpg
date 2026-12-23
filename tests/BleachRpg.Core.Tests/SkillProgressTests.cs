using Adventure;
using Xunit;

public sealed class SkillProgressTests
{
    static Journey Awaken()
    {
        var j=new Journey();
        j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        return j;
    }

    [Fact]
    public void SwappingAKeyChangesTheTrialInstructionButKeepsTheSkillId()
    {
        var j=Awaken();
        Assert.True(j.BindSkill(9,1));
        Assert.Equal("0",j.KeyForArt(1));
        j.OriginHit(0,1,false,false,1);
        Assert.StartsWith("0 · Land Wind Cut",j.OriginHint);
        Assert.True(j.BindSkill(1,1));
        Assert.Equal("0",j.KeyForArt(2));
        Assert.Equal("2",j.KeyForArt(1));
        j.OriginHit(1,0,false,false,8);
        Assert.False(j.BindSkill(4,12));
        j.OriginHit(0,3,false,false,1);
        Assert.True(j.OriginComplete);
        Assert.Contains(12,j.EquippedSkills());
        Assert.False(j.LearnedSkill(13));
        Assert.Equal(1,j.EquippedSkills().Count(x=>x==1));
    }

    [Fact]
    public void NewMovesFillGapsOnceWithoutUndoingRemovalsOnLoad()
    {
        var j=Awaken();
        Assert.True(j.BindSkill(9,11));
        Assert.True(j.BindSkill(0,0));
        Assert.True(j.DiscoverRoost(1));
        Assert.Equal(6,j.EquippedSkills()[0]);
        Assert.True(j.BindSkill(0,0));
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.Equal(j.EquippedSkills(),loaded.EquippedSkills());
            Assert.Equal(11,loaded.EquippedSkills()[9]);
            Assert.DoesNotContain(6,loaded.EquippedSkills());
            loaded.ResetBar();
            Assert.Contains(6,loaded.EquippedSkills());
            Assert.Equal("1",loaded.KeyForArt(1));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FullBarsKeepTheirLayoutWhenLearningAndRejectInvalidAssignments()
    {
        var j=Awaken();
        foreach(int id in new[]{-1,5,11+3,int.MaxValue})Assert.False(j.BindSkill(1,id));
        Assert.False(j.BindSkill(-1,1));
        Assert.False(j.BindSkill(10,1));
        for(int r=0;r<3;r++)
        {
            j.Travel(r);
            j.DiscoverRoost(2*r);
            j.DiscoverRoost(2*r+1);
            j.Investigate();
            for(int i=0;i<4;i++)j.Defeat();
            j.Defeat(true);
            j.EquippedSkills();
        }
        var before=j.EquippedSkills();
        Assert.DoesNotContain(0,before);
        Assert.DoesNotContain(10,before);
        Assert.True(j.LearnedSkill(10));
        Assert.True(j.BindSkill(9,10));
        Assert.Equal(10,j.EquippedSkills()[9]);
        Assert.True(j.LearnedSkill(before[9]));
        Assert.Equal(10,j.EquippedSkills().Distinct().Count());
    }

    [Fact]
    public void ChangingAspectReplacesOnlyTheReleaseMoveAndStat()
    {
        var j=new Journey();
        j.Choose(5);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        j.OriginHit(1,1,false,false,3);
        j.OriginHit(2,2,false,false,2);
        j.OriginHit(0,3,true,false,2);
        Assert.False(j.ReleaseUnlocked);
        Assert.False(j.BindSkill(9,12));
        ArrancarQuestTests.EarnRelease(j);
        Assert.True(j.BindSkill(9,12));
        var keys=j.EquippedSkills();
        Assert.Equal("Sky Hook",j.TechniqueName(12));
        Assert.Equal(Discipline.Hoho,j.ReleaseStat);
        Assert.True(j.EquipAspect(ArrancarAspect.Escorpion));
        Assert.Equal(keys,j.EquippedSkills());
        Assert.Equal("0",j.KeyForArt(12));
        Assert.Equal("Venom Lance",j.TechniqueName(12));
        Assert.Equal("Spiral Fang",j.TechniqueName(11));
        Assert.Equal(Discipline.Arts,j.ReleaseStat);
        Assert.Contains("Arts",j.FocusLesson);
    }

    [Fact]
    public void GroupBossScalingStaysSublinearAndSoloWorksAlone()
    {
        Assert.Equal(100,Balance.GuardianHit(100,0));
        Assert.Equal(100,Balance.GuardianHit(100,1));
        Assert.Equal(69,Balance.GuardianHit(100,2));
        Assert.Equal(43,Balance.GuardianHit(100,4));
        Assert.Equal(43,Balance.GuardianHit(100,12));
        Assert.Equal(0,Balance.GuardianHit(0,3));
        Assert.Equal(1,Balance.GuardianHit(1,4));
    }
}

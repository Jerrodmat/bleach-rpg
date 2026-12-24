using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class IndigoLessonTests
{
    static Journey OldSave()
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":4,"Realm":1,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":5,"Cleared":3,"ChosenTalent":10}""");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    static Journey Reload(Journey j)
    {
        string path=Path.GetTempFileName();
        try{Assert.True(j.Save(path));return Journey.Load(path);}
        finally{File.Delete(path);}
    }

    [Fact]
    public void AppendOnlyLessonsUnlockOnceAndFitExistingBattleSetSlot()
    {
        var j=OldSave();
        Assert.Equal(10,(int)Talent.Calling);
        Assert.Equal(11,(int)Talent.StillThread);
        Assert.Equal(12,(int)Talent.WindThread);
        Assert.Equal(13,TrainingFolioBook.FirstIndex);Assert.Equal(15,(int)Talent.SkyCadence);
        Assert.Equal(16,(int)Talent.Vanguard);Assert.Equal(17,(int)Talent.Lampkeeper);
        Assert.Equal(18,Passive.Book.Length);
        Assert.True(j.IndigoAvailable&&j.CanManageBattleSets);
        Assert.Equal(IndigoLesson.None,j.IndigoStudy);
        Assert.False(j.HasTalent(Talent.StillThread));Assert.False(j.EquipTalent(Talent.WindThread));
        Assert.Equal(Talent.None,j.ClaimIndigo());
        var before=(j.Coins,j.Xp,j.Level,j.Cleared,j.StoryChapter,j.Kills);
        Assert.True(j.BeginIndigo(IndigoLesson.Still));
        Assert.False(j.ProveIndigo(IndigoLesson.Wind));
        Assert.True(j.ProveIndigo(IndigoLesson.Still));
        Assert.False(j.BeginIndigo(IndigoLesson.Wind));
        j=Reload(j);
        Assert.True(j.IndigoProven&&!j.HasTalent(Talent.StillThread));
        Assert.Equal(Talent.StillThread,j.ClaimIndigo());
        Assert.Equal(Talent.None,j.ClaimIndigo());
        Assert.False(j.BeginIndigo(IndigoLesson.Still));
        Assert.True(j.EquipTalent(Talent.StillThread)&&j.StoreBattleSet(0));
        Assert.True(j.BeginIndigo(IndigoLesson.Wind));
        Assert.True(j.ProveIndigo(IndigoLesson.Wind));
        Assert.Equal(Talent.WindThread,j.ClaimIndigo());
        Assert.True(j.EquipTalent(Talent.WindThread)&&j.StoreBattleSet(1));
        j=Reload(j);
        Assert.True(j.BattleSetAvailable(0)&&j.BattleSetAvailable(1));
        Assert.True(j.EquipBattleSet(0,false));Assert.Equal(Talent.StillThread,j.ActiveTalent);
        Assert.True(j.EquipBattleSet(1,true));Assert.Equal(Talent.WindThread,j.ActiveTalent);
        Assert.Equal(before,(j.Coins,j.Xp,j.Level,j.Cleared,j.StoryChapter,j.Kills));
    }

    [Fact]
    public void BothTalentsShareOneExistingFiveSecondBudgetWithoutStacking()
    {
        var j=OldSave();
        j.BeginIndigo(IndigoLesson.Still);j.ProveIndigo(IndigoLesson.Still);j.ClaimIndigo();
        j.BeginIndigo(IndigoLesson.Wind);j.ProveIndigo(IndigoLesson.Wind);j.ClaimIndigo();
        var tracker=new PassiveTracker();
        var counter=new ReleaseHit(0,3,false,true,false,2,false);
        var air=new ReleaseHit(0,3,true,false,false,2,false);
        var opener=air with {Step=1};var airborneCounter=air with {Counter=true};
        Assert.True(j.EquipTalent(Talent.StillThread));
        Assert.Equal(default,tracker.Trigger(j,10,counter,false));
        Assert.Equal(default,tracker.Trigger(j,10,air,true));
        Assert.Equal(new Journey.ArtPerk(Ward:1.5f),tracker.Trigger(j,10,counter,true));
        Assert.Equal(default,tracker.Trigger(j,14.99f,counter,true));
        Assert.True(j.EquipTalent(Talent.WindThread));
        Assert.Equal(default,tracker.Trigger(j,14.99f,air,true));
        Assert.Equal(default,tracker.Trigger(j,15,opener,true));
        Assert.Equal(default,tracker.Trigger(j,15,airborneCounter,true));
        Assert.Equal(new Journey.ArtPerk(Spirit:6),tracker.Trigger(j,15,air,true));
        Assert.Equal(default,tracker.Trigger(j,19.99f,air,true));
        Assert.Equal(new Journey.ArtPerk(Spirit:6),tracker.Trigger(j,20,air,true));
    }
}

using Adventure;
using Xunit;

public sealed class QuincyQuestTests
{
    static Journey Ready()
    {
        var j=Journey.Begin(2);
        Assert.False(j.BeginSurvey());
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        j.CrossOpening();
        j.ReadStory(1);
        j.OriginHit(1,1,false,false,10);
        j.OriginHit(0,2,true,false,3);
        j.OriginHit(2,3,false,false,3);
        Assert.True(j.CanSurvey);
        Assert.Equal("Final Form",j.PendingReleaseQuest);
        return j;
    }

    static Journey Reload(Journey j)
    {
        var path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var copy=Journey.Load(path);
            Assert.Equal(j.SurveyRequirements,copy.SurveyRequirements);
            Assert.Equal(j.FinalFormUnlocked,copy.FinalFormUnlocked);
            Assert.Equal(j.VollstandigUnlocked,copy.VollstandigUnlocked);
            return copy;
        }
        finally { File.Delete(path); }
    }

    static ReleaseState Bow()
    {
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start());
        return r;
    }

    static void Clear(Journey j)
    {
        j.Investigate();
        for(int k=0;k<4;k++)j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
    }

    static StarChart Chart(bool wings)
    {
        var chart=new StarChart(wings);
        Assert.False(chart.Fire());
        for(int n=0;n<chart.Goal;n++)
        {
            for(int i=0;i<300 && !chart.Aligned;i++)chart.Tick(1f/60);
            Assert.True(chart.Fire());
        }
        Assert.False(chart.Fire());
        Assert.Equal(wings?5:3,chart.Hits);
        return chart;
    }

    [Fact]
    public void AReleaseClockAndBossClearsCannotUnlockForms()
    {
        var j=Ready();
        var r=Bow();
        Clear(j);
        for(int n=0;n<3;n++)j.RecordSchriftHit(1,false,10);
        r.Tick(10);
        Assert.False(r.Advance(j));
        Assert.False(r.FinalForm || r.Vollstandig);
        Assert.False(j.RecordSurveyHit(1,false,10,r));
        Assert.False(j.FinishSurvey(Chart(false)));
        Assert.False(Reload(j).FinalFormUnlocked);
        foreach(int route in new[]{1,3,4,5})Assert.False(Journey.Begin(route).BeginSurvey());
    }

    [Fact]
    public void LegacyLevelAndGuardianProgressDoNotGiveFormTechniques()
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""
                {"Route":2,"Level":100,"Training":3,"Awakened":true,"OriginStep":3,
                 "Cleared":3,"SelectedSchool":"Broken Glove","RainHits":3,"AirShots":3}
                """);
            var j=Journey.Load(path);
            Assert.True(j.CanSurvey);
            Assert.Null(j.ActiveSchool);
            Assert.False(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Broken Glove")));
            var glove=j.Disciplines.Single(a=>a.Name=="Last Glove");
            var spear=j.Disciplines.Single(a=>a.Name=="Wing Spear");
            Assert.False(glove.Learned(j));
            Assert.False(spear.Learned(j));
            Assert.True(j.BeginSurvey());
            var r=Bow();
            j.RecordSurveyHit(1,false,12,r);
            j.RecordSurveyHit(2,false,4,r);
            Assert.True(j.FinishSurvey(Chart(false)));
            Assert.True(glove.Learned(j));
            Assert.False(spear.Learned(j));
            Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Broken Glove")));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FinalFormNeedsAcceptedLiveShotsLetterGuardianAndThreeStars()
    {
        var j=Ready();
        var r=Bow();
        Assert.True(j.BeginSurvey());
        Assert.Empty(j.PendingReleaseQuest);
        Assert.False(j.RecordSurveyHit(1,false,10,new()));
        Assert.False(j.RecordSurveyHit(1,false,9.99f,r));
        Assert.False(j.RecordSurveyHit(1,false,float.NaN,r));
        Assert.True(j.RecordSurveyHit(1,false,10,r));
        j=Reload(j);
        Assert.False(j.BeginSurvey());
        Assert.False(j.RecordSurveyHit(1,false,12,r));
        Assert.True(j.RecordSurveyHit(2,false,3,r));
        Assert.False(j.SurveyReady);
        Clear(j);
        Assert.False(j.SurveyReady);
        for(int n=0;n<3;n++)j.RecordSchriftHit(2,false,4);
        Assert.True(j.SurveyReady);
        Assert.False(j.FinishSurvey(new(false)));
        Assert.False(j.FinishSurvey(Chart(true)));
        Assert.True(j.FinishSurvey(Chart(false)));
        Assert.False(j.FinishSurvey(Chart(false)));
        j=Reload(j);
        Assert.True(j.FinalFormUnlocked);
        Assert.False(j.VollstandigUnlocked);
        Assert.Equal("Vollständig",j.PendingReleaseQuest);
        Assert.True(r.Advance(j));
        Assert.False(r.Advance(j));
    }

    [Fact]
    public void WingsRequireFreshFinalFormHitsInBothRealmsAndASecondLetter()
    {
        var j=Ready();
        var r=Bow();
        j.BeginSurvey();
        j.RecordSurveyHit(1,false,10,r);
        j.RecordSurveyHit(2,false,3,r);
        Clear(j);
        for(int n=0;n<3;n++)j.RecordSchriftHit(2,false,4);
        Assert.True(j.FinishSurvey(Chart(false)));
        Assert.Equal("Vollständig",j.PendingReleaseQuest);
        Assert.True(j.BeginSurvey());
        Assert.Empty(j.PendingReleaseQuest);
        Assert.Equal(0,j.SurveyCount);
        j.Travel(1);
        Assert.False(j.RecordSurveyHit(0,true,4,r));
        Assert.True(r.Advance(j));
        Assert.False(j.RecordSurveyHit(0,false,4,r));
        Assert.False(j.RecordSurveyHit(1,false,25,r));
        Assert.True(j.RecordSurveyHit(0,true,4,r));
        Clear(j);
        j=Reload(j);
        j.Travel(2);
        Assert.False(j.RecordSurveyHit(1,false,11.99f,r));
        Assert.True(j.RecordSurveyHit(1,false,12,r));
        Assert.False(j.SurveyReady);
        for(int n=0;n<3;n++)j.RecordSchriftHit(1,false,12);
        Assert.True(j.SurveyReady);
        Assert.False(j.FinishSurvey(Chart(false)));
        Assert.True(j.FinishSurvey(Chart(true)));
        j=Reload(j);
        Assert.True(j.VollstandigUnlocked);
        Assert.Empty(j.PendingReleaseQuest);
        Assert.False(j.BeginSurvey());
        r=Bow();
        r.Tick(9);
        Assert.False(r.FinalForm || r.Vollstandig);
        Assert.True(r.Advance(j));
        Assert.True(r.FinalForm && !r.Vollstandig);
        Assert.True(r.Advance(j));
        Assert.True(r.Vollstandig && !r.FinalForm);
        Assert.False(r.Advance(j));
        r.Tick(ReleaseState.Duration);
        Assert.False(r.Active || r.Vollstandig || r.FinalForm);
        Assert.True(j.VollstandigUnlocked);
    }
}

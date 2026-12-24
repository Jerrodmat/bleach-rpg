using Adventure;
using Xunit;
public sealed class MasteredRivalTests
{
    static Journey Load(bool mastered,int cleared=3)
    {
        string file=Path.GetTempFileName();
        try
        {
            File.WriteAllText(file,$"{{\"Route\":1,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":2,\"Realm\":0,\"Cleared\":{cleared},\"BellflowerRank\":3,\"BladeQuestStarted\":true,\"BladeProofs\":7,\"BladePact\":true,\"SelectedSchool\":\"Night Arc\",\"ProvenSchools\":[{(mastered?"\"Night Arc\"":"")}]}}");
            return Journey.Load(file);
        }
        finally{File.Delete(file);}
    }
    [Fact]
    public void OnlyGenuinelyEarnedParentSchoolUnlocksTraining()
    {
        bool old=MasteredRivalBook.Enabled;
        try
        {
            var earned=Load(true);var unearned=Load(false);var school=earned.ActiveSchool!;
            Assert.NotNull(school);Assert.True(earned.CanStudy(school));Assert.True(earned.Proven(school));
            MasteredRivalBook.Enabled=false;Assert.False(MasteredRivalBook.Available(earned,school));
            MasteredRivalBook.Enabled=true;Assert.True(MasteredRivalBook.Available(earned,school));
            Assert.False(MasteredRivalBook.Available(unearned,school));Assert.False(MasteredRivalBook.Available(earned,null));
            Assert.False(MasteredRivalBook.Available(earned,earned.Schools.First(x=>x!=school)));
            Assert.False(MasteredRivalBook.Available(earned,School.Find(2,0)));
            var demo=earned.Rehearsal(earned.SchoolIndex);
            Assert.True(demo.CanStudy(demo.ActiveSchool!));Assert.True(demo.IsTestRun);
            Assert.False(MasteredRivalBook.Available(demo,demo.ActiveSchool));
            earned.StartTestRun();Assert.False(MasteredRivalBook.Available(earned,school));
            Assert.Equal(MasteredRival.Flanker,MasteredRivalBook.Next(MasteredRival.Hunter));
            Assert.Equal(MasteredRival.Sentry,MasteredRivalBook.Next(MasteredRival.Flanker));
            Assert.Equal(MasteredRival.Hunter,MasteredRivalBook.Next(MasteredRival.Sentry));
            Assert.Equal(2.7f,EnemyProgress.Radius((int)MasteredRival.Hunter));
            Assert.Equal(2.45f,EnemyProgress.Radius((int)MasteredRival.Flanker));
            Assert.Equal(3.25f,EnemyProgress.Radius((int)MasteredRival.Sentry));
        }
        finally{MasteredRivalBook.Enabled=old;}
    }
}

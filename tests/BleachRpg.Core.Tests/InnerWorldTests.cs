using Adventure;
using Xunit;

public class InnerWorldTests
{
    static Journey Awaken(int route)
    {
        var j=new Journey();
        j.Choose(route);
        for(int i=0;i<3;i++) { j.RecordUse((Discipline)i,true); j.Defeat(); }
        return j;
    }

    static BellflowerTrial Win(int rank)
    {
        var trial=new BellflowerTrial(rank);
        for(int hit=0;hit<trial.Goal;hit++)
        {
            trial.Tick(trial.Impact);
            Assert.True(trial.Answer());
        }
        Assert.True(trial.Won);
        Assert.False(trial.Answer());
        return trial;
    }

    [Fact]
    public void EarlyLateAndHeldInputsCannotFinishALesson()
    {
        var trial=new BellflowerTrial(1);
        trial.Tick(trial.Impact-trial.Window);
        Assert.True(trial.Answer());
        Assert.False(trial.Answer());
        Assert.Equal(BellflowerTrial.Result.Early,trial.State);
        trial.Tick(trial.Impact);
        Assert.False(trial.Answer());
        var late=new BellflowerTrial(3);
        late.Tick(late.Impact+late.Window+.01f);
        Assert.False(late.Answer());
        Assert.Equal(BellflowerTrial.Result.Late,late.State);
        Assert.False(Awaken(1).AcceptBellflower(trial));
        Assert.False(Awaken(1).AcceptBellflower(late));
    }

    [Fact]
    public void OnlyAwakenedSoulReapersCanBond()
    {
        var trial=Win(1);
        var human=new Journey();
        human.Choose(1);
        Assert.False(human.AcceptBellflower(trial));
        for(int i=2;i<=Journey.RouteCount;i++)
        {
            var j=Awaken(i);
            Assert.False(j.AcceptBellflower(trial));
            Assert.Equal(default,j.BellflowerEffect(true,true));
        }
    }

    [Fact]
    public void LessonsRequireThePreviousBondAndFieldMilestonesAndPersist()
    {
        var j=Awaken(1);
        var first=Win(1);
        var second=Win(2);
        var last=Win(3);
        Assert.False(j.AcceptBellflower(second));
        Assert.True(j.AcceptBellflower(first));
        Assert.False(j.AcceptBellflower(first));
        Assert.Equal(new Journey.BondEffect(8,0,0),j.BellflowerEffect(true,true));
        Assert.False(j.AcceptBellflower(second));
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(1,0,false,false,2);
        j.OriginHit(0,3,false,false,1);
        Assert.True(j.AcceptBellflower(second));
        Assert.Equal(new Journey.BondEffect(8,1.5f,0),j.BellflowerEffect(true,true));
        for(int realm=0;realm<2;realm++)
        {
            Assert.False(j.AcceptBellflower(last));
            j.Travel(realm);
            j.Investigate();
            for(int i=0;i<4;i++)j.Defeat();
            j.Defeat(true);
        }
        Assert.True(j.AcceptBellflower(last));
        Assert.False(j.AcceptBellflower(last));
        var path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var saved=Journey.Load(path);
            Assert.Equal(3,saved.SpiritBond);
            Assert.Equal(default,saved.BellflowerEffect(false,false));
            Assert.Equal(new Journey.BondEffect(8,1.5f,0),saved.BellflowerEffect(true,false));
            Assert.Equal(new Journey.BondEffect(8,1.5f,2),saved.BellflowerEffect(true,true));
        }
        finally { File.Delete(path); }
    }
}

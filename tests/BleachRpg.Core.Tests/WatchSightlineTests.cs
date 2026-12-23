using System.Numerics;
using Adventure;
using Xunit;

public sealed class WatchSightlineTests
{
    [Fact]
    public void OnlyActualRidgeBearingAndFacingAlign()
    {
        var landing=WatchSightline.Landing;
        var good=WatchSightline.Read(landing,Vector3.UnitX);
        Assert.True(good.Ridge&&good.Paired&&good.Facing);
        Assert.InRange(good.Split,0,4);
        var wrong=WatchSightline.Read(landing,-Vector3.UnitX);
        Assert.True(wrong.Paired);
        Assert.False(wrong.Facing);
        var off=WatchSightline.Read(landing+new Vector3(3,0,4),Vector3.UnitX);
        Assert.True(off.Ridge);
        Assert.False(off.Paired);
        var ground=WatchSightline.Read(landing-Vector3.UnitY*18,Vector3.UnitX);
        Assert.False(ground.Ridge||ground.Paired);
        var otherSide=WatchSightline.Read(new(-25,18,-104.5f),-Vector3.UnitX);
        Assert.False(otherSide.Paired);
        Assert.False(WatchSightline.Read(new(float.NaN,18,0),Vector3.UnitX).Paired);
    }

    [Fact]
    public void OneOptionalRewardPersistsWithoutChangingMainQuest()
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        Assert.False(j.WatchSightAvailable);
        for(int i=1;i<=2;i++)
        {
            j.Investigate();for(int k=0;k<4;k++)j.Defeat();
            j.Defeat(true);j.Travel(i);
        }
        j.Travel(1);
        Assert.False(j.WatchSightAvailable);
        Assert.NotEmpty(j.AdvanceVisit(1,0));Assert.NotEmpty(j.AdvanceVisit(1,1));
        Assert.True(j.WatchSightAvailable);
        Assert.Equal(0,j.WatchSightStage);
        Assert.Empty(j.CompleteWatchSightline());
        Assert.True(j.AcceptWatchSightline());
        Assert.False(j.AcceptWatchSightline());
        var main=(j.Cleared,j.StoryChapter,j.Kills,j.RealmVisitStep(1));
        int coins=j.Coins;
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.Equal(1,j.WatchSightStage);
            j.Travel(0);Assert.Empty(j.CompleteWatchSightline());
            j.Travel(1);Assert.NotEmpty(j.CompleteWatchSightline());
            Assert.Equal(coins+20,j.Coins);
            Assert.Equal(main,(j.Cleared,j.StoryChapter,j.Kills,j.RealmVisitStep(1)));
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.Equal(2,j.WatchSightStage);
            Assert.Empty(j.CompleteWatchSightline());Assert.False(j.AcceptWatchSightline());
            Assert.Equal(coins+20,j.Coins);
        }
        finally{File.Delete(file);}
    }
}

using Adventure;
using Xunit;
using System.IO;

public sealed class KarakuraTrailTests
{
    static Journey Load(int route,int origin=3,int page=2,bool released=true,bool bus=false,bool clue=false)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$"{{\"Route\":{route},\"Awakened\":true,\"Level\":6,\"Training\":3,\"OriginStep\":{origin},\"Pages\":{page},\"Realm\":0,\"ArrancarSchema\":1,\"MaskCarving\":{(released?2:0)},\"PriceStrokes\":{(released?2:0)},\"LastBusStep\":{(bus?4:0)},\"Examined\":[{(clue?"true":"false")},false,false]}}");
            var j=Journey.Load(path);Assert.Equal(route,j.Route);Assert.True(j.Awakened);return j;
        }
        finally{File.Delete(path);}
    }
    static void RestoreBus(Journey j)
    {
        Assert.NotEmpty(j.FindBusClue(BusSite.Crossing,false));
        Assert.Empty(j.FindBusClue(BusSite.School,false));
        Assert.NotEmpty(j.FindBusClue(BusSite.School,true));
        Assert.Empty(j.FindBusClue(BusSite.Clinic,true));
        Assert.NotEmpty(j.FindBusClue(BusSite.Tea,false));
        Assert.Empty(j.FindBusClue(BusSite.Clinic,false));
        Assert.NotEmpty(j.FindBusClue(BusSite.Clinic,true));
        Assert.True(j.BusRestored);
    }
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void ExactFirstFrontierCoinXpParityWithAllHybridHuntCountsAndEitherClueOrder(int route)
    {
        var control=Load(route);Assert.True(control.KarakuraTrailQualified);
        RestoreBus(control);control.Investigate();for(int n=0;n<4;n++)control.Defeat();control.Defeat(true);
        foreach(bool clueFirst in new[]{false,true})
        for(int hunts=0;hunts<=4;hunts++)
        {
            var j=Load(route);Assert.True(j.KarakuraTrailQualified);j.Jobs[0]=0;
            for(int n=0;n<hunts;n++)j.Defeat();if(clueFirst)j.Investigate();
            Assert.Equal(clueFirst&&hunts==4,j.BossReady);
            int coins=j.Coins;var evidence=(j.Kills,j.Jobs[0],j.HollowKills,j.PatrolCount,j.StoryChapter,j.OriginStep);
            RestoreBus(j);
            Assert.Equal(coins+8,j.Coins);Assert.Equal(evidence,(j.Kills,j.Jobs[0],j.HollowKills,j.PatrolCount,j.StoryChapter,j.OriginStep));
            Assert.Equal(clueFirst,j.BossReady);if(!clueFirst)j.Investigate();
            Assert.True(j.BossReady);Assert.Equal(hunts,j.Kills);Assert.Equal(0,j.Jobs[0]);
            j.Defeat(true);
            Assert.Equal((control.Coins,control.Level,control.Xp),(j.Coins,j.Level,j.Xp));
            Assert.Equal(1,j.Cleared);Assert.True(j.BusRestored);Assert.False(j.KarakuraTrailComplete);Assert.False(j.BossReady);
            Assert.Empty(j.FindBusClue(BusSite.Clinic,true));
            for(int n=0;n<4;n++){Assert.False(j.BossReady);j.Defeat();}
            Assert.True(j.BossReady);int rematch=j.Coins;j.Defeat(true);Assert.Equal(rematch+40,j.Coins);Assert.False(j.BossReady);
        }
    }
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void RestoredBusNeverBypassesExistingOriginReleaseOrChapterAndLegacyHuntStillWorks(int route)
    {
        foreach(var j in new[]{Load(route,origin:2,bus:true,clue:true),Load(route,page:1,bus:true,clue:true)})
        {
            Assert.True(j.BusRestored&&j.KarakuraTrailAvailable);Assert.False(j.KarakuraTrailQualified);Assert.False(j.BossReady);
            for(int n=0;n<4;n++)j.Defeat();Assert.True(j.BossReady);
        }
        var old=Load(route,bus:true,clue:true);Assert.True(old.KarakuraTrailComplete&&old.BossReady);
        string file=Path.GetTempFileName();try
        {
            Assert.True(old.Save(file));var restored=Journey.Load(file);
            Assert.True(restored.BusRestored&&restored.KarakuraTrailComplete&&restored.BossReady);
            int coins=restored.Coins;restored.Defeat(true);Assert.Equal(coins+60,restored.Coins);
            Assert.True(restored.Save(file));restored=Journey.Load(file);
            Assert.True(restored.BusRestored);Assert.False(restored.KarakuraTrailComplete);Assert.False(restored.BossReady);
        }
        finally{File.Delete(file);}
    }
    [Fact]
    public void ArrancarOriginTrialWithoutActualResurreccionCannotUseAlternative()
    {
        var j=Load(5,released:false,bus:true,clue:true);
        Assert.True(j.OriginComplete&&j.BusRestored);Assert.False(j.ReleaseUnlocked);Assert.False(j.KarakuraTrailQualified);Assert.False(j.BossReady);
        for(int n=0;n<4;n++)j.Defeat();Assert.True(j.BossReady);
    }
}

using System.Numerics;
using Adventure;
using Xunit;

public sealed class QuietRoadTests
{
    [Fact]
    public void BothMirroredRoadsRequireRealCloseVisibleWitnessAndActualDisplacement()
    {
        foreach(int id in new[]{1,2})
        {
            var route=new QuietRoadRoute(id);
            Assert.True(route.Valid&&route.NearStart(route.Start)&&route.NearExit(route.Exit)&&route.NearLure(route.Lure));
            Assert.True(route.Contains(route.Start)&&route.Contains(route.Exit));
            var close=route.Home+Vector3.UnitZ*4.5f;
            Assert.True(route.Witness(close,route.Home,2.5f,true,false));
            Assert.False(route.Witness(close,route.Home,9,true,false));
            Assert.False(route.Witness(close,route.Home,2.5f,false,false));
            Assert.False(route.Witness(close,route.Home,2.5f,true,true));
            Assert.False(route.Witness(route.Exit,route.Home,2.5f,true,false));
            Assert.False(route.Witness(route.Home+Vector3.UnitZ*2.49f,route.Home,2.5f,true,false));
            Assert.False(route.Contains(close+Vector3.UnitY*2));
            var moved=route.Home-route.Outward*6;
            Assert.True(route.DrawnAway(route.Lure,moved,route.Home,true,true));
            Assert.False(route.DrawnAway(route.Lure,route.Home,route.Home,true,true));
            Assert.False(route.DrawnAway(route.Lure,moved,moved,true,true));
            Assert.False(route.DrawnAway(route.Lure,moved,route.Home,false,true));
            Assert.False(route.DrawnAway(route.Lure,moved,route.Home,true,false));
            Assert.False(route.DrawnAway(route.Exit,moved,route.Home,true,true));
        }
        Assert.False(new QuietRoadRoute(7).Valid);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void BothChoicesPersistAndGrantOneRewardWithoutMainProgress(int modeValue)
    {
        var mode=(QuietRoadStage)modeValue;
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        Assert.False(j.QuietRoadAvailable);
        for(int realm=0;realm<3;realm++)
        {
            j.Investigate();for(int k=0;k<j.Goal;k++)j.Defeat();
            j.Defeat(true);if(realm<2)j.Travel(realm+1);
        }
        Assert.Equal(3,j.Cleared);
        Assert.True(j.QuietRoadAvailable&&j.QuietRoad==QuietRoadStage.Offered);
        Assert.Empty(j.ClaimQuietRoad());
        Assert.True(j.ChooseQuietRoad(mode));
        var other=mode==QuietRoadStage.Stealth?QuietRoadStage.Lure:QuietRoadStage.Stealth;
        Assert.False(j.ProveQuietRoad(other));
        Assert.True(j.ChooseQuietRoad(other));Assert.True(j.ChooseQuietRoad(mode));
        int coins=j.Coins;var before=(j.Cleared,j.StoryChapter,j.Kills);
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Assert.True(j.Save(file));j=Journey.Load(file);Assert.Equal(mode,j.QuietRoad);
            Assert.True(j.ProveQuietRoad(mode));Assert.False(j.ProveQuietRoad(mode));
            Assert.False(j.ChooseQuietRoad(other));Assert.Equal(coins,j.Coins);
            Assert.True(j.Save(file));j=Journey.Load(file);Assert.True(j.QuietRoadProven);
            Assert.NotEmpty(j.ClaimQuietRoad());Assert.Equal(coins+30,j.Coins);
            Assert.Equal(before,(j.Cleared,j.StoryChapter,j.Kills));
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.Equal(mode==QuietRoadStage.Stealth?QuietRoadStage.StealthComplete:QuietRoadStage.LureComplete,j.QuietRoad);
            Assert.Empty(j.ClaimQuietRoad());Assert.False(j.ChooseQuietRoad(other));Assert.Equal(coins+30,j.Coins);
        }
        finally{File.Delete(file);}
    }
}

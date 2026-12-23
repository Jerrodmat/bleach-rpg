using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class FactionOathTests
{
    static Journey Seed(int renown=0)
    {
        string path=Path.GetTempFileName();
        try{
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=4,Realm=0,Awakened=true,Level=12,Training=3,OriginStep=3,Pages=5,Cleared=3,HomeRenown=renown
            }));
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    static Journey Reload(Journey j,Action<JsonObject>? edit=null)
    {
        string path=Path.GetTempFileName();
        try{
            Assert.True(j.Save(path));
            if(edit!=null){
                var json=JsonNode.Parse(File.ReadAllText(path))!.AsObject();edit(json);
                File.WriteAllText(path,json.ToJsonString());
            }
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    static FactionOathRun Complete(Banner side,int realm)
    {
        var run=new FactionOathRun(side,4,realm);
        foreach(bool second in new[]{false,true}){
            run.ResolveWave(second,true);
            Assert.True(run.Contact(second,side==Banner.Home?0:1,false,false,false,2,true,5));
        }
        return run;
    }
    [Theory]
    [InlineData(1,false,false,2f,false)]
    [InlineData(2,false,false,8f,false)]
    [InlineData(3,false,false,3f,false)]
    [InlineData(4,false,false,2f,true)]
    [InlineData(5,true,false,2f,false)]
    public void HomeOathsRequireBothActualSafeOpeningsAndOriginSpecificBasic(int route,bool air,bool counter,float range,bool ward)
    {
        var run=new FactionOathRun(Banner.Home,route,0);
        Assert.False(run.Contact(false,0,false,air,counter,range,ward,10));
        run.ResolveWave(false,false);
        Assert.False(run.Contact(false,0,false,air,counter,range,ward,10));
        run.ResolveWave(false,true);
        Assert.False(run.Contact(false,0,true,air,counter,range,ward,10));
        Assert.False(run.Contact(false,0,false,air,counter,range,ward,0));
        Assert.False(run.Contact(false,1,false,air,counter,range,ward,10));
        bool wrong=route switch{
            1=>run.Contact(false,0,false,true,counter,range,ward,10),
            2=>run.Contact(false,0,false,air,counter,7.99f,ward,10),
            3=>run.Contact(false,0,false,air,counter,4.01f,ward,10),
            4=>run.Contact(false,0,false,air,counter,range,false,10),
            _=>run.Contact(false,0,false,false,counter,range,ward,10)
        };
        Assert.False(wrong);
        Assert.True(run.Contact(false,0,false,air,counter,range,ward,10));
        Assert.False(run.Complete);Assert.Equal(1,run.Count);
        Assert.False(run.Contact(false,0,false,air,counter,range,ward,10));
        Assert.False(run.Contact(true,0,false,air,counter,range,ward,10));
        run.ResolveWave(true,true);
        Assert.True(run.Contact(true,0,false,air,counter,range,ward,10));
        Assert.True(run.Complete);
    }
    [Fact]
    public void LanternRequiresWardBeforeActualOffensiveContactAndBothHalves()
    {
        var run=new FactionOathRun(Banner.Lantern,4,0);
        run.ResolveWave(false,true);
        Assert.False(run.Contact(false,0,false,false,false,2,true,10));
        Assert.False(run.Contact(false,3,false,false,false,2,true,10));
        Assert.False(run.Contact(false,1,false,false,false,2,false,10));
        Assert.True(run.Contact(false,1,false,false,false,8,true,10));
        run.ResolveWave(true,true);run.ResolveWave(true,false);
        Assert.False(run.Contact(true,2,false,false,false,2,true,10)); // next attack was not avoided
        run.ResolveWave(true,true);
        Assert.True(run.Contact(true,4,false,false,false,2,true,10));
        Assert.True(run.Complete);
    }
    [Fact]
    public void CreditedOrdinaryRaidPaysOathOncePerBannerPerRealmAcrossReload()
    {
        var j=Seed();Assert.True(j.JoinFaction(Banner.Home));
        var first=Complete(Banner.Home,0);
        Assert.Empty(j.ClaimFactionOath(first)); // even two proofs aren't a raid win
        int coins=j.Coins;
        Assert.True(j.CanStartFactionOath(Banner.Home));
        j.WinRaid();Assert.Equal(2,j.TrophyRank(0));Assert.Equal(coins+30,j.Coins);
        Assert.Equal(0,j.Reputation(Banner.Home));
        Assert.Contains("+1 renown",j.ClaimFactionOath(first));
        Assert.Equal(1,j.Reputation(Banner.Home));Assert.True(j.OathCleared(Banner.Home,0));
        Assert.Empty(j.ClaimFactionOath(first));Assert.Equal(1,j.Reputation(Banner.Home));
        j=Reload(j);Assert.False(j.CanStartFactionOath(Banner.Home));
        Assert.True(j.OathCleared(Banner.Home,0));
        Assert.True(j.JoinFaction(Banner.Lantern));
        Assert.True(j.CanStartFactionOath(Banner.Lantern));
        Assert.Empty(j.ClaimFactionOath(first)); // wrong allegiance
        var missed=new FactionOathRun(Banner.Lantern,4,0);
        j.WinRaid();Assert.Equal(coins+38,j.Coins);
        Assert.Empty(j.ClaimFactionOath(missed));Assert.Equal(0,j.Reputation(Banner.Lantern));
        Assert.Contains("+1 renown",j.ClaimFactionOath(Complete(Banner.Lantern,0)));
        j.Travel(1);Assert.False(j.OathCleared(Banner.Lantern,1));
        Assert.Empty(j.ClaimFactionOath(Complete(Banner.Lantern,0))); // wrong realm
        j.WinRaid();Assert.Contains("+1 renown",j.ClaimFactionOath(Complete(Banner.Lantern,1)));
        j=Reload(j);Assert.True(j.OathCleared(Banner.Lantern,0)&&j.OathCleared(Banner.Lantern,1));
        Assert.Equal(2,j.Reputation(Banner.Lantern));Assert.Equal(9,j.FactionBonus(Banner.Lantern));
        Assert.Equal(1,j.Reputation(Banner.Home));
    }
    [Fact]
    public void CompletedOathAtCapRecordsButDoesNotInventRewardOrChangeTrophy()
    {
        var j=Seed(6);Assert.True(j.JoinFaction(Banner.Home));j.WinRaid();
        var before=(j.Coins,j.Xp,j.Level,j.TrophyRank(0),j.FactionBonus(Banner.Home));
        Assert.Contains("renown maxed",j.ClaimFactionOath(Complete(Banner.Home,0)));
        Assert.Equal(before,(j.Coins,j.Xp,j.Level,j.TrophyRank(0),j.FactionBonus(Banner.Home)));
        Assert.Equal(6,j.Reputation(Banner.Home));
        Assert.True(j.OathCleared(Banner.Home,0));
        j=Reload(j,save=>save["FactionOathReceipts"]=-1);
        Assert.False(j.OathCleared(Banner.Home,0)); // invalid new ledger cannot grant progress
        Assert.Equal(6,j.Reputation(Banner.Home));Assert.Equal(2,j.TrophyRank(0));
    }
}

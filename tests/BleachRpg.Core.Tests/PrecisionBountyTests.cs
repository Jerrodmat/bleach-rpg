using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class PrecisionBountyTests
{
    static Journey Seed(string extra="")
    {
        string path=Path.GetTempFileName();
        try{
            File.WriteAllText(path,$$"""{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0{{extra}}}""");
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    static Journey Reload(Journey j,Action<JsonObject>? edit=null)
    {
        string path=Path.GetTempFileName();
        try{
            Assert.True(j.Save(path));
            if(edit!=null){var data=JsonNode.Parse(File.ReadAllText(path))!.AsObject();edit(data);File.WriteAllText(path,data.ToJsonString());}
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }

    [Fact]
    public void OneAlternativeSharesOriginalRewardAndCannotCreditKillsOrDuplicateProof()
    {
        var j=Seed();int xp=j.Xp,coins=j.Coins;
        Assert.True(j.BeginBounty(true));Assert.False(j.BeginBounty(false));
        Assert.False(j.RecordBountyKill(0));Assert.False(j.RecordPrecisionPatrol(14));
        Assert.True(j.RecordPrecisionPatrol(1));Assert.False(j.RecordPrecisionPatrol(1));
        Assert.Equal(1,j.Jobs[0]);j=Reload(j);
        Assert.True(j.PrecisionPatrolProved(1));Assert.False(j.RecordPrecisionPatrol(1));
        Assert.True(j.RecordPrecisionPatrol(2));Assert.True(j.RecordPrecisionPatrol(3));
        Assert.False(j.RecordPrecisionPatrol(4));Assert.False(j.AbandonPrecisionBounty());
        Assert.Equal(xp,j.Xp);Assert.Equal(coins,j.Coins);
        Assert.Contains("Contract complete",j.Collect(true));Assert.Equal(xp+36,j.Xp);Assert.Equal(coins+18,j.Coins);
        Assert.False(j.PrecisionBounty(0));j.Collect(true);Assert.Equal(coins+18,j.Coins);
        Assert.True(j.BeginBounty(false));Assert.True(j.RecordBountyKill(0));Assert.False(j.RecordPrecisionPatrol(1));Assert.Equal(1,j.Jobs[0]);
    }
    [Fact]
    public void LegacyOrdinaryAndAbandonPreserveOneSlotAndMalformedProofNeverPays()
    {
        var j=Seed(",\"Jobs\":[2,-1,-1]");Assert.False(j.PrecisionBounty(0));
        Assert.True(j.RecordBountyKill(0));j.Collect(true);int coins=j.Coins;
        Assert.True(j.BeginBounty(true));Assert.True(j.RecordPrecisionPatrol(4));Assert.True(j.AbandonPrecisionBounty());
        Assert.Equal(coins,j.Coins);Assert.True(j.BeginBounty(true));Assert.False(j.PrecisionPatrolProved(4));
        j=Reload(j,data=>data["PrecisionBountyMasks"]=new JsonArray(127,0,0));
        Assert.Equal(-1,j.Jobs[0]);Assert.False(j.PrecisionBounty(0));j.Collect(true);Assert.Equal(coins,j.Coins);
    }
}

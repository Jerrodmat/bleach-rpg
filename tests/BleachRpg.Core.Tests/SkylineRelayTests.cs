using Adventure;
using System.Numerics;
using Xunit;

public sealed class SkylineRelayTests
{
    static Journey Load(string json)
    {
        string file=Path.GetTempFileName();
        try{File.WriteAllText(file,json);return Journey.Load(file);}
        finally{File.Delete(file);}
    }
    static Journey Reload(Journey j)
    {
        string file=Path.GetTempFileName();
        try{Assert.True(j.Save(file));return Journey.Load(file);}
        finally{File.Delete(file);}
    }

    [Theory]
    [InlineData(1)][InlineData(2)][InlineData(3)][InlineData(4)][InlineData(5)]
    public void OptionalRelayIsOneTimeExistingMovementRewardAcrossOrigins(int route)
    {
        var j=Load("{\"Route\":"+route+",\"Awakened\":true,\"Level\":9,\"Training\":3,\"Realm\":0,\"Cleared\":3}");
        Assert.True(j.SkylineRelayAvailable);
        Assert.Equal(SkylineRelayStage.New,j.SkylineRelay);
        var before=(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter,j.Level);
        Assert.False(j.FinishSkylineRelay(out _));
        Assert.True(j.BeginSkylineRelay());
        Assert.False(j.BeginSkylineRelay());
        j=Reload(j);
        Assert.Equal(SkylineRelayStage.Accepted,j.SkylineRelay);
        j.Travel(1);
        Assert.False(j.FinishSkylineRelay(out _));
        j.Travel(0);
        int old=j.MovementScore;
        Assert.True(j.FinishSkylineRelay(out int movement));
        Assert.Equal(20,movement);Assert.Equal(old+20,j.MovementScore);
        Assert.Equal(before,(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter,j.Level));
        j=Reload(j);
        Assert.Equal(SkylineRelayStage.Complete,j.SkylineRelay);
        Assert.False(j.BeginSkylineRelay());Assert.False(j.FinishSkylineRelay(out movement));
        Assert.Equal(0,movement);Assert.Equal(old+20,j.MovementScore);
    }

    [Fact]
    public void RewardUsesExistingCapAndMalformedRecordStartsFresh()
    {
        var j=Load("{\"Route\":1,\"Awakened\":true,\"Level\":9,\"Training\":3,\"Realm\":0,\"Cleared\":3,\"SkylineRelayRecord\":99}");
        Assert.Equal(SkylineRelayStage.New,j.SkylineRelay);
        j.RecordMovement(448);
        int before=j.MovementScore;
        Assert.True(j.BeginSkylineRelay());Assert.True(j.FinishSkylineRelay(out int movement));
        Assert.Equal(450,j.MovementScore);Assert.Equal(450-before,movement);
        Assert.False(j.FinishSkylineRelay(out _));
    }

    [Fact]
    public void RealAdjacentFlightSamplesNeedLaunchAboveAndGroundedRoof()
    {
        var r=new SkylineFlightRun();const float dt=1/60f;
        var ground=SkylineFlightRun.Ground;var deck=SkylineFlightRun.Deck;
        Assert.False(r.Step(deck,deck,false,true,false,true,dt));
        Assert.Equal(SkylineFlightPhase.Ground,r.Phase);
        Assert.True(r.Step(ground,ground+Vector3.UnitY*.1f,true,false,false,true,dt));
        Assert.Equal(SkylineFlightPhase.Climbing,r.Phase);
        // A discontinuous position change cannot skip the continuous route.
        Assert.True(r.Step(deck,deck,false,true,false,true,dt));
        Assert.Equal(SkylineFlightPhase.Ground,r.Phase);

        Vector3 p=ground;
        void Go(Vector3 next,bool fly=true,bool floor=false)
        {
            r.Step(p,next,fly,floor,false,true,dt);p=next;
        }
        Go(p+Vector3.UnitY*.1f);
        while(p.Y<deck.Y+2)Go(p+Vector3.UnitY*.4f);
        Vector3 overhead=new(deck.X,p.Y,deck.Z);
        while(Vector3.Distance(p,overhead)>.4f)
            Go(p+Vector3.Normalize(overhead-p)*.4f);
        Go(overhead);
        Assert.Equal(SkylineFlightPhase.AboveDeck,r.Phase);
        while(p.Y>deck.Y+.3f)Go(p-Vector3.UnitY*.2f);
        Go(deck,false,false);
        Assert.Equal(SkylineFlightPhase.AboveDeck,r.Phase);
        Go(deck,false,true);
        Assert.Equal(SkylineFlightPhase.Landed,r.Phase);
        Go(deck+Vector3.UnitX*2,false,true);
        Assert.Equal(SkylineFlightPhase.Ground,r.Phase);
    }
}

using Adventure;
using Xunit;

public class DistrictLifeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void GuardLineAndRefugeHaveSeparateFootprints(int realm)
    {
        var region=DistrictLife.All[realm];
        var risk=region.Danger;
        Assert.True(risk.Contains(risk.X+12,8,risk.Z));
        Assert.False(risk.Contains(risk.X+12.01f,0,risk.Z));
        Assert.False(risk.Contains(risk.X,8.1f,risk.Z));
        Assert.False(risk.Contains(region.Haven.X,0,region.Haven.Z));
        Assert.False(risk.Contains(region.Station.X,0,region.Station.Z));
        Assert.False(risk.Contains(0,0,8));
        var healing=FieldEffect.At(realm,true,false,false);
        Assert.Equal(2f,healing.Regen);
        Assert.Equal(58f,healing.Health(50,60,1));
        Assert.Equal(60f,healing.Health(58,60,1));
        Assert.Equal(new FieldEffect(Regen:1),FieldEffect.At(realm,false,false,true));
    }

    [Fact]
    public void AssistanceHalvesTheLocalPenaltyAndSandCannotKillOrHeal()
    {
        Assert.Equal(.4f,FieldEffect.At(0,false,true,false).Regen);
        Assert.Equal(.7f,FieldEffect.At(0,false,true,true).Regen);
        Assert.Equal(1.3f,FieldEffect.At(1,false,true,false).Incoming);
        Assert.Equal(1.15f,FieldEffect.At(1,false,true,true).Incoming);
        var thirst=FieldEffect.At(2,false,true,false);
        Assert.Equal(96f,thirst.Health(100,100,1));
        Assert.Equal(98f,FieldEffect.At(2,false,true,true).Health(100,100,1));
        Assert.Equal(25f,thirst.Health(29,100,2));
        Assert.Equal(14f,thirst.Health(14,100,5));
    }

    [Theory]
    [InlineData(Banner.Home,1,2)]
    [InlineData(Banner.Lantern,2,1)]
    public void PromotionChangesRangeAndPartyPriority(Banner banner,int friendly,int rival)
    {
        Assert.Equal(9f,default(PatrolStanding).Radius(friendly,9));
        for(int rank=0;rank<=3;rank++){
            var member=new PatrolStanding(banner,rank);
            Assert.Equal(0f,member.Radius(friendly,9));
            Assert.Equal(0f,member.Radius(friendly,16));
            Assert.Equal(0f,member.Radius(friendly,2.5f));
            Assert.Equal(10+rank,member.Radius(rival,9));
            Assert.True(member.ThreatScore(friendly,64)>member.ThreatScore(rival,64));
            Assert.Equal(2.5f,member.Radius(rival,2.5f));
            Assert.Equal(16f,member.Radius(rival,16));
            Assert.Equal(9f,member.Radius(8,9));
        }
        Assert.True(new PatrolStanding(banner,3).ThreatScore(14,81)<
            new PatrolStanding(banner,0).ThreatScore(14,64));
    }

    [Theory]
    [InlineData(1,Banner.Home,0)]
    [InlineData(2,Banner.Lantern,1)]
    [InlineData(3,Banner.Home,2)]
    [InlineData(4,Banner.Lantern,0)]
    [InlineData(5,Banner.Home,1)]
    [InlineData(6,Banner.Lantern,2)]
    public void OnlyHigherRankingAlliesGetExtendedPatrolCover(int id,Banner side,int grade)
    {
        Assert.Equal(grade,PatrolStanding.Grade(id));
        var peer=new PatrolStanding(side,grade);
        var senior=new PatrolStanding(side,grade+1);
        Assert.Equal(24,peer.CallRange(id));
        Assert.Equal(30,peer.CoverPercent(id));
        Assert.Equal(36,senior.CallRange(id));
        Assert.Equal(50,senior.CoverPercent(id));
        Assert.Equal(0,senior.CallRange(id==1?2:id-1));
        Assert.Equal(0,senior.CoverPercent(14));
        Assert.Equal(0,default(PatrolStanding).CallRange(id));
    }

    [Fact]
    public void AGrudgeFollowsOnlyTheAttackerAndExpiresFromTheLastHit()
    {
        var duty=new PatrolDuty();
        duty.Assign(2,3,0);
        duty.Provoke(1,1);
        Assert.Equal(2,duty.Escort);
        Assert.False(duty.Angry(2,2));
        duty.Provoke(2,3);
        Assert.Equal(0,duty.Escort);
        Assert.False(duty.Available(2,3,4));
        duty.Provoke(1,10);
        Assert.True(duty.Angry(1,34));
        Assert.False(duty.Angry(1,35));
        duty.Provoke(2,36);
        duty.Forget(2);
        Assert.False(duty.Angry(2,36));
        duty.Provoke(1,38);
        duty.Reset();
        Assert.True(duty.Available(1,0,39));
    }

    [Fact]
    public void HigherRankGetsPriorityButEqualRanksDoNotStealAnEscort()
    {
        var duty=new PatrolDuty();
        duty.Assign(1,1,10);
        Assert.True(duty.Available(1,1,11));
        Assert.True(duty.Available(2,2,11));
        Assert.False(duty.Available(2,1,11));
        Assert.False(duty.Available(2,0,11));
        Assert.True(duty.Available(2,0,19));
    }

    [Fact]
    public void ARescueAndTheStationAreBothRequiredAndPayOnceAfterReload()
    {
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try{
            var j=new Journey();
            Assert.Empty(j.RecordDeed(0,1,true));
            j.Choose(1);
            var coins=j.Coins;
            Assert.Empty(j.RecordDeed(0,1,false));
            Assert.Empty(j.RecordDeed(1,0,true));
            Assert.NotEmpty(j.RecordDeed(0,1,true));
            Assert.Empty(j.RecordDeed(0,2,true));
            Assert.NotEmpty(j.RecordDeed(0,0,false));
            Assert.Equal(2,j.NextDeed);
            Assert.NotEmpty(j.RecordDeed(0,2,false));
            Assert.True(j.Save(file));
            j=Journey.Load(file);
            Assert.Equal(3,j.NextDeed);
            Assert.Empty(j.RecordDeed(0,2,true));
            Assert.Equal(coins+25,j.Coins);
        }finally{File.Delete(file);}
    }
}

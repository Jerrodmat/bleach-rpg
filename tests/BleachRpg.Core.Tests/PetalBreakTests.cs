using Adventure;
using System.Text.Json;
using Xunit;

public class PetalBreakTests
{
    [Theory]
    [InlineData(2,4,true,true,2,true)]
    [InlineData(1,2,true,true,2,false)]
    [InlineData(2,2,true,true,2,false)]
    [InlineData(2,4,false,true,2,false)]
    [InlineData(2,4,true,false,2,false)]
    [InlineData(2,4,true,true,1,false)]
    public void EarnedGate(int realm,int receipt,bool pact,bool proof,int arts,bool expected)
    {
        string path=Path.GetTempFileName();
        try{
            File.WriteAllText(path,JsonSerializer.Serialize(new{Route=1,Realm=realm,Training=3,OriginStep=3,
                Awakened=true,Level=16,Cleared=3,RaidFlags=receipt,RaidWins=1,BladeQuestStarted=true,
                BladeProofs=7,BellflowerRank=3,BladePact=pact,SelectedSchool="Orchid Rain",
                ProvenSchools=new[]{proof?"Orchid Rain":"Night Arc"}}));
            var j=Journey.Load(path);
            Assert.True(j.Equip(new(0,0,0,arts),default,false));
            Assert.Equal(expected,j.CanReadPetals);
            Assert.True(j.Study(1));
            Assert.False(j.CanReadPetals);
        }finally{File.Delete(path);}
    }

    static RaidProgress Open(PetalRead run,float gap=1)
    {
        var raid=new RaidProgress(2,false,true);
        raid.Tick(0,1,1);raid.Tick(.1f,1,2);
        run.Observe(raid,raid.Tick(2.2f,1,0,6),2.2f,true,6);
        Assert.False(run.Open);
        raid.Tick(7,1,0,1);
        run.Observe(raid,raid.Tick(9.1f,1,0,gap),9.1f,true,gap);
        return raid;
    }
    [Theory]
    [InlineData(1f,8f,true,true,true)]
    [InlineData(2.34f,11f,true,true,true)]
    [InlineData(2.35f,9f,true,true,false)]
    [InlineData(1f,7.99f,true,true,false)]
    [InlineData(1f,11.1f,true,true,false)]
    [InlineData(1f,8f,false,true,false)]
    [InlineData(1f,8f,true,false,false)]
    public void ExactGroundRadiiAndRealSchoolPair(float gap,float end,bool recast,bool form,bool win)
    {
        var run=new PetalRead();var raid=Open(run,gap);
        var school=School.Find(1,2)!;
        Assert.Equal("Orchid Rain",school.Name);
        Assert.Equal(Trick.Retreat,school.Play.Trick);
        var pair=new SchoolSequence();var target=new object();
        var hit=new SchoolCast(9.5f,gap,false,false,1,1,100,default);
        pair.Cast(school,11,target,hit);
        run.Hit(raid,9.5f,11,raid.Damage(1780,1780,90),form,true,gap,false,false);
        var bonus=pair.Cast(school,12,target,hit with {Time=11,Range=end});
        run.Hit(raid,11,12,raid.Damage(1690,1780,260),form,true,end,recast,bonus==school.Bonus);
        Assert.Equal(win,run.Won);
    }
    [Fact]
    public void MissingContactAndCrossWindowRejectThenFreshGatherRetries()
    {
        foreach(string fault in new[]{"blocked","deadline","airborne","unpaired","half"}){
            var run=new PetalRead();var raid=Open(run);
            run.Hit(raid,10,11,fault=="blocked"?0:80,true,true,1,false,false);
            if(fault=="half")raid.BeginSeals(10.2f,true);
            run.Hit(raid,fault=="deadline"?raid.Until:11,12,210,true,fault!="airborne",9,true,fault!="unpaired");
            Assert.False(run.Won);
        }
        var retry=new PetalRead();var r=Open(retry);
        retry.Hit(r,10,11,80,true,true,1,false,false);
        retry.Hit(r,11,12,210,true,true,9,false,true);
        Assert.Equal("No recast",retry.Miss);
        r.Tick(14,1,0);r.Tick(17,1,0);r.Tick(22,1,0);
        retry.Observe(r,r.Tick(25,1,0,1),25,true,1);
        Assert.True(retry.Open);Assert.False(retry.Spread);
        retry.Hit(r,26,11,80,true,true,1,false,false);
        retry.Hit(r,27,12,210,true,true,9,true,true);
        Assert.True(retry.Won);
    }
    [Fact]
    public void ResponsiveReplyIsNotAnOpening()
    {
        var run=new PetalRead();var r=new RaidProgress(2,false,true);
        r.BeginSeals(0,true);r.Tick(0,1,3);
        var impact=r.Tick(2.1f,1,0,1);
        Assert.True(r.ReplyActive);
        run.Observe(r,impact,2.1f,true,1);Assert.False(run.Open);
        run.Observe(r,r.Tick(3.5f,1,0,6),3.5f,true,6);Assert.False(run.Open);
    }
}

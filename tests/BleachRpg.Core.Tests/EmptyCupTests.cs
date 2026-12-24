using Adventure;
using Xunit;

public sealed class EmptyCupTests
{
    static Journey Start(int realm=2,int route=2)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$$"""{"Route":{{route}},"Level":6,"Training":3,"Awakened":true,"OriginStep":3,"Pages":4,"Realm":{{realm}},"Cleared":2,"AirShots":1,"RainHits":1,"LongShots":1}""");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    static Journey Ready()
    {
        var j=Start();
        for(int i=0;i<2;i++)
        {
            Assert.Equal(Schrift.Tithe,j.RecordSchriftHit(2,false,4));
            Assert.Equal(Schrift.Echo,j.RecordSchriftHit(0,true,12));
        }
        Assert.True(j.EquipSchrift(Schrift.Echo));
        return j;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void EarlierLetterAndEchoUseActualCounters(int art)
    {
        var j=Start(1);
        Assert.False(j.CanHearEmptyCup);
        j.Travel(2);
        Assert.False(j.CanHearEmptyCup);
        for(int n=0;n<2;n++)j.RecordSchriftHit(art,false,art==1?10:4);
        Assert.True(j.CanHearEmptyCup);
        var walker=j.Disciplines.Single(a=>a.Name=="Thread Walker");
        Assert.False(walker.Learned(j));
        Assert.Equal(Schrift.None,j.RecordSchriftHit(0,false,6));
        Assert.Equal(Schrift.Echo,j.RecordSchriftHit(0,true,6));
        Assert.False(j.EquipSchrift(Schrift.Echo));
        j.RecordSchriftHit(0,true,6);
        Assert.True(walker.Learned(j));
        Assert.Null(j.ActiveDiscipline);
        Assert.Equal(2,j.SurveyLetters);
        Assert.Equal(Schrift.Anchor,j.CurrentSchrift);
        Assert.False(Start(route:3).CanHearEmptyCup);
    }

    [Fact]
    public void AirChainFitsActualWindowAndNeedsRealEffect()
    {
        var j=Ready();
        var flow=new CombatFlow();
        var cup=new EmptyCupTrial(j);
        var target=new SchriftTarget();
        int xp=j.Xp,coins=j.Coins;
        Assert.False(cup.Contact(j,1,false,0,Schrift.None,2));
        float t=.27f;
        for(int n=1;n<=3;n++)
        {
            var hit=flow.Strike(t,2,true);
            Assert.Equal(n,flow.Step);
            float contact=t+flow.Beat.Contact;
            Assert.True(contact<2&&flow.Beat.Range>=11);
            var impact=target.Hit(j.CurrentSchrift,0,n,true,false,11,contact,25);
            Assert.Equal(n==3,cup.Contact(j,0,true,n,impact.Letter,2-contact));
            if(n==3)Assert.Equal(38,impact.Damage);
            t+=hit.Recovery+.02f;
        }
        Assert.True(cup.Answered);
        Assert.False(cup.Contact(j,0,true,3,Schrift.Echo,.2f));
        Assert.Equal((xp,coins,0),(j.Xp,j.Coins,j.SurveyCount));
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            Assert.DoesNotContain("EmptyCup",File.ReadAllText(path));
            var copy=Journey.Load(path);
            Assert.False(cup.Mine(copy));Assert.False(new EmptyCupTrial(copy).Answered);
            Assert.Equal(Schrift.Echo,copy.CurrentSchrift);
        }
        finally{File.Delete(path);}
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("not-air")]
    [InlineData("no-effect")]
    [InlineData("missed")]
    [InlineData("other")]
    [InlineData("interrupted")]
    [InlineData("uninscribed")]
    public void NoFalseCadence(string condition)
    {
        var j=Ready();var cup=new EmptyCupTrial(j);
        cup.Contact(j,1,false,0,Schrift.None,2);
        cup.Contact(j,0,true,1,Schrift.None,1.5f);
        if(condition!="missed")cup.Contact(j,0,condition!="not-air",2,Schrift.None,1);
        if(condition=="other")j=Ready();
        if(condition=="interrupted")cup.BreakRhythm();
        if(condition=="uninscribed")Assert.True(j.EquipSchrift(Schrift.Tithe));
        Assert.False(cup.Contact(j,0,true,3,condition=="no-effect"?Schrift.None:Schrift.Echo,condition=="expired"?0:.5f));
        Assert.False(cup.Answered);
    }
}

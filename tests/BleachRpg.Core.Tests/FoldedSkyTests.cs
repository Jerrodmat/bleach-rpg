using Adventure;
using System.Numerics;
using System.Text.Json.Nodes;
using Xunit;

public sealed class FoldedSkyTests : IDisposable
{
    readonly DirectoryInfo root=Directory.CreateTempSubdirectory("folded-sky-");
    public void Dispose()=>root.Delete(true);

    static void Clear(Journey j,int realm)
    {
        j.Travel(realm);
        Assert.Equal(realm,j.Realm);
        j.Investigate();
        for(int n=0;n<j.Goal;n++)j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
        Assert.Equal(realm+1,j.Cleared);
    }

    static ReleaseState Charge(Journey j)
    {
        var bow=new ReleaseState();
        for(int i=0;i<5;i++)bow.Land(false,false,false,true);
        Assert.True(bow.Start(j));
        return bow;
    }

    static void Finish(Journey j,bool advanced)
    {
        var chart=new StarChart(advanced);
        for(int i=0;i<chart.Goal;i++)
        {
            for(int k=0;k<300&&!chart.Aligned;k++)chart.Tick(1f/60);
            Assert.True(chart.Fire());
        }
        Assert.True(j.FinishSurvey(chart));
    }

    static Journey Earn(Schrift letter)
    {
        var j=Journey.Begin(2);
        Assert.True(j.AcceptOpening());
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.ReadStory(0));
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.CrossOpening());
        Assert.NotEmpty(j.ReadStory(1));
        Assert.NotEmpty(j.OriginHit(1,1,false,false,15));
        Assert.NotEmpty(j.OriginHit(0,2,true,false,4));
        Assert.NotEmpty(j.OriginHit(2,3,false,false,3));
        var bow=Charge(j);
        Assert.True(j.BeginSurvey());
        Assert.True(j.RecordSurveyHit(1,false,15,bow));
        Assert.True(j.RecordSurveyHit(2,false,3,bow));
        for(int i=0;i<3;i++)Assert.Equal(Schrift.Horizon,j.RecordSchriftHit(1,false,15));
        Clear(j,0);Finish(j,false);
        Assert.True(j.BeginSurvey());
        bow=Charge(j);
        Assert.True(bow.Advance(j));
        j.Travel(1);
        Assert.True(j.RecordSurveyHit(0,true,4,bow));
        for(int i=0;i<3;i++)Assert.Equal(Schrift.Tithe,j.RecordSchriftHit(2,false,3));
        Clear(j,1);
        j.Travel(2);
        Assert.True(j.RecordSurveyHit(1,false,15,bow));
        Assert.True(j.EquipSchrift(letter));
        Assert.False(j.CanFoldSky);
        Finish(j,true);
        Assert.False(j.CanFoldSky);
        Clear(j,2);
        j.Travel(0);
        Assert.True(j.CanFoldSky);
        return j;
    }

    sealed class Route
    {
        public readonly Journey Hero;
        public readonly ReleaseState Bow;
        public readonly FoldedSkyRun Run;
        public Vector2 Feet;
        public float Time=4;
        public ulong Frame=100;
        public const float Dt=1f/60;
        public Route(Journey j)
        {
            Hero=j;Bow=Charge(j);Run=new(j,Bow);
            Assert.False(Shot(1,15));
            Assert.True(Bow.Advance(j));
            Assert.False(Shot(1,15));
            Assert.True(Bow.Advance(j));
            Assert.True(Bow.Vollstandig);
        }
        public bool Shot(int art,float range)=>Run.Land(Hero,Bow,art,range,Feet,Time,Frame);
        public void Walk(float meters,int frames=180)
        {
            var slide=new Vector2(meters/frames,0);
            for(int i=0;i<frames;i++)
            {
                Feet+=slide;Bow.Tick(Dt);Time+=Dt;Frame++;
                Assert.True(Run.Observe(Feet,slide,Time,Dt,Frame));
                // A buffered action and the watch can see this same completed slide.
                Assert.True(Run.Observe(Feet,slide,Time,Dt,Frame));
            }
        }
    }

    [Theory]
    [InlineData(Schrift.Horizon)]
    [InlineData(Schrift.Tithe)]
    public void BothRoutesKeepOneOriginalDrawingAndNoReward(Schrift letter)
    {
        var j=Earn(letter);
        var archive=new CharacterArchive<string>(root.FullName,a=>a);
        string path=Assert.IsType<string>(archive.Create(j,"Ivy"));
        Assert.DoesNotContain("FoldedSkyInk",File.ReadAllText(path));
        Journey Read()=>Assert.Single(archive.List(()=>"legacy")).Journey;
        var initial=(j.Coins,j.Xp,j.Level,j.Cleared,j.StoryChapter,j.SurveyLetters,j.RaidWins);
        var r=new Route(j);
        int first=letter==Schrift.Horizon?1:2;
        float range=first==1?15:5,opposite=first==1?5:15;
        Assert.False(r.Shot(3-first,opposite));
        Assert.False(r.Shot(first,float.NaN));
        Assert.False(r.Shot(first,first==1?13.99f:6.01f));
        Assert.True(r.Shot(first,range));
        Assert.True(r.Run.Observe(r.Feet,Vector2.Zero,r.Time,Route.Dt,r.Frame));
        Assert.False(r.Shot(first,range));
        Assert.False(r.Shot(3-first,opposite)); // switching targets without moving
        r.Walk(10);
        Assert.True(r.Shot(3-first,opposite));
        Assert.False(j.InkFoldedSky(r.Run));
        Assert.True(archive.Write(path,j,"Ivy"));
        Assert.DoesNotContain("FoldedSkyInk",File.ReadAllText(path));
        Assert.True(Read().SkyPageBlank);
        r.Walk(-6.25f,115);
        Assert.False(r.Shot(first,range)); // enough displacement, outside the fold
        r.Walk(-3.75f,65);
        Assert.True(r.Shot(first,range));
        Assert.False(Read().InkFoldedSky(r.Run));
        Assert.True(j.InkFoldedSky(r.Run));
        Assert.False(j.InkFoldedSky(r.Run));
        Assert.True(j.EquipSchrift(Schrift.Anchor));
        Assert.True(archive.Write(path,j,"Ivy"));
        j=Read();
        Assert.Equal(letter,j.FoldedSky);
        Assert.True(j.EquipSchrift(letter==Schrift.Horizon?Schrift.Tithe:Schrift.Horizon));
        Assert.True(archive.Write(path,j,"Ivy"));
        j=Read();
        Assert.Equal(letter,j.FoldedSky);
        Assert.False(new Route(j).Shot(3-first,opposite));
        Assert.Equal(initial,(j.Coins,j.Xp,j.Level,j.Cleared,j.StoryChapter,j.SurveyLetters,j.RaidWins));
    }

    [Theory]
    [InlineData("warp")]
    [InlineData("speed")]
    [InlineData("time")]
    [InlineData("frame")]
    [InlineData("expiry")]
    [InlineData("invalid")]
    public void ADiscontinuousLegCannotBeUsed(string fault)
    {
        var r=new Route(Earn(Schrift.Horizon));
        Assert.True(r.Shot(1,15));
        r.Walk(7);
        float dt=Route.Dt;
        var slide=new Vector2(fault=="speed"?8:.1f,0);
        var point=r.Feet+slide;
        if(fault=="warp")point.X+=1;
        if(fault=="invalid")point.Y=float.NaN;
        r.Bow.Tick(fault=="expiry"?ReleaseState.Duration:dt);
        Assert.False(r.Run.Observe(point,slide,r.Time+(fault=="time"?1:dt),dt,r.Frame+(fault=="frame"?2UL:1UL)));
        Assert.Equal(0,r.Run.Marks);
        Assert.False(r.Shot(2,4));
        Assert.False(r.Hero.InkFoldedSky(r.Run));
    }

    [Fact]
    public void WrongWorldBorrowedWingsAndTestCharacterFailClosed()
    {
        var j=Earn(Schrift.Horizon);
        var r=new Route(j);
        Assert.True(r.Shot(1,15));r.Walk(7);
        j.Travel(1);
        Assert.False(r.Shot(2,4));Assert.Equal(0,r.Run.Marks);
        j.Travel(0);
        Assert.True(r.Shot(1,15));r.Walk(7);
        Assert.False(r.Run.Land(j,new Route(j).Bow,2,4,r.Feet,r.Time,r.Frame));
        Assert.Equal(0,r.Run.Marks);
        Assert.True(j.EquipSchrift(Schrift.Anchor));
        Assert.False(j.CanFoldSky);
        Assert.True(j.EquipSchrift(Schrift.Horizon));
        string file=Path.Combine(root.FullName,"bad.json");
        Assert.True(j.Save(file));
        var data=JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        data["FoldedSkyInk"]=99;
        File.WriteAllText(file,data.ToJsonString());
        var copy=Journey.Load(file);
        Assert.Equal(2,copy.Route);Assert.Equal(Schrift.None,copy.FoldedSky);
        Assert.False(copy.SkyPageBlank);
        Assert.False(new Route(copy).Shot(1,15));
        j.StartTestRun();Assert.False(j.CanFoldSky);Assert.False(r.Shot(1,15));
    }
}

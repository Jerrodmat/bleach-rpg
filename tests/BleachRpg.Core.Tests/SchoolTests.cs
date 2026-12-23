using Adventure;
using Xunit;

public sealed class SchoolTests
{
    static readonly School Hornet=SchoolCatalog.Routes[1][0];
    static readonly SchoolCast Open=new(1,3,false,false,1,1,75,default);

    static Journey Load(string data)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,data);
            return Journey.Load(path);
        }
        finally { File.Delete(path); }
    }

    static Journey Ready(int route=1,int cleared=3) => Load($$"""
        {"Route":{{route}},"Awakened":true,"Level":100,"Training":3,"OriginStep":3,"Cleared":{{cleared}},"Remembered":7,"SurveyRank":2}
        """);

    [Fact]
    public void EverySchoolCanEquipCastAndPassHostChecks()
    {
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var patterns=new HashSet<Pattern>();
        var motifs=new HashSet<Motif>();
        for(int route=1;route<=5;route++)
        {
            var j=Ready(route);
            Assert.True(j.BindSkill(8,11));
            Assert.True(j.BindSkill(9,12));
            Assert.False(j.Study(j.Schools.Length));
            Assert.False(j.Study(-2));
            var original=j.ReleaseStyleName;
            for(int i=0;i<j.Schools.Length;i++)
            {
                var s=j.Schools[i];
                Assert.True(j.Study(i));
                Assert.Equal(s.Title,j.ReleaseStyleName);
                Assert.Equal(s.Title,j.ReleaseTitle);
                Assert.Equal(s.Stat,j.ReleaseStat);
                Assert.Equal("9",j.KeyForArt(11));
                Assert.Equal("0",j.KeyForArt(12));
                Assert.Equal(s.Starter.Name,j.TechniqueName(11));
                Assert.Equal(s.Finale.Name,j.TechniqueName(12));
                Assert.InRange(s.Gate,0,3);
                Assert.False(string.IsNullOrWhiteSpace(s.Source));
                foreach(string n in new[]{s.Name,s.Starter.Name,s.Finale.Name})Assert.True(names.Add(n),n);
                patterns.Add(s.Pattern);
                motifs.Add(s.Motif);
                foreach(int id in new[]{11,12})
                {
                    var art=id==11?s.Starter:s.Finale;
                    var host=new CoopStrikeProgress();
                    int v=j.TechniqueVariant(id);
                    Assert.True(art.Attack);
                    Assert.InRange(art.Range,1,art.Shape==TechniqueShape.Shot?20:6);
                    Assert.InRange(art.Cost,1,40);
                    Assert.InRange(art.Cooldown,4f,10f);
                    Assert.False(host.AcceptTechnique(0,id,v,route,100,s.Gate,true,art.Range+2,out _));
                    if(id==12)Assert.False(host.AcceptTechnique(0,id,v,route,100,s.Gate,false,0,out _));
                    if(s.Gate>0)Assert.False(host.AcceptTechnique(0,id,v,route,100,s.Gate-1,true,0,out _));
                    Assert.True(host.AcceptTechnique(0,id,v,route,100,s.Gate,id==12,art.Range,out var accepted));
                    Assert.Equal(art,accepted);
                    Assert.False(host.AcceptTechnique(1,id,v,route,100,s.Gate,true,1,out _));
                }
                // Exercise the actual conditional bonus at an attainable distance for every kit.
                var foe=new object();
                var seq=new SchoolSequence();
                bool closeIn=s.Pattern==Pattern.Ambush && s.Finale.Range<7;
                var start=Open with { Range=closeIn ? 7 : 3 };
                Assert.InRange(start.Range,0,s.Starter.Range);
                Assert.Equal(0,seq.Cast(s,11,foe,start));
                seq.Contact(foe,true,false);seq.Contact(foe,false,true);
                float range=s.Pattern switch { Pattern.Barrage=>8,Pattern.Ambush when !closeIn=>7,Pattern.Siege=>6,_=>3 };
                Assert.InRange(range,0,s.Finale.Range);
                var hit=new SchoolCast(2.6f,range,s.Pattern==Pattern.Pursuit,s.Pattern==Pattern.Rampart,.7f,.4f,35,default);
                Assert.True(seq.Qualifies(s,foe,hit),s.Name);
                Assert.Equal("",seq.Missing(s,foe,hit));
                Assert.True(seq.Marked(foe,hit.Time),"Read-only preview consumed mark");
                int bonus=seq.Cast(s,12,foe,hit);
                Assert.True(s.Bonus==bonus,s.Name);
                Assert.False(seq.Qualifies(s,foe,hit));
                Assert.Equal(0,seq.Cast(s,12,foe,hit));
                int burst=s.Starter.Damage(100)+SchoolSequence.Damage(s,12,100,hit,bonus);
                Assert.InRange(burst,390,s.Finale.Shape==TechniqueShape.Shot?750:625);
            }
            Assert.True(j.Study(-1));
            Assert.Equal(original,j.ReleaseStyleName);
        }
        Assert.Equal(Enum.GetValues<Pattern>().Length,patterns.Count);
        Assert.Equal(Enum.GetValues<Motif>().Length,motifs.Count);
    }

    [Theory]
    [InlineData(0,0,false,570)]
    [InlineData(1,0,false,485)]
    [InlineData(2,0,false,266)]
    [InlineData(3,0,false,209)]
    [InlineData(0,15,false,266)]
    [InlineData(0,0,true,247)]
    [InlineData(3,20,true,114)]
    public void DefenseCostsBurstEvenWithMaxHohoAndPermanentMastery(int focus,int training,bool ward,int expected)
    {
        var j=Ready();
        Assert.True(j.Study(0));
        Assert.Equal(Discipline.Hoho,j.ReleaseStat);
        Assert.True(j.EquipPlans(new(0,3,focus,3-focus),default,false,new(new(0,20,training,0)),default));
        for(int i=0;i<50;i++)j.RecordUse(Discipline.Hakuda,false);
        var hit=Open with { Stats=j.Stats,Warded=ward };
        var seq=new SchoolSequence();
        object enemy=new();
        seq.Cast(Hornet,11,enemy,hit);
        int bonus=seq.Cast(Hornet,12,enemy,hit with {Time=2});
        int damage=SchoolSequence.Damage(Hornet,12,100,hit,bonus);
        Assert.Equal(expected,damage);
        Assert.Equal((expected*148+50)/100,j.Stats.Damage(damage,j.ReleaseStat));
    }

    [Fact]
    public void FullReleaseBudgetTradesCoverageAndSustainForBurst()
    {
        // Optimistic upper bound at 100 power. Both techniques start ready, no
        // banked setup, unlimited SP, every possible pair meets its condition.
        foreach(var s in SchoolCatalog.Routes.SelectMany(route=>route))
        {
            float interval=s.Starter.Cooldown-(s.Play.Trick==Trick.Quickdraw?1:0);
            int openers=(int)Math.Ceiling(ReleaseState.Duration/interval);
            int finales=(int)Math.Ceiling(ReleaseState.Duration/s.Finale.Cooldown);
            int pairs=Math.Min(openers,finales);
            int bonus=SchoolSequence.Damage(s,12,100,Open,s.Bonus)-s.Finale.Percent;
            int burst=openers*s.Starter.Percent+finales*s.Finale.Percent+pairs*bonus;
            int ceiling=s.Finale.Shape==TechniqueShape.Wave ? 1620 : 1800;
            if(s.Stat==Discipline.Hakuda && s.Pattern is Pattern.Duel or Pattern.Blitz)
                ceiling=Math.Min(ceiling,1650);
            Assert.True(burst<=ceiling,$"{s.Name} has a {burst}% single-foe ceiling");
            Assert.True(openers*s.Starter.Cost+finales*s.Finale.Cost<=100+11*ReleaseState.Duration);
        }
    }

    [Fact]
    public void MissingTheConditionSpendsTheSetupWithoutAnExtraHit()
    {
        foreach(var s in SchoolCatalog.Routes.SelectMany(route=>route).DistinctBy(s=>s.Pattern))
        {
            var seq=new SchoolSequence();
            var foe=new object();
            seq.Cast(s,11,foe,Open);
            var early=Open with {Time=1.5f};
            var miss=s.Pattern switch
            {
                Pattern.Blitz=>early with {Time=3.01f},
                Pattern.Duel=>early with {Range=4.1f},
                Pattern.Sting=>early with {Warded=true},
                _=>early
            };
            var target=s.Pattern==Pattern.Echo?new object():foe;
            Assert.False(seq.Qualifies(s,target,miss),s.Name);
            Assert.NotEmpty(seq.Missing(s,target,miss));
            Assert.True(seq.Marked(foe,miss.Time),"Read-only preview consumed premature mark");
            Assert.Equal(0,seq.Cast(s,12,target,miss));
            Assert.False(seq.Marked(foe,miss.Time));
        }
    }

    [Fact]
    public void StingRequiresSameFoeAndConsumedOrExpiredMarksCannotDetonate()
    {
        var seq=new SchoolSequence();
        var first=new object();var other=new object();
        seq.Cast(Hornet,11,first,Open);
        Assert.Equal(0,seq.Cast(Hornet,12,other,Open with {Time=2}));
        seq.Cast(Hornet,11,first,Open);
        seq.Contact(other,false,true);
        Assert.Equal(0,seq.Cast(Hornet,12,first,Open with {Time=2}));
        seq.Cast(Hornet,11,first,Open);
        Assert.Equal(0,seq.Cast(Hornet,12,first,Open with {Time=6}));
        seq.Cast(Hornet,11,first,Open);
        Assert.Equal(20,seq.Cast(Hornet,11,first,Open with {Time=5}));
        Assert.Equal(0,seq.Cast(Hornet,12,first,Open with {Time=5.5f}));
    }

    [Fact]
    public void LockedOrMalformedLoadoutsLeaveTheOriginPathAvailable()
    {
        var locked=Ready(1,0);
        Assert.False(locked.Study(Array.FindIndex(locked.Schools,s=>s.Gate>0)));
        Assert.False(new Journey().Study(0));
        var j=Load("""
            {"Route":1,"Awakened":true,"Level":10,"Training":3,"OriginStep":3,
             "SelectedSchool":"Missing","SelectedTechnique":"Missing","ChosenTalent":1234}
            """);
        Assert.Null(j.ActiveSchool);
        Assert.Null(j.ActiveDiscipline);
        Assert.Equal(Talent.None,j.ActiveTalent);
        Assert.Equal("Crosscut",j.TechniqueName(11));
        Assert.Equal("First Petal",j.TechniqueName(12));
        Assert.False(j.LearnedSkill(14));
        foreach(int variant in new[]{-1,99,999,int.MaxValue})
            Assert.False(new CoopStrikeProgress().AcceptTechnique(0,11,variant,1,100,3,true,2,out _));
    }

    [Fact]
    public void DecisionAndReturnedItemTalentsAreExclusiveAndPersistAlongsideSchool()
    {
        var j=Ready();
        Assert.True(j.Study(0));
        Assert.False(j.EquipTalent(Talent.Edge));
        j.ReadStory(0,true);
        Assert.False(j.EquipTalent(Talent.Mercy));
        Assert.True(j.EquipTalent(Talent.Edge));
        Assert.False(j.EquipTalent(Talent.Crane));
        j.Errands[0]=2;
        j.Collect(false);
        Assert.True(j.EquipTalent(Talent.Crane));
        var path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var saved=Journey.Load(path);
            Assert.Equal(Hornet,saved.ActiveSchool);
            Assert.Equal(Talent.Crane,saved.ActiveTalent);
            var tracker=new PassiveTracker();
            var hit=new ReleaseHit(11,0,false,false,false,3,false);
            Assert.Equal(default,tracker.Trigger(saved,1,hit,false));
            Assert.Equal(2,tracker.Trigger(saved,1,hit,true).Slot);
            Assert.True(saved.EquipTalent(Talent.Edge));
            var link=hit with { Slot=1,Linked=true };
            Assert.Equal(default,tracker.Trigger(saved,5.99f,link,true));
            Assert.True(tracker.Trigger(saved,6,link,true).Step);
        }
        finally{ File.Delete(path); }
    }
}

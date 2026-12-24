using Adventure;
using System.Numerics;
using Xunit;

public sealed class ReedDrumTests
{
    static readonly Vector3 Start=new(0,0,8),End=new(0,0,1);
    static Journey Load(int flags=0,bool alreadyFull=false,int realm=1)
    {
        string file=Path.GetTempFileName();
        try
        {
            string bar=alreadyFull?"[1,2,3,4,5,6,7,9,10,11]":"[1,2,3,4,0,0,0,0,0,0]";
            File.WriteAllText(file,$$"""{"Route":1,"Training":3,"Level":8,"Awakened":true,"Cleared":2,"Realm":{{realm}},"Hotbar":{{bar}},"RoostFlags":{{flags}},"SelectedSpirit":1}""");
            return Journey.Load(file);
        }
        finally{File.Delete(file);}
    }

    [Fact]
    public void LiveWaveRadiusIncludesRimAndRespectsScreenedTargets()
    {
        var art=Load().TechniqueFor(8);
        Assert.Equal((TechniqueShape.Wave,6,19,7,7f),(art.Shape,art.Range,art.Cost,art.Spirit,art.Cooldown));
        Assert.Equal(3,ReedDrumStudy.Footprint(Start,art,7));
        Assert.Equal(7,ReedDrumStudy.Footprint(End,art,7));
        Assert.Equal(3,ReedDrumStudy.Footprint(End,art,3));
        Assert.Equal(7,ReedDrumStudy.Footprint(new(0,0,2.5f),art,7));
        Assert.Equal(3,ReedDrumStudy.Footprint(new(0,0,2.51f),art,7));
        Assert.Equal(0,ReedDrumStudy.Footprint(End,art with{Shape=TechniqueShape.Shot},7));
        Assert.Equal(0,ReedDrumStudy.Footprint(End,art with{Range=2},7));
    }

    [Theory]
    [InlineData(30)] [InlineData(60)] [InlineData(120)]
    public void DirectedWalkRequiresBothMeasurementsAndActualRoost(int hz)
    {
        var run=new ReedDrumStudy();
        Assert.False(run.Measure(End,1,true,true,7,true));
        Assert.False(run.Measure(Start,1,false,true,3,false));Assert.False(run.Pair);
        Assert.False(run.Measure(Start,1,true,true,7,false));Assert.False(run.Pair);
        Assert.False(run.Measure(Start,1,true,true,3,false));Assert.True(run.Pair);
        for(int i=1;i<=2*hz;i++)run.Observe(Vector3.Lerp(Start,End,i/(2f*hz)),(ulong)i+1,1f/hz,true);
        ulong tick=(ulong)(2*hz)+1;
        Assert.False(run.Measure(End,tick,true,true,7,false));
        Assert.False(run.Measure(End,tick,true,true,3,true));
        Assert.True(run.Measure(End,tick,true,true,7,true));
        Assert.False(run.Measure(End,tick,true,true,7,true));
    }

    [Fact]
    public void FlightTeleportGapAndBadDeltaCannotCarryTheFirstReading()
    {
        foreach(var sample in new[]{(Start,2UL,.016f,false),(Start,4UL,.016f,true),(End,2UL,.016f,true),
            (Start,2UL,float.NaN,true),(Start+Vector3.UnitY,2UL,.016f,true)})
        {
            var run=new ReedDrumStudy();
            Assert.False(run.Measure(Start,1,true,true,3,false));
            run.Observe(sample.Item1,sample.Item2,sample.Item3,sample.Item4);
            Assert.False(run.Pair);Assert.False(run.Measure(End,3,true,true,7,true));
        }
    }

    [Fact]
    public void SharedSkillIsOptionalEvenForANonReaperAndCannotStartInTestMode()
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":3,"Realm":1,"Awakened":true,"Training":3,"Cleared":1,"RepairedPosts":1,"Level":5}""");
            var j=Journey.Load(path);
            Assert.True(j.CanStudyTempleDrum);
            j.StartTestRun();Assert.False(j.CanStudyTempleDrum);
        }
        finally{File.Delete(path);}
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ExistingPostAndSingleDiscoveryOwnTheUnlockEvenWithFullBar(bool full)
    {
        var j=Load(full?55:0,full);
        var court=Settlement.All.Single(x=>x.Origin==1);
        Assert.False(j.CanStudyTempleDrum);
        Assert.False(j.RestorePost(court,1));Assert.False(j.CanStudyTempleDrum);
        Assert.True(j.RestorePost(court,court.Correct));Assert.True(j.CanStudyTempleDrum);
        var initial=(j.Xp,j.Coins,j.Kills,j.SupplyPacked,j.StoryChapter);
        var keys=j.EquippedSkills();
        string file=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(file));string prior=File.ReadAllText(file);
            for(int i=0;i<5;i++){Assert.True(j.CanStudyTempleDrum);_ = j.TechniqueFor(8).Guide;}
            Assert.True(j.Save(file));Assert.Equal(prior,File.ReadAllText(file));
            j.Travel(0);Assert.False(j.CanStudyTempleDrum);j.Travel(1);
            Assert.True(j.DiscoverRoost(3));Assert.False(j.CanStudyTempleDrum);
            Assert.True(j.LearnedSkill(8));Assert.False(j.DiscoverRoost(3));
            if(full)Assert.Equal(keys,j.EquippedSkills());
            else Assert.Contains(8,j.EquippedSkills());
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.False(j.CanStudyTempleDrum);Assert.Equal(full?1:2,j.Companion);
            Assert.Equal(initial,(j.Xp,j.Coins,j.Kills,j.SupplyPacked,j.StoryChapter));
            if(full)Assert.DoesNotContain(8,j.EquippedSkills());
        }
        finally{File.Delete(file);}
    }
}

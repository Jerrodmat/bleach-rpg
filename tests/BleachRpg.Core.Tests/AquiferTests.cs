using Adventure;
using Xunit;

public sealed class AquiferTests
{
    static Journey Frontier()
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        for(int realm=0;realm<2;realm++)
        {
            j.Investigate();for(int k=0;k<j.Goal;k++)j.Defeat();
            j.Defeat(true);j.Travel(realm+1);
        }
        Assert.Equal(2,j.Realm);
        return j;
    }

    static void RestoreBowl(Journey j)
    {
        Assert.True(j.AdvanceChronicle(8,0));Assert.True(j.AdvanceChronicle(8,1));
        Assert.NotEmpty(j.ResolveChronicle(8,SpiritChronicle.All[8].Correct));
    }

    static AquiferTrace Stroke()
    {
        var t=new AquiferTrace();
        for(int i=0;i<=320;i++)
        {
            float x=i*.1f;
            t.Advance(x,0,AquiferTrace.Bend(x),1f/60,true);
        }
        Assert.True(t.Full);
        return t;
    }

    [Fact]
    public void ExistingDeedAndRestorationBothRequired()
    {
        var a=Frontier();var b=Frontier();
        RestoreBowl(a);Assert.False(a.AcceptAquifer());
        Assert.NotEmpty(b.RecordDeed(2,0,true));Assert.False(b.AcceptAquifer());
        RestoreBowl(b);Assert.True(b.AquiferAvailable);
        b.Travel(1);Assert.False(b.AcceptAquifer());
        b.Travel(2);Assert.False(b.ReleaseAquifer(Stroke()));
        Assert.True(b.AcceptAquifer());Assert.False(b.AcceptAquifer());
        Assert.False(b.ReleaseAquifer(new AquiferTrace()));
        Assert.False(b.WaterSpring(AquiferStage.Quartz));
        b.Travel(1);Assert.False(b.ReleaseAquifer(Stroke()));
    }

    [Fact]
    public void MustActuallyWalkTheBendsInOneGroundedStroke()
    {
        var t=new AquiferTrace();
        void Start(){Assert.False(t.Advance(0,0,0,.02f,true));Assert.Equal(0f,t.Front);}
        void Broken(){Assert.True(t.Front<0);Assert.False(t.Full);}
        Start();t.Advance(.1f,0,0,.02f,false);Broken();
        Start();t.Advance(.1f,1,0,.02f,true);Broken();
        Start();t.Advance(.1f,0,0,0,true);Broken();
        Start();t.Advance(float.NaN,0,0,.02f,true);Broken();
        Start();t.Advance(32,0,0,.02f,true);Broken();
        for(int i=0;i<=320;i++)Assert.False(t.Advance(i*.1f,0,0,.02f,true));
        Broken();
        var fresh=Stroke();fresh.Reset();Assert.False(fresh.Full);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void BothFinalSitesAreExclusiveThroughSaveAndReturn(int destination)
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var j=Frontier();RestoreBowl(j);Assert.NotEmpty(j.RecordDeed(2,0,true));
            Assert.True(j.Save(file));Assert.DoesNotContain("AquiferStep",File.ReadAllText(file));
            var initial=(j.Xp,j.Coins,j.Cleared,j.Level,j.ChronicleTotal,j.Scouts,j.LocalPassage);
            Journey Reload(){Assert.True(j.Save(file));return Journey.Load(file);}
            Assert.True(j.AcceptAquifer());j=Reload();Assert.Equal(AquiferStage.Tracing,j.Aquifer);
            var t=Stroke();Assert.True(j.ReleaseAquifer(t));Assert.False(t.Full);
            j=Reload();Assert.Equal(AquiferStage.Released,j.Aquifer);
            Assert.False(j.WaterSpring(AquiferStage.Offered));
            j.Travel(0);Assert.False(j.WaterSpring((AquiferStage)destination));j.Travel(2);
            Assert.True(j.WaterSpring((AquiferStage)destination));
            j=Reload();Assert.Equal((AquiferStage)destination,j.Aquifer);
            Assert.False(j.AcceptAquifer());Assert.False(j.ReleaseAquifer(Stroke()));
            Assert.False(j.WaterSpring(AquiferStage.Quartz));Assert.False(j.WaterSpring(AquiferStage.Orrery));
            Assert.Equal(initial,(j.Xp,j.Coins,j.Cleared,j.Level,j.ChronicleTotal,j.Scouts,j.LocalPassage));
            Assert.True(j.ChroniclePathOpen(8));Assert.False(j.ChroniclePathOpen(7));Assert.False(j.ChroniclePathOpen(6));
            Assert.True(j.HasDeed(0));Assert.False(j.HasDeed(1));
            string json=File.ReadAllText(file);
            File.WriteAllText(file,json.Replace("\"AquiferStep\":"+destination,"\"AquiferStep\":88"));
            var bad=Journey.Load(file);Assert.Equal(j.Route,bad.Route);Assert.Equal(AquiferStage.Invalid,bad.Aquifer);
            Assert.False(bad.AquiferAvailable);Assert.False(bad.AcceptAquifer());
        }
        finally{if(File.Exists(file))File.Delete(file);}
    }
}

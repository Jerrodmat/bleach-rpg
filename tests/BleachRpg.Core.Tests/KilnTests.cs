using Adventure;
using Xunit;

public sealed class KilnTests
{
    static readonly Settlement Tavi=Settlement.All.Single(s=>s.Origin==5);
    static ReleaseState First(Journey j)
    {
        var r=new ReleaseState();r.Land(true,false,false,false);
        Assert.True(r.Start(j));return r;
    }
    static Journey Fused()
    {
        var j=Journey.Begin(5);j.AcceptOpening();j.FinishOpeningFight();j.ReadStory(0,true);
        j.OriginHit(1,1,false,false,3);j.OriginHit(2,1,false,false,3);j.OriginHit(0,1,true,false,3);
        j.FinishOpeningFight();Assert.NotEmpty(j.CrossOpening());j.ReadStory(1);
        Assert.True(j.BeginArrancarQuest());
        Assert.True(j.RecordArrancarHit(1,false,false,false,8,new()));
        Assert.True(j.RecordArrancarHit(0,false,true,false,2,new()));
        Assert.True(j.ClaimArrancarQuest());
        for(int r=0;r<3;r++)
        {
            j.Travel(r);j.Investigate();
            for(int n=0;n<4;n++)j.Defeat();
            j.Defeat(true);
        }
        Assert.True(j.BeginArrancarQuest());
        foreach(var (beast,id) in new[]{(ArrancarAspect.Halcon,0),(ArrancarAspect.Escorpion,1),(ArrancarAspect.Toro,2)})
        {
            Assert.True(j.EquipAspect(beast));
            Assert.True(j.RecordArrancarHit(id,id==0,false,false,2,First(j)));
        }
        Assert.True(j.ArrancarQuestReady);Assert.False(j.KilnAvailable);
        Assert.True(j.ClaimArrancarQuest());Assert.True(j.SegundaEtapa);
        return j;
    }

    [Fact]
    public void EarnedSecondFormIsNotAnActiveSecondForm()
    {
        var j=Fused();var r=First(j);
        Assert.True(r.Advance(j));Assert.False(j.BeginKiln(r));
        Assert.False(j.RestorePost(Tavi,0));Assert.True(j.RestorePost(Tavi,Tavi.Correct));
        Assert.True(j.KilnAvailable);Assert.False(j.BeginKiln(new()));
        Assert.False(j.BeginKiln(First(j)));
        r.Tick(ReleaseState.Duration);Assert.False(j.BeginKiln(r));
        r=First(j);Assert.True(r.Advance(j));j.Travel(1);
        Assert.False(j.KilnAvailable);Assert.False(j.BeginKiln(r));
        j.Travel(2);Assert.True(j.BeginKiln(r));Assert.False(j.BeginKiln(r));
        Assert.Equal(ReleaseState.Duration,r.Remaining);Assert.True(r.Segunda);
        Assert.False(j.ReadKilnSeal(true));Assert.False(j.FireKiln(KilnStage.Workshop));
        Assert.False(Journey.Begin(3).BeginKiln(r));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void TheKilnFiresOnceAndKeepsTheOriginalSettlement(int branch)
    {
        var j=Fused();Assert.True(j.RestorePost(Tavi,Tavi.Correct));
        var r=First(j);Assert.True(r.Advance(j));
        var money=(j.Level,j.Xp,j.Coins,j.Cleared,j.SettlementCount,j.SupplyPacked,j.PackedSupply);
        var route=(j.Aspect,j.Memories,j.ResurreccionUnlocked,j.SegundaEtapa,j.RealmVisitStep(2),j.Scouts);
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            Journey Reload(){Assert.True(j.Save(path));return Journey.Load(path);}
            j=Reload();Assert.DoesNotContain("KilnMark",File.ReadAllText(path));
            Assert.True(j.BeginKiln(r));j=Reload();Assert.Equal(KilnStage.Impression,j.Kiln);
            j.Travel(0);Assert.False(j.PressKilnSeal());j.Travel(2);
            Assert.True(j.PressKilnSeal());Assert.False(j.PressKilnSeal());
            j=Reload();Assert.Equal(KilnStage.Foot,j.Kiln);
            Assert.False(j.ReadKilnSeal(false));Assert.False(j.FireKiln(KilnStage.Beacon));
            Assert.True(j.ReadKilnSeal(true));Assert.False(j.ReadKilnSeal(true));
            j=Reload();Assert.Equal(KilnStage.Read,j.Kiln);
            Assert.False(j.FireKiln(KilnStage.Offered));j.Travel(1);
            Assert.False(j.FireKiln((KilnStage)branch));j.Travel(2);
            Assert.True(j.FireKiln((KilnStage)branch));
            j=Reload();Assert.Equal((KilnStage)branch,j.Kiln);
            Assert.False(j.BeginKiln(r));Assert.False(j.FireKiln(KilnStage.Workshop));Assert.False(j.FireKiln(KilnStage.Beacon));
            Assert.False(j.RestorePost(Tavi,Tavi.Correct));
            Assert.Equal(money,(j.Level,j.Xp,j.Coins,j.Cleared,j.SettlementCount,j.SupplyPacked,j.PackedSupply));
            Assert.Equal(route,(j.Aspect,j.Memories,j.ResurreccionUnlocked,j.SegundaEtapa,j.RealmVisitStep(2),j.Scouts));
            var text=File.ReadAllText(path);File.WriteAllText(path,text.Replace("\"KilnMark\":"+branch,"\"KilnMark\":99"));
            var bad=Journey.Load(path);Assert.True(bad.SegundaEtapa);Assert.Equal(KilnStage.Invalid,bad.Kiln);
            Assert.False(bad.KilnAvailable);Assert.False(bad.BeginKiln(r));
        }
        finally{if(File.Exists(path))File.Delete(path);}
    }
}

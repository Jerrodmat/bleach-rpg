using Adventure;
using Xunit;

public sealed class ArrancarQuestTests
{
    static Journey Reload(Journey j)
    {
        var path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var copy=Journey.Load(path);
            Assert.Equal(5,copy.Route);
            Assert.Equal(j.ArrancarQuestCount,copy.ArrancarQuestCount);
            Assert.Equal(j.ArrancarQuestHint,copy.ArrancarQuestHint);
            Assert.Equal(j.ArrancarQuestStarted,copy.ArrancarQuestStarted);
            Assert.Equal(j.ResurreccionUnlocked,copy.ResurreccionUnlocked);
            Assert.Equal(j.SegundaEtapa,copy.SegundaEtapa);
            Assert.Equal(j.Memories,copy.Memories);
            return copy;
        }
        finally { File.Delete(path); }
    }

    static ReleaseState Activate()
    {
        var release=new ReleaseState();
        release.Land(true,false,false,false);
        Assert.True(release.Start());
        return release;
    }

    static Journey Arrive()
    {
        var j=Journey.Begin(5);
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0,true);
        j.OriginHit(1,1,false,false,3);
        j.OriginHit(2,1,false,false,3);
        j.OriginHit(0,1,true,false,3);
        Assert.True(j.OriginComplete);
        Assert.False(j.BeginArrancarQuest());
        j.FinishOpeningFight();
        Assert.NotEmpty(j.CrossOpening());
        j.ReadStory(1);
        Assert.False(j.ResurreccionUnlocked);
        Assert.Equal("Resurrección",j.PendingReleaseQuest);
        return j;
    }

    static Journey EarnRelease()
    {
        var j=Arrive();
        EarnRelease(j);
        return j;
    }

    internal static void EarnRelease(Journey j)
    {
        Assert.True(j.BeginArrancarQuest());
        Assert.True(j.RecordArrancarHit(1,false,false,false,8,new()));
        Assert.True(j.RecordArrancarHit(0,false,true,false,2,new()));
        Assert.True(j.ClaimArrancarQuest());
        Assert.True(j.ResurreccionUnlocked);
    }

    internal static void EarnSegunda(Journey j)
    {
        Assert.True(j.BeginArrancarQuest());
        foreach(var (aspect,id) in new[]{(ArrancarAspect.Toro,2),(ArrancarAspect.Escorpion,1),(ArrancarAspect.Halcon,0)})
        {
            Assert.True(j.EquipAspect(aspect));
            Assert.True(j.RecordArrancarHit(id,id==0,false,false,2,Activate()));
        }
        Assert.True(j.ClaimArrancarQuest());
        Assert.True(j.SegundaEtapa);
        Assert.Empty(j.PendingReleaseQuest);
    }

    static void ClearGuardians(Journey j)
    {
        for(int r=0;r<3;r++)
        {
            j.Travel(r);
            j.Investigate();
            for(int i=0;i<4;i++)j.Defeat();
            j.Defeat(true);
        }
    }

    [Fact]
    public void CrossingAndTrialAloneDoNotReleaseTheMask()
    {
        var j=Reload(Arrive());
        Assert.False(j.EquipAspect(ArrancarAspect.Toro));
        Assert.Equal(Journey.Memory.None,j.RecallAspect(1,false));
        Assert.False(j.RecordArrancarHit(1,false,false,false,9,new()));
        Assert.False(j.ClaimArrancarQuest());
        Assert.True(j.BeginArrancarQuest());
        Assert.Empty(j.PendingReleaseQuest);
        Assert.False(j.BeginArrancarQuest());
        Assert.False(j.RecordArrancarHit(0,false,true,false,2,new()));
        Assert.False(j.RecordArrancarHit(1,false,false,false,float.PositiveInfinity,new()));
        Assert.False(j.RecordArrancarHit(1,false,false,false,7.99f,new()));
        Assert.False(j.RecordArrancarHit(1,false,false,false,11,Activate()));
        Assert.True(j.BindSkill(7,1));
        Assert.StartsWith("8 ",j.ArrancarQuestHint);
        Assert.True(j.RecordArrancarHit(1,false,false,false,8,new()));
        j=Reload(j);
        Assert.False(j.ClaimArrancarQuest());
        Assert.False(j.RecordArrancarHit(1,false,false,false,8,new()));
        Assert.False(j.RecordArrancarHit(0,true,true,false,2,new()));
        Assert.True(j.RecordArrancarHit(0,false,false,true,2,new()));
        Assert.True(j.ArrancarQuestReady);
        Assert.False(j.ResurreccionUnlocked);
        j=Reload(j);
        Assert.True(j.ClaimArrancarQuest());
        Assert.False(j.ClaimArrancarQuest());
        Assert.True(j.ResurreccionUnlocked);
        Assert.False(j.SegundaEtapa);
        Assert.Equal("Segunda Etapa",j.PendingReleaseQuest);
        Assert.True(Reload(j).EquipAspect(ArrancarAspect.Toro));
    }

    [Fact]
    public void MemoriesAndGuardiansDoNotReplaceThreeQuestSpecificAspectHits()
    {
        var j=EarnRelease();
        var release=Activate();
        foreach(int id in new[]{0,1,2})
            Assert.True(j.RecordArrancarHit(id,id==0,false,false,2,release));
        Assert.True(j.StoryMastery);
        ClearGuardians(j);
        j=Reload(j);
        Assert.False(j.SegundaEtapa);
        Assert.True(j.BeginArrancarQuest());
        Assert.False(j.ClaimArrancarQuest());
        Assert.Equal(0,j.ArrancarQuestCount);
        Assert.False(j.RecordArrancarHit(1,false,false,false,2,release));
        Assert.False(j.RecordArrancarHit(0,true,false,false,2,new()));
        Assert.True(j.RecordArrancarHit(0,true,false,false,2,release));
        Assert.False(j.RecordArrancarHit(0,true,false,false,2,release));
        Assert.True(j.ArrancarNeedsAspect);
        j=Reload(j);
        Assert.Contains("Escorpión",j.ArrancarQuestHint);
        Assert.True(j.EquipAspect(ArrancarAspect.Toro));
        Assert.False(j.ArrancarNeedsAspect);
        release.Tick(ReleaseState.Duration);
        Assert.False(j.RecordArrancarHit(2,false,false,false,2,release));
        Assert.True(j.RecordArrancarHit(2,false,false,false,2,Activate()));
        Assert.False(j.ArrancarQuestReady);
        Assert.True(j.EquipAspect(ArrancarAspect.Escorpion));
        Assert.True(j.RecordArrancarHit(1,false,false,false,2,Activate()));
        Assert.True(j.ArrancarQuestReady);
        Assert.False(j.SegundaEtapa);
        Assert.False(Activate().Advance(j));
        Assert.Equal(160,j.AspectStrike(100,0,false,false,true,false,segunda:true).Damage);
        Assert.True(j.ClaimArrancarQuest());
        Assert.False(j.BeginArrancarQuest());
        Assert.False(j.ClaimArrancarQuest());
        j=Reload(j);
        Assert.True(j.SegundaEtapa);
        Assert.Equal(160,j.AspectStrike(100,0,false,false,true,false).Damage);
        Assert.Equal(180,j.AspectStrike(100,0,false,false,true,false,segunda:true).Damage);
        var invoked=Activate();
        invoked.Tick(9);
        Assert.False(invoked.Segunda);
        Assert.Equal("Segunda Etapa",invoked.NextForm(j));
        Assert.True(invoked.Advance(j));
        Assert.True(invoked.Segunda);
        Assert.False(invoked.Advance(j));
        invoked.Tick(ReleaseState.Duration);
        Assert.False(invoked.Segunda);
    }

    [Fact]
    public void TheThreeBeastsCanRestoreMemoriesAlongsideQuestProgressButNeedGuardians()
    {
        var j=EarnRelease();
        Assert.True(j.BeginArrancarQuest());
        foreach(var (aspect,id) in new[]{(ArrancarAspect.Toro,2),(ArrancarAspect.Escorpion,1),(ArrancarAspect.Halcon,0)})
        {
            j.EquipAspect(aspect);
            Assert.True(j.RecordArrancarHit(id,id==0,false,false,2,Activate()));
        }
        Assert.Equal(3,j.ArrancarQuestCount);
        Assert.True(j.StoryMastery);
        Assert.True(j.ArrancarNeedsGuardians);
        Assert.False(j.ClaimArrancarQuest());
        j=Reload(j);
        ClearGuardians(j);
        Assert.True(j.ArrancarQuestReady);
        Assert.True(j.ClaimArrancarQuest());
    }

    [Fact]
    public void ChoosingArrancarOnAnUnawakenedCharacterDoesNotGrantTheFirstReleaseOnReload()
    {
        var j=new Journey();
        j.Choose(5);
        for(int i=0;i<3;i++)
        {
            j.RecordUse((Discipline)i,true);
            j.Defeat();
        }
        j.OriginHit(1,1,false,false,2);
        j.OriginHit(2,1,false,false,2);
        j.OriginHit(0,1,true,false,2);
        Assert.True(j.OriginComplete);
        var copy=Reload(j);
        Assert.False(copy.ResurreccionUnlocked);
        Assert.True(copy.BeginArrancarQuest());
    }

    [Fact]
    public void PartialLegacyProgressOnlyPreservesTheFirstRelease()
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":5,"Level":8,"Training":3,"Awakened":true,"OriginStep":3,"Cleared":3,"Remembered":3,"Beast":2}""");
            var j=Journey.Load(path);
            Assert.True(j.ResurreccionUnlocked);
            Assert.Equal(ArrancarAspect.Toro,j.Aspect);
            Assert.True(j.RecordArrancarHit(2,false,false,false,2,Activate()));
            Assert.True(j.StoryMastery);
            Assert.False(j.SegundaEtapa);
            Assert.True(j.BeginArrancarQuest());
            Assert.Equal(0,Reload(j).ArrancarQuestCount);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void OtherOriginsCannotClaimEitherRelease(int route)
    {
        var j=Journey.Begin(route);
        Assert.False(j.BeginArrancarQuest());
        Assert.False(j.RecordArrancarHit(1,false,false,false,10,Activate()));
        Assert.False(j.ClaimArrancarQuest());
        Assert.False(j.ResurreccionUnlocked);
        Assert.False(j.SegundaEtapa);
    }
}

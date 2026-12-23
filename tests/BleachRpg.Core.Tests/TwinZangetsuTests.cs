using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class TwinZangetsuTests
{
    static BellflowerTrial Win(int rank)
    {
        var trial=new BellflowerTrial(rank);
        for(int i=0;i<trial.Goal;i++)
        {
            trial.Tick(trial.Impact);
            Assert.True(trial.Answer());
        }
        Assert.True(trial.Won);
        return trial;
    }

    static ReleaseState Shikai()
    {
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start());
        Assert.False(r.Bankai);
        Assert.False(r.LegacyZabimaru);
        return r;
    }

    static Journey Graduate()
    {
        var j=Journey.Begin(1);
        Assert.True(j.AcceptOpening());
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.ReadStory(0));
        Assert.NotEmpty(j.FinishOpeningFight());
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(1,1,false,false,2);
        j.OriginHit(0,3,false,false,1);
        Assert.True(j.TrialMovesComplete);
        Assert.True(j.AcceptBellflower(Win(1)));
        Assert.True(j.DemonstrateShikai(Shikai()));
        Assert.NotEmpty(j.CrossOpening());
        Assert.NotEmpty(j.ReadStory(1));
        Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Night Arc")));
        return j;
    }

    static Journey WithBankai(bool mastered=true)
    {
        var j=Graduate();
        Assert.True(j.BeginBankaiQuest());
        Assert.True(j.AcceptBellflower(Win(2)));
        var r=Shikai();
        Assert.True(j.RecordShikaiHit(1,false,false,r));
        Assert.True(j.RecordShikaiHit(2,false,false,r));
        Assert.True(j.RecordShikaiHit(0,true,false,r));
        for(int realm=0;realm<2;realm++)
        {
            j.Travel(realm);
            j.Investigate();
            for(int i=0;i<j.Goal;i++)j.Defeat();
            Assert.True(j.BossReady);
            j.Defeat(true);
            Assert.Equal(realm+1,j.Cleared);
        }
        Assert.True(j.CompleteBankai(Win(3)));
        Assert.True(j.BankaiUnlocked);
        if(mastered)
        {
            var school=j.ActiveSchool!;
            // Exercise the actual existing proof method, not fabricated
            // save progress. Runtime ApplyDamage owns the contact gate.
            Assert.NotEmpty(j.ProveSchool(school,12,school.Bonus));
            Assert.True(j.Proven(school));
        }
        return j;
    }

    [Fact]
    public void TrueTwinUsesExistingQuestAndMasteryWithOriginalDefault()
    {
        var j=Graduate();
        Assert.False(j.TwinZangetsuUnlocked);
        Assert.False(j.SelectTwinZangetsu(true));
        j=WithBankai(false);
        Assert.False(j.TwinZangetsuUnlocked);
        Assert.False(j.SelectTwinZangetsu(true));
        var old=Shikai();
        Assert.True(old.Advance(j));
        Assert.True(old.Bankai);
        Assert.Equal(25,old.BankaiBonus(100));
        var school=j.ActiveSchool!;
        Assert.NotEmpty(j.ProveSchool(school,12,school.Bonus));
        Assert.True(j.TwinZangetsuUnlocked);
        Assert.False(j.TwinZangetsuSelected);
        Assert.True(j.SelectTwinZangetsu(true));
        int index=j.SchoolIndex;
        Assert.True(j.Study(-1));
        Assert.False(j.TwinZangetsuSelected);
        Assert.True(j.Study(index));
        Assert.True(j.TwinZangetsuSelected);
        Assert.False(j.LegacyZabimaruSelected);
    }

    [Fact]
    public void TwinIsTwelveSecondShikaiWithOneQualifyingPairReward()
    {
        var j=WithBankai();
        Assert.True(j.SelectTwinZangetsu(true));
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start(j,allowTwin:true));
        Assert.True(r.TrueTwin);
        Assert.False(r.Bankai);
        Assert.True(r.TwinPairReady);
        Assert.Equal(ReleaseState.Duration,r.Remaining);
        Assert.Equal(0,r.BankaiBonus(100));
        Assert.Empty(r.NextForm(j));
        Assert.False(r.Advance(j));
        Assert.False(r.InvokeBankai(j));
        var school=j.ActiveSchool!;
        var seq=new SchoolSequence();
        var foe=new object();
        var hit=new SchoolCast(1f,4f,false,false,.9f,.9f,50f,default);
        seq.Cast(school,11,foe,hit);
        int unqualified=seq.Cast(school,12,foe,hit with {Time=2f});
        Assert.Equal(0,unqualified);
        Assert.False(r.ClaimTwinPair(unqualified==school.Bonus));
        Assert.True(r.TwinPairReady);
        seq.Cast(school,11,foe,hit);
        seq.Contact(foe,false,true);
        int qualified=seq.Cast(school,12,foe,hit with {Time=2f});
        Assert.Equal(school.Bonus,qualified);
        Assert.False(r.ClaimTwinPair(false)); // qualified cast did not actually make live contact
        Assert.True(r.ClaimTwinPair(qualified==school.Bonus));
        Assert.False(r.ClaimTwinPair(true));
        Assert.False(r.TwinPairReady);
        r.Tick(ReleaseState.Duration);
        Assert.False(r.TrueTwin);
        Assert.False(r.ClaimTwinPair(true));
        r.Land(true,false,false,false);
        Assert.True(r.Start(j,allowTwin:true));
        Assert.True(r.TwinPairReady);
    }

    [Fact]
    public void PartyAutomaticallyUsesOriginalAndKeepsSoloPreference()
    {
        var j=WithBankai();
        Assert.True(j.SelectTwinZangetsu(true));
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start(j,allowTwin:false));
        Assert.False(r.TrueTwin);
        Assert.False(r.TwinPairReady);
        Assert.False(r.ClaimTwinPair(true));
        Assert.True(r.Advance(j,allowLegacy:false));
        Assert.True(r.Bankai);
        Assert.Equal(25,r.BankaiBonus(100));
        Assert.True(j.TwinZangetsuSelected);
    }

    [Fact]
    public void AdditiveSaveAndPacketFallbackAreCompatible()
    {
        var j=WithBankai();
        Assert.True(j.SelectTwinZangetsu(true));
        int index=j.SchoolIndex;
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.True(loaded.TwinZangetsuSelected);
            Assert.Equal(index,loaded.SchoolIndex);
            var old=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(old.Remove("PreferTwinZangetsu"));
            File.WriteAllText(path,old.ToJsonString());
            loaded=Journey.Load(path);
            Assert.False(loaded.TwinZangetsuSelected);
            Assert.True(loaded.TwinZangetsuUnlocked);
            Assert.Equal(index,loaded.SchoolIndex);
        }
        finally{File.Delete(path);}
        var school=j.ActiveSchool!;
        var visual=new ReleaseVisual(1,school.Motif,school.Pattern,0,index,TrueTwin:true);
        var original=visual with { TrueTwin=false };
        Assert.True(visual.IsTrueTwin);
        Assert.False((visual with { Bankai=true }).IsTrueTwin);
        Assert.False((visual with { Index=-1 }).IsTrueTwin);
        foreach(float age in new[]{0f,1f,7f,11.95f})
        {
            Assert.Equal(Manifestation.Shikai,visual.At(age));
            Assert.Equal(original.Flags(age),visual.Flags(age));
            Assert.Equal(original,ReleaseVisual.Read(1,visual.Flags(age)|4095,out _));
        }
        Assert.Contains("reforged twin",ReleaseTitles.StageTitle(visual,Manifestation.Shikai));
        Assert.Equal("Getsuga Jūjishō",SchoolSignatureTitles.Name("Night Arc",12,false,trueTwin:true));
        Assert.Equal(209,SchoolCatalog.Routes.Sum(r=>r.Length));
    }
}

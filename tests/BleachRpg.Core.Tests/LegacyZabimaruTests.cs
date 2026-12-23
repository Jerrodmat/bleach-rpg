using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class LegacyZabimaruTests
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
        Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Spine Whip")));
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
    public void RecallRequiresBothExistingUnlocksAndCurrentSchool()
    {
        var j=Graduate();
        Assert.False(j.LegacyZabimaruUnlocked);
        Assert.False(j.SelectLegacyZabimaru(true));
        j=WithBankai(false);
        Assert.False(j.LegacyZabimaruUnlocked);
        Assert.False(j.SelectLegacyZabimaru(true));
        var r=Shikai();
        Assert.True(r.Advance(j));
        Assert.False(r.LegacyZabimaru);
        Assert.Equal(25,r.BankaiBonus(100));
        var school=j.ActiveSchool!;
        Assert.NotEmpty(j.ProveSchool(school,12,school.Bonus));
        Assert.True(j.LegacyZabimaruUnlocked);
        Assert.False(j.LegacyZabimaruSelected); // no change to existing default
        Assert.True(j.SelectLegacyZabimaru(true));
        int spine=j.SchoolIndex;
        Assert.True(j.Study(-1));
        Assert.False(j.LegacyZabimaruSelected);
        Assert.False(j.SelectLegacyZabimaru(true));
        Assert.True(j.Study(spine));
        Assert.True(j.LegacyZabimaruSelected);
    }

    [Fact]
    public void SoloSnapshotIsExplicitAndHasBoundedCombatTradeoff()
    {
        var j=WithBankai();
        Assert.True(j.SelectLegacyZabimaru(true));
        var r=Shikai();
        Assert.Equal(0,r.BankaiBonus(100));
        Assert.Equal(0,r.LegacyFinisherSpirit(true,true));
        Assert.Contains("Hihiō",r.NextForm(j));
        Assert.True(r.Advance(j,allowLegacy:true));
        Assert.True(r.Bankai);
        Assert.True(r.LegacyZabimaru);
        Assert.Equal(ReleaseState.Duration,r.Remaining);
        Assert.Equal(15,r.BankaiBonus(100));
        Assert.Equal(15,r.BankaiBonus(103));
        Assert.Equal(12,r.LegacyFinisherSpirit(true,true));
        Assert.Equal(0,r.LegacyFinisherSpirit(false,true));
        Assert.Equal(0,r.LegacyFinisherSpirit(true,false));
        Assert.False(r.Advance(j));
        Assert.True(j.SelectLegacyZabimaru(false));
        Assert.True(r.LegacyZabimaru); // transient snapshot, no live menu rerender
        r.Tick(ReleaseState.Duration);
        Assert.False(r.Active);
        Assert.False(r.LegacyZabimaru);
        Assert.Equal(0,r.BankaiBonus(100));
        Assert.Equal(0,r.LegacyFinisherSpirit(true,true));
    }

    [Fact]
    public void PartyFallbackPreservesPreferenceAndOrdinaryDamage()
    {
        var j=WithBankai();
        Assert.True(j.SelectLegacyZabimaru(true));
        var r=Shikai();
        Assert.Equal("Bankai",r.NextForm(j,allowLegacy:false));
        Assert.True(r.Advance(j,allowLegacy:false));
        Assert.True(r.Bankai);
        Assert.False(r.LegacyZabimaru);
        Assert.Equal(25,r.BankaiBonus(103));
        Assert.Equal(0,r.LegacyFinisherSpirit(true,true));
        Assert.True(j.LegacyZabimaruSelected);
    }

    [Fact]
    public void AdditivePreferenceRoundTripsAndOldSaveDefaultsToTrue()
    {
        var j=WithBankai();
        Assert.True(j.SelectLegacyZabimaru(true));
        int index=j.SchoolIndex, coins=j.Coins, xp=j.Xp;
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.Equal(index,loaded.SchoolIndex);
            Assert.Equal(coins,loaded.Coins);
            Assert.Equal(xp,loaded.Xp);
            Assert.True(loaded.LegacyZabimaruSelected);
            var old=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(old.Remove("PreferLegacyZabimaru"));
            File.WriteAllText(path,old.ToJsonString());
            loaded=Journey.Load(path);
            Assert.True(loaded.BankaiUnlocked);
            Assert.Equal(index,loaded.SchoolIndex);
            Assert.False(loaded.LegacyZabimaruSelected);
            Assert.True(loaded.LegacyZabimaruUnlocked);
            // A tampered locked profile cannot select the form on load.
            var cadet=Graduate();
            Assert.True(cadet.Save(path));
            var locked=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            locked["PreferLegacyZabimaru"]=true;
            File.WriteAllText(path,locked.ToJsonString());
            loaded=Journey.Load(path);
            Assert.False(loaded.LegacyZabimaruSelected);
            Assert.True(loaded.Save(path));
            Assert.False(JsonNode.Parse(File.ReadAllText(path))!["PreferLegacyZabimaru"]!.GetValue<bool>());
        }
        finally{File.Delete(path);}
    }

    [Fact]
    public void LocalVisualIsDistinctButPacketFormatRemainsCurrent()
    {
        var j=WithBankai();
        var s=j.ActiveSchool!;
        var local=new ReleaseVisual(1,s.Motif,s.Pattern,0,j.SchoolIndex,Bankai:true,LegacyZabimaru:true);
        var ordinary=local with { LegacyZabimaru=false };
        Assert.True(local.IsLegacyZabimaru);
        Assert.NotEqual(ordinary,local);
        foreach(float age in new[]{0f,2f,7f,11.95f})
        {
            Assert.Equal(Manifestation.Bankai,local.At(age));
            Assert.Contains("Hihiō",ReleaseTitles.StageTitle(local,local.At(age)));
            Assert.Equal(ordinary.Flags(age),local.Flags(age));
            var remote=ReleaseVisual.Read(1,local.Flags(age)|4095,out var elapsed);
            Assert.Equal(ordinary,remote);
            Assert.Equal(Manifestation.Bankai,remote.At(elapsed));
            Assert.Contains("Sōō",ReleaseTitles.StageTitle(remote,remote.At(elapsed)));
        }
        Assert.Contains("Hihiō",SchoolSignatureTitles.Name("Spine Whip",11,true,true)!);
        Assert.Contains("Hihiō",SchoolSignatureTitles.Name("Spine Whip",12,true,true)!);
        Assert.Equal(SchoolSignatureTitles.Name("Spine Whip",11,false),
            SchoolSignatureTitles.Name("Spine Whip",11,false,true));
        Assert.Equal(209,SchoolCatalog.Routes.Sum(r=>r.Length));
    }
}

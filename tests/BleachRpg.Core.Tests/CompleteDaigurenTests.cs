using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class CompleteDaigurenTests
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
        Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Rime Crown")));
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
    public void RequiresExistingBankaiAndRimeMasteryAndKeepsDefault()
    {
        var j=Graduate();
        Assert.False(j.RimeCompletionUnlocked);
        Assert.False(j.SelectRimeCompletion(true));
        j=WithBankai(false);
        Assert.False(j.RimeCompletionUnlocked);
        Assert.False(j.SelectRimeCompletion(true));
        var school=j.ActiveSchool!;
        Assert.NotEmpty(j.ProveSchool(school,12,school.Bonus));
        Assert.True(j.RimeCompletionUnlocked);
        Assert.False(j.RimeCompletionSelected);
        var r=Shikai();
        Assert.True(r.Advance(j));
        Assert.False(r.RimeCompletionPath);
        r.Tick(7);
        Assert.False(r.TryCompleteRime());
        Assert.Equal(25,r.BankaiBonus(103));
        Assert.True(j.SelectRimeCompletion(true));
        int n=j.SchoolIndex;
        Assert.True(j.Study(-1));
        Assert.False(j.RimeCompletionSelected);
        Assert.True(j.Study(n));
        Assert.True(j.RimeCompletionSelected);
        Assert.Equal(209,SchoolCatalog.Routes.Sum(route=>route.Length));
    }

    [Fact]
    public void ThreeFlowersAndExplicitVNeverRestartBankai()
    {
        var j=WithBankai();
        Assert.True(j.SelectRimeCompletion(true));
        var r=Shikai();
        Assert.True(r.Advance(j));
        Assert.True(r.RimeCompletionPath);
        Assert.False(r.RimeComplete);
        Assert.Equal(3,r.RimeFlowers);
        Assert.False(r.TryCompleteRime());
        Assert.Equal(12f,r.Remaining);
        r.Tick(2);
        Assert.Equal(2,r.RimeFlowers);
        r.Tick(2);
        Assert.Equal(1,r.RimeFlowers);
        r.Tick(1.875f);
        Assert.False(r.TryCompleteRime());
        Assert.Equal(6.125f,r.Remaining);
        r.Tick(.125f);
        Assert.Equal(0,r.RimeFlowers);
        Assert.True(r.RimeCanComplete);
        Assert.Contains("Complete",r.NextForm(j));
        Assert.False(r.RimeHoldReady);
        Assert.True(r.TryCompleteRime());
        Assert.Equal(6f,r.Remaining);
        Assert.Equal(25,r.BankaiBonus(103));
        Assert.False(r.TryCompleteRime());
        Assert.False(r.Advance(j));
        Assert.False(r.ClaimRimeHold(false));
        Assert.True(r.RimeHoldReady);
        Assert.True(r.ClaimRimeHold(true));
        Assert.False(r.ClaimRimeHold(true));
        Assert.False(r.RimeHoldReady);
        r.Tick(6);
        Assert.False(r.Active);
        Assert.False(r.Bankai);
        Assert.False(r.RimeCompletionPath);
        Assert.False(r.RimeComplete);
        Assert.False(r.RimeHoldReady);
        r.Land(true,false,false,false);
        Assert.True(r.Start());
        Assert.True(r.Advance(j));
        Assert.True(r.RimeCompletionPath);
        Assert.Equal(3,r.RimeFlowers);
    }

    [Fact]
    public void PreferenceAndVisualPacketStayCompatible()
    {
        var j=WithBankai();
        Assert.True(j.SelectRimeCompletion(true));
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            int index=j.SchoolIndex;
            var loaded=Journey.Load(path);
            Assert.Equal(index,loaded.SchoolIndex);
            Assert.True(loaded.RimeCompletionSelected);
            var r=Shikai();
            Assert.Equal("Bankai",r.NextForm(loaded,allowLegacy:false,allowRime:false));
            Assert.True(r.Advance(loaded,allowLegacy:false,allowRime:false));
            Assert.False(r.RimeCompletionPath);
            Assert.True(loaded.RimeCompletionSelected);
            var school=loaded.ActiveSchool!;
            var ordinary=new ReleaseVisual(1,school.Motif,school.Pattern,0,index,Bankai:true);
            var local=ordinary with {RimeCompletionPath=true,RimeComplete=true};
            Assert.True(local.IsRimeComplete);
            Assert.Equal(Manifestation.Bankai,local.At(6));
            Assert.Contains("Complete Bankai",ReleaseTitles.StageTitle(local,local.At(6)));
            Assert.Equal(ordinary.Flags(6),local.Flags(6));
            Assert.Equal(ordinary,ReleaseVisual.Read(1,local.Flags(6),out _));
            var old=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(old.Remove("PreferRimeCompletion"));
            File.WriteAllText(path,old.ToJsonString());
            loaded=Journey.Load(path);
            Assert.True(loaded.RimeCompletionUnlocked);
            Assert.False(loaded.RimeCompletionSelected);
            var cadet=Graduate();
            Assert.True(cadet.Save(path));
            var tampered=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            tampered["PreferRimeCompletion"]=true;
            File.WriteAllText(path,tampered.ToJsonString());
            loaded=Journey.Load(path);
            Assert.False(loaded.RimeCompletionSelected);
            Assert.True(loaded.Save(path));
            Assert.False(JsonNode.Parse(File.ReadAllText(path))!["PreferRimeCompletion"]!.GetValue<bool>());
        }
        finally{File.Delete(path);}
    }
}

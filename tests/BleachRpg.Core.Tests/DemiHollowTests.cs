using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class DemiHollowTests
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

    static ReleaseState Start(Journey j,bool solo=true)
    {
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start(j,allowTwin:solo));
        return r;
    }

    [Fact]
    public void ThirdChoiceUsesExistingProofWithoutChangingOldTwin()
    {
        var j=Graduate();
        Assert.False(j.SelectDemiHollow());
        j=WithBankai(false);
        Assert.False(j.SelectDemiHollow());
        var school=j.ActiveSchool!;
        Assert.NotEmpty(j.ProveSchool(school,12,school.Bonus));
        Assert.False(j.DemiHollowSelected);
        Assert.True(j.SelectTwinZangetsu(true));
        Assert.False(j.DemiHollowSelected);
        var regular=Start(j);
        Assert.False(regular.DemiPath);
        Assert.True(regular.TwinPairReady);
        Assert.False(regular.TryPrimeDemi(true));
        Assert.True(regular.ClaimTwinPair(true));
        Assert.True(j.SelectDemiHollow());
        Assert.True(j.TwinZangetsuSelected);
        Assert.True(j.DemiHollowSelected);
        int index=j.SchoolIndex;
        Assert.True(j.Study(-1));
        Assert.False(j.DemiHollowSelected);
        Assert.True(j.Study(index));
        Assert.True(j.DemiHollowSelected);
        Assert.True(j.SelectTwinZangetsu(false));
        Assert.False(j.DemiHollowSelected);
        var original=Start(j);
        Assert.True(original.Advance(j));
        Assert.Equal(25,original.BankaiBonus(103));
        Assert.Equal(209,SchoolCatalog.Routes.Sum(route=>route.Length));
    }

    [Fact]
    public void CounterPrimeVAndPairAreBoundedToOneTwelveSecondShikai()
    {
        var j=WithBankai();
        Assert.True(j.SelectDemiHollow());
        var r=Start(j);
        Assert.True(r.TrueTwin&&r.DemiPath);
        Assert.False(r.DemiActive||r.Bankai||r.TwinPairReady);
        Assert.False(r.TryInvokeDemi());
        Assert.False(r.TryPrimeDemi(false));
        Assert.False(r.ClaimTwinPair(true));
        r.Tick(2);
        Assert.True(r.TryPrimeDemi(true));
        Assert.False(r.TryPrimeDemi(true));
        Assert.Contains("Demi-Hollow",r.NextForm(j));
        Assert.True(r.TryInvokeDemi());
        Assert.True(r.DemiActive&&r.TrueTwin&&r.TwinPairReady);
        Assert.False(r.Bankai||r.TryInvokeDemi()||r.Advance(j)||r.InvokeBankai(j));
        Assert.Equal(10f,r.Remaining);
        Assert.Equal(0,r.Charge);
        Assert.Equal(0,r.BankaiBonus(100));
        Assert.False(r.ClaimTwinPair(false));
        Assert.True(r.ClaimTwinPair(true));
        Assert.False(r.ClaimTwinPair(true));
        r.Tick(10);
        Assert.False(r.Active||r.TrueTwin||r.DemiPath||r.DemiActive||r.DemiPrimed||r.TwinPairReady);
        r.Land(true,false,false,false);
        Assert.True(r.Start(j));
        Assert.True(r.DemiPath&&!r.DemiActive&&!r.DemiPrimed);
    }

    [Fact]
    public void AdditivePreferenceAndLocalVisualDoNotChangePartyPacket()
    {
        var j=WithBankai();
        Assert.True(j.SelectDemiHollow());
        var school=j.ActiveSchool!;
        int index=j.SchoolIndex;
        var party=Start(j,solo:false);
        Assert.False(party.TrueTwin||party.DemiPath);
        Assert.True(party.Advance(j));
        Assert.True(party.Bankai);
        Assert.True(j.DemiHollowSelected);
        var ordinary=new ReleaseVisual(1,school.Motif,school.Pattern,0,index);
        var local=ordinary with { TrueTwin=true,DemiActive=true };
        Assert.True(local.IsDemiHollow);
        Assert.Equal(Manifestation.Shikai,local.At(5));
        Assert.Contains("Demi-Hollow",ReleaseTitles.StageTitle(local,local.At(5)));
        Assert.Equal(ordinary.Flags(5),local.Flags(5));
        Assert.Equal(ordinary,ReleaseVisual.Read(1,local.Flags(5),out _));
        Assert.Contains("Cero Getsuga",SchoolSignatureTitles.Name("Night Arc",12,false,trueTwin:true,demi:true)!);
        Assert.Contains("Jūjishō",SchoolSignatureTitles.Name("Night Arc",12,false,trueTwin:true)!);
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var loaded=Journey.Load(path);
            Assert.True(loaded.DemiHollowSelected);
            Assert.Equal(index,loaded.SchoolIndex);
            var old=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(old.Remove("PreferDemiHollow"));
            File.WriteAllText(path,old.ToJsonString());
            loaded=Journey.Load(path);
            Assert.True(loaded.TwinZangetsuSelected);
            Assert.False(loaded.DemiHollowSelected);
            var bad=Graduate();
            Assert.True(bad.Save(path));
            var locked=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            locked["PreferTwinZangetsu"]=true;locked["PreferDemiHollow"]=true;
            File.WriteAllText(path,locked.ToJsonString());
            loaded=Journey.Load(path);
            Assert.False(loaded.DemiHollowSelected);
            Assert.True(loaded.Save(path));
            Assert.False(JsonNode.Parse(File.ReadAllText(path))!["PreferDemiHollow"]!.GetValue<bool>());
        }
        finally{File.Delete(path);}
    }

    [Fact]
    public void ReforgedBankaiRequiresActualDemiPairAndRetainsOnlyOrdinaryBankaiBalance()
    {
        var j=WithBankai();
        Assert.True(j.SelectDemiHollow());
        var r=Start(j);
        Assert.False(r.TryInvokeReforgedBankai(j,true));
        Assert.True(r.TryPrimeDemi(true));
        Assert.True(r.TryInvokeDemi());
        Assert.False(r.TryInvokeReforgedBankai(j,true));
        Assert.True(r.ClaimTwinPair(true));
        Assert.False(r.CanInvokeReforgedBankai(j,false));
        Assert.False(r.TryInvokeReforgedBankai(j,false));
        Assert.Contains("Reforged Bankai",r.NextForm(j));
        r.Tick(3);
        Assert.True(r.TryInvokeReforgedBankai(j,true));
        Assert.Equal(ReleaseState.Duration,r.Remaining);
        Assert.True(r.Bankai&&r.ReforgedBankai);
        Assert.False(r.TrueTwin||r.DemiPath||r.DemiActive||r.TwinPairReady||r.ClaimTwinPair(true));
        Assert.Equal(25,r.BankaiBonus(100));
        Assert.Equal(0,r.Charge);
        Assert.False(r.TryInvokeReforgedBankai(j,true));
        Assert.False(r.Advance(j));
        Assert.Empty(r.NextForm(j));
        var s=j.ActiveSchool!;
        var ordinary=new ReleaseVisual(1,s.Motif,s.Pattern,0,j.SchoolIndex,Bankai:true);
        var combined=ordinary with {ReforgedBankai=true};
        Assert.True(combined.IsReforgedBankai);
        Assert.False(combined.IsTrueTwin||combined.IsDemiHollow);
        Assert.Contains("Reforged Bankai",ReleaseTitles.StageTitle(combined,combined.At(0)));
        Assert.Contains("(game)",SchoolSignatureTitles.Name("Night Arc",12,true,reforged:true)!);
        Assert.Equal(ordinary.Flags(3),combined.Flags(3));
        Assert.Equal(ordinary,ReleaseVisual.Read(1,combined.Flags(3),out _));
        r.Tick(ReleaseState.Duration);
        Assert.False(r.ReforgedBankai||r.Bankai||r.Active);
        r.Land(true,false,false,false);
        Assert.True(r.Start(j));
        Assert.True(r.DemiPath&&!r.DemiActive&&!r.ReforgedBankai);
        Assert.True(j.SelectTwinZangetsu(true));
        var twin=Start(j);
        Assert.True(twin.ClaimTwinPair(true));
        Assert.False(twin.CanInvokeReforgedBankai(j));
        Assert.True(j.SelectDemiHollow());
        var party=Start(j,solo:false);
        Assert.False(party.TryInvokeReforgedBankai(j,true));
        Assert.True(party.Advance(j)&&party.Bankai&&!party.ReforgedBankai);
    }

}

using Adventure;
using System;
using Xunit;

public sealed class TwinPathTests
{
    static BellflowerTrial Won(int rank)
    {
        var trial=new BellflowerTrial(rank);
        for(int i=0;i<trial.Goal;i++){trial.Tick(trial.Impact);Assert.True(trial.Answer());}
        return trial;
    }
    static ReleaseState Start(Journey j,bool solo=true)
    {
        var r=new ReleaseState();r.Land(true,false,false,false);
        Assert.True(r.Start(j,solo));
        return r;
    }
    static Journey Graduate()
    {
        var j=Journey.Begin(1);
        Assert.All(j.Schools,s=>Assert.False(j.CanStudy(s)));
        Assert.True(j.AcceptOpening()&&j.FinishOpeningFight()!=""&&j.ReadStory(0,true)!=""&&
            j.EquipTalent(Talent.Edge)&&j.FinishOpeningFight()!="");
        j.OriginHit(0,1,false,false,2);j.OriginHit(1,1,false,false,2);j.OriginHit(0,3,false,false,2);
        Assert.True(j.AcceptBellflower(Won(1))&&j.DemonstrateShikai(Start(j))&&j.CrossOpening()!=""&&j.ReadStory(1)!="");
        var field=Start(j);
        Assert.False(j.RecordShikaiHit(1,false,false,field));
        Assert.True(j.BeginBankaiQuest()&&j.AcceptBellflower(Won(2)));
        Assert.True(j.RecordShikaiHit(2,false,false,field));
        Assert.False(j.RecordShikaiHit(2,false,false,field));
        Assert.True(j.RecordShikaiHit(0,false,true,field));
        Assert.True(j.RecordShikaiHit(1,false,false,field));
        Assert.False(j.CompleteBankai(Won(3)));
        return j;
    }
    static void Clear(Journey j)
    {
        int realm=j.Cleared;
        Assert.True(j.CanTravel(realm));j.Travel(realm);j.Investigate();
        for(int n=0;n<j.Goal;n++)j.Defeat();
        Assert.True(j.BossReady);j.Defeat(true);Assert.Equal(realm+1,j.Cleared);
        if(realm==0)Assert.NotEmpty(j.ReadStory(2));
    }
    static Journey Earn()
    {
        var j=Graduate();Clear(j);Clear(j);
        Assert.True(j.CompleteBankai(Won(3)));
        return j;
    }
    static void Catalog(Journey j,bool pact)
    {
        Assert.Equal(69,j.Schools.Length);
        for(int i=0;i<j.Schools.Length;i++)
        {
            var s=j.Schools[i];
            bool available=j.Cleared>=s.Gate;
            Assert.Equal(available,j.GoalPlan(s).Ready);
            Assert.Equal(available,j.CanStudy(s));
            Assert.Contains(i,j.FindSchools(s.Title,null,false));
            if(s.AdvancedTitle is string title)Assert.Contains(i,j.FindSchools(title,null,false));
            Assert.Equal(available,j.Study(i));
            if(!available)continue;
            Assert.False(j.Proven(s));
            var v=new ReleaseVisual(1,s.Motif,s.Pattern,0,i);
            var r=Start(j);
            Assert.EndsWith(" · "+s.Title,ReleaseTitles.StageTitle(v,v.At(0)));
            Assert.Equal(pact,r.Advance(j));
            Assert.Equal(pact,r.Bankai);
            if(pact)
            {
                v=v with {Bankai=r.Bankai};
                Assert.EndsWith(" · "+(s.AdvancedTitle??s.Title),ReleaseTitles.StageTitle(v,v.At(0)));
                Assert.False(r.Advance(j));
            }
        }
    }
    [Fact] public void SharedPactIsSeparateFromAllSchoolGates()
    {
        var j=Graduate();
        Catalog(j,false);Clear(j);Catalog(j,false);Clear(j);Catalog(j,false);
        Assert.False(j.CompleteBankai(Won(2)));
        Assert.True(j.CompleteBankai(Won(3)));
        Assert.False(j.CompleteBankai(Won(3)));
        Catalog(j,true);Clear(j);Catalog(j,true);
    }
    static void Equip(Journey j,string key)=>Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name==key)));
    static void Master(Journey j)
    {
        var s=j.ActiveSchool!;
        var seq=new SchoolSequence();var target=new object();
        var hit=new SchoolCast(0,3,false,false,1,1,80,j.Stats);
        Assert.Equal(0,seq.Cast(s,11,target,hit));
        if(s.Pattern==Pattern.Weave)
        {
            Assert.False(seq.Qualifies(s,target,hit));
            seq.Contact(target,false,true);
            Assert.False(seq.Qualifies(s,target,hit with {Time=5}));
        }
        int bonus=seq.Cast(s,12,target,hit with {Time=.8f,Air=s.Pattern==Pattern.Pursuit});
        Assert.Equal(s.Bonus,bonus);
        Assert.NotEmpty(j.ProveSchool(s,12,bonus));
        var before=(j.Level,j.Xp,j.Coins);
        Assert.Empty(j.ProveSchool(s,12,bonus));
        Assert.Equal(before,(j.Level,j.Xp,j.Coins));
    }
    [Fact] public void TwinDemiAndReforgedReadTheActualClock()
    {
        var j=Earn();Equip(j,"Night Arc");
        Assert.False(j.SelectTwinZangetsu(true));Assert.False(j.SelectDemiHollow());
        Master(j);
        Assert.True(j.SelectTwinZangetsu(true));
        var twin=Start(j);
        Assert.False(twin.Advance(j));Assert.False(twin.TryPrimeDemi(true));
        Assert.Contains("no second V",j.FieldReleasePath(twin,true));
        twin.Tick(12);Assert.True(j.SelectDemiHollow());
        var party=Start(j,false);
        Assert.Equal(j.ReleasePath,j.FieldReleasePath(party,false));
        Assert.Equal(j.ReleasePath,j.FieldReleasePath(party,true));
        Assert.True(party.Advance(j));
        var r=Start(j);
        Assert.Contains("same foe",j.FieldReleasePath(r,true));
        Assert.False(r.TryPrimeDemi(false));Assert.False(r.TryInvokeDemi());
        Assert.True(r.TryPrimeDemi(true));Assert.False(r.ClaimTwinPair(true));
        Assert.Contains("Awaken Demi",j.FieldReleasePath(r,true));
        r.Tick(2);Assert.True(r.TryInvokeDemi());Assert.Equal(10f,r.Remaining);
        Assert.Contains("core art",j.FieldReleasePath(r,true));
        Assert.False(r.ClaimTwinPair(false));Assert.False(r.TryInvokeReforgedBankai(j,true));
        Assert.True(r.ClaimTwinPair(true));Assert.False(r.ClaimTwinPair(true));
        Assert.Contains("Invoke Reforged",j.FieldReleasePath(r,true));
        Assert.False(r.TryInvokeReforgedBankai(j,false));
        Assert.True(r.TryInvokeReforgedBankai(j,true));
        Assert.Contains("Reforged Bankai active",j.FieldReleasePath(r,true));
        r.Tick(12);
        Assert.False(r.TryInvokeReforgedBankai(j,true));
        Assert.Contains("Charge",j.FieldReleasePath(r,true));
        int opener=Array.IndexOf(j.EquippedSkills(),11);
        Assert.True(j.BindSkill(opener,0));Assert.Contains("bind the opener",j.FieldReleasePath(r,true));
        Assert.True(j.BindSkill(9,11));Assert.Contains("same foe",j.FieldReleasePath(r,true));
        Assert.True(j.SelectTwinZangetsu(false));
        Assert.Equal(j.ReleasePath,j.FieldReleasePath(r,true));
    }
    [Fact] public void OtherSoloVariantsKeepOrdinarySecondV()
    {
        var j=Earn();Equip(j,"Spine Whip");
        Assert.False(j.SelectLegacyZabimaru(true));Master(j);Assert.True(j.SelectLegacyZabimaru(true));
        var r=Start(j);Assert.Equal(j.ReleasePath,j.FieldReleasePath(r,true));Assert.True(r.Advance(j)&&r.LegacyZabimaru);
        r.Tick(12);Equip(j,"Rime Crown");
        Assert.False(j.SelectRimeCompletion(true));Master(j);Assert.True(j.SelectRimeCompletion(true));
        r=Start(j);Assert.Equal(j.ReleasePath,j.FieldReleasePath(r,true));Assert.True(r.Advance(j)&&r.RimeCompletionPath);
        Assert.False(r.TryCompleteRime());r.Tick(6);Assert.True(r.TryCompleteRime());Assert.Equal(6f,r.Remaining);
    }
}

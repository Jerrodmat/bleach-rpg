using Adventure;
using System.Text.Json.Nodes;
using Xunit;

[CollectionDefinition("Oath role switches",DisableParallelization=true)]
public sealed class OathRoleCollection { }

[Collection("Oath role switches")]
public sealed class OathRoleTests : IDisposable
{
    readonly bool roles=OathRole.Enabled,folios=TrainingFolioBook.Enabled;
    public OathRoleTests()=>OathRole.Enabled=true;
    public void Dispose(){OathRole.Enabled=roles;TrainingFolioBook.Enabled=folios;}

    static Journey Reload(Journey? j=null,Action<JsonObject>? edit=null)
    {
        string path=Path.GetTempFileName();
        try
        {
            if(j==null)File.WriteAllText(path,"""{"Route":4,"Realm":0,"Cleared":2,"Awakened":true,"Training":3,"Level":10,"OriginStep":3,"Pages":5,"ChosenTalent":1,"Coins":17,"HomeRenown":1,"LanternRenown":3}""");
            else Assert.True(j.Save(path));
            if(edit!=null)
            {
                var data=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                edit(data);File.WriteAllText(path,data.ToJsonString());
            }
            var loaded=Journey.Load(path);Assert.Equal(4,loaded.Route);return loaded;
        }
        finally{File.Delete(path);}
    }

    static FactionOathRun EarnOath(Journey j,Banner side)
    {
        Assert.True(j.JoinFaction(side));
        Assert.True(j.CanStartFactionOath(side));
        var run=new FactionOathRun(side,j.Route,j.Realm);
        foreach(bool second in new[]{false,true})
        {
            run.ResolveWave(second,true);
            Assert.True(run.Contact(second,side==Banner.Home?0:1,false,false,false,2,true,7));
        }
        int coins=j.Coins,renown=j.Reputation(side);
        j.WinRaid();
        Assert.NotEmpty(j.ClaimFactionOath(run));
        Assert.Equal(renown+1,j.Reputation(side));
        Assert.Equal(coins+(j.RaidWins==1?30:8),j.Coins);
        Assert.Empty(j.ClaimFactionOath(run));
        Assert.False(j.CanStartFactionOath(side));
        return run;
    }

    static Journey Learned()
    {
        var j=Reload();
        foreach(var role in new[]{OathRole.Home,OathRole.Lantern})
        {
            Assert.False(j.EquipTalent(role.Id));
            for(int i=1;i<Journey.ArtMastered;i++)Assert.True(j.RecordArt(role.Art));
            var run=EarnOath(j,role.Side);
            Assert.False(j.EquipTalent(role.Id)); // 14 is not mastery
            j=Reload(j);
            var before=(j.Xp,j.Level,j.Coins,j.RaidWins,j.Reputation(role.Side));
            Assert.Empty(j.ClaimFactionOath(run));
            Assert.True(j.RecordArt(role.Art));
            Assert.False(j.RecordArt(role.Art));
            Assert.True(j.HasTalent(role.Id));Assert.Equal(Talent.Resolve,j.ActiveTalent);
            Assert.Equal(before,(j.Xp,j.Level,j.Coins,j.RaidWins,j.Reputation(role.Side)));
        }
        return j;
    }

    [Fact]
    public void ExistingProofAndMasteryOnly_NoNewReceiptOrDuplicatePayout()
    {
        var j=Learned();Assert.Equal(55,j.Coins);
        Assert.True(j.JoinFaction(Banner.None));
        Assert.True(j.BindSkill(9,2));
        Assert.Contains("Press 0",OathRole.Home.Guide(j));
        Assert.True(j.EquipTalent(Talent.Vanguard)&&j.StoreBattleSet(0));
        Assert.True(j.BindSkill(9,0));
        Assert.Contains("Bind",OathRole.Home.Guide(j));
        Assert.True(j.EquipTalent(Talent.Lampkeeper)&&j.StoreBattleSet(1));
        var before=(j.Coins,j.Xp,j.Level,j.RaidWins,j.Reputation(Banner.Home),j.Reputation(Banner.Lantern));
        OathRole.Enabled=false;
        j=Reload(j);
        Assert.Equal(Talent.None,j.ActiveTalent);
        Assert.False(j.EquipTalent(Talent.Lampkeeper));
        Assert.NotNull(j.SavedBattleSet(0));Assert.NotNull(j.SavedBattleSet(1));
        Assert.False(j.EquipBattleSet(0,true));Assert.False(j.EquipBattleSet(1,false));
        j=Reload(j); // an actual save and load with the option off
        OathRole.Enabled=true;j=Reload(j);
        Assert.Equal(Talent.Lampkeeper,j.ActiveTalent);
        Assert.True(j.EquipBattleSet(0,false));
        Assert.Equal(Talent.Vanguard,j.ActiveTalent);Assert.Equal("0",j.KeyForArt(2));
        Assert.True(j.EquipBattleSet(1,true));
        Assert.Equal(Talent.Lampkeeper,j.ActiveTalent);Assert.Equal("Equip via F1",j.KeyForArt(2));
        Assert.Equal(before,(j.Coins,j.Xp,j.Level,j.RaidWins,j.Reputation(Banner.Home),j.Reputation(Banner.Lantern)));
    }

    [Fact]
    public void InvalidOrWrongSideProofAndMalformedCastsFailClosed()
    {
        var j=Learned();
        Assert.True(j.EquipTalent(Talent.Vanguard)&&j.StoreBattleSet(0));
        foreach(int invalid in new[]{-1,64,0,8,4}) // 8 Lantern only, 4 uncleared third realm
        {
            var copy=Reload(j,data=>data["FactionOathReceipts"]=invalid);
            Assert.Equal(Talent.None,copy.ActiveTalent);Assert.Null(copy.SavedBattleSet(0));
            Assert.False(copy.EquipTalent(Talent.Vanguard));
        }
        var bad=Reload(j,data=>data["Casts"]=JsonNode.Parse("[15,16,0,0]"));
        Assert.Null(bad.SavedBattleSet(0));
        Assert.False(bad.HasTalent(Talent.Vanguard));Assert.True(bad.HasTalent(Talent.Lampkeeper));
        var low=Reload(j,data=>data["Level"]=5);
        Assert.False(low.HasTalent(Talent.Vanguard));Assert.True(low.HasTalent(Talent.Lampkeeper));
    }

    [Fact]
    public void ConfirmedLinkedSweepAndWardedShotShareTheExistingClock()
    {
        var j=Learned();var tracker=new PassiveTracker();
        var sweep=new ReleaseHit(2,1,false,false,true,3,false);
        var shot=new ReleaseHit(1,0,false,false,false,8,true);
        var paid=new OathRoleContact(10,12);
        Assert.True(j.EquipTalent(Talent.Vanguard));
        Assert.Equal(default,tracker.Trigger(j,1,sweep,true)); // pre-defense contact
        Assert.Equal(default,tracker.Trigger(j,1,sweep,false,role:paid));
        Assert.Equal(default,tracker.Trigger(j,float.NaN,sweep,true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,1,sweep with{Linked=false},true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,1,sweep with{Slot=14},true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,1,sweep with{Range=float.NaN},true,role:paid));
        foreach(var miss in new OathRoleContact[]{new(0,10),new(-1,12),new(9,0),new(9,float.PositiveInfinity)})
            Assert.Equal(default,tracker.Trigger(j,1,sweep,true,role:miss));
        Assert.Equal(new Journey.ArtPerk(Slot:4,Seconds:2.5f),tracker.Trigger(j,1,sweep,true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,1,sweep,true,role:paid));
        Assert.True(j.EquipTalent(Talent.Lampkeeper));
        Assert.Equal(default,tracker.Trigger(j,5.99f,shot,true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,6,shot with{Guarded=false},true,role:paid));
        Assert.Equal(default,tracker.Trigger(j,6,shot with{Range=7.999f},true,role:paid));
        Assert.Equal(new Journey.ArtPerk(Slot:3,Seconds:3),tracker.Trigger(j,6,shot,true,role:paid));
        Assert.True(j.EquipTalent(Talent.Resolve));
        var finisher=new ReleaseHit(0,3,false,false,false,2,false);
        Assert.Equal(default,tracker.Trigger(j,10,finisher,true));
        Assert.Equal(default,tracker.Trigger(j,11,finisher,true,role:paid));
        Assert.Equal(new Journey.ArtPerk(Spirit:6),tracker.Trigger(j,11,finisher,true));
        Assert.True(j.EquipTalent(Talent.Lampkeeper));
        Assert.Equal(new Journey.ArtPerk(Slot:3,Seconds:.2f),tracker.Trigger(j,16,shot,true,role:new OathRoleContact(1,.2f)));
        j.StartTestRun();Assert.Equal(default,tracker.Trigger(j,21,shot,true,role:paid));
    }

    [Fact]
    public void EarnedRoleTracksItsOwnRenownThroughLossAndUnpledging()
    {
        var j=Learned();var tracker=new PassiveTracker();
        var shot=new ReleaseHit(1,0,false,false,false,9,true);
        Assert.True(j.EquipTalent(Talent.Lampkeeper));
        for(int i=0;i<Journey.PatrolGoal;i++)Assert.True(j.PatrolKill());
        Assert.NotEmpty(j.AdvanceRift(Journey.RiftDuration));
        Assert.Equal(3,j.Reputation(Banner.Lantern));Assert.True(j.JoinFaction(Banner.None));
        j=Reload(j);Assert.Equal(Talent.Lampkeeper,j.ActiveTalent);
        Assert.Equal(new Journey.ArtPerk(Slot:3,Seconds:2.5f),
            tracker.Trigger(j,1,shot,true,role:new OathRoleContact(2,7)));
    }

    [Theory]
    [InlineData(false,false,13)]
    [InlineData(false,true,16)]
    [InlineData(true,false,15)]
    [InlineData(true,true,18)]
    public void PassiveGridUsesStableIdsWhenEitherFlagIsOff(bool roleOn,bool folioOn,int count)
    {
        OathRole.Enabled=roleOn;TrainingFolioBook.Enabled=folioOn;
        var ids=OathRole.VisiblePassives();
        Assert.Equal(count,ids.Length);
        Assert.Equal(Enumerable.Range(0,13),ids.Take(13));
        Assert.Equal(roleOn,ids.Contains(16));Assert.Equal(roleOn,ids.Contains(17));
        foreach(var folio in TrainingFolioBook.Offers)Assert.Equal(folioOn,ids.Contains((int)folio));
    }
}

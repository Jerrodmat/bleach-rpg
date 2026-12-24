using Adventure;
using System.Numerics;
using Xunit;

// Integration-only. References RPG-11, 12 and 13 together. No legacy flags,
// editor saves, level injection or test-mode cheats. Drives domain entry points.
// Live contact, walking and menu visibility have separate native fixtures.
public sealed class FieldJourneyIsolationTests
{
    static Journey Arrive(int route)
    {
        var j=Journey.Begin(route);
        Assert.True(j.AcceptOpening());
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.ReadStory(0,route==5));
        if(route==5)
        {
            Assert.NotEmpty(j.OriginHit(1,1,false,false,3));
            Assert.NotEmpty(j.OriginHit(2,1,false,false,3));
            Assert.NotEmpty(j.OriginHit(0,1,true,false,3));
        }
        Assert.NotEmpty(j.FinishOpeningFight());
        Assert.NotEmpty(j.CrossOpening());
        Assert.NotEmpty(j.ReadStory(1));
        if(route==2)
        {
            Assert.NotEmpty(j.OriginHit(1,1,false,false,10));
            Assert.NotEmpty(j.OriginHit(0,2,true,false,3));
            Assert.NotEmpty(j.OriginHit(2,3,false,false,3));
        }
        Assert.True(j.OriginComplete);
        Assert.False(j.CanFoldSky||j.KilnAvailable||j.CanStudyTempleDrum);
        return j;
    }

    static ReleaseState Release(Journey j)
    {
        Assert.True(j.ReleaseUnlocked);
        var r=new ReleaseState();
        r.Land(true,false,false,false);
        Assert.True(r.Start(j));
        return r;
    }

    static void Guardian(Journey j,int realm)
    {
        Assert.Equal(realm,j.Cleared);
        j.Travel(realm);Assert.Equal(realm,j.Realm);
        j.Investigate();
        for(int n=0;n<j.Goal;n++)j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
        Assert.Equal(realm+1,j.Cleared);
    }

    static void Chart(Journey j,bool second)
    {
        var chart=new StarChart(second);
        for(int n=0;n<chart.Goal;n++)
        {
            for(int k=0;k<300&&!chart.Aligned;k++)chart.Tick(1f/60);
            Assert.True(chart.Fire());
        }
        Assert.True(j.FinishSurvey(chart));
        Assert.False(j.FinishSurvey(chart));
    }

    static void CompleteSkyPrerequisites(Journey j,Schrift choice)
    {
        Assert.True(j.BeginSurvey());
        var r=Release(j);
        Assert.True(j.RecordSurveyHit(1,false,10,r));
        Assert.True(j.RecordSurveyHit(2,false,4,r));
        for(int k=0;k<SchriftBook.Goal;k++)j.RecordSchriftHit(2,false,4);
        Guardian(j,0);
        Chart(j,false);
        Assert.True(j.BeginSurvey());
        j.Travel(1);r=Release(j);
        Assert.True(r.Advance(j));
        Assert.True(j.RecordSurveyHit(0,true,4,r));
        Guardian(j,1);
        j.Travel(2);r=Release(j);
        Assert.True(r.Advance(j));
        Assert.True(j.RecordSurveyHit(1,false,12,r));
        for(int k=0;k<SchriftBook.Goal;k++)j.RecordSchriftHit(1,false,12);
        Chart(j,true);
        Assert.True(j.VollstandigUnlocked&&j.EquipSchrift(choice));
        Assert.False(j.CanFoldSky);
        Guardian(j,2);
        Assert.True(j.CanFoldSky);
        Assert.True(j.EquipSchrift(Schrift.Anchor));
        Assert.False(j.CanFoldSky);
        Assert.True(j.EquipSchrift(choice));
    }

    static void CompleteKilnPrerequisites(Journey j)
    {
        Assert.True(j.BeginArrancarQuest());
        Assert.True(j.RecordArrancarHit(1,false,false,false,8,new()));
        Assert.True(j.RecordArrancarHit(0,false,true,false,2,new()));
        Assert.True(j.ClaimArrancarQuest());
        Assert.True(j.BeginArrancarQuest());
        foreach(var (aspect,slot) in new[]{(ArrancarAspect.Toro,2),(ArrancarAspect.Escorpion,1),(ArrancarAspect.Halcon,0)})
        {
            Assert.True(j.EquipAspect(aspect));
            Assert.True(j.RecordArrancarHit(slot,slot==0,false,false,2,Release(j)));
        }
        Guardian(j,0);Guardian(j,1);j.Travel(2);
        Assert.False(j.ClaimArrancarQuest());
        Assert.False(j.KilnAvailable);
        Guardian(j,2);
        Assert.True(j.ClaimArrancarQuest());
        Assert.True(j.SegundaEtapa);
        Assert.False(j.KilnAvailable);
    }

    static void Repair(Journey j,int origin)
    {
        var site=Settlement.All.Single(s=>s.Origin==origin);
        Assert.Equal(site.Realm,j.Realm);
        Assert.True(j.RestorePost(site,site.Correct));
        Assert.False(j.RestorePost(site,site.Correct));
    }

    // Synthetic contact samples for the domain state machine. Each leg lasts
    // 3 seconds, so the last contact follows the stock 5-second rain cooldown.
    static void Fold(Journey j,ReleaseState r,Journey other,int hz)
    {
        var proof=new FoldedSkyRun(j,r);
        ulong frame=0;float clock=0,dt=1f/hz;
        Vector2 Position()=>new(0,proof.NextArt==1?15:4);
        Vector2 point=Position();
        for(int i=0;i<3;i++)
        {
            if(i!=0)
            {
                Vector2 start=point,end=Position();
                for(int k=1;k<=3*hz;k++)
                {
                    var next=Vector2.Lerp(start,end,k/(3f*hz));
                    clock+=dt;r.Tick(dt);
                    Assert.True(proof.Observe(next,next-point,clock,dt,++frame));
                    point=next;
                }
            }
            Assert.True(proof.Land(j,r,proof.NextArt,point.Length(),point,clock,frame));
        }
        Assert.True(proof.Complete);
        Assert.False(other.InkFoldedSky(proof));
        Assert.True(j.InkFoldedSky(proof));
        Assert.False(j.InkFoldedSky(proof));
    }

    [Theory]
    [InlineData(Schrift.Horizon,true)]
    [InlineData(Schrift.Tithe,false)]
    public void OneArchiveSeparatesBothFormsAndChiyosSharedArt(Schrift letter,bool teachQuincy)
    {
        var folder=Directory.CreateTempSubdirectory("field-journeys-");
        try
        {
            var q=Arrive(2);var a=Arrive(5);
            CompleteSkyPrerequisites(q,letter);
            CompleteKilnPrerequisites(a);
            var db=new CharacterArchive<string>(folder.FullName,x=>x);
            foreach(var j in new[]{q,a})
            {
                Repair(j,5);
                Assert.Equal(j==a,j.KilnAvailable);
                Assert.Equal(j==q,j.CanFoldSky);
                Assert.False(j.BeginKiln(Release(j)));
                j.Travel(0);Assert.True(j.DiscoverRoost(0)&&j.DiscoverRoost(1));
                j.Travel(1);Assert.True(j.DiscoverRoost(2));
                Assert.False(j.CanStudyTempleDrum);
                Repair(j,1);
                Assert.True(j.CanStudyTempleDrum);
                Assert.False(j.KilnAvailable);
                Assert.True(j.HasCompanion(2));
                Assert.False(j.LearnedSkill(8));
                Assert.DoesNotContain(0,j.EquippedSkills());
            }
            // Same displayed name, different paths. Keep the unchosen file byte-for-byte.
            var learner=teachQuincy?q:a;
            var other=teachQuincy?a:q;
            var path=db.Create(learner,"Twin")!;
            var peer=db.Create(other,"Twin")!;
            Assert.NotNull(path);Assert.NotNull(peer);Assert.NotEqual(path,peer);
            var baseline=File.ReadAllBytes(peer);
            var cost=(learner.Coins,learner.Level,learner.Xp,learner.Companion,learner.PackedSupply);
            var skills=learner.EquippedSkills();
            Assert.True(learner.DiscoverRoost(3));
            Assert.False(learner.DiscoverRoost(3));
            Assert.True(learner.LearnedSkill(8));
            Assert.False(learner.CanStudyTempleDrum);
            Assert.Equal(skills,learner.EquippedSkills());
            Assert.True(learner.BindSkill(9,8));
            Assert.True(db.Write(path,learner,"Twin"));
            var slots=db.List(()=>"Legacy");
            Assert.Equal(2,slots.Count);Assert.Equal(0,db.Unreadable);
            var learned=slots.Single(x=>x.Path==path).Journey;
            var unlearned=slots.Single(x=>x.Path==peer).Journey;
            Assert.Equal(learner.Route,learned.Route);Assert.Equal(other.Route,unlearned.Route);
            Assert.Equal("0",learned.KeyForArt(8));
            Assert.True(unlearned.CanStudyTempleDrum&&!unlearned.LearnedSkill(8));
            Assert.Equal(cost,(learned.Coins,learned.Level,learned.Xp,learned.Companion,learned.PackedSupply));
            Assert.Equal(baseline,File.ReadAllBytes(peer));
            foreach(var slot in slots)
            {
                var j=slot.Journey;
                j.Travel(2);
                Assert.False(j.CanStudyTempleDrum);
                Assert.Equal(j.Route==2,j.CanFoldSky);
                Assert.Equal(j.Route==5,j.KilnAvailable);
                var before=(j.Level,j.Xp,j.Coins,j.PackedSupply,j.Cleared,j.Companion);
                var bar=j.EquippedSkills();
                var r=Release(j);
                Assert.True(r.Advance(j));
                if(j.Route==2)
                {
                    Assert.True(r.Advance(j)&&r.Vollstandig);
                    Assert.Equal(letter,j.CurrentSchrift);
                    Assert.False(j.BeginKiln(r));
                    Fold(j,r,slots.Single(s=>s.Path!=slot.Path).Journey,teachQuincy?60:120);
                    Assert.Equal(letter,j.FoldedSky);
                    Assert.True(j.EquipSchrift(letter==Schrift.Horizon?Schrift.Tithe:Schrift.Horizon));
                    Assert.Equal(letter,j.FoldedSky);
                }
                else
                {
                    Assert.True(r.Segunda&&j.BeginKiln(r));
                    Assert.False(j.BeginKiln(r));
                }
                Assert.Equal(before,(j.Level,j.Xp,j.Coins,j.PackedSupply,j.Cleared,j.Companion));
                Assert.Equal(bar,j.EquippedSkills());
                Assert.True(db.Write(slot.Path,j,slot.Wardrobe));
            }
            var middle=db.List(()=>"Legacy");
            Assert.Equal(2,middle.Count);Assert.Equal(0,db.Unreadable);
            var potter=middle.Single(s=>s.Journey.Route==5);
            var bow=middle.Single(s=>s.Journey.Route==2);
            var snapshot=File.ReadAllBytes(bow.Path);
            var pot=potter.Journey;
            var oldBudget=(pot.Coins,pot.Level,pot.Xp,pot.PackedSupply,pot.Cleared);
            Assert.Equal(KilnStage.Impression,pot.Kiln);
            Assert.True(pot.PressKilnSeal());
            Assert.False(pot.ReadKilnSeal(false));
            Assert.True(pot.ReadKilnSeal(true));
            var choice=teachQuincy?KilnStage.Workshop:KilnStage.Beacon;
            Assert.True(pot.FireKiln(choice));
            Assert.Equal(oldBudget,(pot.Coins,pot.Level,pot.Xp,pot.PackedSupply,pot.Cleared));
            Assert.True(db.Write(potter.Path,pot,potter.Wardrobe));
            Assert.Equal(snapshot,File.ReadAllBytes(bow.Path));
            var final=db.List(()=>"Legacy");
            Assert.Equal(2,final.Count);Assert.Equal(0,db.Unreadable);
            foreach(var slot in final)
            {
                var j=slot.Journey;
                Assert.Equal(slot.Path==path,j.LearnedSkill(8));
                Assert.Equal(j.Route==5?choice:KilnStage.Offered,j.Kiln);
                Assert.Equal(j.Route==2?letter:Schrift.None,j.FoldedSky);
                Assert.False(j.FireKiln(KilnStage.Workshop));
                Assert.False(j.FireKiln(KilnStage.Beacon));
                if(j.Route==5)Assert.Equal(oldBudget,(j.Coins,j.Level,j.Xp,j.PackedSupply,j.Cleared));
                else Assert.NotEqual(j.CurrentSchrift,j.FoldedSky);
            }
        }
        finally{folder.Delete(true);}
    }
}

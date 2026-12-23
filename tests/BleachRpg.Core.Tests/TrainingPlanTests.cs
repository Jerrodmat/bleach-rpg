using Adventure;
using Xunit;

public class TrainingPlanTests
{
    static Journey Saved(int level, string extra = "")
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, $$"""{"Route":1,"Level":{{level}},"Awakened":true,"Training":3,"Progress":[0,0,0]{{extra}}}""");
            var j = Journey.Load(path);
            Assert.Equal(level,j.Level);
            return j;
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(7,0)]
    [InlineData(8,1)]
    [InlineData(9,1)]
    [InlineData(22,8)]
    [InlineData(40,17)]
    [InlineData(46,20)]
    [InlineData(86,40)]
    [InlineData(100,47)]
    public void LegacyJourneyDerivesUnspentBudget(int level,int expected)
    {
        var j = Saved(level);
        Assert.Equal(expected,j.TrainingAvailable);
        Assert.Equal(expected,j.TrainingBudget);
        Assert.Equal(6,j.Focus);
    }

    [Fact]
    public void PlansValidateBothDraftsBeforeChangingEither()
    {
        var j = Saved(40);
        var a = new TrainingPlan(new(14,0,3,0),TrainingSignature.Breaker);
        var b = new TrainingPlan(new(0,0,17,0),TrainingSignature.Shelter);
        Assert.True(j.EquipPlans(new(3,0,0,3),new(0,3,3,0),false,a,b));
        Assert.Equal(0,j.TrainingAvailable);
        Assert.False(j.EquipPlans(default,default,true,a,b with {Points=new(0,0,18,0)}));
        Assert.False(j.EquipPlans(default,default,true,a,b with {Signature=TrainingSignature.Flow}));
        Assert.False(j.EquipPlans(default,default,true,a,b with {Signature=(TrainingSignature)99}));
        Assert.False(j.EquipPlans(default,default,true,a,b with {Signature=TrainingSignature.Shatter}));
        Assert.Equal(a,j.ActivePlan);
        Assert.Equal(b,j.TrainingB);
        Assert.Equal(3,j.ActiveBuild.Zanjutsu);
        Assert.Equal(TrainingSignature.None,a.Adjust(Discipline.Zanjutsu,-7,17).Signature);
        Assert.Equal(TrainingSignature.Breaker,a.Adjust(Discipline.Zanjutsu,-6,17).Signature);
    }

    [Fact]
    public void DamageDiminishesAndUsesOneBucketPerHit()
    {
        var j = Saved(100);
        Assert.False(j.EquipPlans(default,default,false,new(new(21,0,0,0)),default));
        Assert.False(j.EquipPlans(default,default,false,new(new(20,20,8,0)),default));
        Assert.True(j.EquipPlans(new(3,0,3,0),default,false,new(new(20,7,20,0)),default));
        Assert.Equal(30,j.Stats.TrainingBonus(Discipline.Zanjutsu));
        Assert.Equal(14,j.Stats.TrainingBonus(Discipline.Hoho));
        Assert.Equal(0,j.Stats.TrainingBonus(Discipline.Arts));
        Assert.Equal(39,j.Stats.CounterHeal);
        Assert.Equal(157,j.Stats.WardHeal);
        Assert.Equal(1540,j.MaxHp);
        var stats = new TrainingStats(new(3,0,0,3),new(5,5,5,5),new(20,10,0,11));
        Assert.Equal(158,stats.Damage(100,Discipline.Zanjutsu));
        Assert.Equal(130,stats.Damage(100,Discipline.Hoho));
        Assert.Equal(110,stats.Damage(100,Discipline.Hakuda));
        Assert.Equal(149,stats.Damage(100,Discipline.Arts));
    }

    [Fact]
    public void CoreWardLessonUsesEffectiveLevelAndOriginalDuration()
    {
        var j=Saved(100, ""","Cleared":3""");
        Assert.Equal(157,j.Stats.WardHeal);
        Assert.Contains("Restore up to 157 HP",j.CoreWardLesson);
        Assert.Contains("for 5 s",j.CoreWardLesson);
        for(int form=1;form<=5;form++)Assert.Equal(form==5?8:5,Journey.CoreWardDuration(form));
        j.SyncContract(8);
        Assert.Equal(40,j.Stats.WardHeal);
        Assert.Contains("Restore up to 40 HP",j.CoreWardLesson);
        Assert.Contains("for 5 s",j.CoreWardLesson);
        j.SyncContract(0);
        Assert.Contains("Restore up to 157 HP",j.CoreWardLesson);
        var mask=Journey.Begin(5);
        Assert.Contains("Restore up to 40 HP",mask.CoreWardLesson);
        Assert.Contains("for 8 s",mask.CoreWardLesson);
    }

    [Fact]
    public void PlannerBreakpointMatchesInGameRoundingAndDoesNotAffectDuels()
    {
        var j = Saved(40, ""","Uses":[50,50,50,50]""");
        Assert.True(j.Equip(new(3,0,0,3),default,false));
        int before = DuelImpact.Force(j,Discipline.Zanjutsu);
        for (int n = 0; n <= 4; n++)
        {
            Assert.True(j.EquipPlans(j.BuildA,default,false,new(new(17-n,0,n,0)),default));
            var flow = new CombatFlow();
            int hits = 0, hp = 2670;
            float time = 0;
            while (hp > 0)
            {
                var strike = flow.Strike(time,1);
                hp -= j.Stats.Damage(Balance.Basic(j.Power,1,flow,strike.PowerPercent),Discipline.Zanjutsu);
                hits++;
                time += strike.Recovery;
            }
            Assert.Equal(n == 4 ? 12 : 11,hits);
            var preview = TrainingPlan.Preview(j.Stats,2670,j.Power,j.Route);
            Assert.Equal(hits,preview.Hits);
            if(n<=3) Assert.Equal(3-n,preview.Spare);
            Assert.Equal(before,DuelImpact.Force(j,Discipline.Zanjutsu));
            if (n == 3) Assert.Equal(626,j.MaxHp);
        }
    }

    [Theory]
    [InlineData(Discipline.Zanjutsu)]
    [InlineData(Discipline.Hoho)]
    [InlineData(Discipline.Hakuda)]
    [InlineData(Discipline.Arts)]
    public void LateTrialsRequireLiveActionsAndPersistAcrossRefunds(Discipline d)
    {
        var j = Saved(60);
        var early = Saved(59);
        var points = default(Build).Adjust(d,8,27,TrainingPlan.Limit);
        var plan = new TrainingPlan(points).Cycle(d,false);
        Assert.True(early.EquipPlans(default,default,false,plan,default));
        Assert.Equal("Trial at Lv 60",early.SignatureTrialCaption(d,plan));
        Assert.False(early.CanTrainSignature(d));
        Assert.False(early.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.Equal("Invest 8 · 0/5",j.SignatureTrialCaption(d,default));
        Assert.Equal("Equip draft · 0/5",j.SignatureTrialCaption(d,plan));
        Assert.False(j.CanTrainSignature(d));
        Assert.False(j.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.True(j.EquipPlans(default,default,false,plan,default));
        Assert.True(j.CanTrainSignature(d));
        Assert.EndsWith(" · 0/5",j.SignatureTrialCaption(d,plan));
        Assert.DoesNotContain("Equip draft",j.SignatureTrialCaption(d,plan));
        Assert.False(j.RecordSignatureTrial(d,true,true,false).Changed);
        if (d!=Discipline.Hakuda) Assert.False(j.RecordSignatureTrial(d,false,false,true).Changed);
        Assert.True(j.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.True(j.EquipPlans(default,default,false,default,plan));
        Assert.Equal("Equip draft · 1/5",j.SignatureTrialCaption(d,plan));
        Assert.False(j.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.True(j.EquipPlans(default,default,true,default,plan));
        for (int i=1; i<5; i++) Assert.True(j.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.False(j.RecordSignatureTrial(d,true,true,true).Changed);
        Assert.True(j.AlternateUnlocked(d));
        Assert.False(j.CanTrainSignature(d));
        Assert.Equal("Learned · needs 8",j.SignatureTrialCaption(d,default));
        Assert.Equal(TrainingPlan.Alternate(d)+" ready",j.SignatureTrialCaption(d,plan));
        var alternate = plan.Cycle(d,true);
        Assert.Equal("Selected",j.SignatureTrialCaption(d,alternate));
        Assert.Equal(TrainingPlan.Alternate(d),alternate.Signature);
        Assert.True(j.EquipPlans(default,default,true,default,alternate));
        string path = Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var loaded = Journey.Load(path);
            Assert.Equal(alternate,loaded.ActivePlan);
            Assert.True(loaded.EquipPlans(default,default,false,default,default));
            Assert.True(loaded.AlternateUnlocked(d));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void InvalidPlansAreRepairedWithoutErasingTheCharacter()
    {
        var j = Saved(60, ""","SignatureTrials":[5,6,-1,1],"TrainingA":{"Points":{"Zanjutsu":10},"Signature":99},"TrainingB":{"Points":{"Hoho":25}}""");
        Assert.Equal(10,j.ActiveTraining.Zanjutsu);
        Assert.Equal(TrainingSignature.None,j.ActiveSignature);
        Assert.Equal(default,j.TrainingB);
        Assert.True(j.AlternateUnlocked(Discipline.Zanjutsu));
        Assert.Equal(0,j.SignatureCount(Discipline.Hoho));
        Assert.Equal(0,j.SignatureCount(Discipline.Hakuda));
        Assert.Equal(1,j.SignatureCount(Discipline.Arts));
    }
}

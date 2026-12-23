using Adventure;
using Xunit;

public sealed class ReleaseStyleTests
{
    static Journey Ready(int form)
    {
        var j=new Journey();
        j.Choose(form);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        int[] moves=form switch
        {
            1=>[0,1,0], 2=>[1,0,2], 3=>[0,0,2], 4=>[1,0,2], _=>[1,2,0]
        };
        for(int n=0;n<moves.Length;n++)
            j.OriginHit(moves[n],n+1,(form,n) is (2,1) or (3,0) or (5,2),false,form==2?10:2);
        Assert.True(j.OriginComplete);
        return j;
    }

    static void Clear(Journey j)
    {
        for(int realm=0;realm<3;realm++){
            j.Travel(realm);
            j.Investigate();
            for(int i=0;i<4;i++)j.Defeat();
            j.Defeat(true);
        }
    }

    [Fact]
    public void AllVariantsHaveRealConditionsAndScaleTheirOwnDiscipline()
    {
        var names=new HashSet<string>();
        void Verify(Journey j,ReleaseHit hit)
        {
            Assert.True(names.Add(j.ReleaseStyleName));
            Assert.Contains(j.ReleaseStat.ToString(),j.ReleaseStyleGuide);
            Assert.Contains(j.TechniqueName(12),j.ReleasePreview(ReleaseStyle.Index(j)));
            foreach(var ordinary in Enum.GetValues<Discipline>())
            {
                Assert.Equal(ordinary,j.AttackStat(ordinary,false));
                Assert.Equal(j.ReleaseStat,j.AttackStat(ordinary,true));
            }
            var track=new ReleaseStyleProgress();
            Assert.Equal(default,track.Apply(j,false,0,hit));
            Assert.Equal(default,track.Apply(j,true,0,hit with {Slot=3}));
            var before=track.Apply(j,true,0,hit);
            Assert.NotEqual(default,before);
            Assert.Equal(default,track.Apply(j,true,2.49f,hit));
            Assert.True(j.Equip(default(Build).Adjust(j.ReleaseStat,3,j.Focus),default,false));
            Assert.Contains($"+{j.Stats.Bonus(j.ReleaseStat)}%",j.ReleaseStyleGuide);
            var after=track.Apply(j,true,2.5f,hit);
            Assert.True(after.Ward>before.Ward || after.Spirit>before.Spirit ||
                after.Seconds>before.Seconds || after.Heal>before.Heal);
            Assert.True(j.Equip(default,default,false));
        }

        var opener=new ReleaseHit(0,1,false,false,false,2,false);
        var sweep=opener with {Slot=2,Linked=true};
        var bolt=opener with {Slot=1,Linked=true,Range=10};
        var finish=opener with {Step=3};
        var air=opener with {Air=true};
        var blade=Ready(1);
        Clear(blade);
        Verify(blade,opener);
        for(int rank=1;rank<=3;rank++){
            var trial=new BellflowerTrial(rank);
            for(int n=0;n<trial.Goal;n++){trial.Tick(trial.Impact);trial.Answer();}
            Assert.True(blade.AcceptBellflower(trial));
            Verify(blade,rank switch {1=>bolt,2=>finish,_=>finish with {Counter=true}});
        }

        var bow=Ready(2);
        Clear(bow);
        Verify(bow,opener);
        foreach(var (letter,hit) in new[]{(Schrift.Horizon,bolt),(Schrift.Tithe,sweep),(Schrift.Echo,air with {Step=3})}){
            for(int n=0;n<3;n++)bow.RecordSchriftHit(hit.Slot,hit.Air,hit.Range);
            Assert.True(bow.EquipSchrift(letter));
            Verify(bow,hit);
        }

        var claw=Ready(3);
        Clear(claw);
        Verify(claw,opener);
        for(int n=0;n<12;n++)claw.ConsumeHollow(true);
        // The two new early forms preserve the original Claws release style.
        Assert.True(claw.EvolveHollow());
        HollowEvolutionTests.CompleteCurrentQuest(claw);
        Assert.True(claw.EvolveHollow());
        Assert.Equal(0,claw.HollowStage);
        foreach(var hit in new[]{sweep,air,bolt}){
            HollowEvolutionTests.CompleteCurrentQuest(claw);
            Assert.True(claw.EvolveHollow());
            Verify(claw,hit);
        }

        var chain=Ready(4);
        Clear(chain);
        foreach(var item in Enum.GetValues<Keepsake>()){
            Assert.True(chain.EquipKeepsake(item));
            Verify(chain,item switch {Keepsake.Bracelet=>opener with {Guarded=true},Keepsake.Watch=>sweep,_=>air});
        }

        var mask=Ready(5);
        ArrancarQuestTests.EarnRelease(mask);
        void VerifyMask(){
            foreach(var aspect in Enum.GetValues<ArrancarAspect>()){
                Assert.True(mask.EquipAspect(aspect));
                Verify(mask,aspect switch {ArrancarAspect.Halcon=>air with {Step=3},
                    ArrancarAspect.Escorpion=>bolt,_=>finish with {Guarded=true}});
            }
        }
        VerifyMask();
        mask.RecallAspect(0,true);mask.RecallAspect(1,false);mask.RecallAspect(2,false);
        Clear(mask);
        ArrancarQuestTests.EarnSegunda(mask);
        VerifyMask();
        Assert.Equal(21,names.Count);
    }

    [Fact]
    public void EmptyPerksWaitForAnActualBenefit()
    {
        float[] ready=[0,0,0,0];
        var cooldown=new ReleaseReward(Art:4,Seconds:1);
        Assert.False(cooldown.CanGrant(ready,0,0,0));
        Assert.True(cooldown.CanGrant([0,0,0,5],0,0,0));
        Assert.False(new ReleaseReward(Spirit:9).CanGrant(ready,10,0,0));
        Assert.False(new ReleaseReward(Heal:5).CanGrant(ready,0,10,0));
        Assert.False(new ReleaseReward(Ward:1).CanGrant(ready,0,0,2));
        Assert.True(new ReleaseReward(Ward:1).CanGrant(ready,0,0,.5f));
    }

    [Fact]
    public void EndgameHealingKeepsPaceWithBaseHealthAndTrainingImprovesReleaseDamage()
    {
        var j=Ready(4);
        Clear(j);
        for(int round=0;round<400 && j.Level<100;round++)
        {
            for(int i=0;i<4;i++)j.Defeat();
            j.Defeat(true);
        }
        Assert.Equal(100,j.Level);
        var focus=default(Build).Adjust(j.ReleaseStat,3,j.Focus);
        var plan=default(TrainingPlan).Adjust(j.ReleaseStat,20,j.TrainingBudget);
        Assert.True(j.EquipPlans(focus,default,false,plan,default));
        Assert.Contains($"+{j.Stats.Bonus(j.ReleaseStat)}%",j.ReleaseStyleGuide);
        Assert.Contains("+30%",j.ReleaseStyleGuide);
        var heal=ReleaseStyle.For(j).Reward(j).Heal;
        Assert.InRange(heal,j.BaseHp/100,j.BaseHp/50);
        Assert.Equal(39,IdentityProgress.PounceHeal(j.BaseHp));
    }

    [Fact]
    public void MasteryScalesBeforeInvestingAndLevelLockedPerksHaveFallbacks()
    {
        var j=Ready(2);
        for(int n=0;n<3;n++) j.RecordSchriftHit(1,false,10);
        j.EquipSchrift(Schrift.Horizon);
        var style=ReleaseStyle.For(j);
        Assert.False(j.Unlocked(4));
        var start=style.Reward(j);
        Assert.Equal(8,start.Spirit);
        j.RecordUse(Discipline.Arts,false);
        Assert.Equal(9,style.Reward(j).Spirit);
        Clear(j);
        Assert.Equal(4,style.Reward(j).Art);
    }

    [Fact]
    public void ToroOriginBuildCaptionShowsBothActualReleaseStatsWithoutChangingThem()
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":5,"Awakened":true,"Level":40,"Training":3,"OriginStep":3,"Cleared":3,"Remembered":7}""");
            var j=Journey.Load(path);
            Assert.True(j.SegundaEtapa);
            Assert.True(j.EquipAspect(ArrancarAspect.Toro));
            Assert.Equal((Discipline.Hakuda,Discipline.Zanjutsu,true),j.ReleaseBuildStages());
            Assert.Equal(Discipline.Zanjutsu,j.ReleaseStat); // existing advanced-stage API
            Assert.Equal(Discipline.Hakuda,j.AttackStat(Discipline.Arts,true,false));
            Assert.Equal(Discipline.Zanjutsu,j.AttackStat(Discipline.Arts,true,true));
            var active=new Build(3,0,0,3);
            var plan=new TrainingPlan(new(12,0,0,5));
            Assert.True(j.EquipPlans(active,default,false,plan,default));
            var draft=j.Stats with { Points=new(0,0,3,3),Training=new(0,0,12,5) };
            Assert.Equal("Resurrección Hakuda +0% → +40% · Segunda Zanjutsu +40% → +0%",
                j.ReleaseBuildCaption(draft,j.Stats));
            Assert.Contains("First V · Resurrección: all attacks use Hakuda (+0%)",j.ReleaseStyleGuide);
            Assert.Contains("Second V · Segunda Etapa: all attacks use Zanjutsu (+40%)",j.ReleaseStyleGuide);
            Assert.Contains(j.TechniqueFor(12,false).Name,j.TechniqueGuide(12));
            Assert.Contains(j.TechniqueFor(12,true).Name,j.TechniqueGuide(12));
            Assert.Equal(active,j.ActiveBuild);
            Assert.Equal(plan,j.ActivePlan);

            // A selected named school has one real discipline across both
            // stages; never invent the origin Toro split for that school.
            Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Blue Prowler")));
            var stages=j.ReleaseBuildStages();
            Assert.False(stages.Split);
            Assert.Equal(stages.First,stages.Second);
        }
        finally { File.Delete(path); }
    }
}

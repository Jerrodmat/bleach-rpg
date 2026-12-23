using Adventure;
using Xunit;

public sealed class TechniqueTests
{
    [Fact]
    public void RoostsTeachEachMoveOnceAndMetadataIsAvailableWhileLocked()
    {
        var j=new Journey();
        j.Choose(1);
        for(int id=5;id<=13;id++)
        {
            Assert.False(j.LearnedSkill(id));
            var art=j.TechniqueFor(id);
            Assert.False(string.IsNullOrWhiteSpace(j.TechniqueName(id)));
            Assert.Contains($"{art.Cost} SP",j.TechniqueGuide(id));
            Assert.Contains($"{art.Cooldown:0.#} s cooldown",j.TechniqueGuide(id));
        }
        Assert.Contains(j.ReleaseStat.ToString(),j.TechniqueGuide(12));
        Assert.True(j.DiscoverRoost(0));
        Assert.False(j.DiscoverRoost(0));
        Assert.True(j.LearnedSkill(5));
        Assert.False(j.LearnedSkill(6));
        Assert.True(j.DiscoverRoost(1));
        Assert.True(j.LearnedSkill(6));
        Assert.False(j.DiscoverRoost(2));
        Assert.False(j.LearnedSkill(7));
    }

    [Fact]
    public void HealthTradesCannotKillOrWasteHealthAtFullSpirit()
    {
        var art=Technique.Get(9,1);
        Assert.False(art.Affordable(art.LifeCost,0));
        Assert.False(art.Affordable(200,100));
        Assert.True(art.Affordable(art.LifeCost+1,0));
        Assert.Equal(40,art.Spirit);
        Assert.False(Technique.Get(5,1).Affordable(100,7));
        Assert.True(Technique.Get(5,1).Affordable(100,8));
        Assert.Equal(64,art.AtHealth(1200).LifeCost);
        Assert.Equal(60,Technique.Get(10,1).AtHealth(1200).Heal);
    }

    [Fact]
    public void AllFiveRacesAndEveryReleaseStyleHaveDistinctPlayableAttacks()
    {
        int[] count=[4,4,4,3,6];
        var names=new HashSet<string>();
        var effects=new HashSet<Technique>();
        for(int route=1;route<=5;route++)
        {
            void Check(int id,int style)
            {
                var art=Technique.Get(id,route,style);
                Assert.True(names.Add(art.Name));
                Assert.True(effects.Add(art with {Name=""}));
                Assert.True(art.Attack);
                Assert.InRange(art.Range,1,art.Shape==TechniqueShape.Shot?20:6);
                Assert.InRange(art.Damage(100),150,425);
                var cadence=new CoopStrikeProgress();
                Assert.True(cadence.AcceptTechnique(0,id,style,route,18,3,id==12,art.Range,out var verified));
                Assert.Equal(art,verified);
            }
            Check(11,0);
            for(int style=0;style<count[route-1];style++)Check(12,style);
            Assert.False(Technique.Get(12,route,count[route-1]).Attack);
        }
        Assert.Equal(26,names.Count);
    }

    [Fact]
    public void HostChecksAttackTypeRangeProgressionAndReleaseBeforeSpendingCooldown()
    {
        var cadence=new CoopStrikeProgress();
        bool Accept(int id,int style=0,int form=5,int cleared=0,bool released=false,float range=2) =>
            cadence.AcceptTechnique(1,id,style,form,5,cleared,released,range,out _);
        foreach(int id in new[]{-1,4,5,6,9,14,int.MaxValue})Assert.False(Accept(id));
        Assert.False(Accept(7));
        Assert.False(Accept(8));
        Assert.False(Accept(10,cleared:1));
        Assert.False(Accept(11,form:0));
        Assert.False(Accept(11,style:1));
        Assert.False(Accept(12));
        Assert.False(Accept(12,style:-1,released:true));
        Assert.False(Accept(12,style:5,cleared:2,released:true));
        Assert.False(Accept(13));
        Assert.False(Accept(13,cleared:1,range:8));
        Assert.False(Accept(13,cleared:1,range:float.NaN));
        Assert.True(Accept(13,cleared:1,range:6));
    }

    [Fact]
    public void BellflowerGuardIsAvailableBeforeWardenAndRiposteAfter()
    {
        var cadence=new CoopStrikeProgress();
        Assert.False(cadence.AcceptTechnique(1,12,3,1,4,1,true,3,out _));
        Assert.True(cadence.AcceptTechnique(1,12,2,1,4,0,true,3,out var guard));
        Assert.Equal("Still Garden",guard.Name);
        Assert.True(cadence.AcceptTechnique(9,12,3,1,6,2,true,3,out var riposte));
        Assert.Equal("Last Word",riposte.Name);
    }

    [Fact]
    public void HostUsesIndependentMoveCooldownsAndCapsPrimaryAndSplashDamage()
    {
        var cadence=new CoopStrikeProgress();
        bool Cast(float time,int id) => cadence.AcceptTechnique(time,id,0,1,6,1,false,3,out _);
        Assert.True(Cast(1,7));
        Assert.False(Cast(1,8));
        Assert.False(Cast(2,7));
        Assert.True(Cast(2,8));
        Assert.True(cadence.Accept(3,1,1,6,3));
        Assert.True(Cast(6,7));
        var wave=Technique.Get(8,1);
        int Cap(bool primary,int rolled=int.MaxValue)=>
            CoopStrikeProgress.LimitTechnique(wave,rolled,6,0,false,primary);
        Assert.Equal(0,Cap(true,-100));
        Assert.Equal(wave.Damage(26),Cap(false,wave.Damage(26)));
        Assert.Equal(59,Cap(false));
        Assert.Equal(79,Cap(true));
    }
}

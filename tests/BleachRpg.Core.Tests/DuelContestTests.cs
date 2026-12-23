using Adventure;
using Xunit;

public sealed class DuelContestTests
{
    static DuelImpact Attack(int form, int slot, int style = 0)
    {
        var flow = new CombatFlow();
        if (slot == 0) flow.Strike(1, form, false, style);
        return DuelImpact.From(form, slot, flow);
    }

    [Fact]
    public void OnlyContemporaneousSameKindImpactsPair()
    {
        var arrow = Attack(2, 0);
        Assert.True(arrow.Pairs(Attack(5, 1), .14f));
        Assert.False(arrow.Pairs(Attack(5, 1), .141f));
        Assert.False(arrow.Pairs(Attack(1, 0), .02f));
        Assert.True(Attack(3, 0).Pairs(Attack(4, 0), .05f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GranReyConsumesBalaWithAQuarterOfDamageLost(bool hostWins)
    {
        var bala = Attack(5, 1);
        var granRey = Attack(5, 4);
        var fight = new DuelContestProgress(1, hostWins ? granRey : bala, hostWins ? bala : granRey);
        Assert.Empty(fight.Beats);
        Assert.Equal(0, fight.Tap(false, 10));
        Assert.Equal(25, fight.Match.BlockedPercent);
        Assert.Equal(hostWins ? 1 : -1, fight.Outcome);
        Assert.Equal(36, fight.Damage);
    }

    [Fact]
    public void InvestmentImprovesBalaAbsorptionWithoutBoostingUnopposedDamage()
    {
        var fighter=new Journey();
        fighter.Choose(5);
        for(int i=0;i<3;i++){fighter.RecordUse((Discipline)i,true);fighter.Defeat();}
        int lower=DuelImpact.Force(fighter,Discipline.Arts);
        Assert.True(fighter.Equip(new Build(0,0,0,3),default,false));
        for(int i=0;i<5;i++)fighter.RecordUse(Discipline.Arts,false);
        int higher=DuelImpact.Force(fighter,Discipline.Arts);
        var bala=DuelImpact.From(5,1,new CombatFlow(),higher);
        var granRey=DuelImpact.From(5,4,new CombatFlow(),lower);
        var fight=new DuelContestProgress(1,bala,granRey);
        Assert.Equal(130,higher);
        Assert.Equal(108,lower);
        Assert.Equal(22,bala.Damage);
        Assert.False(fight.Match.Close);
        Assert.Equal(-1,fight.Outcome);
        Assert.Equal(30,fight.Match.BlockedPercent);
        Assert.InRange(fight.Damage,33.55f,33.56f);
    }

    [Fact]
    public void HeavyBladeBreaksThroughLightStanceButLosesBlockedDamage()
    {
        var heavy = Attack(1, 0, 3);
        var light = Attack(1, 0, 1);
        var fight = new DuelContestProgress(1, heavy, light);
        Assert.False(fight.Match.Close);
        Assert.Equal(1, fight.Outcome);
        Assert.InRange(fight.Damage, 1, heavy.Damage - 1);
    }

    [Fact]
    public void EvenBeamStruggleScoresBothPlayersAndRewardsTheWinningStrike()
    {
        var fight = new DuelContestProgress(9, Attack(4, 1), Attack(5, 1));
        Assert.True(fight.Match.Close);
        int first = fight.Beats[0];
        Assert.Equal(2, fight.Tap(true, first));
        Assert.Equal(0, fight.Tap(true, first + 1));
        Assert.Equal(1, fight.Tap(false, first + 6));
        Assert.Equal(-1, fight.Outcome);
        Assert.Equal(22, fight.Damage);
        Assert.Equal(1, fight.Tap(false, fight.Beats[1] - 6));
        Assert.Equal(0, fight.Damage);
        Assert.Equal(2, fight.Tap(false, fight.Beats[2]));
        Assert.Equal(1, fight.Outcome);
        while (!fight.Done) fight.Advance();
        Assert.Equal(0, fight.Tap(true, fight.Tick));
    }

    [Fact]
    public void MissedInputsLockOutMashingAndATieDealsNoDamage()
    {
        var fight = new DuelContestProgress(9, Attack(3, 0), Attack(4, 0));
        Assert.Equal(0, fight.Tap(true, fight.Beats[0] - 10));
        Assert.Equal(0, fight.Tap(true, fight.Beats[0]));
        while (!fight.Done) fight.Advance();
        Assert.Equal(0, fight.Outcome);
        Assert.Equal(0, fight.Damage);
    }

    [Fact]
    public void MeleeComboThroughputStaysComparableAcrossFormsAndStances()
    {
        for (int form = 0; form <= 5; form++)
        for (int style = 0; style < (form == 1 ? Kendo.Styles.Length : 1); style++)
        {
            var flow = new CombatFlow();
            float time = 0, damage = 0;
            for (int strike = 0; strike < 3; strike++)
            {
                flow.Strike(time, form, false, style);
                damage += DuelImpact.From(form, 0, flow).Damage;
                time += flow.Beat.Recovery;
            }
            Assert.InRange(damage / time, form == 2 ? 26 : 30, form == 2 ? 30 : 38);
        }
    }
}

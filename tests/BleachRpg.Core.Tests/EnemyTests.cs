using Adventure;
using Xunit;

public class EnemyTests
{
    [Fact]
    public void OnlyTheSixSharedHuntSlotsHaveTactics()
    {
        foreach(int id in new[]{0,7,8,9,10}){
            Assert.Equal(EnemyRole.None,EnemyProgress.Role(id));
            Assert.Equal(default,EnemyProgress.Decide(id,1,0,0,false,true));
        }
        for(int id=1;id<=3;id++){
            Assert.NotEqual(EnemyRole.None,EnemyProgress.Role(id));
            Assert.Equal(EnemyProgress.Role(id),EnemyProgress.Role(id+3));
        }
    }

    [Fact]
    public void FirstHuntHasSlowerApproachesAndLongerTells()
    {
        for(int id=1;id<=6;id++){
            var order=EnemyProgress.Decide(id,8,0,0,false,false);
            Assert.InRange(MathF.Sqrt(order.Forward*order.Forward+order.Side*order.Side),2,2.6f);
            Assert.True(EnemyProgress.Warning(id,false)>EnemyProgress.Warning(id,true));
            Assert.True(EnemyProgress.Warning(id,false)>=1);
        }
    }

    [Fact]
    public void HunterClosesFlankersSplitAndSentryHasWiderSlowerSwing()
    {
        var hunt=EnemyProgress.Decide(1,7,0,0,false,true);
        var left=EnemyProgress.Decide(2,7,0,0,false,true);
        var right=EnemyProgress.Decide(5,7,0,0,false,true);
        Assert.True(hunt.Forward>left.Forward);
        Assert.Equal(0,hunt.Side);
        Assert.True(left.Side*right.Side<0);
        Assert.True(EnemyProgress.Decide(2,2,0,1,false,true).Forward<0);
        Assert.True(EnemyProgress.Radius(3)>EnemyProgress.Radius(1));
        Assert.True(EnemyProgress.Warning(3,true)>EnemyProgress.Warning(1,true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryRoleConvergesAndWarnsInsideItsDamageVolume(bool awakened)
    {
        for(int id=1;id<=6;id++){
            float gap=9;
            for(int frame=0;frame<300;frame++){
                var order=EnemyProgress.Decide(id,gap,0,0,false,awakened);
                if(order.Strike)break;
                float radial=gap-order.Forward/60, lateral=order.Side/60;
                gap=MathF.Sqrt(radial*radial+lateral*lateral);
            }
            Assert.True(EnemyProgress.Decide(id,gap,0,0,false,awakened).Strike);
            Assert.True(AerialProgress.InBlast(gap,0,EnemyProgress.Radius(id),false));
            Assert.False(EnemyProgress.Decide(id,gap,0,.2f,false,awakened).Strike);
            Assert.False(EnemyProgress.Decide(id,gap,2.26f,0,false,awakened).Strike);
        }
    }

    [Fact]
    public void OverlapMakesRoomButTwoDistantFightsRunIndependently()
    {
        Assert.True(EnemyProgress.Overlap(2.7f,3.25f,25,0));
        Assert.False(EnemyProgress.Overlap(2.7f,3.25f,36,0));
        Assert.False(EnemyProgress.Overlap(2.7f,3.25f,0,-5));
        for(int id=1;id<=6;id++){
            var turn=EnemyProgress.Decide(id,1,0,0,true,true);
            Assert.False(turn.Strike);
            Assert.True(turn.Forward<0);
            Assert.True(EnemyProgress.Decide(id,1,0,0,false,true).Strike);
        }
    }

    [Fact]
    public void OnlySoloTownNorthRoadSentryRehearsesTheToll()
    {
        Assert.True(EnemyProgress.TeachesToll(3,0,false,false,false));
        Assert.False(EnemyProgress.TeachesToll(3,0,true,false,false)); // opening ambush
        Assert.False(EnemyProgress.TeachesToll(3,0,false,true,false));
        Assert.False(EnemyProgress.TeachesToll(3,0,false,false,true));
        foreach(int realm in new[]{1,2})
            Assert.False(EnemyProgress.TeachesToll(3,realm,false,false,false));
        foreach(int id in new[]{0,1,2,4,5,6,7,8,9,10,11,DistrictLife.FirstGuard,DistrictLife.LastGuard})
            Assert.False(EnemyProgress.TeachesToll(id,0,false,false,false));
    }

    [Theory]
    [InlineData(true,72,1.09f)]
    [InlineData(false,42,1.30f)]
    public void CentralSweepKeepsItsFullTellAndLeavesTimeToStepBackIn(bool awakened,int hp,float tell)
    {
        Assert.Equal(hp,Balance.FoeHp(0,false,awakened));
        Assert.Equal(tell,EnemyProgress.Warning(3,awakened),3);
        Assert.Equal(3.25f,EnemyProgress.Radius(3));
        Assert.Equal(new EnemyOrder(0,0,true),EnemyProgress.Decide(3,2.5f,0,0,false,awakened));
        // Even after a short reaction delay there is room to walk out,
        // then cover the same 3 m back into melee range during recovery.
        Assert.True((tell-.3f)*6.4f>3);
        Assert.False(AerialProgress.InBlast(5.5f,0,EnemyProgress.Radius(3),false));
        var rest=EnemyProgress.AfterSweep(true,false);
        Assert.Equal(SentryRecovery.Kneel,rest);
        Assert.True(EnemyProgress.SentryRest>.3f+3/6.4f);
        foreach(float gap in new[]{5.5f,2.5f,.5f})
            foreach(float remaining in new[]{1.7f,.8f,.01f})
                Assert.Equal(default,EnemyProgress.Decide(3,gap,0,remaining,true,awakened,rest));
        Assert.True(EnemyProgress.Decide(3,2,0,0,false,awakened,rest).Strike);
    }

    [Fact]
    public void LandedSweepBacksUpOnceWithoutChasingAndDisengagementCancelsIt()
    {
        var rest=EnemyProgress.AfterSweep(true,true);
        Assert.Equal(SentryRecovery.Withdraw,rest);
        float travel=0;
        for(int frame=1;frame<102;frame++){
            float remaining=EnemyProgress.SentryRest-frame/60f;
            var order=EnemyProgress.Decide(3,frame%2==0?1:8,0,remaining,false,true,rest);
            Assert.False(order.Strike);
            Assert.Equal(0,order.Side);
            Assert.True(order.Forward<=0);
            if(remaining<1.1f)Assert.Equal(0,order.Forward);
            travel-=order.Forward/60;
        }
        Assert.InRange(travel,1.45f,1.51f);
        Assert.Equal(SentryRecovery.None,EnemyProgress.AfterSweep(false,true));
        Assert.Equal(SentryRecovery.None,EnemyProgress.AfterSweep(false,false));
        Assert.Equal(EnemyProgress.Decide(6,8,0,1.6f,false,true),
            EnemyProgress.Decide(6,8,0,1.6f,false,true,rest));
    }
}

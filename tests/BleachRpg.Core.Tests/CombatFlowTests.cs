using Adventure;
using Xunit;

public class CombatFlowTests
{
    [Fact]
    public void ChainFinishesThenRestartsAndTimesOut()
    {
        var flow=new CombatFlow();
        Assert.Equal(85,flow.Strike(0).PowerPercent);
        Assert.Equal(105,flow.Strike(.25f).PowerPercent);
        Assert.Equal(175,flow.Strike(.55f).PowerPercent);
        Assert.Equal(85,flow.Strike(1).PowerPercent);
        Assert.Equal(85,flow.Strike(2).PowerPercent);
    }

    [Fact]
    public void ParryRequiresFreshGuardAndGrantsOneCounter()
    {
        var flow=new CombatFlow();
        flow.RaiseGuard(1);
        Assert.False(flow.TryParry(1.05f,false));
        Assert.True(flow.TryParry(1.15f,true));
        flow.RaiseGuard(1.16f);
        Assert.False(flow.TryParry(1.17f,true));
        Assert.True(flow.Strike(1.45f).Counter);
        Assert.False(flow.Strike(2).Counter);
        flow.RaiseGuard(3);
        Assert.False(flow.TryParry(3.17f,true));
        flow.RewardTiming(4);
        Assert.False(flow.Strike(5.2f).Counter);
    }

    [Theory]
    [InlineData(1, .68f, .48f, 1.6f, 3.5f)]
    [InlineData(2, 0, -1.25f, 0, 18)]
    [InlineData(3, .76f, .56f, 2.35f, 3.5f)]
    [InlineData(4, .81f, .41f, 1.87f, 3.25f)]
    [InlineData(5, .56f, 1.34f, 1.72f, 3.9f)]
    public void EachAttackConnectsBeforeRecoveryAndTravelIsFrameIndependent(
        int form,float first,float second,float last,float range)
    {
        var flow=new CombatFlow();
        float now=0;
        foreach(float distance in new[]{first,second,last}){
            var strike=flow.Strike(now,form);
            var beat=flow.Beat;
            Assert.Equal(range,beat.Range);
            Assert.InRange(beat.Contact,.09f,strike.Recovery-.06f);
            Assert.Equal(beat.Recovery,strike.Recovery);
            foreach(int fps in new[]{30,60,120}){
                float displacement=0;
                for(int i=0;i<fps;i++)
                    displacement+=beat.Travel((i+1f)/fps)-beat.Travel((float)i/fps);
                Assert.Equal(distance,displacement,4);
            }
            now+=strike.Recovery;
        }
        flow.RewardTiming(now);
        var counter=flow.Strike(now,form);
        Assert.Equal(3,flow.Step);
        Assert.True(counter.Recovery>flow.Beat.Contact);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void LaunchGivesAnIndependentChainAndOneFinisherPerJump(int form)
    {
        var flow=new CombatFlow();
        flow.Strike(0,form);
        flow.Confirm();
        flow.Cancel();
        float now=.2f;
        for(int i=1;i<=3;i++){
            var attack=flow.Strike(now,form,true);
            Assert.Equal(i,flow.Step);
            Assert.Equal(AttackBeat.Air(form,i),flow.Beat);
            Assert.True(flow.Aerial);
            Assert.Equal(i==3,flow.AirSpent);
            Assert.InRange(flow.Beat.Contact,.09f,attack.Recovery-.07f);
            now+=attack.Recovery;
        }
        flow.Cancel();
        Assert.True(flow.AirSpent);
        flow.Land();
        Assert.False(flow.AirSpent);
        flow.Strike(now,form);
        Assert.False(flow.Aerial);
        Assert.Equal(1,flow.Step);
    }

    [Fact]
    public void LinksRequireContactAndCancelsDiscardOldInputs()
    {
        var flow=new CombatFlow();
        flow.Strike(0,1);
        Assert.False(flow.CanLink(.19f));
        Assert.True(flow.CanBufferLink(.08f));
        flow.Queue(2,.08f);
        flow.Confirm();
        Assert.False(flow.CanLink(.14f));
        Assert.True(flow.CanLink(flow.Beat.Contact+.034f));
        flow.Cancel();
        Assert.False(flow.CanLink(flow.Beat.Contact+.035f));
        Assert.Equal(-1,flow.Take(.18f));
        flow.Strike(.21f,1);
        flow.Cancel();
        flow.Confirm();
        Assert.False(flow.CanLink(.43f));
    }

    [Fact]
    public void SwordStylesHaveIndependentRangesRhythmsAndGuardWindows()
    {
        Assert.Equal(5,Kendo.Styles.Length);
        var names=new HashSet<string>();
        for(int i=0;i<Kendo.Styles.Length;i++){
            var style=Kendo.Styles[i];
            var flow=new CombatFlow();
            float t=0;
            for(int step=1;step<=3;step++){
                var hit=flow.Strike(t,1,false,i);
                Assert.Equal(step,flow.Step);
                Assert.True(names.Add(flow.Beat.Name));
                Assert.Equal(AttackBeat.Sword(i,step),flow.Beat);
                Assert.Equal(style.Range,flow.Beat.Range);
                Assert.Equal(style.Damage,flow.DamageScale);
                Assert.InRange(flow.Beat.Contact,.09f,hit.Recovery-.085f);
                t+=hit.Recovery;
            }
            Assert.True(flow.RaiseGuard(t,Kendo.Window(1,i)));
            Assert.False(flow.RaiseGuard(t+.05f,Kendo.Window(1,i)));
            Assert.False(flow.TryParry(t+style.Parry+.001f,true));
            flow.Strike(t,1,true,i);
            Assert.Equal(100,flow.DamageScale);
            Assert.Equal(AttackBeat.Air(1,1),flow.Beat);
        }
        Assert.True(Kendo.Styles[0].Damage>Kendo.Styles[1].Damage);
        Assert.True(AttackBeat.Sword(0,1).Recovery>AttackBeat.Sword(1,1).Recovery);
        Assert.True(Kendo.Styles[4].Parry>Kendo.Styles[3].Parry);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void SuccessfulParrySpendsOneRaceCounter(int form)
    {
        var flow=new CombatFlow();
        flow.RaiseGuard(1,Kendo.Window(form,4));
        Assert.True(flow.TryParry(1.08f,true));
        Assert.True(flow.Strike(1.2f,form,false,4).Counter);
        Assert.Equal(AttackBeat.Counter(form),flow.Beat);
        Assert.Equal(100,flow.DamageScale);
        Assert.NotEqual(AttackBeat.For(form,3),flow.Beat);
        Assert.False(flow.Strike(1.8f,form,false,4).Counter);
        Assert.Equal(1,flow.Step);
        if(form!=1)Assert.Equal(AttackBeat.For(form,1),flow.Beat);
    }

    [Fact]
    public void BufferDoesNotReplayActions()
    {
        var flow=new CombatFlow();
        flow.Queue(2,1);
        Assert.Equal(2,flow.Take(1.14f));
        Assert.Equal(-1,flow.Take(1.15f));
        flow.Queue(1,2);
        Assert.Equal(-1,flow.Take(2.19f));
    }
}

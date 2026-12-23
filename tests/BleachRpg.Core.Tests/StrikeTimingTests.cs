using Adventure;
using Xunit;

public class StrikeTimingTests
{
    static IEnumerable<AttackBeat> Beats(int race){
        yield return AttackBeat.Counter(race);
        for(int step=1;step<=3;step++){
            yield return AttackBeat.For(race,step);
            yield return AttackBeat.Air(race,step);
            if(race==1)
                for(int style=0;style<Kendo.Styles.Length;style++)
                    yield return AttackBeat.Sword(style,step);
        }
    }

    [Theory]
    [InlineData(24)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void EveryStrikeShowsContactAndFinishesOnTime(int fps){
        float dt=1f/fps;
        for(int race=0;race<6;race++)
        foreach(var beat in Beats(race))
        foreach(bool heavy in new[]{true,false}){
            var timing=new StrikeTiming();
            bool contact=false;
            float previous=0;
            for(float t=0;t<beat.Recovery;t+=dt){
                float pose=timing.Sample(beat,t,dt,false,heavy,race==2);
                Assert.InRange(pose,previous,t);
                Assert.Equal(pose,timing.Sample(beat,t,0,false,heavy,race==2));
                contact|=pose==beat.Contact;
                previous=pose;
            }
            Assert.True(contact,beat.Name);
            Assert.Equal(beat.Recovery,timing.Sample(beat,beat.Recovery,dt,false,heavy,race==2));
        }
    }

    [Fact]
    public void ConfirmationJustBeforeContactCannotRewindOnRelease(){
        var timing=new StrikeTiming();
        var beat=AttackBeat.Counter(1);
        Assert.Equal(beat.Contact,timing.Sample(beat,.15f,0,true,true,false));
        Assert.Equal(beat.Contact,timing.Sample(beat,.16f,.01f,false,true,false));
        Assert.True(timing.Sample(beat,.25f,.09f,false,true,false)>beat.Contact);
    }
}

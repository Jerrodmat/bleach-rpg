using Adventure;
using Xunit;
using static Adventure.SignatureProgress;

public sealed class SignatureTests
{
    [Theory]
    [InlineData(0,4.5f)]
    [InlineData(1,3.7f)]
    [InlineData(2,4.9f)]
    public void GuardianHasExactlyOneShieldAndAnOpening(int realm,float duration)
    {
        int max=Balance.FoeHp(realm,true,true);
        int hp=max-Damage(max,max,int.MaxValue,false,false);
        Assert.Equal(Gate(max),hp);
        Assert.Equal(0,Damage(hp,max,100,true,false));
        Assert.Equal(25,Damage(hp,max,20,false,true));
        Assert.Equal(hp,Damage(hp,max,int.MaxValue,false,true));
        Assert.Equal(19,Damage(hp-1,max,19,false,false));
        Assert.Equal(duration,Remaining(realm,0),3);
        // A snapshot arriving halfway through any beat must recover the same warning.
        for(int i=0;i<Count(realm);i++){
            Assert.Equal(i,Beat(realm,Remaining(realm,i)));
            Assert.Equal(i,Beat(realm,Remaining(realm,i)-Seconds(realm,i)/2));
            Assert.False(Hits(realm,i,12,0,0));
            Assert.False(Hits(realm,i,0,2.26f,0));
        }
    }

    [Fact]
    public void TollkeeperTravelsOutwardLeavingTheCenterOpen()
    {
        for(int i=0;i<3;i++)
            for(int zone=0;zone<3;zone++)
                Assert.Equal(zone==i,Hits(0,i,0,0,2+4*zone));
    }

    [Fact]
    public void SoloTollReturnsButOnlineSnapshotsKeepTheOriginalFootprint()
    {
        var solo=SelectPattern(0,false,false,false);
        Assert.Equal(TollPattern.Returning,solo);
        Assert.Equal(TollPattern.Classic,SelectPattern(0,false,true,true));
        Assert.Equal(TollPattern.FootprintOnly,SelectPattern(0,false,false,true));
        foreach(int realm in new[]{1,2})
            Assert.Equal(TollPattern.Classic,SelectPattern(realm,false,false,false));
        var online=SelectPattern(0,true,false,true);
        Assert.Equal(TollPattern.Classic,online);
        int final=Beat(0,.6f);
        Assert.Equal(2,final);
        Assert.False(Hits(0,final,0,0,0,online));
        Assert.True(Hits(0,final,0,0,0,solo));
        Assert.Equal("Move inside the ring",Cue(0,final,online));
        Assert.Equal("Stand between the rings",Cue(0,final,solo));
        Assert.Equal(2,Enumerable.Range(0,3).Count(i=>Hits(0,i,0,0,0,solo)));
        for(int i=0;i<2;i++) Assert.Equal(Band(i),Band(i,solo));
    }

    [Fact]
    public void ReturningDiscAndAnnulusIncludeAllPaintedEdgesAtBothHeightLimits()
    {
        foreach(var pattern in new[]{TollPattern.FootprintOnly,TollPattern.Returning})
        {
            var paint=Band(2,pattern);
            Assert.Equal(new TollFootprint(8,11,4),paint);
            foreach(float y in new[]{-2.251f,-2.25f,0,2.25f,2.251f})
                foreach(float r in new[]{0,3.999f,4,4.001f,5.5f,7.999f,8,8.001f,11,11.001f})
                {
                    bool danger=r<=4 || r>=8 && r<=11;
                    Assert.Equal(danger,paint.Distance(r)<=0);
                    Assert.Equal(danger && Math.Abs(y)<=2.25f,Hits(0,2,0,y,-r,pattern));
                }
            Assert.False(Hits(0,2,3,0,4,pattern));
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void WalkOutInOutAfterThreeTenthsReactionWithAccelerationAndBraking(int hz)
    {
        float r=0, speed=0, dt=1f/hz;
        float[] route=[5.5f,2.5f,5.5f];
        for(int beat=0;beat<3;beat++)
        {
            for(int frame=0;frame<MathF.Floor(Seconds(0,beat)*hz);frame++)
            {
                float remaining=route[beat]-r;
                float intent=frame*dt<.3f || Math.Abs(remaining)<.32f ? 0 : Math.Sign(remaining)*6.4f;
                float step=(intent==0 ? 65 : 50)*dt;
                speed+=Math.Clamp(intent-speed,-step,step);
                r+=speed*dt;
            }
            Assert.InRange(Math.Abs(route[beat]-r),0,.32f);
            Assert.False(Hits(0,beat,r,0,0,TollPattern.Returning));
        }
    }

    [Fact]
    public void OnlyAnUnguardedFinalHitCostsTheLongOpening()
    {
        var solo=TollPattern.Returning;
        Assert.Equal(TollOutcome.Avoided,ResolveToll(solo,false,false));
        Assert.Equal(TollOutcome.Guarded,ResolveToll(solo,true,true));
        Assert.Equal(TollOutcome.Guarded,ResolveToll(solo,false,true));
        Assert.Equal(TollOutcome.Hit,ResolveToll(solo,true,false));
        Assert.Equal(.8f,Stagger(TollOutcome.Hit));
        Assert.Contains("Volley",OpeningCue(TollOutcome.Hit));
        foreach(var success in new[]{TollOutcome.Avoided,TollOutcome.Guarded})
        {
            Assert.Equal(2.2f,Stagger(success));
            Assert.Contains("Full stagger",OpeningCue(success));
        }
        foreach(var pattern in new[]{TollPattern.Classic,TollPattern.FootprintOnly})
            Assert.Equal(TollOutcome.Standard,ResolveToll(pattern,true,false));
        Assert.Equal(2.2f,Stagger(TollOutcome.Standard));
    }

    [Fact]
    public void WardenTurnsCardinalBarsIntoADiagonalLattice()
    {
        Assert.True(Hits(1,0,0,0,6));
        Assert.False(Hits(1,0,4,0,4));
        Assert.False(Hits(1,1,0,0,6));
        Assert.True(Hits(1,1,4,0,4));
        Assert.True(Hits(1,1,-4,0,4));
    }

    [Fact]
    public void EachChoirShelterMovesWithinWalkingDistance()
    {
        for(int i=0;i<3;i++){
            var p=Refuge(0,i);
            var q=Refuge(1,i);
            Assert.False(Hits(2,0,p.X,0,p.Y));
            Assert.True(Hits(2,1,p.X,0,p.Y));
            Assert.False(Hits(2,1,q.X,0,q.Y));
            Assert.True(Hits(2,0,q.X,0,q.Y));
            Assert.True((p-q).Length()<Seconds(2,1)*4);
        }
    }
}

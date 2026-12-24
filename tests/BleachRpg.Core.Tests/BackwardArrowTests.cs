using Adventure;
using System.Numerics;
using Xunit;

public sealed class BackwardArrowTests
{
    static readonly Vector3 Print=new(48,0,21);
    static BackwardArrowTrial Trace(bool shadow,int rate=60)
    {
        var run=new BackwardArrowTrial(shadow,Print);
        for(int i=1;i<=rate*3;i++)
        {
            float t=(float)i/rate;
            var p=shadow?Print:Print-Vector3.UnitZ*(6.4f*t);
            run.Sample(p,(shadow?-8:-220)+23*t,1f/rate,(ulong)i,true,shadow);
        }
        Assert.True(run.Complete);Assert.False(run.Failed);return run;
    }

    [Theory]
    [InlineData(30)] [InlineData(60)] [InlineData(120)]
    public void ContinuousGroundStrokeOrLastCarriageAtMultipleRates(int rate)
    {
        Assert.False(Trace(false,rate).Shadow);Assert.True(Trace(true,rate).Shadow);
    }

    [Fact]
    public void WrongLaneHeightGapTrainOrModeInterruptsAndHoldingOnAStaticOrRecycledTrainFails()
    {
        foreach(var sample in new[]{
            (Print with{X=50},-150f,.016f,true,2UL),(Print with{Z=10},-150f,.016f,true,2UL),
            (Print with{Y=.5f},-150f,.016f,true,2UL),(Print,-150f,float.NaN,true,2UL),
            (Print,-150f,.016f,true,3UL),(Print,-150f,.016f,false,2UL),
            (Print,float.PositiveInfinity,.016f,true,2UL),(Print,20f,.016f,true,2UL)})
        {
            var run=new BackwardArrowTrial(false,Print);
            run.Sample(Print,-150,.016f,1,true,false);
            run.Sample(sample.Item1,sample.Item2,sample.Item3,sample.Item5,sample.Item4,false);
            Assert.True(run.Failed);Assert.False(run.Complete);
        }
        Assert.True(new BackwardArrowTrial(false,Print+Vector3.UnitZ*5).Failed);
        for(int mode=0;mode<4;mode++)
        {
            var shadow=new BackwardArrowTrial(true,Print);
            for(int i=1;i<=180;i++)
            {
                float z=mode==0?12:mode==1&&i>=90?220:-8+i*23f/60;
                bool sense=mode!=2&&(mode!=3||i!=123);
                shadow.Sample(Print,z,1f/60,(ulong)i,true,sense);
            }
            Assert.False(shadow.Complete);
        }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void RealSaveReloadLegacyInvalidRealmAndOneEndingWithoutRewards(bool shadow)
    {
        var path=Path.GetTempFileName();
        bool enabled=BackwardArrowTrial.Enabled;
        try
        {
            BackwardArrowTrial.Enabled=true;
            Assert.False(Journey.Begin(1).BeginBackwardArrow(1));
            File.WriteAllText(path,"""{"Route":1,"Cleared":1,"Awakened":true,"Level":8,"Training":3,"Coins":71,"Xp":17,"Pages":2,"BackwardArrowRecord":99}""");
            var j=Journey.Load(path);
            Assert.Equal(BackwardArrowStage.Offered,j.BackwardArrow);
            Assert.False(j.BeginBackwardArrow(1));Assert.NotEmpty(j.HearResident(1));
            Assert.False(j.BeginBackwardArrow(2));Assert.False(j.TraceBackwardArrow(Trace(shadow)));
            Assert.True(j.BeginBackwardArrow(1));Assert.False(j.BeginBackwardArrow(1));
            Assert.True(j.Save(path));j=Journey.Load(path);
            Assert.Equal(BackwardArrowStage.Commissioned,j.BackwardArrow);
            Assert.False(j.TraceBackwardArrow(new(shadow,Print)));Assert.False(j.FinishBackwardArrow(1));
            j.Travel(1);Assert.Equal(1,j.Realm);Assert.False(j.TraceBackwardArrow(Trace(shadow)));
            j.Travel(0);Assert.Equal(0,j.Realm);
            Assert.True(j.TraceBackwardArrow(Trace(shadow)));Assert.False(j.TraceBackwardArrow(Trace(!shadow)));
            Assert.True(j.Save(path));j=Journey.Load(path);
            Assert.False(j.FinishBackwardArrow(shadow?1:2));
            Assert.True(j.FinishBackwardArrow(shadow?2:1));Assert.False(j.FinishBackwardArrow(shadow?2:1));
            BackwardArrowTrial.Enabled=false;
            Assert.True(j.Save(path));j=Journey.Load(path);
            Assert.False(j.BackwardArrowAvailable);
            Assert.Equal(shadow?BackwardArrowStage.Shadow:BackwardArrowStage.Street,j.BackwardArrow);
            Assert.Equal((71,17,8,2,1,0,1,BusSite.Crossing),(j.Coins,j.Xp,j.Level,j.StoryChapter,j.Cleared,j.Kills,j.LocalVoices,j.NextBusSite));
        }
        finally{BackwardArrowTrial.Enabled=enabled;File.Delete(path);}
    }
}

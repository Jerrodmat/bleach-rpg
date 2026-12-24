using Adventure;
using System.Numerics;
using Xunit;
public sealed class MawChoiceTests
{
    static Journey Old()
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"{\"Route\":1,\"Realm\":2,\"Cleared\":3,\"Awakened\":true,\"Level\":60,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"DistrictDeeds\":448}");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    static MawChoiceRun Start(MawChoice mode)
    {
        var r=new MawChoiceRun(mode);
        r.Step(new(0,0,-12.5f),new(0,0,-11.9f),.1f,true,true,false,true,false);
        Assert.Equal(MawChoicePhase.First,r.Phase);return r;
    }
    static Vector3 Move(MawChoiceRun run,Vector3 from,Vector3 to,bool warning=false)
    {
        int count=Math.Max(1,(int)Math.Ceiling(Vector3.Distance(from,to)));
        for(int i=1;i<=count;i++){
            var p=Vector3.Lerp(from,to,(float)i/count);var previous=Vector3.Lerp(from,to,(float)(i-1)/count);
            run.Step(previous,p,.1f,true,false,true,true,warning);
        }
        return to;
    }
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TwoActualRouteProofsMustFinishBeforeOneReceipt(int selected)
    {
        MawChoice mode=(MawChoice)selected;
        bool old= MawChoiceBook.Enabled;
        try
        {
            MawChoiceBook.Enabled=true;var j=Old();Assert.True(j.MawChoiceAvailable);Assert.Equal(MawChoice.None,j.MawRemembrance);
            var r=Start(mode);Assert.False(j.RecordMawChoice(r));
            int first=r.Last==14?15:14;var red=new Vector3(-5,0,-5);
            var safe=mode==MawChoice.Shelter?new Vector3(0,0,-2):new Vector3(-6,0,0);
            r.Death(first,false);Assert.Equal(MawChoicePhase.AwaitWarning,r.Phase);
            Move(r,new(0,0,-11.9f),red);
            r.Warning(r.Last,MawBasinProgress.Pattern(r.Last),red,true,true);
            Assert.Equal(MawChoicePhase.Warning,r.Phase);
            Move(r,red,safe,true);
            r.Impact(r.Last,MawBasinProgress.Pattern(r.Last),safe,true,false);
            Assert.Equal(MawChoicePhase.Safe,r.Phase);Assert.False(j.RecordMawChoice(r));
            if(mode==MawChoice.Shelter)
            {
                // Keep the actual body path continuous from the recorded
                // entry. These domain samples do not replace native physics.
                Move(r,safe,new(0,0,-12.5f));
            }
            else r.Death(r.Last,true);
            Assert.Equal(MawChoicePhase.Return,r.Phase);
            Assert.True(j.RecordMawChoice(r));Assert.False(j.RecordMawChoice(r));
            Assert.Equal(mode,j.MawRemembrance);Assert.Equal(80,j.Coins);Assert.Equal(37,j.Xp);
            Assert.Equal(3,j.NextDeed);Assert.Equal(4,j.StoryChapter);
        }
        finally{MawChoiceBook.Enabled=old;}
    }
    [Fact]
    public void WrongOrderUnsafeAirborneInterruptedAndEarlyExitCannotProve()
    {
        var r=Start(MawChoice.Shelter);r.Death(r.Last,false);Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Shelter);r.Death(15,false);r.Warning(14,MawPattern.Teeth,new(0,0,0),true,false);
        Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Shelter);r.Death(15,false);Move(r,new(0,0,-11.9f),new(0,0,-6));r.Warning(14,MawPattern.Teeth,new(0,0,-6),true,true);
        Assert.Equal(MawChoicePhase.Warning,r.Phase);
        r.Impact(14,MawPattern.Teeth,new(0,0,-6),true,true);Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Clear);r.Death(14,false);Move(r,new(0,0,-11.9f),new(-5,0,-5));r.Warning(15,MawPattern.Cross,new(-5,0,-5),true,true);
        Assert.Equal(MawChoicePhase.Warning,r.Phase);
        r.Step(new(-5,0,-5),new(-5,1,-4.5f),.1f,false,false,true,true,true);Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Clear);r.Death(14,false);Move(r,new(0,0,-11.9f),new(-5,0,-5));r.Warning(15,MawPattern.Cross,new(-5,0,-5),true,true);
        Assert.Equal(MawChoicePhase.Warning,r.Phase);
        r.Step(new(-5,0,-5),new(-5,0,-4.5f),.1f,true,false,true,true,false);Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Clear);r.Death(14,false);r.Death(15,true);Assert.Equal(MawChoicePhase.Failed,r.Phase);
        r=Start(MawChoice.Shelter);r.Step(new(0,0,-11.9f),new(0,0,-12.5f),.1f,true,false,false,true,false);
        Assert.Equal(MawChoicePhase.Failed,r.Phase);
    }
}

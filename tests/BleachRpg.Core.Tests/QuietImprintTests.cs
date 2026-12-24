using Adventure;
using System.Text.Json;
using Xunit;
using Leg=Adventure.QuietImprint.Leg;

public sealed class QuietImprintTests
{
    [Theory]
    [InlineData(2,1,5,1,"Cloud Pad",true)]
    [InlineData(2,1,4,1,"Cloud Pad",false)]
    [InlineData(2,1,5,1,"Reishi Glide",false)]
    [InlineData(4,1,5,1,"Cloud Pad",false)]
    [InlineData(2,0,5,1,"Cloud Pad",false)]
    [InlineData(2,1,5,2,"Cloud Pad",false)]
    [InlineData(2,1,5,3,"Cloud Pad",false)]
    public void ExistingCourierAuthority(int route,int realm,int level,int stage,string skill,bool ready)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,JsonSerializer.Serialize(new{
                Route=route,Awakened=true,Training=3,Level=level,Cleared=1,Realm=realm,OriginStep=3,
                Errands=new[]{3,stage,0},SelectedTechnique=skill,Coins=120,Uses=new[]{1,1,1,4}}));
            var j=Journey.Load(path);
            Assert.Equal(route,j.Route);Assert.Equal(ready,j.QuietPad);
            if(stage==1||stage==3)
            {
                Assert.Equal("Objective incomplete.",j.Collect(false));
                Assert.Equal(120,j.Coins);Assert.Equal(0,j.Xp);
            }
            if(stage!=2)return;
            Assert.False(j.HasTalent(Talent.Seal));
            j.Collect(false);
            Assert.True(j.HasTalent(Talent.Seal));Assert.False(j.QuietCourier);
            Assert.True(j.Save(path));j=Journey.Load(path);
            j.Collect(false);
            Assert.Equal(145,j.Coins);Assert.Equal(50,j.Xp);
        }
        finally{File.Delete(path);}
    }

    [Fact]
    public void UnseenCrossingAndPhysicalCarry()
    {
        var run=new QuietImprint();
        run.Cross(false,true,true,true);Assert.Equal(Leg.Start,run.Stage);
        run.Cross(true,true,true,true);Assert.Equal(Leg.Patrol,run.Stage);
        run.Cross(true,false,true,true);Assert.Equal(Leg.Start,run.Stage);
        for(int i=0;i<3;i++)run.Cross(true,true,true,true);
        run.Cast(0,8,1.7f,false);Assert.Equal(Leg.Launch,run.Stage);
        run.Cast(0,8,1.7f,true);
        run.Carry(.3f,3,true,false,true);Assert.Equal(Leg.Launch,run.Stage);
        run.Cross(false,true,true,false);run.Cast(1,8,1.7f,true);Assert.Equal(Leg.Launch,run.Stage);
        run.Cross(false,true,true,true);run.Cast(2,8,1.7f,true);
        run.Carry(2.15f,7,true,true,false);
        run.Carry(run.Until,3,true,false,true);Assert.Equal(Leg.Launch,run.Stage);
        run.Cross(false,true,true,true);run.Cast(12,8,1.7f,true);
        run.Carry(12.15f,7,true,true,false);
        run.Carry(13,3,true,false,true);Assert.Equal(Leg.Read,run.Stage);
        run.Carry(24,10,false,false,false);Assert.Equal(Leg.Read,run.Stage);
    }
}

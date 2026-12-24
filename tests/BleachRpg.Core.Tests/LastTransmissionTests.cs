using Adventure;
using Xunit;
public sealed class LastTransmissionTests
{
    static Journey Legacy(string extra="")
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"{\"Route\":1,\"Realm\":0,\"Cleared\":3,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"DistrictDeeds\":7,\"RepairedPosts\":2"+extra+"}");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnePhysicalChoiceReceiptAndSameEmptySupply(bool hill)
    {
        bool old=LastTransmissionBook.Enabled;
        try
        {
            LastTransmissionBook.Enabled=false;var j=Legacy();
            Assert.True(j.LastTransmissionAvailable);Assert.Equal(TransmissionStage.Offered,j.LastTransmission);
            Assert.False(j.ChooseTransmission(hill));
            LastTransmissionBook.Enabled=true;
            Assert.False(j.DeliverTransmission(hill));Assert.False(j.HearTransmission());Assert.False(j.PackTransmissionSupply(hill,1));
            Assert.True(j.ChooseTransmission(hill));Assert.False(j.ChooseTransmission(!hill));
            Assert.False(j.DeliverTransmission(hill));Assert.True(j.HearTransmission());Assert.False(j.HearTransmission());
            Assert.False(j.DeliverTransmission(!hill));Assert.True(j.DeliverTransmission(hill));Assert.False(j.DeliverTransmission(hill));
            Assert.False(j.PackTransmissionSupply(!hill,2));Assert.False(j.PackTransmissionSupply(hill,3));
            Assert.True(j.PackTransmissionSupply(hill,2));Assert.Equal(2,j.SupplyOrigin);
            Assert.False(j.PackTransmissionSupply(hill,1));Assert.False(j.UseSupply(j.MaxHp*.51f));Assert.True(j.UseSupply(j.MaxHp*.5f));
            Assert.False(j.SupplyPacked);Assert.Equal(80,j.Coins);Assert.Equal(37,j.Xp);Assert.Equal(3,j.NextDeed);
            Assert.Equal(1,j.SettlementCount);Assert.Equal(4,j.StoryChapter);
            string path=Path.GetTempFileName();
            try
            {
                Assert.True(j.Save(path));LastTransmissionBook.Enabled=false;
                j=Journey.Load(path);Assert.True(LastTransmissionBook.Open(j.LastTransmission));Assert.False(j.PackTransmissionSupply(hill,2));
                Assert.True(j.Save(path));LastTransmissionBook.Enabled=true;j=Journey.Load(path);
                Assert.True(j.PackTransmissionSupply(hill,2));Assert.Equal(2,j.SupplyOrigin);
            }
            finally{File.Delete(path);}
            var invalid=Legacy(",\"LastTransmissionRecord\":999");Assert.Equal(TransmissionStage.Offered,invalid.LastTransmission);
        }
        finally{LastTransmissionBook.Enabled=old;}
    }
    [Fact]
    public void RealContinuousHoldCannotAccumulateInterruptedOrInvalidTime()
    {
        var hold=new TransmissionListen();
        for(int i=0;i<70;i++)Assert.False(hold.Step(1f/60,true));
        Assert.True(hold.Held>1);Assert.False(hold.Step(1f/60,false));Assert.Equal(0,hold.Held);
        Assert.False(hold.Step(float.NaN,true));Assert.False(hold.Step(-1,true));Assert.False(hold.Step(.2f,true));
        for(int i=0;i<74;i++)Assert.False(hold.Step(1f/60,true));
        Assert.False(hold.Step(1f/60,false));Assert.Equal(0,hold.Held);
        bool done=false;for(int i=0;i<80;i++)done=hold.Step(1f/60,true);
        Assert.True(done);Assert.Equal(LastTransmissionBook.ListenSeconds,hold.Held);
    }
}

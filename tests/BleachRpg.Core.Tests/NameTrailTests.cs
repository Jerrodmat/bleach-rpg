using Adventure;
using Xunit;

public sealed class NameTrailTests
{
    static Journey OpenRealms()
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        Assert.False(j.NameTrailAvailable);
        for(int i=1;i<=2;i++)
        {
            j.Investigate();for(int k=0;k<4;k++)j.Defeat();
            j.Defeat(true);j.Travel(i);
        }
        Assert.True(j.NameTrailAvailable);
        return j;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void BothChoicesRequireOrderedCrossRealmProofAndPayOnlyOnce(int decision)
    {
        var choice=(NameTrailDecision)decision;
        var j=OpenRealms();
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            int coins=j.Coins,cleared=j.Cleared,chapter=j.StoryChapter;
            Assert.False(j.BeginNameTrail()); // wrong realm
            j.Travel(0);Assert.True(j.BeginNameTrail());
            Assert.False(j.BeginNameTrail());Assert.False(j.ReadNameArchive());
            j.Travel(1);Assert.True(j.ReadNameArchive());
            Assert.False(j.AcceptNameEcho());j.Travel(2);Assert.True(j.AcceptNameEcho());
            int kills=j.Kills;
            Assert.False(j.HearNameEcho(7,"Perfect parry")); // guardian not a Hunter
            Assert.False(j.HearNameEcho(1,"Guard"));
            Assert.False(j.ChooseNameTrail(choice));
            j.Travel(1);Assert.False(j.HearNameEcho(1,"Perfect dodge"));j.Travel(2);
            Assert.True(j.HearNameEcho(4,"Perfect parry"));
            Assert.False(j.HearNameEcho(4,"Perfect dodge"));
            Assert.Equal(kills,j.Kills);
            Assert.False(j.ChooseNameTrail(NameTrailDecision.None));
            Assert.True(j.ChooseNameTrail(choice));Assert.Equal(choice,j.NameTrailChoice);
            Assert.False(j.ChooseNameTrail(choice));Assert.False(j.ReturnNameArchive());
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.Equal(choice,j.NameTrailChoice);Assert.Equal(NameTrailStage.Chosen,j.NameTrail);
            Assert.Empty(j.FinishNameTrail());
            j.Travel(1);Assert.True(j.ReturnNameArchive());
            Assert.Contains(choice==NameTrailDecision.LinkNames?"golden line":"stays sealed",j.NameTrailEnding);
            Assert.Empty(j.FinishNameTrail());
            j.Travel(0);Assert.NotEmpty(j.FinishNameTrail());
            Assert.Equal(coins+45,j.Coins);Assert.Equal(NameTrailStage.Complete,j.NameTrail);
            Assert.Equal((cleared,chapter),(j.Cleared,j.StoryChapter));
            Assert.True(j.Save(file));j=Journey.Load(file);
            Assert.Equal(choice,j.NameTrailChoice);Assert.Empty(j.FinishNameTrail());
            Assert.Equal(coins+45,j.Coins);Assert.False(j.BeginNameTrail());
        }
        finally{File.Delete(file);}
    }
}

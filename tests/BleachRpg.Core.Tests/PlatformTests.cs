using System.Text.Json.Nodes;
using Adventure;
using Xunit;

public sealed class PlatformTests : IDisposable
{
    readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("platform-zero-");
    public void Dispose() => directory.Delete(true);

    static Journey Trial(bool signal)
    {
        var j = Journey.Begin(4);
        Assert.True(j.AcceptOpening());
        j.FinishOpeningFight();
        Assert.Contains(signal ? "sentry" : "hunter",j.StoryConsequence(0,signal));
        Assert.NotEmpty(j.ReadStory(0,signal));
        // One move landed at school still counts after the crossing.
        j.OriginHit(1,1,false,false,2);
        j.FinishOpeningFight();
        j.CrossOpening();
        Assert.NotEmpty(j.ReadStory(1));
        Assert.Equal(PartyTask.Release,j.SharedTask);
        Assert.False(j.UncoverPlatform(PlatformInput.StampIn));
        j.OriginHit(0,1,false,false,2);
        j.OriginHit(2,1,false,false,2);
        j.TouchKeepsake(2,1,false,false);
        Assert.Equal(signal ? PartyTask.Master : PartyTask.Aya,j.SharedTask);
        return j;
    }

    static void Master(Journey j)
    {
        for (int i=1;i<Journey.AttunementGoal;i++) j.TouchKeepsake(2,1,false,false);
        Assert.True(j.StoryMastery);
    }

    static void Clear(Journey j,int realm)
    {
        j.Travel(realm);
        j.Investigate();
        for (int i=0;i<4;i++) j.Defeat();
        Assert.True(j.BossReady);
        j.Defeat(true);
        Assert.Equal(realm+1,j.Cleared);
    }

    [Theory]
    [InlineData(false,false,false)]
    [InlineData(false,false,true)]
    [InlineData(false,true,false)]
    [InlineData(false,true,true)]
    [InlineData(true,false,false)]
    [InlineData(true,false,true)]
    [InlineData(true,true,false)]
    [InlineData(true,true,true)]
    public void BothInvestigationsAndEndingsSurviveDeferralAndTravel(bool signal,bool joke,bool patrol)
    {
        var j = Trial(signal);
        var slots = new CharacterArchive<string>(directory.FullName,a => a);
        var path = slots.Create(j,"Neri");
        Assert.NotNull(path);
        void Reload()
        {
            Assert.True(slots.Write(path!,j,"Neri"));
            j = Assert.Single(slots.List(() => "Legacy")).Journey;
        }
        var correct = signal ? PlatformInput.ShortShort : PlatformInput.StampIn;
        var reply = joke ? PlatformStage.Joke : PlatformStage.Safe;
        Assert.False(j.UncoverPlatform(correct));
        if (patrol) Clear(j,0);
        if (signal) Master(j);
        else { j.Errands[0]=2; j.Collect(false); }
        Assert.Equal(PartyTask.Platform,j.SharedTask);
        Assert.Contains("01",j.StoryGoal);
        Assert.Equal(j.StoryGoal,j.GuideStep(guest:true).Instruction);
        Assert.Contains(signal ? "two short" : "stub",j.PlatformClue);
        Assert.False(j.AnswerPlatform(reply));
        foreach (var input in Enum.GetValues<PlatformInput>().Where(i => i != correct))
            Assert.False(j.UncoverPlatform(input));
        Assert.True(j.UncoverPlatform(correct));
        Reload();
        Assert.Equal(PlatformStage.Found,j.Platform);
        Assert.False(j.UncoverPlatform(correct));
        Assert.Empty(j.ReadStory(2));
        Assert.Contains("Answer",j.GuideStep().Instruction);
        if (patrol)
        {
            j.Travel(1);
            Reload();
            Assert.Equal(StoryTarget.Gate,j.GuideStep().Target);
            Assert.Contains("Karakura",j.StoryGoal);
            Assert.False(j.AnswerPlatform(reply));
            j.Travel(0);
        }
        var before = (j.Level,j.Xp,j.Coins,j.TownVisits,j.NextBusSite,j.Cleared,j.Kills);
        Assert.True(j.AnswerPlatform(reply));
        Reload();
        Assert.Equal(reply,j.Platform);
        Assert.False(j.AnswerPlatform(joke ? PlatformStage.Safe : PlatformStage.Joke));
        Assert.Equal(before,(j.Level,j.Xp,j.Coins,j.TownVisits,j.NextBusSite,j.Cleared,j.Kills));
        if (!patrol)
        {
            Assert.Equal(StoryTarget.Clue,j.GuideStep().Target);
            Clear(j,0);
        }
        Assert.Equal(PartyTask.Read,j.SharedTask);
        Assert.NotEmpty(j.ReadStory(2,patrol));
        Assert.Empty(j.ReadStory(2,!patrol));
        Assert.Contains("passenger side",j.SceneAt(2).Line);
        if (patrol) j.SharedRiftWin();
        else { j.Travel(1); j.Errands[1]=2; j.Collect(false); }
        Clear(j,1);
        Assert.NotEmpty(j.ReadStory(3));
        if (!signal) Master(j);
        Clear(j,2);
        Assert.NotEmpty(j.ReadStory(4));
        j.Travel(0);
        Reload();
        Assert.Equal(PartyTask.Finished,j.SharedTask);
        Assert.Equal(patrol,j.SecondAnswer(2));
        Assert.Equal(signal,j.SecondAnswer(0));
        Assert.Contains(joke ? "better joke" : "both our names",j.SceneAt(4).Line);
        Assert.Contains(joke ? "chalk" : "lamp",j.PlatformClue);
        Assert.Empty(j.ReadStory(4));
    }

    [Theory]
    [InlineData(Keepsake.Watch)]
    [InlineData(Keepsake.Wings)]
    public void AStoredKeepsakeStillCarriesTheAnnouncement(Keepsake item)
    {
        var j = Trial(true);
        Assert.True(j.EquipKeepsake(item));
        bool wings = item == Keepsake.Wings;
        for (int n=0;n<Journey.AttunementGoal;n++)
            j.TouchKeepsake(0,wings ? 1 : 3,wings,false);
        Assert.True(j.EquipKeepsake(Keepsake.Bracelet));
        Assert.True(j.PlatformPending);
        Assert.False(j.UncoverPlatform(PlatformInput.StampIn));
        Assert.True(j.UncoverPlatform(PlatformInput.ShortShort));
        Assert.False(j.AnswerPlatform(PlatformStage.Blank));
        Assert.False(j.AnswerPlatform(PlatformStage.Found));
        Assert.False(j.AnswerPlatform((PlatformStage)99));
        Assert.Equal(PlatformStage.Found,j.Platform);
    }

    [Fact]
    public void MissingVersionLeavesLegacyEndingAndGateIntact()
    {
        var j = Trial(true);
        Master(j);
        Clear(j,0);
        var path = Path.Combine(directory.FullName,"old.json");
        Assert.True(j.Save(path));
        var old = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.True(old.Remove("PlatformSchema"));
        Assert.True(old.Remove("PlatformRecord"));
        File.WriteAllText(path,old.ToJsonString());
        j = Journey.Load(path);
        Assert.True(j.StoryReady);
        Assert.True(j.StoryMastery);
        Assert.True(j.CanTravel(1));
        Assert.NotEmpty(j.ReadStory(2));
        Assert.True(j.UncoverPlatform(PlatformInput.ShortShort));
        j.Travel(1);
        j.Errands[1]=2;
        j.Collect(false);
        Clear(j,1);
        Assert.NotEmpty(j.ReadStory(3));
        Clear(j,2);
        Assert.NotEmpty(j.ReadStory(4));
        Assert.Contains("You still cheat",j.SceneAt(4).Line);
        j.Travel(0);
        Assert.True(j.AnswerPlatform(PlatformStage.Safe));
        Assert.Contains("both our names",j.SceneAt(4).Line);
    }

    [Fact]
    public void SharedHuntsAndRelicsCannotAnswerForTheOtherPlayer()
    {
        Assert.Equal(13,(int)PartyTask.Hunt);
        Assert.Equal(14,(int)PartyTask.Platform);
        var ticket = Trial(false);
        var signal = Trial(true);
        ticket.Errands[0]=1;
        Master(signal);
        foreach (var j in new[]{ticket,signal})
        {
            var deeds = new SharedStoryProgress();
            deeds.Receive(j,1,0,SharedDeed.Relic,true,false);
            if (j==ticket) j.Collect(false);
            deeds.Receive(j,2,0,SharedDeed.Clue,true,false);
            for (int n=3;n<=6;n++) deeds.Receive(j,n,0,SharedDeed.Hunt,true,false);
            deeds.Receive(j,7,0,SharedDeed.Guardian,true,false);
            Assert.Equal(1,j.Cleared);
            Assert.Equal(PartyTask.Platform,j.SharedTask);
            Assert.Equal(PlatformStage.Blank,j.Platform);
            Assert.True(j.UncoverPlatform(j==ticket ? PlatformInput.StampIn : PlatformInput.ShortShort));
        }
        Assert.True(ticket.AnswerPlatform(PlatformStage.Safe));
        Assert.Equal(PartyTask.Platform,signal.SharedTask);
        Assert.True(signal.AnswerPlatform(PlatformStage.Joke));
        foreach (var j in new[]{ticket,signal})
        {
            int coins = j.Coins;
            Assert.NotEmpty(j.ReadStory(2));
            Assert.Empty(j.ReadStory(2));
            Assert.Equal(coins+j.GiftAt(2).Coins,j.Coins);
        }
        Assert.NotEqual(ticket.Platform,signal.Platform);
    }
}

using Adventure;
using Xunit;

public sealed class OriginEchoTests
{
    static Journey Start(int route)
    {
        var j = Journey.Begin(route);
        Assert.Null(j.PersonalEcho);
        j.AcceptOpening();
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        if (route==1) OpeningTests.DemonstrateBlade(j);
        j.CrossOpening();
        return j;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void LocalEvidenceAndBothChoicesPersistWithoutPaymentOrGates(int route)
    {
        var directory = Directory.CreateTempSubdirectory("echo-");
        try
        {
            var archive = new JourneyArchive(directory.FullName);
            foreach (bool second in new[]{false,true})
            {
                var j = Start(route);
                var site = j.PersonalEcho!;
                var chosen = second ? site.Second : site.First;
                Assert.False(j.LeaveEcho(chosen.Mark));
                // The same scene works on either side of a chapter claim.
                if (second) Assert.NotEmpty(j.ReadStory(1));
                var before = (j.Level,j.Xp,j.Coins,j.StoryGoal,j.SharedTask,j.Kills,j.TownVisits,j.NextBusSite);
                EchoAction[] steps = route switch
                {
                    1 => [EchoAction.Seven],
                    2 when second => [EchoAction.TurnBack],
                    2 => [EchoAction.Turn,EchoAction.Turn,EchoAction.Turn],
                    3 => [EchoAction.Salt,EchoAction.Rice,EchoAction.Plum],
                    _ when second => [EchoAction.Reverse,EchoAction.Face,EchoAction.TwoHands],
                    _ => [EchoAction.Face,EchoAction.Reverse,EchoAction.TwoHands]
                };
                Assert.False(j.ExamineEcho(EchoAction.Six));
                Assert.False(j.ExamineEcho(EchoAction.Plum));
                Assert.False(j.ExamineEcho(EchoAction.TwoHands));
                foreach (var step in steps)
                {
                    Assert.True(j.ExamineEcho(step));
                    Assert.True(archive.Save(j));
                    j = archive.Resume();
                    if (step!=EchoAction.Turn) Assert.False(j.ExamineEcho(step));
                }
                Assert.True(j.EchoReady);
                Assert.False(j.LeaveEcho(route==1 ? EchoMark.Seal : EchoMark.Ribbon));
                Assert.True(j.LeaveEcho(chosen.Mark));
                Assert.True(archive.Save(j));
                j = archive.Resume();
                Assert.Equal(chosen,j.EchoResult);
                Assert.Equal(chosen.Memory,j.EchoAccount);
                Assert.False(j.LeaveEcho(second ? site.First.Mark : site.Second.Mark));
                Assert.Equal(before,(j.Level,j.Xp,j.Coins,j.StoryGoal,j.SharedTask,j.Kills,j.TownVisits,j.NextBusSite));
                if (!second) Assert.NotEmpty(j.ReadStory(1));
            }
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PersonalDiscoveryCanPrecedeOrFollowFinalChapter(bool late)
    {
        var j = Start(1);
        void RollCall()
        {
            Assert.True(j.ExamineEcho(EchoAction.Seven));
            Assert.True(j.LeaveEcho(EchoMark.Ribbon));
        }
        if (!late) RollCall();
        Assert.NotEmpty(j.ReadStory(1));
        for (int realm=0;realm<3;realm++)
        {
            j.Travel(realm);
            if (realm<2) { j.Errands[realm]=2; j.Collect(false); }
            j.Investigate();
            for (int i=0;i<4;i++) j.Defeat();
            j.Defeat(true);
            Assert.NotEmpty(j.ReadStory(realm+2));
        }
        j.Travel(0);
        if (late) RollCall();
        Assert.Equal(PartyTask.Finished,j.SharedTask);
        Assert.Contains("Miki",j.EchoAccount);
        Assert.Equal(j.PersonalEcho!.Second.After,j.EchoAccount);
    }

    [Fact]
    public void DifferentOriginsNeverAcceptEachOthersEvidenceOrShareDecisions()
    {
        var group = new[]{Start(1),Start(2),Start(3),Start(5)};
        EchoAction[] first = [EchoAction.Seven,EchoAction.Turn,EchoAction.Salt,EchoAction.Face];
        Assert.Equal(4,group.Select(j => j.PersonalEcho!.Title).Distinct().Count());
        Assert.Equal(8,group.SelectMany(j => new[]{j.PersonalEcho!.First.Mark,j.PersonalEcho.Second.Mark}).Distinct().Count());
        for (int i=0;i<group.Length;i++)
        {
            var j = group[i];
            foreach (var action in first.Where(a => a!=first[i])) Assert.False(j.ExamineEcho(action));
            var party = new SharedStoryProgress();
            party.Receive(j,1,0,SharedDeed.Clue,true,false);
            for (int serial=2;serial<=5;serial++) party.Receive(j,serial,0,SharedDeed.Hunt,true,false);
            party.Receive(j,6,0,SharedDeed.Guardian,true,false);
            Assert.Equal(0,j.EchoProgress);
            j.Travel(1);
            Assert.Equal(1,j.Realm);
            Assert.False(j.ExamineEcho(first[i]));
            j.Travel(0);
            Assert.True(j.ExamineEcho(first[i]));
        }
        Assert.True(group[0].LeaveEcho(EchoMark.Register));
        Assert.All(group.Skip(1),j => Assert.Null(j.EchoResult));
        Assert.Null(Start(4).PersonalEcho);
    }
}

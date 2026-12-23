using Adventure;
using Xunit;
using System.Text.Json.Nodes;

public sealed class HollowEvolutionTests
{
    static Journey Awaken(int route = 3)
    {
        var j = new Journey();
        j.Choose(route);
        for (int i = 0; i < 3; i++)
        {
            j.RecordUse((Discipline)i, true);
            j.Defeat();
        }
        return j;
    }

    static void CompleteTrial(Journey j)
    {
        j.OriginHit(0,1,true,false,1);
        j.OriginHit(0,1,false,false,1);
        j.OriginHit(2,1,false,false,1);
        Assert.True(j.OriginComplete);
    }

    internal static void CompleteCurrentQuest(Journey j)
    {
        switch(j.HollowEvolutionStage)
        {
            case 1:
                j.RecordHollowHit(1,false,false,false,false);
                break;
            case 2:
                j.RecordHollowHit(0,false,true,false,false);
                break;
            case 3:
                j.RecordHollowHit(2,false,false,false,true);
                j.RecordHollowHit(0,true,false,false,true);
                break;
            case 4:
                j.RecordHollowHit(1,false,false,false,true);
                j.ConsumeHollow(true);
                break;
        }
    }

    static void ClearRealm(Journey j, int realm)
    {
        j.Travel(realm);
        j.Investigate();
        for (int i = 0; i < 4; i++)
        {
            j.ConsumeHollow(false);
            j.Defeat();
        }
        j.ConsumeHollow(false);
        j.Defeat(true);
    }

    [Fact]
    public void EvolutionRequiresKillsTrialGuardiansAndHuntWhileReleased()
    {
        var j = Awaken();
        Assert.Equal("Small Hollow",j.HollowTitle);
        Assert.Equal(0,j.HollowEvolutionStage);
        var small = j.HollowFormScale;
        Assert.False(j.ToggleMutation(HollowMutation.Talons));
        Assert.False(j.EvolveHollow());
        Assert.True(j.ConsumeHollow(false));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Medium Hollow",j.HollowTitle);
        Assert.Equal(1,j.HollowEvolutionStage);
        Assert.Equal(0,j.HollowStage);
        Assert.Equal(102,j.MutatedDamage(100,0));
        Assert.Equal((0,4),j.MutationRecovery(0,1,true,false));
        Assert.Equal((0,0),j.MutationRecovery(0,3,false,false));
        Assert.True(j.HollowFormScale.Height > small.Height);
        Assert.False(j.EvolveHollow());
        Assert.True(j.ConsumeHollow(false));
        Assert.False(j.CanEvolve);
        Assert.True(j.RecordHollowHit(1,false,false,false,false));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Large Hollow",j.HollowTitle);
        Assert.Equal(2,j.HollowEvolutionStage);
        Assert.Equal(103,j.MutatedDamage(100,0));
        Assert.Equal((4,0),j.MutationRecovery(0,3,false,false));
        Assert.Equal((0,0),j.MutationRecovery(0,1,true,false));
        var large = j.HollowFormScale;
        Assert.False(j.EvolveHollow());
        j.ConsumeHollow(true);
        Assert.False(j.HuntedInRelease);
        Assert.False(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(0,false,true,false,false));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Menos Grande",j.HollowTitle);
        Assert.Equal(3,j.HollowEvolutionStage);
        Assert.Equal(1,j.HollowStage);
        Assert.True(j.HollowFormScale.Height > large.Height);
        var menos = j.HollowFormScale;
        Assert.True(j.ToggleMutation(HollowMutation.Talons));
        Assert.False(j.ToggleMutation(HollowMutation.Glands));
        Assert.Equal(114,j.MutatedDamage(100,0));
        Assert.Equal(104,j.MutatedDamage(100,1));
        ClearRealm(j,0);
        Assert.False(j.EvolveHollow());
        Assert.False(j.RecordHollowHit(2,false,false,false,true));
        CompleteTrial(j);
        Assert.False(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(0,true,false,false,true));
        Assert.False(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(2,false,false,false,true));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Adjuchas",j.HollowTitle);
        Assert.Equal(4,j.HollowEvolutionStage);
        Assert.True(j.HollowFormScale.Width > menos.Width);
        var adjuchas = j.HollowFormScale;
        Assert.True(j.ToggleMutation(HollowMutation.Glands));
        Assert.Equal(120,j.MutatedDamage(100,2));
        Assert.False(j.EvolveHollow());
        ClearRealm(j,1);
        ClearRealm(j,2);
        Assert.Equal(12,j.HollowKills);
        Assert.False(j.EvolveHollow());
        Assert.True(j.ConsumeHollow(true));
        Assert.False(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(1,false,false,false,true));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Vasto Lorde",j.HollowTitle);
        Assert.Equal(5,j.HollowEvolutionStage);
        Assert.True(j.HollowEvolutionComplete);
        Assert.True(j.HollowFormScale.Width < adjuchas.Width);
        Assert.False(j.ConsumeHollow(true));
        Assert.False(j.EvolveHollow());
        Assert.True(j.ToggleMutation(HollowMutation.Marrow));
        Assert.False(j.ToggleMutation(HollowMutation.Siphon));
        Assert.True(j.ToggleMutation(HollowMutation.Glands));
        Assert.True(j.ToggleMutation(HollowMutation.Siphon));
        Assert.Equal((9,8),j.MutationRecovery(0,3,false,true));
        Assert.Equal((0,8),j.MutationRecovery(0,1,true,false));
        Assert.Equal((0,0),j.MutationRecovery(2,3,true,true));
        Assert.Equal((9,0),j.MutationRecovery(0,3,false,false));
        Assert.Equal("Hollow",j.Race);
    }

    [Fact]
    public void MutationsSurviveTravelAndReloadWhileInvalidDataFailsClosed()
    {
        string path = Path.GetTempFileName();
        try
        {
            var j = Awaken();
            ClearRealm(j,0);
            j.Travel(1);
            for (int form=0; form<3; form++)
            {
                CompleteCurrentQuest(j);
                Assert.True(j.EvolveHollow());
            }
            j.ToggleMutation(HollowMutation.Marrow);
            Assert.True(j.Save(path));
            var saved = Journey.Load(path);
            Assert.Equal(1,saved.Realm);
            Assert.Equal(5,saved.HollowKills);
            Assert.Equal(1,saved.HollowStage);
            Assert.Equal(3,saved.HollowEvolutionStage);
            Assert.True(saved.HasMutation(HollowMutation.Marrow));
            Assert.False(saved.ToggleMutation((HollowMutation)32));
            string json = File.ReadAllText(path);
            File.WriteAllText(path,json.Replace("\"MutationBits\":4","\"MutationBits\":15"));
            var repaired = Journey.Load(path);
            Assert.Equal(0,repaired.EquippedMutations);
            Assert.Equal(1,repaired.Realm);
            Assert.True(repaired.ToggleMutation(HollowMutation.Siphon));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(5)]
    public void MutationEffectsNeverApplyOutsideTheAwakenedHollow(int route)
    {
        var j = route == 0 ? new Journey() : Awaken(route);
        if (route == 0) j.Choose(3);
        Assert.False(j.ConsumeHollow(true));
        Assert.False(j.RecordHollowHit(1,false,false,false,true));
        Assert.False(j.EvolveHollow());
        Assert.False(j.ToggleMutation(HollowMutation.Talons));
        Assert.Equal(100,j.MutatedDamage(100,0));
        Assert.Equal(j.Race,j.HollowTitle);
    }

    [Theory]
    [InlineData(1,"Menos Grande")]
    [InlineData(2,"Adjuchas")]
    [InlineData(3,"Vasto Lorde")]
    public void LegacySavedRankMigratesWithoutLosingMutationOrStory(int oldRank, string title)
    {
        string path = Path.GetTempFileName();
        try
        {
            var j = Awaken();
            CompleteTrial(j);
            for (int realm=0; realm<3; realm++) ClearRealm(j, realm);
            j.ConsumeHollow(true);
            for (int form=0; form<5; form++)
            {
                CompleteCurrentQuest(j);
                Assert.True(j.EvolveHollow());
            }
            Assert.True(j.ToggleMutation(HollowMutation.Marrow));
            Assert.True(j.Save(path));
            var legacy = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            legacy.Remove("EvolutionSchema");
            legacy.Remove("PackMarks");
            legacy["Evolved"] = oldRank;
            File.WriteAllText(path,legacy.ToJsonString());
            var restored = Journey.Load(path);
            Assert.Equal(oldRank,restored.HollowStage);
            Assert.Equal(oldRank+2,restored.HollowEvolutionStage);
            Assert.Equal(title,restored.HollowTitle);
            Assert.Equal(3,restored.Cleared);
            Assert.Equal(12,restored.HollowKills);
            Assert.True(restored.HuntedInRelease);
            Assert.True(restored.HasMutation(HollowMutation.Marrow));
            Assert.True(restored.StoryMastery);
            if (oldRank < 3)
            {
                Assert.False(restored.CanEvolve);
                CompleteCurrentQuest(restored);
                Assert.True(restored.EvolveHollow());
                Assert.True(restored.Save(path));
                var upgraded = Journey.Load(path);
                Assert.Equal(oldRank+3,upgraded.HollowEvolutionStage);
                Assert.True(upgraded.HasMutation(HollowMutation.Marrow));
            }
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1,"Medium Hollow")]
    [InlineData(2,"Large Hollow")]
    public void EarlyFormsReloadAsTheirOwnStageRatherThanLegacyRank(int stage, string title)
    {
        string path = Path.GetTempFileName();
        try
        {
            var j = Awaken();
            for (int n=0; n<stage; n++)
            {
                Assert.True(j.ConsumeHollow(false));
                CompleteCurrentQuest(j);
                Assert.True(j.EvolveHollow());
            }
            Assert.True(j.Save(path));
            var restored = Journey.Load(path);
            Assert.Equal(stage,restored.HollowEvolutionStage);
            Assert.Equal(title,restored.HollowTitle);
            Assert.Equal(0,restored.HollowStage);
            Assert.False(restored.StoryMastery);
            Assert.False(restored.EvolveHollow());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OpeningHuntsCountButEvolutionWaitsUntilMasteryMenuIsAccessible()
    {
        var j = Journey.Begin(3);
        Assert.True(j.ConsumeHollow(false));
        Assert.False(j.CanEvolve);
        Assert.False(j.EvolveHollow());
        Assert.DoesNotContain("evolve",j.FinishOpeningFight());
        Assert.NotEmpty(j.ReadStory(0,false));
        Assert.True(j.ConsumeHollow(false));
        Assert.False(j.CanEvolve);
        Assert.DoesNotContain("evolve",j.FinishOpeningFight());
        Assert.Contains("Medium Hollow",j.CrossOpening());
        Assert.Equal(2,j.HollowKills);
        Assert.True(j.CanEvolve);
        Assert.True(j.EvolveHollow());
        Assert.Equal("Medium Hollow",j.HollowTitle);
        Assert.False(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(1,false,false,false,false));
        Assert.True(j.EvolveHollow());
        Assert.Equal("Large Hollow",j.HollowTitle);
        Assert.False(j.CanEvolve);
    }

    [Fact]
    public void EarlierHuntsAndReleasedHitsCannotPayForLaterForms()
    {
        var j=Awaken();
        CompleteTrial(j);
        for(int r=0;r<3;r++)ClearRealm(j,r);
        Assert.True(j.ConsumeHollow(true));
        Assert.True(j.HuntedInRelease);
        Assert.Equal(12,j.HollowKills);
        Assert.False(j.RecordHollowHit(1,false,false,false,true));
        Assert.True(j.EvolveHollow());
        Assert.False(j.CanEvolve);
        Assert.True(j.BindSkill(8,1));
        Assert.Contains("9   ·   Land Fang Shot",j.HollowQuestHint);
        Assert.True(j.RecordHollowHit(1,false,false,false,true));
        Assert.False(j.RecordHollowHit(1,false,false,false,true));
        Assert.True(j.EvolveHollow());
        Assert.False(j.CanEvolve);
        Assert.False(j.RecordHollowHit(2,false,true,false,false));
        Assert.True(j.RecordHollowHit(0,false,false,true,false));
        Assert.True(j.EvolveHollow());
        Assert.False(j.CanEvolve);
        Assert.False(j.RecordHollowHit(2,false,false,false,false));
        Assert.False(j.RecordHollowHit(0,true,false,false,false));
        CompleteCurrentQuest(j);
        Assert.True(j.EvolveHollow());
        Assert.False(j.CanEvolve);
        Assert.False(j.RecordHollowHit(1,false,false,false,false));
        Assert.True(j.RecordHollowHit(1,false,false,false,true));
        Assert.False(j.CanEvolve);
        Assert.Contains("as Adjuchas",j.HollowQuestHint);
        Assert.False(j.ConsumeHollow(false));
        Assert.True(j.ConsumeHollow(true));
        Assert.False(j.ConsumeHollow(true));
        Assert.True(j.EvolveHollow());
        Assert.True(j.HollowEvolutionComplete);
        Assert.False(j.RecordHollowHit(1,false,false,false,true));
        Assert.False(j.CanEvolve);
    }

    [Fact]
    public void EachQuestRestoresItsOwnStepsAndChecksAcrossReload()
    {
        string path=Path.GetTempFileName();
        try
        {
            var j=Awaken();
            CompleteTrial(j);
            for(int r=0;r<3;r++)ClearRealm(j,r);
            var names=new HashSet<string>();
            for(int stage=0;stage<5;stage++)
            {
                Assert.True(names.Add(j.HollowQuestName));
                if(stage==3)
                {
                    Assert.True(j.RecordHollowHit(2,false,false,false,true));
                    Assert.Contains("Space + LMB",j.HollowQuestHint);
                }
                if(stage==4)
                {
                    Assert.True(j.ConsumeHollow(true));
                    Assert.Contains("Fang Shot",j.HollowQuestHint);
                }
                Assert.Equal(stage>0,j.HollowNeedsTechnique);
                Assert.True(j.Save(path));
                var loaded=Journey.Load(path);
                Assert.Equal(j.HollowGoal,loaded.HollowGoal);
                Assert.Equal(j.HollowQuestHint,loaded.HollowQuestHint);
                if(stage>0)Assert.False(loaded.CanEvolve);
                CompleteCurrentQuest(loaded);
                Assert.True(loaded.Save(path));
                j=Journey.Load(path);
                Assert.True(j.CanEvolve);
                Assert.Contains(j.NextStage,j.HollowQuestHint);
                Assert.True(j.EvolveHollow());
            }
            Assert.Equal("Vasto Lorde",j.HollowTitle);
        }
        finally { File.Delete(path); }
    }
}

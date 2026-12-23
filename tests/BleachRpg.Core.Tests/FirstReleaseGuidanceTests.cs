using System;
using Adventure;
using Xunit;

public sealed class FirstReleaseGuidanceTests
{
    static Journey Enter(int route)
    {
        var j=Journey.Begin(route);
        if(route!=3)Assert.True(j.AcceptOpening());
        j.FinishOpeningFight();
        j.ReadStory(0);
        j.FinishOpeningFight();
        Assert.NotEmpty(j.CrossOpening());
        Assert.NotEmpty(j.ReadStory(1));
        Assert.Equal(PartyTask.Release,j.SharedTask);
        return j;
    }
    static void Remove(Journey j,int art)
    {
        int index=Array.IndexOf(j.EquippedSkills(),art);
        Assert.True(index>=0);
        Assert.True(j.BindSkill(index,0));
        Assert.Equal("Equip via F1",j.KeyForArt(art));
    }
    static void Required(Journey j,int id,int done)
    {
        Assert.Equal(id,j.OriginProofArt);
        Remove(j,id);
        var step=j.GuideStep();
        Assert.Equal(id,step.BindArt);
        Assert.Equal(StoryTarget.None,step.Target);
        Assert.Equal((done,3),(step.Done,step.Total));
        Assert.Contains("Bind "+j.Skill(id),step.Instruction);
        Assert.Equal(done,j.OriginStep);
        Assert.True(j.BindSkill(9,id));
        Assert.Equal(StoryTarget.Enemy,j.GuideStep().Target);
        Assert.Equal(0,j.GuideStep().BindArt);
        Assert.Contains("0 ·",j.GuideStep().Instruction);
    }
    [Fact]
    public void FirstQuincyProofsGuideOnlyActualUnboundRequiredArts()
    {
        var j=Enter(2);
        Required(j,1,0);
        Assert.Empty(j.OriginHit(1,1,false,false,9.9f));
        Assert.NotEmpty(j.OriginHit(1,1,false,false,12));
        Assert.Equal(0,j.GuideStep().BindArt);
        Assert.Equal(0,j.OriginProofArt);
        Assert.NotEmpty(j.OriginHit(0,1,true,false,2));
        Required(j,2,2);
        Assert.NotEmpty(j.OriginHit(2,1,false,false,3));
        Assert.True(j.ReleaseUnlocked);
        Assert.Equal(0,j.OriginProofArt);
    }
    [Fact]
    public void FirstHollowReleaseAndMediumFangHaveIndependentBindingsAndProofs()
    {
        var j=Enter(3);
        j.ConsumeHollow(false);j.ConsumeHollow(false);
        Assert.True(j.EvolveHollow());
        Assert.Equal(1,j.HollowEvolutionStage);
        Assert.Equal(1,j.HollowProofArt);
        Remove(j,1);
        var fang=j.HollowObjective();
        Assert.Equal(1,fang.BindArt);
        Assert.Equal(StoryTarget.None,fang.Target);
        Assert.Equal(0,j.OriginStep);
        Assert.True(j.BindSkill(8,1));
        Assert.Equal(0,j.HollowObjective().BindArt);
        Assert.True(j.RecordHollowHit(1,false,false,false,false));
        Assert.True(j.CanEvolve);
        Assert.Equal(0,j.HollowProofArt);
        Assert.Equal(0,j.OriginStep);
        j.ToggleStoryFirst();
        Assert.True(j.StoryFirst);
        Assert.Equal(StoryTarget.Enemy,j.GuideStep().Target);
        Assert.NotEmpty(j.OriginHit(0,1,true,false,2));
        Assert.NotEmpty(j.OriginHit(0,1,false,false,2));
        Required(j,2,2);
        Assert.NotEmpty(j.OriginHit(2,1,false,false,2));
        Assert.True(j.ReleaseUnlocked);
        Assert.Equal(1,j.HollowEvolutionStage);
    }

    [Fact]
    public void LaterPackArtMetadataFollowsOnlyCurrentAuthoredMark()
    {
        var j=Enter(3);
        j.ConsumeHollow(false);j.ConsumeHollow(false);j.ConsumeHollow(false);
        Assert.True(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(1,false,false,false,false));Assert.True(j.EvolveHollow());
        Assert.True(j.RecordHollowHit(0,false,true,false,false));Assert.True(j.EvolveHollow());
        Assert.Equal(3,j.HollowEvolutionStage);
        j.OriginHit(0,1,true,false,1);j.OriginHit(0,1,false,false,1);j.OriginHit(2,1,false,false,1);
        Assert.Equal(2,j.HollowProofArt);
        Remove(j,2);Assert.Equal(2,j.HollowObjective().BindArt);
        Assert.True(j.BindSkill(9,2));
        Assert.True(j.RecordHollowHit(2,false,false,false,true));
        Assert.Equal(0,j.HollowProofArt); // airborne claws, not another art
        Assert.Equal(0,j.HollowObjective().BindArt);
    }
}

using Adventure;
using Xunit;

public sealed class SchoolGoalTests
{
    static Journey Seed(int route,int cleared,bool special=false,bool accepted=false)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=route,Realm=0,Awakened=true,Level=12,Training=3,OriginStep=3,Pages=2,Cleared=cleared,
                SurveyRank=route==2&&special?1:0,SurveyAccepted=route==2&&accepted,
                ArrancarSchema=route==5?1:0,MaskCarving=route==5?(special?4:accepted?3:2):0,
                Remembered=route==5?7:0,PriceStrokes=route==5?2:0,Signatures=route==5&&special?7:0
            }));
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    [Fact]
    public void EverySchoolPlanUsesExactRealAvailabilityAcrossOpeningAndFieldGates()
    {
        int count=0;
        for(int route=1;route<=5;route++){
            var opening=Journey.Begin(route);
            foreach(var school in opening.Schools){
                var plan=opening.GoalPlan(school);
                Assert.False(plan.Ready);Assert.Equal(SchoolGoalAction.Opening,plan.Action);
                Assert.NotEmpty(plan.Next);count++;
            }
            for(int gate=0;gate<=3;gate++){
                var j=Seed(route,gate);
                Assert.Equal(route,j.Route);
                foreach(var school in j.Schools){
                    var plan=j.GoalPlan(school);
                    Assert.Equal(j.CanStudy(school)&&!j.OpeningActive,plan.Ready);
                    Assert.Equal(plan.Ready,plan.Action==SchoolGoalAction.Equip);
                    Assert.Equal(plan.Gates.Length,plan.Gates.Select(g=>g.Caption).Distinct().Count());
                    Assert.NotEmpty(plan.Next);
                }
            }
        }
        Assert.Equal(209,count);
    }
    [Fact]
    public void QuincyPinnedBrokenGloveStartsSurveyBeforeSecondGuardianAndUpdatesActualProof()
    {
        var j=Seed(2,0);var school=j.Schools.Single(s=>s.Name=="Broken Glove");
        Assert.True(j.PinSchool(Array.IndexOf(j.Schools,school)));
        var first=j.GoalPlan(school);
        Assert.False(first.Ready);Assert.Equal(SchoolGoalAction.Quincy,first.Action);
        Assert.Contains("Accept Iori",first.Next);
        Assert.Contains(first.Gates,g=>g.Caption.Contains("Warden Shino")&&!g.Complete);
        Assert.True(j.BeginSurvey());
        var release=new ReleaseState();release.Land(true,false,false,false);Assert.True(release.Start());
        Assert.True(j.RecordSurveyHit(1,false,12,release));
        var proof=j.GoalPlan(school);
        Assert.Contains("1/2",proof.Compact);Assert.Contains("Arrow Rain",proof.Next);
        Assert.False(proof.Ready);Assert.Same(school,j.PinnedSchool);
        Assert.False(j.Study(j.PinIndex));
        j=Seed(2,1,true);
        Assert.Equal(SchoolGoalAction.Guardian,j.GoalPlan(school).Action);
        j=Seed(2,2,true);
        Assert.True(j.GoalPlan(school).Ready);
    }
    [Fact]
    public void ArrancarPinnedBlackAntlersOffersCommissionBeforeAllGuardiansAndNoFalseEquip()
    {
        var j=Seed(5,1);
        var school=j.Schools.Single(s=>s.Name=="Black Antlers");
        Assert.True(j.ResurreccionUnlocked);
        var plan=j.GoalPlan(school);
        Assert.Equal(SchoolGoalAction.Arrancar,plan.Action);Assert.Contains("Accept",plan.Next);
        Assert.False(plan.Ready);
        Assert.True(j.BeginArrancarQuest());
        Assert.Equal(SchoolGoalAction.Arrancar,j.GoalPlan(school).Action);
        Assert.False(j.CanStudy(school));
        j=Seed(5,3,true);
        Assert.True(j.GoalPlan(school).Ready&&j.CanStudy(school));
    }
}

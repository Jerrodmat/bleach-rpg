using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class BattleSetTests
{
    static Journey Seed()
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":4,"Realm":2,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":5,"Cleared":3}""");
            var j=Journey.Load(path);
            Assert.True(j.CanManageBattleSets);
            return j;
        }
        finally {File.Delete(path);}
    }

    static Journey Reload(Journey j,Action<JsonObject>? edit=null)
    {
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            if(edit!=null)
            {
                var json=JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                edit(json);File.WriteAllText(path,json.ToJsonString());
            }
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }

    static void Equip(Journey j,bool b,string school,string discipline,Talent talent,int trophy)
    {
        var a=new Build(3,0,0,3);var fb=new Build(0,3,3,0);
        var pa=new TrainingPlan(new Build(15,0,0,12),TrainingSignature.Breaker);
        var pb=new TrainingPlan(new Build(0,9,18,0),TrainingSignature.Shelter);
        Assert.True(j.EquipPlans(a,fb,b,pa,pb));
        Assert.True(j.Study(Array.FindIndex(j.Schools,s=>s.Name==school)));
        Assert.True(j.ChooseDiscipline(Array.FindIndex(j.Disciplines,d=>d.Name==discipline)));
        Assert.True(j.EquipTalent(talent));Assert.True(j.EquipTrophy(trophy));
        j.BindSkill(b?8:9,14);j.BindSkill(b?9:8,11);
    }

    [Fact]
    public void TwoStoredKitsRestoreOnlySelectedTrainingSlotAndAllLegalChoices()
    {
        var j=Seed();Assert.Null(j.SavedBattleSet(0));
        var original=(j.Route,j.Level,j.Cleared,j.Coins,j.Xp,j.StoryChapter);
        Equip(j,false,"Folded Page","Loose Thread",Talent.Resolve,1);
        var kitA=j.CurrentBattleSet();Assert.True(j.StoreBattleSet(0));
        Equip(j,true,"Flower Pins","Three Leaves",Talent.Mercy,2);
        var kitB=j.CurrentBattleSet();Assert.True(j.StoreBattleSet(1));
        // Neither slot was implicitly applied while recording the other.
        Assert.Equal("Flower Pins",j.ActiveSchool?.Name);
        Assert.Equal(8,Array.IndexOf(j.EquippedSkills(),14));
        j=Reload(j);Assert.True(j.BattleSetAvailable(0)&&j.BattleSetAvailable(1));
        Assert.False(j.EquipBattleSet(2,false));
        var preservedA=(j.BuildA,j.TrainingA);
        Assert.True(j.EquipBattleSet(0,true));
        Assert.True(j.UsingB);
        Assert.Equal(preservedA,(j.BuildA,j.TrainingA));
        Assert.Equal((kitA.Focus,kitA.Training),(j.ActiveBuild,j.ActivePlan));
        Assert.Equal((kitA.SchoolKey,kitA.TechniqueKey,kitA.Talent,kitA.Trophy),
            (j.ActiveSchool?.Name,j.ActiveDiscipline?.Name,j.ActiveTalent,j.Trophy.Id));
        Assert.Equal(kitA.Bar,j.EquippedSkills());
        var preservedB=(j.BuildB,j.TrainingB);
        Assert.True(j.EquipBattleSet(1,false));
        Assert.False(j.UsingB);
        Assert.Equal(preservedB,(j.BuildB,j.TrainingB));
        Assert.Equal((kitB.Focus,kitB.Training),(j.ActiveBuild,j.ActivePlan));
        Assert.Equal((kitB.SchoolKey,kitB.TechniqueKey,kitB.Talent,kitB.Trophy),
            (j.ActiveSchool?.Name,j.ActiveDiscipline?.Name,j.ActiveTalent,j.Trophy.Id));
        Assert.Equal(kitB.Bar,j.EquippedSkills());
        Assert.Equal(original,(j.Route,j.Level,j.Cleared,j.Coins,j.Xp,j.StoryChapter));
        j=Reload(j);
        Assert.Equal("Flower Pins",j.ActiveSchool?.Name);
        Assert.Equal(kitB.Bar,j.EquippedSkills());
        Assert.Equal(kitA.Bar,j.SavedBattleSet(0)!.Bar);
        Assert.Equal(kitB.Bar,j.SavedBattleSet(1)!.Bar);
    }

    [Fact]
    public void SetPreviewComparesActualFieldsAndKeepsRaceMasterySeparate()
    {
        var j=Seed();
        Equip(j,false,"Folded Page","Loose Thread",Talent.Resolve,1);
        Assert.True(j.EquipKeepsake(Keepsake.Bracelet));
        var kit=j.CurrentBattleSet();
        Assert.True(j.StoreBattleSet(0));
        Assert.Empty(Journey.BattleSetChanges(j.CurrentBattleSet(),kit with{Bar=(int[])kit.Bar.Clone()}));
        Assert.True(j.EquipKeepsake(Keepsake.Watch));
        Assert.Empty(Journey.BattleSetChanges(j.CurrentBattleSet(),kit));
        Equip(j,true,"Flower Pins","Three Leaves",Talent.Mercy,2);
        var other=j.CurrentBattleSet();
        var changes=Journey.BattleSetChanges(other,kit);
        Assert.Equal(7,changes.Length);
        Assert.Contains("Release school",changes);
        Assert.Contains("Training & signature",changes);
        Assert.Contains(changes,c=>c.StartsWith("Hotbar ("));
        Assert.Equal(changes,Journey.BattleSetChanges(kit,other));
        Assert.True(j.EquipBattleSet(0,true));
        Assert.Empty(Journey.BattleSetChanges(j.CurrentBattleSet(),kit));
        Assert.Equal(Keepsake.Watch,j.Treasure);
        j=Reload(j);
        Assert.Empty(Journey.BattleSetChanges(j.CurrentBattleSet(),j.SavedBattleSet(0)!));
        Assert.Equal(Keepsake.Watch,j.Treasure);
    }

    [Theory]
    [InlineData("wrong-origin")]
    [InlineData("missing-school")]
    [InlineData("locked-technique")]
    [InlineData("locked-talent")]
    [InlineData("duplicate-key")]
    [InlineData("over-budget")]
    public void MalformedOrUnavailableSetNeverEvictsActiveKitOrGrantsUnlock(string damage)
    {
        var j=Seed();
        Equip(j,false,"Folded Page","Loose Thread",Talent.Resolve,1);
        Assert.True(j.StoreBattleSet(0));
        Equip(j,true,"Flower Pins","Three Leaves",Talent.Mercy,2);
        Assert.True(j.StoreBattleSet(1));var active=j.CurrentBattleSet();
        j=Reload(j,save=>{
            var slot=save["BattleSets"]!.AsArray()[0]!.AsObject();
            switch(damage)
            {
                case "wrong-origin":slot["Route"]=1;break;
                case "missing-school":slot["SchoolKey"]="Not a school";break;
                case "locked-technique":slot["TechniqueKey"]="Margin Note";break;
                case "locked-talent":slot["Talent"]=(int)Talent.Crane;break;
                case "duplicate-key":slot["Bar"]!.AsArray()[1]=slot["Bar"]!.AsArray()[0]!.GetValue<int>();break;
                case "over-budget":slot["Focus"]!.AsObject()["Zanjutsu"]=90;break;
            }
        });
        Assert.Equal(4,j.Route);
        Assert.Null(j.SavedBattleSet(0));Assert.True(j.BattleSetAvailable(1));
        Assert.False(j.EquipBattleSet(0,false));
        Assert.Equal((active.SchoolKey,active.TechniqueKey,active.Talent,active.Trophy,active.Focus,active.Training),
            (j.ActiveSchool?.Name,j.ActiveDiscipline?.Name,j.ActiveTalent,j.Trophy.Id,j.ActiveBuild,j.ActivePlan));
        Assert.Equal(active.Bar,j.EquippedSkills());
    }

    [Fact]
    public void UnawakenedAndUnsavedCharactersCannotCreateBattleSet()
    {
        var j=new Journey();Assert.False(j.StoreBattleSet(0));Assert.False(j.EquipBattleSet(0,false));
        j=Seed();
        j.StartTestRun();Assert.False(j.StoreBattleSet(0));
        Assert.False(j.EquipBattleSet(0,false));
    }
}

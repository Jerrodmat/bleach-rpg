using Adventure;
using Xunit;

namespace BleachRpg.Core.Tests;

public class DraftRehearsalTests
{
    [Fact]
    public void DraftUsesExistingCharacterAndBlocksGrowthAndSaveWithoutChangingOriginal()
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"BellflowerRank":1,"Errands":[3,0,0],"ChosenTalent":6,"Casts":[4,0,0,0],"Uses":[4,4,4,4]}""");
            var j=Journey.Load(file);
            Assert.Equal(60,j.Level);
            int school=Array.FindIndex(j.Schools,s=>s.Name=="Night Arc");
            Assert.True(j.Study(school));
            Build a=new(0,0,0,2),b=new(0,2,1,0);
            TrainingPlan pa=new(new(0,0,0,8),TrainingSignature.Flow),pb=new(new(0,0,8,1),TrainingSignature.Shelter);
            Assert.True(j.EquipPlans(a,default,false,pa,default));
            var draft=new TrainingDraft(a,b,true,pa,pb);
            var copy=j.RehearseDraft(draft);
            Assert.NotNull(copy);
            Assert.True(copy.IsTestRun&&copy.IsDraftRehearsal);
            Assert.Equal(60,copy.Level);Assert.Equal(j.ActiveSchool,copy.ActiveSchool);
            Assert.Equal(pb,copy.ActivePlan);Assert.Equal(b,copy.ActiveBuild);
            Assert.Equal(j.ActiveTalent,copy.ActiveTalent);Assert.Equal(j.EquippedSkills(),copy.EquippedSkills());
            Assert.False(copy.RecordArt(1));Assert.False(copy.RecordUse(Discipline.Arts,false).Changed);
            Assert.False(copy.RecordSignatureTrial(Discipline.Hakuda,false,false,true).Changed);
            Assert.False(copy.RecordMovement(100).Changed);
            Assert.Equal(4,copy.ArtUses(1));Assert.Equal(4,copy.Count(Discipline.Arts));
            Assert.Equal(0,copy.SignatureCount(Discipline.Hakuda));
            Assert.True(copy.BindSkill(0,0));Assert.Equal(1,j.EquippedSkills()[0]);
            Assert.False(copy.Save(file));
            Assert.False(j.UsingB);Assert.Equal(pa,j.ActivePlan);Assert.Equal(default(TrainingPlan),j.TrainingB);
            Assert.Equal(6,(int)j.ActiveTalent);
            Assert.Null(j.RehearseDraft(draft with{FocusB=new(9,0,0,0)}));
            Assert.Null(copy.RehearseDraft(draft));
        }
        finally {File.Delete(file);}
    }

    [Fact]
    public void FullbringDraftRetainsCurrentKeepsakeStrengthWithoutEarningAttunement()
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"MemoriesOfHome":[4,0,0]}""");
            var j=Journey.Load(file);int school=Array.FindIndex(j.Schools,s=>s.Gate==0&&j.CanStudy(s));
            Assert.True(school>=0&&j.Study(school));
            var copy=j.RehearseDraft(new(default,default,false,default,default));
            Assert.NotNull(copy);
            var effect=copy.TouchKeepsake(2,0,false,true);
            Assert.Equal(1.5f,effect.Ward);Assert.Equal(1f,effect.Bind);Assert.False(effect.Mastered);
            Assert.Equal(4,copy.Attunement(Keepsake.Bracelet));Assert.Equal(4,j.Attunement(Keepsake.Bracelet));
        }
        finally {File.Delete(file);}
    }
}

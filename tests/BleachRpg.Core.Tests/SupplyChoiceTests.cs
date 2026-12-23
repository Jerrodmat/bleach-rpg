using Adventure;
using Xunit;
using System.Text.Json;

public sealed class SupplyChoiceTests
{
    static Journey Awaken()
    {
        var j=new Journey();j.Choose(1);
        for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
        return j;
    }
    [Fact]
    public void RestoredRecipesEnableExplicitChoiceWithoutChangingOneChargeOrReward()
    {
        var j=Awaken();var silver=Settlement.All.Single(s=>s.Origin==2);var brass=Settlement.All.Single(s=>s.Origin==4);
        int xp=j.Xp,coins=j.Coins;
        Assert.True(j.SupplyRecipe(1));Assert.False(j.SupplyRecipe(2));Assert.False(j.ChooseSupply(silver,2));
        Assert.True(j.RestorePost(silver,silver.Correct));
        Assert.Equal(FieldSupply.For(1),j.PackedSupply);Assert.True(j.SupplyPacked);
        Assert.True(j.SupplyRecipe(2));Assert.False(j.SupplyRecipe(4));Assert.False(j.ChooseSupply(silver,4));
        Assert.True(j.ChooseSupply(silver,2));Assert.Equal(FieldSupply.For(2),j.PackedSupply);
        Assert.False(j.ChooseSupply(silver,2));Assert.False(j.PackSupply(silver));Assert.True(j.SupplyPacked);
        Assert.True(j.RestorePost(brass,brass.Correct));Assert.Equal(FieldSupply.For(2),j.PackedSupply);
        Assert.True(j.SupplyRecipe(4));Assert.True(j.ChooseSupply(silver,4));Assert.Equal(FieldSupply.For(4),j.PackedSupply);
        Assert.True(j.ChooseSupply(brass,1));Assert.Equal(FieldSupply.For(1),j.PackedSupply);
        Assert.True(j.ChooseSupply(silver,2));Assert.False(j.UseSupply(j.MaxHp*.5f+.01f));
        Assert.True(j.UseSupply(j.MaxHp*.5f));Assert.False(j.UseSupply(1));Assert.False(j.SupplyPacked);
        Assert.True(j.PackSupply(silver));Assert.Equal(FieldSupply.For(1),j.PackedSupply);Assert.True(j.UseSupply(1));
        Assert.True(j.ChooseSupply(brass,4));Assert.True(j.UseSupply(1));Assert.False(j.UseSupply(1));
        Assert.Equal((xp,coins),(j.Xp,j.Coins));
    }
    [Fact]
    public void ChoicePersistsAndOldOrInvalidSavedRecipeStillUsesTrueNativeFallback()
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            var j=Awaken();var silver=Settlement.All.Single(s=>s.Origin==2);
            Assert.True(j.RestorePost(silver,silver.Correct));Assert.True(j.ChooseSupply(silver,2));Assert.True(j.Save(file));
            var loaded=Journey.Load(file);
            Assert.True(loaded.SupplyPacked);Assert.Equal(FieldSupply.For(2),loaded.PackedSupply);
            Assert.True(loaded.UseSupply(1));Assert.True(loaded.Save(file));Assert.False(Journey.Load(file).SupplyPacked);
            foreach(int? origin in new int?[]{null,0,99,4})
            {
                var json=new Dictionary<string,object>{{"Route",1},{"Awakened",true},{"Level",6},{"Training",3},
                    {"OriginStep",3},{"Pages",2},{"RepairedPosts",2},{"Provisioned",true}};
                if(origin.HasValue)json["ProvisionOrigin"]=origin.Value;
                File.WriteAllText(file,JsonSerializer.Serialize(json));
                loaded=Journey.Load(file);
                Assert.True(loaded.SupplyPacked);Assert.Equal(FieldSupply.For(1),loaded.PackedSupply);
                Assert.False(loaded.SupplyRecipe(4));
            }
        }
        finally{File.Delete(file);}
    }
    [Fact]
    public void RecipesAreAllDistinctActualExistingEffectsAndRequireRealRestoredKeeper()
    {
        var j=Awaken();var local=Settlement.All.Single(s=>s.Origin==2);
        var far=Settlement.All.Single(s=>s.Origin==1);
        Assert.True(j.RestorePost(local,local.Correct));
        Assert.False(j.ChooseSupply(far,2));
        Assert.Equal(5,Enumerable.Range(1,5).Select(FieldSupply.For).Distinct().Count());
    }
}

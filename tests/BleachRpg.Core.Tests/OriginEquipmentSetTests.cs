using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class OriginEquipmentSetTests
{
    static Journey Seed(int route,string extra="")
    {
        string path=Path.GetTempFileName();
        try{
            File.WriteAllText(path,$$"""{"Route":{{route}},"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":2,"Realm":0{{extra}}}""");
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    static Journey Reload(Journey j,Action<JsonObject>? edit=null)
    {
        string path=Path.GetTempFileName();
        try{
            Assert.True(j.Save(path));
            if(edit!=null){var data=JsonNode.Parse(File.ReadAllText(path))!.AsObject();edit(data);File.WriteAllText(path,data.ToJsonString());}
            return Journey.Load(path);
        }finally{File.Delete(path);}
    }
    static JsonObject Slot(JsonObject data,int index)=>data["BattleSets"]!.AsArray()[index]!.AsObject();

    [Fact]
    public void FullbringOptInStoresOnlyChoiceAndLegacySetsStayShared()
    {
        var j=Seed(4,",\"MemoriesOfHome\":[4,0,2]");
        Assert.True(j.StoreBattleSet(0)); // ordinary/legacy
        Assert.True(j.StoreBattleSet(1,true)); // bracelet
        Assert.True(j.EquipKeepsake(Keepsake.Watch));Assert.True(j.StoreBattleSet(2,true));
        Assert.Null(j.SavedBattleSet(0)!.OriginGear);
        Assert.Equal(new OriginEquipment(4,(int)Keepsake.Bracelet),j.SavedBattleSet(1)!.OriginGear);
        Assert.Equal(new OriginEquipment(4,(int)Keepsake.Watch),j.SavedBattleSet(2)!.OriginGear);
        Assert.Contains("Origin equipment",Journey.BattleSetChanges(j.CurrentBattleSet(true),j.SavedBattleSet(1)!));
        Assert.Empty(Journey.BattleSetChanges(j.CurrentBattleSet(true),j.SavedBattleSet(0)!));
        j=Reload(j,data=>Slot(data,0).Remove("OriginGear")); // exact older JSON
        Assert.True(j.EquipBattleSet(0,false));Assert.Equal(Keepsake.Watch,j.Treasure);
        Assert.True(j.EquipBattleSet(1,true));Assert.Equal(Keepsake.Bracelet,j.Treasure);
        Assert.Equal(4,j.Attunement(Keepsake.Bracelet));
        Assert.True(j.TouchKeepsake(2,0,false,false).Mastered);
        Assert.True(j.EquipBattleSet(2,false));Assert.Equal(Keepsake.Watch,j.Treasure);
        Assert.True(j.EquipBattleSet(1,false));Assert.Equal(5,j.Attunement(Keepsake.Bracelet));
        j=Reload(j);Assert.Equal(Keepsake.Bracelet,j.Treasure);Assert.Equal(5,j.Attunement(Keepsake.Bracelet));
        Assert.Equal(2,j.Attunement(Keepsake.Wings));
        Assert.True(j.StoreBattleSet(1));Assert.Null(j.SavedBattleSet(1)!.OriginGear);
    }

    [Fact]
    public void QuincyRejectsUnlearnedAndUnknownInscriptionsBeforeAnyEquip()
    {
        var j=Seed(2,",\"LongShots\":2,\"RainHits\":3");
        Assert.Equal(Schrift.Anchor,j.CurrentSchrift);Assert.True(j.StoreBattleSet(0,true));
        Assert.True(j.EquipSchrift(Schrift.Tithe));Assert.True(j.StoreBattleSet(1,true));
        var original=j.CurrentBattleSet(true);
        j=Reload(j,data=>Slot(data,0)["OriginGear"]=new JsonObject{["Route"]=2,["Selection"]=(int)Schrift.Horizon});
        Assert.Null(j.SavedBattleSet(0));Assert.False(j.EquipBattleSet(0,true));
        Assert.Equal(original.OriginGear,j.CurrentBattleSet(true).OriginGear);
        Assert.Equal(2,j.SchriftCount(Schrift.Horizon));Assert.Equal(Schrift.Tithe,j.CurrentSchrift);
        j=Reload(j,data=>Slot(data,1)["OriginGear"]=new JsonObject{["Route"]=4,["Selection"]=1});
        Assert.Null(j.SavedBattleSet(1));Assert.Equal(Schrift.Tithe,j.CurrentSchrift);
    }

    [Fact]
    public void HollowMutationMaskRestoresOnlyEarnedSlotsAndRejectsOverflow()
    {
        var j=Seed(3,",\"Consumed\":3,\"Evolved\":3,\"EvolutionSchema\":1");
        Assert.Equal(1,j.MutationSlots);Assert.True(j.ToggleMutation(HollowMutation.Talons));
        Assert.True(j.StoreBattleSet(0,true));Assert.True(j.ToggleMutation(HollowMutation.Talons));
        Assert.True(j.ToggleMutation(HollowMutation.Marrow));Assert.True(j.StoreBattleSet(1,true));
        Assert.True(j.EquipBattleSet(0,false));Assert.True(j.HasMutation(HollowMutation.Talons));
        Assert.False(j.HasMutation(HollowMutation.Marrow));Assert.Equal(1,j.EquippedMutations);
        Assert.True(j.EquipBattleSet(1,true));Assert.True(j.HasMutation(HollowMutation.Marrow));
        j=Reload(j,data=>Slot(data,0)["OriginGear"]=new JsonObject{["Route"]=3,["Selection"]=15});
        Assert.Null(j.SavedBattleSet(0));Assert.False(j.EquipBattleSet(0,false));
        Assert.True(j.HasMutation(HollowMutation.Marrow));Assert.Equal(3,j.HollowEvolutionStage);Assert.Equal(3,j.HollowKills);
    }

    [Fact]
    public void ArrancarRestoresAspectWithoutGrantingMemoriesAndSoulReaperNeverCaptures()
    {
        var j=Seed(5,",\"ArrancarSchema\":1,\"MaskCarving\":2,\"PriceStrokes\":2,\"Remembered\":2");
        Assert.True(j.ResurreccionUnlocked);Assert.False(j.SegundaEtapa);
        Assert.True(j.EquipAspect(ArrancarAspect.Escorpion));Assert.True(j.StoreBattleSet(0,true));
        Assert.True(j.EquipAspect(ArrancarAspect.Toro));Assert.True(j.StoreBattleSet(1,true));
        j=Reload(j);Assert.True(j.EquipBattleSet(0,true));Assert.Equal(ArrancarAspect.Escorpion,j.Aspect);
        Assert.Equal(Journey.Memory.Sting,j.Memories);Assert.False(j.SegundaEtapa);
        j=Reload(j,data=>Slot(data,1)["OriginGear"]=new JsonObject{["Route"]=5,["Selection"]=99});
        Assert.Null(j.SavedBattleSet(1));Assert.Equal(ArrancarAspect.Escorpion,j.Aspect);
        var reaper=Seed(1);Assert.True(reaper.CanManageBattleSets);
        Assert.False(reaper.CanCaptureOriginGear);Assert.False(reaper.StoreBattleSet(0,true));Assert.True(reaper.StoreBattleSet(0));
        Assert.Null(reaper.SavedBattleSet(0)!.OriginGear);
    }
}

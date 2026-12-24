using Adventure;
using Xunit;

public sealed class TrainingFolioTests
{
    static Journey Load(string? overrides=null)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":1,"Realm":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Cleared":1,"Coins":165,"Xp":37,"ChosenTalent":2,"ChronicleBits":192"""+
                (overrides??"")+"}");
            return Journey.Load(path);
        }
        finally{File.Delete(path);}
    }
    static Journey RoundTrip(Journey j)
    {
        string path=Path.GetTempFileName();
        try{Assert.True(j.Save(path));return Journey.Load(path);}
        finally{File.Delete(path);}
    }
    [Fact]
    public void ThreeAppendOnlyReceiptsKeepOldChoicesAndShareTheExistingSlot()
    {
        bool prior=TrainingFolioBook.Enabled;
        try
        {
            TrainingFolioBook.Enabled=true;var j=Load();
            Assert.Equal(Talent.Mercy,j.ActiveTalent);
            Assert.Equal(0,j.TrainingFolioCount);
            for(int i=0;i<TrainingFolioBook.Offers.Length;i++)
            {
                var perk=TrainingFolioBook.Offers[i];
                Assert.Equal(i+13,(int)perk);
                Assert.False(j.HasTalent(perk));Assert.False(j.EquipTalent(perk));
                Assert.True(j.BuyTrainingFolio(perk));Assert.False(j.BuyTrainingFolio(perk));
                Assert.Equal(165-(i+1)*55,j.Coins);
                Assert.Equal(i+1,j.TrainingFolioCount);
                Assert.Equal(Talent.Mercy,j.ActiveTalent);
                Assert.True(j.HasTalent(perk));
            }
            Assert.True(j.EquipTalent(Talent.FarRhythm)&&j.StoreBattleSet(2));
            Assert.Equal(Talent.FarRhythm,j.ActiveTalent);
            var proof=(j.Cleared,j.StoryChapter,j.ChronicleStage(3),j.Xp,j.Coins);
            TrainingFolioBook.Enabled=false;
            j=RoundTrip(j);
            Assert.Equal(3,j.TrainingFolioCount);Assert.Equal(Talent.None,j.ActiveTalent);
            Assert.NotNull(j.SavedBattleSet(2));Assert.False(j.BattleSetAvailable(2));Assert.False(j.EquipBattleSet(2,false));
            Assert.False(j.BuyTrainingFolio(Talent.CounterBreath));
            TrainingFolioBook.Enabled=true;j=RoundTrip(j);
            Assert.Equal(Talent.FarRhythm,j.ActiveTalent);
            Assert.True(j.BattleSetAvailable(2)&&j.EquipBattleSet(2,true));
            Assert.Equal(proof,(j.Cleared,j.StoryChapter,j.ChronicleStage(3),j.Xp,j.Coins));
            var invalid=Load(",\"TrainingFolioMask\":999");
            Assert.Equal(0,invalid.TrainingFolioCount);
            Assert.False(invalid.BuyTrainingFolio(Talent.FarRhythm));Assert.Equal(165,invalid.Coins);
            Assert.False(invalid.HasTalent(Talent.CounterBreath));Assert.Equal(Talent.Mercy,invalid.ActiveTalent);
        }
        finally{TrainingFolioBook.Enabled=prior;}
    }
    [Fact]
    public void RealExistingTriggerAuthorityRejectsWrongContactAndUsesSharedTimer()
    {
        bool prior=TrainingFolioBook.Enabled;
        try
        {
            TrainingFolioBook.Enabled=true;var j=Load();var tracker=new PassiveTracker();
            foreach(var perk in TrainingFolioBook.Offers)Assert.True(j.BuyTrainingFolio(perk));
            var close=new ReleaseHit(0,1,false,true,false,2,false);
            var far=new ReleaseHit(1,0,false,false,false,10,false);
            var sky=new ReleaseHit(0,3,true,false,false,2,false);
            Assert.True(j.EquipTalent(Talent.CounterBreath));
            Assert.Equal(default,tracker.Trigger(j,0,close,false));
            Assert.Equal(default,tracker.Trigger(j,0,close with{Counter=false},true));
            Assert.Equal(new Journey.ArtPerk(Spirit:10),tracker.Trigger(j,0,close,true));
            Assert.True(j.EquipTalent(Talent.FarRhythm));
            Assert.Equal(default,tracker.Trigger(j,4.99f,far,true));
            Assert.Equal(default,tracker.Trigger(j,5,far with{Range=9.99f},true));
            Assert.Equal(default,tracker.Trigger(j,5,far with{Range=float.NaN},true));
            Assert.Equal(default,tracker.Trigger(j,5,far with{Slot=3},true));
            Assert.Equal(new Journey.ArtPerk(Spirit:10),tracker.Trigger(j,5,far,true));
            Assert.True(j.EquipTalent(Talent.SkyCadence));
            Assert.Equal(default,tracker.Trigger(j,9.99f,sky,true));
            Assert.Equal(default,tracker.Trigger(j,10,sky with{Step=2},true));
            Assert.Equal(default,tracker.Trigger(j,10,sky with{Air=false},true));
            Assert.Equal(default,tracker.Trigger(j,10,sky with{Counter=true},true));
            Assert.Equal(new Journey.ArtPerk(Slot:1,Seconds:2),tracker.Trigger(j,10,sky,true));
            Assert.Equal(default,tracker.Trigger(j,14.99f,sky,true));
            TrainingFolioBook.Enabled=false;
            Assert.Equal(default,tracker.Trigger(j,15,sky,true));
        }
        finally{TrainingFolioBook.Enabled=prior;}
    }
}

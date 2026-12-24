using Adventure;
using Xunit;

public sealed class CompanionBondTests
{
    static Journey Load(int realm=0,int flags=0,int selected=0,int talent=0,string extra="")
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$"{{\"Route\":1,\"Realm\":{realm},\"Cleared\":3,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"RoostFlags\":{flags},\"SelectedSpirit\":{selected},\"ChosenTalent\":{talent}"+extra+"}");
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
    public void ExplicitBothRoostsAndSeparatePerSpiritChoiceRetainOldFamiliar()
    {
        bool old=CompanionBondBook.Enabled;
        try
        {
            CompanionBondBook.Enabled=true;
            var j=Load(0,1,1,0);
            Assert.Equal(1,j.CompanionRoosts(1));Assert.False(j.CompanionBondKnown(1));
            Assert.False(j.ChooseCompanionBond(1,true));Assert.Equal(0,j.SelectedCompanionBond);
            Assert.True(j.DiscoverRoost(1));Assert.Equal(2,j.CompanionRoosts(1));Assert.True(j.CompanionBondKnown(1));
            Assert.True(j.ChooseCompanionBond(1,true));Assert.False(j.ChooseCompanionBond(1,true));
            Assert.Equal(1,j.SelectedCompanionBond);Assert.Equal(Talent.None,j.ActiveTalent);Assert.Equal(0,j.ActiveCompanionBond);
            Assert.Equal(80,j.Coins);Assert.Equal(37,j.Xp);
            Assert.True(j.EquipTalent(Talent.Companion));Assert.Equal(1,j.ActiveCompanionBond);
            Assert.True(j.ChooseCompanionBond(1,false));Assert.Equal(0,j.SelectedCompanionBond);
            Assert.True(j.ChooseCompanionBond(1,true));
            CompanionBondBook.Enabled=false;j=RoundTrip(j);
            Assert.Equal(0,j.ActiveCompanionBond);Assert.True(j.CompanionBondRemembered(1));Assert.Equal(Talent.Companion,j.ActiveTalent);
            Assert.False(j.ChooseCompanionBond(1,false));
            CompanionBondBook.Enabled=true;j=RoundTrip(j);
            Assert.Equal(1,j.ActiveCompanionBond);
            var other=Load(1,63,2,9,",\"FamiliarBondMask\":1");
            Assert.Equal(0,other.SelectedCompanionBond);Assert.False(other.ChooseCompanionBond(1,true));
            Assert.True(other.ChooseCompanionBond(2,true));Assert.Equal(2,other.ActiveCompanionBond);
            Assert.True(other.ChooseCompanion(3));Assert.Equal(0,other.ActiveCompanionBond);
            Assert.True(other.ChooseCompanion(1));Assert.Equal(1,other.ActiveCompanionBond);
            var malformed=Load(0,3,1,9,",\"FamiliarBondMask\":999");
            Assert.Equal(0,malformed.ActiveCompanionBond);Assert.True(malformed.ChooseCompanionBond(1,true));
            Assert.Equal(1,malformed.ActiveCompanionBond);
        }
        finally{CompanionBondBook.Enabled=old;}
    }
    [Fact]
    public void PositivePostDefenseWitnessOnlyAndOneOriginalSharedCooldown()
    {
        bool old=CompanionBondBook.Enabled;
        try
        {
            CompanionBondBook.Enabled=true;
            var j=Load(0,63,1,9);
            var hit=new ReleaseHit(7,0,false,false,false,10,false);
            var witness=new BondContact(true,true,true,true);
            var tracker=new PassiveTracker();
            Assert.Equal(new Journey.ArtPerk(Spirit:8),tracker.Trigger(j,0,hit,true,allowBond:true));
            Assert.True(j.ChooseCompanionBond(1,true));
            Assert.Equal(default,tracker.Trigger(j,4.99f,hit,true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit,true,true)); // pre-damage cannot prove bond
            Assert.Equal(default,tracker.Trigger(j,5,hit,false,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Slot=5},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Slot=6},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Slot=9},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Range=7.999f},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Range=float.NaN},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit with{Range=float.PositiveInfinity},true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit,true,true,witness with{StepCooling=false}));
            Assert.Equal(new Journey.ArtPerk(Step:true),tracker.Trigger(j,5,hit,true,true,witness));
            Assert.Equal(default,tracker.Trigger(j,5,hit,true,true,witness)); // duplicate same input
            Assert.True(j.ChooseCompanionBond(1,false));
            Assert.Equal(default,tracker.Trigger(j,9.99f,hit,true,true)); // switching cannot reset
            Assert.Equal(default,tracker.Trigger(j,10,hit,true,true,witness)); // no generic post double
            Assert.Equal(new Journey.ArtPerk(Spirit:8),tracker.Trigger(j,10,hit,true,true));
            Assert.True(j.ChooseCompanionBond(1,true)); // ordinary/online fallback to old mechanic
            Assert.Equal(new Journey.ArtPerk(Spirit:8),tracker.Trigger(j,15,hit,true,allowBond:false));
            var butterfly=Load(1,63,2,9);Assert.True(butterfly.ChooseCompanionBond(2,true));
            Assert.Equal(default,tracker.Trigger(butterfly,19.99f,hit,true,true,witness));
            Assert.Equal(default,tracker.Trigger(butterfly,20,hit,true,true,witness with{WardCanGrow=false}));
            Assert.Equal(new Journey.ArtPerk(Ward:1),tracker.Trigger(butterfly,20,hit,true,true,witness));
            var manta=Load(2,63,3,9);Assert.True(manta.ChooseCompanionBond(3,true));
            Assert.Equal(default,tracker.Trigger(manta,25,hit,true,true,witness with{Hurt=false}));
            Assert.Equal(new Journey.ArtPerk(Heal:(manta.BaseHp*2+50)/100),tracker.Trigger(manta,25,hit,true,true,witness));
            Assert.Equal(default,tracker.Trigger(manta,29.99f,hit,true,true,witness));
            Assert.True(manta.EquipTalent(Talent.Resolve));Assert.Equal(0,manta.ActiveCompanionBond);
            Assert.Equal(default,tracker.Trigger(manta,30,hit,true,true,witness));
        }
        finally{CompanionBondBook.Enabled=old;}
    }
}

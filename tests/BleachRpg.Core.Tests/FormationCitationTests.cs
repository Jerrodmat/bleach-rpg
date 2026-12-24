using Adventure;
using Xunit;

public sealed class FormationCitationTests
{
    static Journey Load(Banner side,string? further=null)
    {
        string file=Path.GetTempFileName();
        try
        {
            File.WriteAllText(file,
                """{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":1,"Cleared":1,"Coins":42,"Xp":11,"HomeRenown":4,"LanternRenown":6,"Defenses":5,"FactionOathReceipts":1,"ChronicleBits":192,"SelectedSchool":"Night Arc","ProvenSchools":["Night Arc"],"Oath":"""+
                (int)side+",\"WestPosts\":[0,"+(int)side+",0]"+(further??"")+"}");
            return Journey.Load(file);
        }
        finally{File.Delete(file);}
    }
    static Journey Reload(Journey j)
    {
        string file=Path.GetTempFileName();
        try{Assert.True(j.Save(file));return Journey.Load(file);}
        finally{File.Delete(file);}
    }
    static FormationCitationRun Complete(Journey j)
    {
        var r=new FormationCitationRun(j.Allegiance,j.Route,j.Realm,j.ActiveSchool!.Name,10);
        var ally=new object();var enemy=new object();
        Assert.True(r.Rally(ally,enemy,11,true));
        Assert.True(r.Defend(ally,enemy,13,true,true));
        Assert.True(r.Finale(ally,enemy,r.School,14,true,true,12,22,true));
        Assert.True(r.Defeat(ally,enemy,15,true,true));
        return r;
    }

    [Fact]
    public void OnlySameActualFormationAndLiveWindowCanProveTheCitation()
    {
        var r=new FormationCitationRun(Banner.Home,1,1,"Night Arc",10);
        var ally=new object();var enemy=new object();var impostor=new object();
        Assert.False(r.Rally(ally,enemy,float.NaN,true));
        Assert.False(r.Rally(ally,enemy,10,false));
        Assert.False(r.Rally(ally,ally,10,true));
        Assert.False(r.Defend(ally,enemy,11,true,true));
        Assert.True(r.Rally(ally,enemy,11,true));
        Assert.False(r.Rally(impostor,enemy,12,true));
        Assert.False(r.Defend(ally,impostor,12,true,true));
        Assert.False(r.Defend(impostor,enemy,12,true,true));
        Assert.False(r.Defend(ally,enemy,12,false,true));
        Assert.False(r.Defend(ally,enemy,12,true,false));
        Assert.False(r.Finale(ally,enemy,"Night Arc",12,true,true,12,10,true));
        Assert.True(r.Defend(ally,enemy,13,true,true));
        Assert.False(r.Finale(ally,enemy,"Night Arc",14,true,false,12,10,true));
        Assert.False(r.Finale(ally,enemy,"Night Arc",14,true,true,1,10,true));
        Assert.False(r.Finale(ally,enemy,"Night Arc",14,true,true,12,0,true));
        Assert.False(r.Finale(ally,enemy,"Night Arc",14,true,true,12,10,false));
        Assert.False(r.Finale(ally,enemy,"Other",14,true,true,12,10,true));
        Assert.False(r.Finale(ally,impostor,"Night Arc",14,true,true,12,10,true));
        Assert.False(r.Finale(ally,enemy,"Night Arc",100,true,true,12,10,true));
        Assert.True(r.Finale(ally,enemy,"Night Arc",14,true,true,12,10,true));
        Assert.False(r.Defeat(ally,enemy,15,true,false));
        Assert.False(r.Defeat(ally,enemy,15,false,true));
        r.LoseFormation();
        Assert.False(r.Defeat(ally,enemy,15,true,true));
        Assert.Equal(FormationStage.AwaitRally,r.Stage);
        Assert.True(r.Rally(impostor,enemy,16,true));
        Assert.False(r.Defeat(impostor,enemy,17,true,true));
        Assert.True(r.Defend(impostor,enemy,17,true,true));
        Assert.True(r.Finale(impostor,enemy,"Night Arc",18,true,true,12,22,true));
        Assert.True(r.Defeat(impostor,enemy,19,true,true));Assert.True(r.Complete);
        Assert.False(r.Defeat(impostor,enemy,20,true,true));Assert.False(r.Live(20));
    }

    [Fact]
    public void LegacyReceiptsAreIndependentIdempotentAndFlagOffPreservesEarnedSchool()
    {
        bool prior=FormationCitationBook.Enabled;
        try
        {
            FormationCitationBook.Enabled=false;var old=Load(Banner.Home);
            Assert.Equal(1,old.Route);Assert.True(old.Proven(old.ActiveSchool!));
            Assert.Equal(0,old.FormationCitationCount);Assert.False(old.CanStartFormationCitation(Banner.Home));
            FormationCitationBook.Enabled=true;
            foreach(var side in new[]{Banner.Home,Banner.Lantern})
            {
                var j=Load(side);Assert.True(j.CanStartFormationCitation(side));
                Assert.Equal(0,j.FormationCitationCount);var oldFields=(j.Cleared,j.Realm,j.StoryChapter,j.RiftWins,j.WestOwner,j.ChronicleStage(3),j.OathCleared(Banner.Home,0));
                var incomplete=new FormationCitationRun(side,j.Route,j.Realm,j.ActiveSchool!.Name,0);
                Assert.Equal("",j.ClaimFormationCitation(incomplete));
                var run=Complete(j);int xp=j.Xp,coins=j.Coins,rank=j.Reputation(side),other=j.Reputation(side==Banner.Home?Banner.Lantern:Banner.Home);
                Assert.NotEqual("",j.ClaimFormationCitation(run));
                Assert.Equal(xp+30,j.Xp);Assert.Equal(coins+12,j.Coins);Assert.Equal(Math.Min(6,rank+1),j.Reputation(side));
                Assert.Equal(other,j.Reputation(side==Banner.Home?Banner.Lantern:Banner.Home));
                Assert.Equal(oldFields,(j.Cleared,j.Realm,j.StoryChapter,j.RiftWins,j.WestOwner,j.ChronicleStage(3),j.OathCleared(Banner.Home,0)));
                Assert.Equal("Night Arc",j.FormationCitation(side)?.Name);Assert.Equal(1,j.FormationCitationCount);
                Assert.Equal("",j.ClaimFormationCitation(run));Assert.False(j.CanStartFormationCitation(side));
                FormationCitationBook.Enabled=false;
                var disabled=Reload(j);Assert.Equal("Night Arc",disabled.FormationCitation(side)?.Name);
                Assert.False(disabled.CanStartFormationCitation(side));Assert.Equal(j.Coins,disabled.Coins);
                FormationCitationBook.Enabled=true;j=Reload(disabled);
                Assert.Equal(1,j.FormationCitationCount);Assert.Equal("Night Arc",j.FormationCitation(side)?.Name);
                Assert.False(j.CanStartFormationCitation(side));
            }
            var malformed=Load(Banner.Home,",\"HomeFormationSchool\":\"nonexistent\"");
            Assert.Equal(0,malformed.FormationCitationCount);Assert.Equal(42,malformed.Coins);
        }
        finally{FormationCitationBook.Enabled=prior;}
    }
}

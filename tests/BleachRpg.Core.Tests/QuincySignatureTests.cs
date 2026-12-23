using Adventure;
using Xunit;

public sealed class QuincySignatureTests
{
    static Journey Ready(int cleared,string key="")
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$$"""
                {"Route":2,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,
                 "Cleared":{{cleared}},"SelectedSchool":"{{key}}"}
                """);
            return Journey.Load(path);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("Polar Shift",1,"Uryu Ishida","Mirror Arrow","Reverse Injury")]
    [InlineData("Forked Future",3,"Yhwach","First Omen","Chosen Ending")]
    public void TheyAreExistingSelectableCombatSchoolsWithStableSaveIds(
        string key,int gate,string character,string opener,string finale)
    {
        var j=Ready(gate);
        int index=Array.FindIndex(j.Schools,s=>s.Name==key);
        Assert.True(index>=0);
        Assert.False(Ready(gate-1).Study(index));
        Assert.True(j.Study(index));
        var s=j.ActiveSchool!;
        Assert.Contains(character,s.Title);
        Assert.Equal(key,s.Name);
        Assert.Equal(gate,s.Gate);
        Assert.Equal(s,Ready(gate,key).ActiveSchool);
        Assert.Equal(opener,j.TechniqueName(11));
        Assert.Equal(finale,j.TechniqueName(12));
        Assert.Equal(School.Offset+index,j.TechniqueVariant(12));

        var release=new ReleaseState();
        release.Land(true,false,false,false);
        Assert.True(release.Start());
        var visual=new ReleaseVisual(2,s.Motif,s.Pattern,0,index);
        Assert.Equal(Manifestation.Bow,visual.At(0));
        Assert.Equal(Manifestation.Bow,visual.At(8));
        var final=visual with { FinalForm=true };
        Assert.Equal(Manifestation.FinalForm,final.At(0));
        Assert.Equal(Manifestation.FinalForm,final.At(8));
        var wings=visual with { Vollstandig=true };
        Assert.Equal(Manifestation.Vollstandig,wings.At(0));
        release.Tick(8);
        Assert.True(release.Active);
        Assert.Contains(key=="Polar Shift"?"Antithesis":"Almighty",
            ReleaseTitles.StageTitle(wings,wings.At(8)));
        var host=new CoopStrikeProgress();
        int v=j.TechniqueVariant(11);
        Assert.True(host.AcceptTechnique(0,11,v,2,100,gate,false,5,out var start));
        Assert.Equal(s.Starter,start);
        Assert.False(host.AcceptTechnique(1,12,v,2,100,gate,false,5,out _));
        Assert.True(host.AcceptTechnique(2,12,v,2,100,gate,true,5,out var finish));
        Assert.Equal(s.Finale,finish);
    }

    [Fact]
    public void AntithesisRequiresARealCounterAndAlmightyRequiresTheSameMarkedFoeLater()
    {
        var uryu=Ready(3,"Polar Shift").ActiveSchool!;
        var king=Ready(3,"Forked Future").ActiveSchool!;
        object foe=new(), other=new();
        var start=new SchoolCast(1,5,false,false,.6f,1,75,default);
        var sequence=new SchoolSequence();
        Assert.True(uryu.Starter.Step);
        Assert.True(uryu.Finale.Heal>0);
        Assert.Equal(Discipline.Hoho,uryu.Stat);
        sequence.Cast(uryu,11,foe,start);
        Assert.Equal(0,sequence.Cast(uryu,12,foe,start with {Time=2}));
        sequence.Cast(uryu,11,foe,start);
        sequence.Contact(foe,true,false);
        Assert.Equal(uryu.Bonus,sequence.Cast(uryu,12,foe,start with {Time=2}));
        Assert.True(king.Finale.Spirit>0);
        Assert.Equal(Discipline.Arts,king.Stat);
        sequence.Cast(king,11,foe,start);
        Assert.Equal(0,sequence.Cast(king,12,foe,start with {Time=2}));
        sequence.Cast(king,11,foe,start);
        Assert.Equal(0,sequence.Cast(king,12,other,start with {Time=3}));
        sequence.Cast(king,11,foe,start);
        Assert.Equal(king.Bonus,sequence.Cast(king,12,foe,start with {Time=3}));
        Assert.Equal(0,sequence.Cast(king,12,foe,start with {Time=3}));
        Assert.NotEqual(uryu.Play,king.Play);
    }
}

using Adventure;
using Xunit;

public sealed class ArrancarPriorityTests
{
    static Journey Ready(int guardians, bool segundaEarned=false)
    {
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,$$"""
                {"Route":5,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,"Cleared":{{guardians}},"Remembered":{{(segundaEarned?7:0)}}}
                """);
            return Journey.Load(path);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("Blue Prowler","Pantera",0,"Desgarrón",false)]
    [InlineData("Flood Shark","Tiburón",1,"Cascada",false)]
    [InlineData("Dark Pinion","Murciélago",1,"Cero Oscuras",false)]
    [InlineData("Black Antlers","Murciélago · Segunda Etapa",3,"Lanza del Relámpago",true)]
    public void NamedFormRetainsGateActualCombatArtAndPartyIdentity(string key,string title,int gate,string finale,bool second)
    {
        var index=Array.FindIndex(SchoolCatalog.Routes[5],s=>s.Name==key);
        Assert.True(index>=0);
        if(gate>0)Assert.False(Ready(gate-1).Study(index));
        if(second)Assert.False(Ready(gate).Study(index));
        var journey=Ready(gate,second);
        Assert.True(journey.Study(index));
        Assert.Equal(title,journey.ReleaseStyleName);
        Assert.Equal(finale,journey.TechniqueName(12));
        Assert.True(journey.BindSkill(9,12));
        var school=journey.ActiveSchool!;
        int variant=journey.TechniqueVariant(12);
        var host=new CoopStrikeProgress();
        Assert.False(host.AcceptTechnique(0,12,variant,5,100,gate,false,0,out _));
        Assert.True(host.AcceptTechnique(0,12,variant,5,100,gate,true,school.Finale.Range,out var accepted));
        Assert.Equal(school.Finale,accepted);
        foreach(bool active in new[]{false,true})
        {
            var selected=new ReleaseVisual(5,school.Motif,school.Pattern,0,index,Segunda:active);
            var remote=ReleaseVisual.Read(5,selected.Flags(4),out float age);
            var stage=active?Manifestation.Segunda:Manifestation.Resurreccion;
            Assert.Equal(stage,remote.At(age));
            var label=ReleaseTitles.StageTitle(remote,stage);
            Assert.StartsWith(ReleaseVisual.Label(stage),label);
            Assert.EndsWith(second?"Murciélago":title,label);
            Assert.Equal(active,label.Contains("Segunda Etapa"));
        }
    }
}

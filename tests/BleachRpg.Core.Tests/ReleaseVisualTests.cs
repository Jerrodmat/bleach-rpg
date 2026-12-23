using Adventure;
using Xunit;

public sealed class ReleaseVisualTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void BurstGrowsWithEachEarnedStageAndSurvivesPartyUpdates(int race)
    {
        int last=race switch { 2=>2, 3=>5, 4=>Journey.AttunementGoal, _=>1 };
        for(int index=-1;index<SchoolCatalog.Routes[race].Length;index++)
        {
            float previous=-1;
            for(int rank=0;rank<=last;rank++)
            {
                var visual=new ReleaseVisual(race,Motif.Star,Pattern.Duel,0,index,
                    Bankai:race==1 && rank==1,FinalForm:race==2 && rank==1,
                    Vollstandig:race==2 && rank==2,Segunda:race==5 && rank==1,
                    Progress:race is 3 or 4 ? rank : 0);
                Assert.True(visual.BurstPower>previous);
                if(rank==0)Assert.Equal(0f,visual.BurstPower);
                if(rank==last)Assert.Equal(1f,visual.BurstPower);
                previous=visual.BurstPower;
                int flags=visual.Flags(.65f);
                Assert.Equal(0,flags&4095);
                var remote=ReleaseVisual.Read(race,flags|4095,out float age);
                Assert.Equal(.65f,age,3);
                Assert.Equal(visual.BurstPower,remote.BurstPower);
                Assert.Equal(index,remote.Index);
            }
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void UnknownProgressBitsFallBackToTheBaseBurst(int race)
    {
        foreach(int variant in new[]{6,7})
            Assert.Equal(0f,ReleaseVisual.Read(race,variant<<20,out _).BurstPower);
    }

    [Theory]
    [InlineData(1,"Shikai")]
    [InlineData(2,"Bow")]
    [InlineData(3,"Ravenous Instinct")]
    [InlineData(4,"Fullbring")]
    [InlineData(5,"Resurrección")]
    public void BaseFormNeverAdvancesOnTheReleaseClock(int race,string sequence)
    {
        var release=new ReleaseState();
        var visual=new ReleaseVisual(race,Motif.Star,Pattern.Duel,0);
        release.Land(true,false,false,false);
        Assert.True(release.Start());
        List<string> seen=[];
        for(int step=0;step<48;step++)
        {
            Assert.True(release.Active);
            Assert.False(release.Start());
            var label=ReleaseVisual.Label(visual.At(ReleaseState.Duration-release.Remaining));
            if(seen.LastOrDefault()!=label)seen.Add(label);
            release.Tick(.25f);
        }
        Assert.Equal(sequence,string.Join('|',seen));
        Assert.False(release.Active);
        Assert.Equal(0,release.Charge);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SoulReaperSelectionSurvivesLatePartyJoinsWithOrWithoutASchool(bool bankai)
    {
        var blades=SchoolCatalog.Routes[1];
        for(int index=-1;index<blades.Length;index++)
        {
            var school=index<0?null:blades[index];
            var local=new ReleaseVisual(1,school?.Motif??Motif.Bell,school?.Pattern??Pattern.Duel,0,index,bankai);
            var expected=bankai?Manifestation.Bankai:Manifestation.Shikai;
            foreach(float age in new[]{0f,3.95f,4f,4.05f,11.95f,12f})
            {
                int flags=local.Flags(age);
                Assert.Equal(0,flags&4095);
                var remote=ReleaseVisual.Read(1,flags|4095,out float elapsed);
                Assert.Equal(age,elapsed,3);
                Assert.Equal(local,remote);
                Assert.Equal(expected,local.At(age));
                Assert.Equal(expected,remote.At(elapsed));
                string title=ReleaseTitles.StageTitle(remote,remote.At(elapsed));
                Assert.StartsWith(expected.ToString(),title);
                if(school!=null)
                    Assert.EndsWith(bankai?school.AdvancedTitle??school.Title:school.Title,title);
            }
        }
    }

    [Theory]
    [InlineData(2,false,false,false,"Bow")]
    [InlineData(2,true,false,false,"Final Form")]
    [InlineData(2,false,true,false,"Vollständig")]
    [InlineData(5,false,false,false,"Resurrección")]
    [InlineData(5,false,false,true,"Segunda Etapa")]
    public void DefaultReleaseKeepsItsSelectedFormAcrossLateJoins(int race,bool final,bool wings,bool segunda,string expected)
    {
        var visual=new ReleaseVisual(race,Motif.Star,Pattern.Duel,race==5?2:0,
            FinalForm:final,Vollstandig:wings,Segunda:segunda);
        foreach(float age in new[]{0,1.95f,2,5,8,11.95f,12})
        {
            var remote=ReleaseVisual.Read(race,visual.Flags(age)|4095,out float elapsed);
            Assert.Equal(visual,remote);
            Assert.Equal(age,elapsed,3);
            Assert.Equal(expected,ReleaseTitles.StageTitle(remote,remote.At(elapsed)));
        }
    }

    [Fact]
    public void StageAndSchoolSurvivePartyUpdatesWithoutTouchingMovementBits()
    {
        int total=0;
        for(int race=1;race<=5;race++)
        foreach(var school in SchoolCatalog.Routes[race])
        {
            total++;
            int variants=race switch { 2=>3,5=>6,_=>1 };
            for(int variant=0;variant<variants;variant++)
            {
                int index=Array.IndexOf(SchoolCatalog.Routes[race],school);
                var local=new ReleaseVisual(race,school.Motif,school.Pattern,race==5?variant%3:0,index,
                    FinalForm:race==2 && variant==1,Vollstandig:race==2 && variant==2,
                    Segunda:race==5 && variant>=3);
                foreach(float age in new[]{0,1.95f,2,3.95f,4,5,8,11.95f,12})
                {
                    int flags=local.Flags(age);
                    Assert.Equal(0,flags&4095);
                    var remote=ReleaseVisual.Read(race,flags|4095,out float elapsed);
                    Assert.Equal(local,remote);
                    Assert.Same(school,remote.Equipped);
                    Assert.Equal(local.At(age),remote.At(elapsed));
                    if(race is 2 or 5)
                    {
                        var expected=race==5 ? variant>=3 ? Manifestation.Segunda : Manifestation.Resurreccion :
                            variant==2 ? Manifestation.Vollstandig : variant==1 ? Manifestation.FinalForm : Manifestation.Bow;
                        Assert.Equal(expected,remote.At(elapsed));
                        Assert.StartsWith(ReleaseVisual.Label(expected),ReleaseTitles.StageTitle(remote,expected));
                    }
                }
            }
        }
        Assert.Equal(209,total);
    }

    [Fact]
    public void InvalidVariantsAndSchoolIdsDoNotCreateAdvancedForms()
    {
        foreach(int race in new[]{1,2,5})
        {
            var remote=ReleaseVisual.Read(race,-1,out var age);
            Assert.Equal(12,age);
            Assert.Null(remote.Equipped);
            Assert.Equal(race switch { 1=>Manifestation.Shikai, 2=>Manifestation.Bow, _=>Manifestation.Resurreccion },
                remote.At(age));
        }
    }

    [Fact]
    public void EverySchoolHasItsOwnLightAndParticleMotionWithoutColour()
    {
        var schools=SchoolCatalog.Routes.SelectMany(r=>r).ToArray();
        var art=schools.Select(s=>SchoolLight.Designs[s.Name]).ToArray();
        Assert.Equal(209,art.Select(a=>(a.Path,a.Border)).Distinct().Count());
        Assert.Equal(209,art.Select(a=>(a.Shape,a.Flight)).Distinct().Count());
        Assert.All(schools,s=>Assert.False(string.IsNullOrWhiteSpace(s.Title)));
        Assert.Equal(209,schools.Select(s=>s.Title).Distinct().Count());
        var frost=schools.Single(s=>s.Name=="Rime Crown");
        Assert.Equal("Hyōrinmaru",frost.Title);
        Assert.Equal("Daiguren Hyōrinmaru",frost.AdvancedTitle);
    }
}

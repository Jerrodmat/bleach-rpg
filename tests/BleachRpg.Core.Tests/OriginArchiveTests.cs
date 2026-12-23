using Adventure;
using Xunit;

public sealed class OriginArchiveTests : IDisposable
{
    readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("origin-");
    public void Dispose() => directory.Delete(true);

    [Fact]
    public void SwitchingKeepsEveryJourneyAndPreservesTheOriginal()
    {
        string path = Path.Combine(directory.FullName,"journey-v1.json");
        var original = new Journey();
        original.Choose(2);
        original.RecordUse(Discipline.Arts,true);
        Assert.True(original.Save(path));
        var old = File.ReadAllBytes(path);
        var archive = new JourneyArchive(directory.FullName);
        Assert.Equal(2, archive.Resume().Route);
        for(int route=1; route<=5; route++)
        {
            var j=archive.Read(route)!;
            Assert.Equal(route==2?1:0,j.Training);
            j.Jobs[0]=route%4;
            j.Defeat();
            Assert.True(archive.Save(j));
            Assert.Equal(route,archive.Resume().Route);
        }
        var resumed=new JourneyArchive(directory.FullName);
        Assert.Equal(5,resumed.Resume().Route);
        for(int route=1; route<=5; route++)
        {
            var j=resumed.Read(route)!;
            Assert.Equal(route,j.Route);
            Assert.Equal(1,j.Kills);
            Assert.Equal(route%4,j.Jobs[0]);
        }
        Assert.Equal(old,File.ReadAllBytes(path));
    }

    [Fact]
    public void UnreadableOrMislabeledSlotsAreNotReplaced()
    {
        var archive=new JourneyArchive(directory.FullName);
        string path=Path.Combine(directory.FullName,"journey-origin-4.json");
        File.WriteAllText(path,"{");
        Assert.Null(archive.Read(4));
        Assert.Equal("{",File.ReadAllText(path));
        Assert.True(archive.Read(1)!.Save(path));
        Assert.Null(archive.Read(4));
        Assert.Null(archive.Read(0));
        Assert.Null(archive.Read(6));
    }

    [Fact]
    public void FirstTrialFillsOneReleaseThenLiveHitsMustRebuildIt()
    {
        var power=new ReleaseState();
        Assert.False(power.Start());
        power.Land(true,false,false,false);
        Assert.True(power.Start());
        power.Tick(6);
        Assert.Equal(.5f,power.Gauge);
        power.Land(false,true,true,false);
        Assert.False(power.Start());
        power.Tick(10);
        Assert.False(power.Active);
        Assert.Equal(0,power.Charge);
        power.Land(false,true,true,false);
        power.Land(false,false,true,false);
        power.Land(false,false,false,true);
        power.Land(false,false,false,false);
        Assert.Equal(96,power.Charge);
        Assert.False(power.Start());
        power.Land(false,false,false,true);
        Assert.Equal(100,power.Charge);
        Assert.True(power.Start());
        Assert.Equal(0,power.Charge);
    }
}

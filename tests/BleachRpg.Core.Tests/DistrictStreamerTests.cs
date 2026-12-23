using Adventure;
using Xunit;

public class DistrictStreamerTests
{
    readonly HashSet<DistrictCell> active = [];
    readonly List<DistrictCell> loads = [];
    readonly List<DistrictCell> evictions = [];
    readonly DistrictStreamer<DistrictCell> stream;

    public DistrictStreamerTests()
    {
        stream = new(cell => {
            Assert.True(cell.Streamable);
            Assert.True(active.Add(cell));
            loads.Add(cell);
            return cell;
        }, cell => {
            Assert.True(active.Remove(cell));
            evictions.Add(cell);
        });
    }

    [Theory]
    [InlineData(-5000, -8)]
    [InlineData(-192, -1)]
    [InlineData(-64.001f, -1)]
    [InlineData(-64, 0)]
    [InlineData(63.999f, 0)]
    [InlineData(64, 1)]
    [InlineData(192, 2)]
    [InlineData(1024, 8)]
    [InlineData(5000, 8)]
    public void GridCentersOnCrossingAndClampsAtWorldEdge(float meters, int index)
    {
        var cell = WorldLayout.CellAt(meters, meters);
        Assert.Equal(new DistrictCell(index, index), cell);
        Assert.Equal(index * 128, cell.CenterX);
        Assert.Equal(index * 128, cell.CenterZ);
    }

    [Fact]
    public void SpawnHasImmediateNeighborsThenOnePreloadPerTick()
    {
        stream.Step(0, 8, 0, 0);
        Assert.Equal(8, active.Count);
        Assert.DoesNotContain(default(DistrictCell), active);
        Assert.All(active, c => Assert.True(Math.Abs(c.X)<=1 && Math.Abs(c.Z)<=1));
        for (int i=1; i<=16; i++)
        {
            stream.Step(0, 0, 60, 0);
            Assert.Equal(8+i, active.Count);
        }
        Assert.Equal(new DistrictCell(2, 0), loads[8]);
        for (int i=0; i<60; i++) stream.Step(-42, 37, -100, 80);
        Assert.Equal(24, loads.Count);
        Assert.Empty(evictions);
    }

    [Fact]
    public void CrossingTheSameSeamRepeatedlyDoesNotRebuildTheNeighborhood()
    {
        for (int i=0; i<30; i++) stream.Step(63, 0, 20, 0);
        for (int i=0; i<60; i++)
        {
            int count = loads.Count;
            stream.Step(i%2==0 ? 65 : 63, 0, 0, 0);
            Assert.InRange(loads.Count-count, 0, 1);
        }
        Assert.Equal(29, loads.Count);
        Assert.Empty(evictions);
    }

    [Fact]
    public void TeleportRetiresOldGeometryBeforePreloadCompletes()
    {
        stream.Step(0, 0, 0, 0);
        stream.Step(1024, -1024, 0, 0);
        Assert.Equal(8, evictions.Count);
        Assert.Equal(4, active.Count);
        Assert.Contains(new DistrictCell(8,-8), active);
        for (int i=0; i<40; i++) stream.Step(1024, -1024, 100, -100);
        Assert.Equal(9, active.Count);
        stream.Step(float.NaN, 0, 0, 0);
        Assert.Equal(9, active.Count);
        stream.Step(0, 0, 0, 0);
        Assert.Equal(8, active.Count);
        Assert.Equal(17, evictions.Count);
    }

    [Fact]
    public void RapidTravelAlwaysHasNearbyPhysicsAndABoundedResidentSet()
    {
        for (int z=-8; z<=8; z++)
        for (int x=-8; x<=8; x++)
        {
            var center = new DistrictCell(x,z);
            stream.Step(center.CenterX, center.CenterZ, 100, 0);
            Assert.InRange(active.Count, 3, 49);
            Assert.All(active, c => Assert.True(Math.Abs(c.X-x)<=3 && Math.Abs(c.Z-z)<=3));
            for (int dx=-1; dx<=1; dx++)
            for (int dz=-1; dz<=1; dz++)
            {
                var cell = new DistrictCell(x+dx,z+dz);
                if (cell.Streamable) Assert.Contains(cell, active);
            }
        }
    }
}

using Adventure;
using Xunit;

public sealed class SchriftTests
{
    static Journey Awaken(int route)
    {
        var j = new Journey();
        j.Choose(route);
        for (int i = 0; i < 3; i++)
        {
            j.RecordUse((Discipline)i, true);
            j.Defeat();
        }
        Assert.True(j.Awakened);
        return j;
    }

    [Fact]
    public void OnlyAwakenedQuinciesCanInscribe()
    {
        var human = new Journey();
        human.Choose(2);
        foreach (var j in new[] { human, Awaken(1), Awaken(3), Awaken(4), Awaken(5) })
        {
            Assert.Equal(Schrift.None, j.CurrentSchrift);
            Assert.False(j.EquipSchrift(Schrift.Anchor));
            Assert.Equal(Schrift.None, j.RecordSchriftHit(1, false, 16));
        }
        var quincy = Awaken(2);
        Assert.Equal(Schrift.Anchor, quincy.CurrentSchrift);
        Assert.False(quincy.EquipSchrift((Schrift)100));
        Assert.False(quincy.EquipSchrift(Schrift.None));
        Assert.Equal(Schrift.None, quincy.RecordSchriftHit(1, false, 9.99f));
        Assert.Equal(Schrift.None, quincy.RecordSchriftHit(0, false, 15));
    }

    [Theory]
    [InlineData(Schrift.Horizon, 1, false, 10)]
    [InlineData(Schrift.Echo, 0, true, 4)]
    [InlineData(Schrift.Tithe, 2, false, 3)]
    public void TrialsAndLetterPersistIndependently(Schrift letter, int slot, bool air, float distance)
    {
        var j = Awaken(2);
        string path = Path.GetTempFileName();
        try
        {
            Assert.Equal(letter, j.RecordSchriftHit(slot, air, distance));
            Assert.True(j.Save(path));
            j = Journey.Load(path);
            Assert.Equal(1, j.SchriftCount(letter));
            Assert.Equal(letter, j.RecordSchriftHit(slot, air, distance));
            Assert.False(j.EquipSchrift(letter));
            Assert.Equal(letter, j.RecordSchriftHit(slot, air, distance));
            Assert.Equal(Schrift.None, j.RecordSchriftHit(slot, air, distance));
            Assert.Equal(Schrift.Anchor, j.CurrentSchrift);
            Assert.True(j.EquipSchrift(letter));
            Assert.True(j.Save(path));
            j = Journey.Load(path);
            Assert.Equal(letter, j.CurrentSchrift);
            Assert.True(j.EquipSchrift(Schrift.Anchor));
            Assert.True(j.EquipSchrift(letter));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void AnchorHasIndependentTargetTimers()
    {
        var first = new SchriftTarget();
        var second = new SchriftTarget();
        Assert.Equal(Schrift.Anchor, first.Hit(Schrift.Anchor, 0, 1, false, false, 5, 1, 10).Letter);
        Assert.Equal(Schrift.None, first.Hit(Schrift.Anchor, 0, 1, false, false, 5, 2, 10).Letter);
        Assert.Equal(Schrift.Anchor, second.Hit(Schrift.Anchor, 0, 1, false, false, 5, 2, 10).Letter);
        Assert.Equal(Schrift.None, first.Hit(Schrift.Anchor, 0, 1, true, false, 5, 4, 10).Letter);
        Assert.Equal(Schrift.Anchor, first.Hit(Schrift.Anchor, 0, 1, false, false, 5, 4, 10).Letter);
    }

    [Fact]
    public void LetterEffectsRequireTheirOwnTechniques()
    {
        var target = new SchriftTarget();
        int Arrow(float range) => target.Hit(Schrift.Horizon, 1, 0, false, false, range, 0, 100).Damage;
        Assert.Equal(100, Arrow(9.99f));
        Assert.Equal(120, Arrow(10));
        Assert.Equal(140, Arrow(15));
        Assert.Equal(160, Arrow(30));
        Assert.Equal(100, target.Hit(Schrift.Horizon, 0, 3, true, false, 16, 0, 100).Damage);
        Assert.Equal(150, target.Hit(Schrift.Echo, 0, 3, true, false, 16, 0, 100).Damage);
        Assert.Equal(100, target.Hit(Schrift.Echo, 0, 3, true, true, 16, 0, 100).Damage);
        Assert.Equal(100, target.Hit(Schrift.Echo, 0, 2, true, false, 16, 0, 100).Damage);
        Assert.Equal(Schrift.Tithe, target.Hit(Schrift.Tithe, 2, 0, false, false, 4, 0, 100).Letter);
        Assert.Equal(Schrift.None, target.Hit(Schrift.Tithe, 1, 0, false, false, 4, 0, 100).Letter);
    }
}

using Adventure;
using Xunit;

public class MovementProgressTests
{
    static Journey Awaken(int route = 1)
    {
        var j = new Journey();
        j.Choose(route);
        foreach (var d in new[] { Discipline.Arts, Discipline.Hakuda, Discipline.Zanjutsu })
        {
            j.RecordUse(d, true);
            j.Defeat();
        }
        Assert.True(j.Awakened);
        return j;
    }

    [Fact]
    public void NoPreAwakeningXpOrUnearnedPoints()
    {
        var j = new Journey();
        j.Choose(2);
        Assert.False(j.RecordMovement(300).Changed);
        Assert.False(j.EquipMovement(new(0,0,1,0)));
        Assert.Equal(0,j.Mobility.Rank);
        Assert.Equal(9,j.Mobility.SprintSpeed);
        Assert.Equal(0,j.Mobility.TravelSpeed);
        Assert.Equal(1,j.Mobility.Steps);
    }

    [Theory]
    [InlineData(0,1,12,18,8,1)]
    [InlineData(20,2,15,28,12,2)]
    [InlineData(60,3,18,40,18,3)]
    [InlineData(140,4,22,55,25,4)]
    [InlineData(260,5,26,75,35,5)]
    [InlineData(450,6,30,100,50,7)]
    public void SpecializationReachesEachTravelCeiling(int xp, int rank, float sprint,
        float speed, float step, int count)
    {
        var j = Awaken();
        if (xp>0)
        {
            j.RecordMovement(xp-1);
            Assert.Equal(rank-1,j.MovementRank);
            Assert.Equal(xp,j.NextMovementXp);
            Assert.NotEmpty(j.RecordMovement(1).Notice);
        }
        Assert.Equal(rank,j.MovementRank);
        int investment = Math.Min(rank,3);
        Assert.True(j.EquipMovement(new(investment,0,0,0)));
        Assert.Equal(sprint,j.Mobility.SprintSpeed);
        Assert.Equal(speed,j.Mobility.TravelSpeed);
        Assert.True(j.EquipMovement(new(0,0,investment,0)));
        Assert.Equal(step,j.Mobility.StepRange);
        Assert.Equal(count,j.Mobility.Steps);
        Assert.True(j.Mobility.TravelSpeed<speed);
        Assert.Equal(3,j.Level);
    }

    [Fact]
    public void CombatMasteryBoostsMovementButFocusSwapsCannotInvalidateIt()
    {
        var j = Awaken(5);
        j.RecordMovement(10);
        j.RecordUse(Discipline.Hoho,false);
        Assert.Equal(20,j.MovementScore);
        Assert.Equal(2,j.MovementRank);
        Assert.True(j.EquipMovement(new(0,1,1,1)));
        var before = j.Mobility;
        Assert.True(j.Equip(default,new(0,3,0,0),true));
        Assert.Equal(before,j.Mobility);
        Assert.False(j.EquipMovement(new(0,1,1,2)));
        Assert.False(j.EquipMovement(new(1,1,1,0)));
        Assert.False(j.EquipMovement(new(-1,0,3,0)));
        Assert.Equal(before,j.Mobility);
        Assert.False(j.RecordMovement(-2).Changed);
        Assert.True(j.RecordMovement(int.MaxValue).Changed);
        Assert.Equal(450,j.MovementScore);
        Assert.False(j.RecordMovement(1).Changed);
        Assert.False(j.EquipMovement(new(4,0,0,0)));
        Assert.False(j.EquipMovement(new(3,1,3,0)));
        Assert.False(j.EquipMovement(new(3,0,3,5)));
        Assert.True(j.EquipMovement(new(3,0,3,4)));
    }

    [Fact]
    public void CircuitKeepsTheFastestValidTimeInEachRealm()
    {
        var j = Awaken();
        Assert.False(j.RecordCircuit(0));
        Assert.True(j.RecordCircuit(36500));
        Assert.False(j.RecordCircuit(39000));
        Assert.True(j.RecordCircuit(32000));
        j.Examined[0] = true;
        for(int i=0;i<4;i++)j.Defeat();
        j.Defeat(true);
        j.Travel(1);
        Assert.Equal(0,j.BestCircuitMs);
        Assert.True(j.RecordCircuit(41500));
        j.Travel(0);
        Assert.Equal(32000,j.BestCircuitMs);
    }

    [Fact]
    public void ProgressRoundTripsAndInvalidOrMissingMovementDataKeepJourney()
    {
        var j = Awaken(4);
        j.RecordMovement(140);
        Assert.True(j.EquipMovement(new(1,2,1,3)));
        string path = Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            Assert.Equal(j.Mobility,Journey.Load(path).Mobility);
            Assert.True(j.RecordCircuit(21345));
            Assert.True(j.Save(path));
            Assert.Equal(21345,Journey.Load(path).BestCircuitMs);
            var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            json["MovementXp"] = int.MaxValue;
            File.WriteAllText(path,json.ToJsonString());
            var restored = Journey.Load(path);
            Assert.Equal("Fullbringer",restored.Race);
            Assert.Equal(0,restored.MovementXp);
            Assert.Equal(default,restored.Movement);
            json.Remove("MovementXp");
            json.Remove("Movement");
            File.WriteAllText(path,json.ToJsonString());
            Assert.Equal(1,Journey.Load(path).MovementRank);
        }
        finally { File.Delete(path); }
    }
}

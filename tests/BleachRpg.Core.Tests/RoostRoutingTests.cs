using Adventure;
using Xunit;
using System.IO;

public sealed class RoostRoutingTests
{
    [Fact]
    public void RouteHintUsesOnlyExistingRealmAndDiscoveryEligibility()
    {
        var opening=Journey.Begin(1);
        Assert.True(opening.OpeningActive);
        Assert.Equal(RoostRouteAction.Opening,opening.RoostRoute(0));
        string path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var j=Journey.Load(path);
            Assert.Equal(RoostRouteAction.Here,j.RoostRoute(1));
            Assert.Equal(RoostRouteAction.RealmGate,j.RoostRoute(2));
            Assert.Equal(RoostRouteAction.Sealed,j.RoostRoute(4));
            Assert.Equal(RoostRouteAction.None,j.RoostRoute(-1));
            Assert.Equal(RoostRouteAction.None,j.RoostRoute(6));
            Assert.False(j.FoundRoost(1));Assert.False(j.LearnedSkill(6));
            Assert.True(j.DiscoverRoost(1));Assert.Equal(RoostRouteAction.None,j.RoostRoute(1));
            j.Travel(1);Assert.Equal(1,j.Realm);
            Assert.Equal(RoostRouteAction.Here,j.RoostRoute(2));
            Assert.Equal(RoostRouteAction.RealmGate,j.RoostRoute(0));
            Assert.Equal(RoostRouteAction.None,j.RoostRoute(1));
            Assert.Equal(RoostRouteAction.Sealed,j.RoostRoute(4));
        }
        finally{File.Delete(path);}
    }
}

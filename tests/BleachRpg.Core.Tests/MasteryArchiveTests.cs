using Adventure;
using Xunit;

/// <summary>Exercise the shared archive with all five builds and an interrupted invasion.</summary>
public sealed class MasteryArchiveTests
{
    [Fact]
    public void SwitchingOriginsKeepsEachPowerAndRivalInItsOwnJourney()
    {
        var dir=Directory.CreateTempSubdirectory("mastery-");
        try
        {
            var archive=new JourneyArchive(dir.FullName);
            for(int route=1;route<=Journey.RouteCount;route++)
            {
                var j=archive.Read(route)!;
                Assert.False(j.Awakened);
                for(int i=0;i<3;i++)
                {
                    j.RecordUse((Discipline)i,true);
                    j.Defeat();
                }
                Assert.True(j.JoinFaction(route%2==0?Banner.Lantern:Banner.Home));
                for(int i=0;i<3;i++)j.PatrolKill();
                j.AdvanceRift(route);
                j.DefeatInvader(RiftPhase.Herald,0);
                switch(route)
                {
                    case 1:
                        var lesson=new BellflowerTrial(1);
                        for(int beat=0;beat<lesson.Goal;beat++)
                        {
                            lesson.Tick(lesson.Impact);
                            Assert.True(lesson.Answer());
                        }
                        Assert.True(j.AcceptBellflower(lesson));
                        break;
                    case 2:
                        for(int hit=0;hit<3;hit++)j.RecordSchriftHit(0,true,8);
                        Assert.True(j.EquipSchrift(Schrift.Echo));
                        break;
                    case 3:
                        for(int kill=0;kill<3;kill++)j.ConsumeHollow(false);
                        for(int form=0;form<3;form++){
                            HollowEvolutionTests.CompleteCurrentQuest(j);
                            Assert.True(j.EvolveHollow());
                        }
                        Assert.True(j.ToggleMutation(HollowMutation.Marrow));
                        break;
                    case 4:
                        Assert.True(j.EquipKeepsake(Keepsake.Watch));
                        break;
                    case 5:
                        j.OriginHit(1,0,false,false,3);
                        j.OriginHit(2,0,false,false,3);
                        j.OriginHit(0,1,true,false,3);
                        ArrancarQuestTests.EarnRelease(j);
                        Assert.True(j.EquipAspect(ArrancarAspect.Toro));
                        break;
                }
                Assert.True(archive.Save(j));
            }
            var reload=new JourneyArchive(dir.FullName);
            Assert.Equal(5,reload.Resume().Route);
            for(int route=5;route>=1;route--)
            {
                var j=reload.Read(route)!;
                Assert.Equal(route,j.Route);
                Assert.Equal(route==1?1:0,j.SpiritBond);
                Assert.Equal(route==2?Schrift.Echo:Schrift.None,j.CurrentSchrift);
                Assert.Equal(route==3,j.HasMutation(HollowMutation.Marrow));
                Assert.Equal(route==4,j.Treasure==Keepsake.Watch);
                Assert.Equal(route==5?ArrancarAspect.Toro:ArrancarAspect.Halcon,j.Aspect);
                Assert.Equal(route%2==0?Banner.Lantern:Banner.Home,j.Allegiance);
                Assert.Equal(RiftPhase.Rival,j.Invasion);
                Assert.Equal(Journey.RiftDuration-route,j.RiftSeconds);
                j.DefeatInvader(RiftPhase.Rival,route==4?1:0);
                Assert.True(reload.Save(j));
            }
            for(int route=1;route<=5;route++)
                Assert.Equal(route==4?1:0,reload.Read(route)!.RivalResistance);
        }
        finally { dir.Delete(true); }
    }
}

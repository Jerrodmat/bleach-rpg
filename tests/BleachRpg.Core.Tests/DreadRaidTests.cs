using Adventure;
using System.Text.Json;
using Xunit;

public class DreadRaidTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void EveryWindowHasAReadablePatternAndTheLastOneEndsTheAttempt(int realm)
    {
        foreach(bool second in new[]{false,true})
        {
            var raid=new RaidProgress(realm,true);
            raid.BeginSeals(0,second);
            raid.Tick(1,2,3);
            for(int round=1;round<=RaidProgress.MaxRounds;round++)
            {
                Assert.Equal(round,raid.Round);
                var wave=(round%2==1)^second ? RaidPhase.Retreat : RaidPhase.Gather;
                Assert.Equal(wave,raid.Phase);
                Assert.Null(raid.Tick(raid.Until-.01f,2,0));
                Assert.Equal(wave,raid.Tick(raid.Until,2,0));
                for(int i=0;i<(second?2:1);i++)
                {
                    Assert.Equal(RaidPhase.Echo,raid.Phase);
                    Assert.Equal((round-1+i)%SignatureProgress.Count(realm),raid.Beat);
                    Assert.Equal(0,raid.Damage(400,400,999));
                    Assert.Equal(RaidPhase.Echo,raid.Tick(raid.Until,2,0));
                }
                Assert.Equal(RaidPhase.Exposed,raid.Phase);
                Assert.Equal(second?400:200,raid.Damage(400,400,999));
                Assert.Equal(100,raid.Damage(400,400,115));
                raid.Tick(raid.Until-.1f,1,0);
                Assert.Equal(115,raid.Damage(400,400,115));
                raid.Tick(raid.Until,0,0); // stepping out cannot pause the clock
            }
            Assert.Equal(RaidPhase.Failed,raid.Phase);
            Assert.Equal(0,raid.Damage(400,400,999));
            raid.Tick(1000,3,3);
            Assert.Equal(RaidPhase.Failed,raid.Phase);
        }
    }

    [Fact]
    public void DreadPaintMatchesTheStolenPatternsAndHasSafeGround()
    {
        for(int realm=0;realm<3;realm++)
        for(int beat=0;beat<SignatureProgress.Count(realm);beat++)
        {
            int danger=0,safe=0;
            for(int x=-11;x<=11;x++)
            for(int z=-11;z<=11;z++)
            {
                bool hit=RaidProgress.Threat(realm,RaidPhase.Echo,beat,x,z);
                Assert.Equal(SignatureProgress.Hits(realm,beat,x,0,z,TollPattern.Returning),hit);
                if(hit)danger++;
                else if(x*x+z*z<=100)safe++;
            }
            Assert.True(danger>30 && safe>20);
        }
        Assert.True(RaidProgress.Threat(0,RaidPhase.Retreat,0,5,0));
        Assert.False(RaidProgress.Threat(0,RaidPhase.Gather,0,2,0));
        Assert.True(RaidProgress.Threat(0,RaidPhase.Gather,0,2.35f,0));
        Assert.False(RaidProgress.Threat(0,RaidPhase.Seals,0,12,0));
    }

    // A rotation budget, not a prediction of human survival. Two bow strings
    // plus arts in range. A trained solo archer resets Star Arrow on each
    // finisher. No release, trophy, ambush, faction or perfect counter bonus.
    static int HalfDamage(int level,int count,bool specialized)
    {
        int power=14+2*level;
        var stats=specialized
            ? new TrainingStats(new(3,0,0,3),new(5,0,0,5),new(20,0,0,20))
            : new TrainingStats(new(1,2,2,1),new(4,4,4,4),new(8,8,8,8));
        var raid=new RaidProgress(2,true);
        raid.Tick(0,count,3);
        int total=0;
        for(int i=0;i<RaidProgress.MaxRounds;i++)
        {
            raid.Tick(raid.Until,count,0);
            raid.Tick(raid.Until,count,0);
            Assert.Equal(RaidPhase.Exposed,raid.Phase);
            int Hit(int raw,Discipline d)=>count*raid.Damage(64000,64000,stats.Damage(raw,d));
            var flow=new CombatFlow();
            float clock=0;
            for(int n=0;n<6;n++)
            {
                var beat=flow.Strike(clock,2);
                total+=Hit(Balance.Basic(power,2,flow,beat.PowerPercent),Discipline.Zanjutsu);
                clock+=beat.Recovery;
            }
            // A regular archer gets another shot after the 2 s cooldown.
            // With Zanjutsu, fire at the start and after both finishers.
            int arrows=stats.RefreshShot(true)?3:2;
            int nova=i%2==0?1:0;
            var starfall=Technique.Get(11,2);
            total+=arrows*Hit(3*power,Discipline.Arts)+Hit(2*power,Discipline.Arts)
                +Hit(starfall.Damage(power),Discipline.Arts)+nova*Hit(5*power,Discipline.Arts);
            clock+=.18f*(arrows+1+nova)+.28f;
            Assert.True(clock<RaidProgress.Opening);
            Assert.True(arrows*10+20+starfall.Cost+40*nova<=100+clock*11);
            raid.Tick(raid.Until,count,0);
        }
        return total;
    }

    [Fact]
    public void SoloNeedsInvestmentAndSmallPartiesHaveRoomForMisses()
    {
        int easiest=RaidProgress.Health(0,true)/2,hardest=RaidProgress.Health(2,true)/2;
        Assert.True(HalfDamage(100,1,false)<easiest);
        Assert.InRange(HalfDamage(100,1,true),hardest,hardest*11/10);
        Assert.True(HalfDamage(90,2,false)>=hardest*11/10);
        Assert.True(HalfDamage(70,3,false)>=hardest*11/10);
        Assert.True(HalfDamage(45,2,false)<easiest);
    }

    [Fact]
    public void OldClearsGrantTrophiesAndDreadUpgradesPersistAtLevelCap()
    {
        var j=JsonSerializer.Deserialize<Journey>(
            """{"Route":1,"Level":100,"Training":3,"Awakened":true,"Cleared":3,"RaidFlags":1}""")!;
        Assert.NotNull(Journey.ValidateSave(j));
        Assert.Equal(default,j.Trophy);
        Assert.Equal(new[]{new BossTrophy(1,2),new BossTrophy(2,1),new BossTrophy(3,1)},j.OwnedTrophies());
        Assert.False(j.EquipTrophy(4));
        Assert.True(j.EquipTrophy(1));
        Assert.Equal(2,j.Trophy.Rank);
        j.Travel(2);
        Assert.True(j.EquipTrophy(3));
        Assert.Equal(1,j.Trophy.Rank);
        j.WinRaid();
        Assert.Equal(2,j.Trophy.Rank);
        Assert.Contains("+6% art damage",j.TrophyNotice);
        Assert.Contains("Equipped upgrade",j.TrophyNotice);
        for(int i=0;i<4;i++)
        {
            string result=j.WinRaid(true);
            Assert.DoesNotContain("XP",result);
            Assert.Contains("+100 coins",result);
            Assert.Equal(Math.Min(5,3+i),j.Trophy.Rank);
        }
        string path=Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            var restored=Journey.Load(path);
            Assert.Equal(new BossTrophy(3,5),restored.Trophy);
            Assert.Equal(115,restored.Trophy.Damage(100,1,0,false));
            Assert.Equal(100,restored.Trophy.Damage(100,0,3,false));
            Assert.Equal(2,restored.TrophyRank(0));
            Assert.Equal(1,restored.TrophyRank(1));
            Assert.True(restored.EquipTrophy(0));
            Assert.Equal(default,restored.Trophy);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CorruptTrophyFieldsAreDiscardedWithoutLosingTheCharacter()
    {
        var j=JsonSerializer.Deserialize<Journey>(
            """{"Route":1,"Level":100,"Training":3,"Awakened":true,"Cleared":1,"RaidFlags":1,"DreadWins":[999,-1,2],"TrophySlot":3}""")!;
        Assert.Same(j,Journey.ValidateSave(j));
        Assert.Equal(2,j.TrophyRank(0));
        Assert.Equal(0,j.TrophyRank(2));
        Assert.Equal(default,j.Trophy);
    }

    [Fact]
    public void TrophiesCannotStackOrDoubleCountCountersAsFinishers()
    {
        Assert.False(new Journey().EquipTrophy(1));
        Assert.False(new BossTrophy(1,6).Valid);
        Assert.False(new BossTrophy(0,1).Valid);
        Assert.Equal(130,new BossTrophy(1,5).Damage(100,0,3,false));
        Assert.Equal(100,new BossTrophy(1,5).Damage(100,0,3,true));
        Assert.Equal(150,new BossTrophy(2,5).Damage(100,0,3,true));
        Assert.Equal(100,new BossTrophy(2,5).Damage(100,0,3,false));
    }

    [Fact]
    public void LaterPatrolsPursueAtRangeButStillCommitToTheFullWarning()
    {
        Assert.Equal(1,EnemyProgress.Pursuit(1,0,8,true));
        Assert.Equal(1,EnemyProgress.Pursuit(1,2,3,true));
        Assert.Equal(1,EnemyProgress.Pursuit(1,2,8,false));
        Assert.True(EnemyProgress.Pursuit(1,2,8,true)*3.65f>6.4f);
        Assert.True(EnemyProgress.Strike(2,2).Recovery<EnemyProgress.Strike(1,2).Recovery);
        Assert.True(EnemyProgress.Strike(3,2).Damage>EnemyProgress.Strike(1,2).Damage);
        Assert.Equal((9,1.7f),EnemyProgress.Strike(3,0));
    }
}

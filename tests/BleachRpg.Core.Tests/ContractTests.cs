using Adventure;
using System.Text.Json.Nodes;
using Xunit;

public sealed class ContractTests
{
    static Journey AfterChoir(int route = 1)
    {
        var j = new Journey();
        j.Choose(route);
        for (int n = 0; n < 3; n++)
        {
            j.RecordUse((Discipline)n, true);
            j.Defeat();
        }
        for (int realm = 0; realm < 3; realm++)
        {
            j.Travel(realm);
            j.Investigate();
            for (int n = 0; n < 4; n++) j.Defeat();
            j.Defeat(true);
        }
        Assert.Equal((3, 8, 35), (j.Cleared, j.Level, j.Xp));
        return j;
    }

    static int Earned(Journey j) => (j.Level - 1) * (10 * j.Level + 40) + j.Xp;

    static Journey Reload(Journey j, Action<JsonObject>? edit = null)
    {
        string path = Path.GetTempFileName();
        try
        {
            Assert.True(j.Save(path));
            if (edit != null)
            {
                var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                edit(json);
                File.WriteAllText(path, json.ToJsonString());
            }
            return Journey.Load(path);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CheckpointSelectorUsesExistingPartialReceiptsAcrossEarlierRematchesAndCurrentHunt()
    {
        var j=AfterChoir();
        Assert.Empty(j.SavedContractCheckpoints());
        j.Travel(Contracts.Get(8).Realm);
        for(int step=0;step<3;step++)Assert.NotEmpty(j.CreditContract(8,step));
        int tokens=j.ContractTokens(0);
        int repeat=j.ContractXp(8);
        Assert.NotEmpty(j.CreditContract(8,0));
        Assert.Equal(repeat-(repeat+2)/5,j.ContractRemainingXp(8,1));
        j.Travel(Contracts.Get(10).Realm);
        Assert.NotEmpty(j.CreditContract(10,0));
        Assert.Equal(10,j.ContractTier);
        Assert.Equal(new[]{8,10},j.SavedContractCheckpoints());
        var loaded=Reload(j);
        Assert.Equal(new[]{8,10},loaded.SavedContractCheckpoints());
        Assert.Equal(10,loaded.ContractTier);
        loaded.Travel(Contracts.Get(8).Realm);
        int before=Earned(loaded);
        int remaining=loaded.ContractRemainingXp(8,1);
        Assert.Empty(loaded.CreditContract(8,0));
        Assert.NotEmpty(loaded.CreditContract(8,1));
        Assert.NotEmpty(loaded.CreditContract(8,2));
        Assert.Equal(remaining,Earned(loaded)-before);
        Assert.Equal(tokens+1,loaded.ContractTokens(0));
        Assert.Equal(new[]{10},loaded.SavedContractCheckpoints());
        Assert.Equal(10,loaded.ContractTier);
    }

    [Fact]
    public void LevelSyncScalesOnlyCombatAndDoesNotRewriteBuildsOrSaves()
    {
        var j=AfterChoir();
        for(int tier=8;tier<=98;tier+=2){
            j.Travel(Contracts.Get(tier).Realm);
            for(int step=0;step<3;step++)j.CreditContract(tier,step);
        }
        var plan=new TrainingPlan(new Build(20,0,20,7),TrainingSignature.Breaker);
        Assert.True(j.EquipPlans(default,default,false,plan,default));
        int hp=j.MaxHp;
        for(int tier=8;tier<=100;tier+=2){
            j.SyncContract(tier);
            Assert.Equal(tier,j.CombatLevel);
            Assert.Equal(tier/2-3,j.CombatPlan.Points.Spent);
            Assert.Equal(100,j.Level);
            Assert.Equal(plan,j.ActivePlan);
            Assert.Equal(2*tier+14,j.Power);
            Assert.Equal(j.CombatPlan.Points,j.Stats.Training);
            Assert.Equal(j.CombatPlan.Points.Zanjutsu>=8?TrainingSignature.Breaker:TrainingSignature.None,j.ActiveSignature);
        }
        j.SyncContract(8);
        Assert.Equal(new Build(1,0,0,0),j.CombatPlan.Points);
        Assert.Equal(204+4*j.Rank(Discipline.Hakuda),j.MaxHp);
        var restored=Reload(j);
        Assert.Equal((100,hp,plan),(restored.CombatLevel,restored.MaxHp,restored.CombatPlan));
        j.SyncContract(0);
        Assert.Equal(hp,j.MaxHp);
        Assert.Equal(TrainingSignature.None,new TrainingPlan(new(20,0,0,0),TrainingSignature.Anchor).AtLevel(58).Signature);
    }

    [Fact]
    public void OnlyLargePartiesGetAThirdRegularFoeAndTheStoryRosterStaysIntact()
    {
        var tier=Contracts.Get(20);
        Assert.Equal(new[]{0,0,0},tier.Pack(0,3));
        Assert.Equal(new[]{0,0},tier.Pack(0,2));
        Assert.Equal(tier.Wave(2),tier.Pack(2,4));
        Assert.Single(Contracts.Get(100).Pack(0,4));
        Assert.Equal(28,CoopStrikeProgress.BonusLimit(6));
        Assert.Equal(30,CoopStrikeProgress.BonusLimit(8));
        Assert.Equal(58,CoopStrikeProgress.BonusLimit(100));
    }

    [Fact]
    public void AlternateRoadSharesCheckpointAndPaysNamedBountyOnlyOnce()
    {
        var j=AfterChoir();
        for(int tier=8;tier<=100;tier+=2){
            var hunt=Contracts.Get(tier);
            j.Travel(hunt.Realm);
            int tokens=j.ContractTokens(hunt.Realm);
            bool bounty=tier is >=60 and <100;
            if(hunt.HasDetour){
                var foe=Contracts.Enemy(tier,Assert.Single(hunt.Pack(1,1,true)));
                Assert.Equal(bounty,foe.Guardian);
                Assert.Equal(!bounty,foe.Elite);
            }
            j.CreditContract(tier,0,detour:true);
            j.CreditContract(tier,1,detour:true);
            j=Reload(j);
            Assert.Equal(bounty,j.BountyPaid(tier));
            Assert.Empty(j.CreditContract(tier,1));
            j.CreditContract(tier,2,soloMs:76000);
            Assert.Equal(tokens+(bounty?2:1),j.ContractTokens(hunt.Realm));
        }
        int total=Enumerable.Range(0,3).Sum(j.ContractTokens);
        foreach(int tier in new[]{60,100}){
            j.Travel(Contracts.Get(tier).Realm);
            for(int step=0;step<3;step++)j.CreditContract(tier,step,detour:true,soloMs:82000);
        }
        j=Reload(j);
        Assert.Equal(76000,j.ChampionBestMs);
        Assert.Equal(total+2,Enumerable.Range(0,3).Sum(j.ContractTokens));
    }

    [Fact]
    public void UntouchedRewardsAnyActualCleanGuardianWaveIncludingOptionalDetour()
    {
        var j=AfterChoir();
        // Use actual sequential contract prerequisites, without earning any
        // clean guardian title en route. The low-tier detour is only an elite.
        for(int tier=8;tier<60;tier+=2)
        {
            j.Travel(Contracts.Get(tier).Realm);
            for(int step=0;step<3;step++)
                j.CreditContract(tier,step,clean:tier==40&&step==1,detour:tier==40);
            Assert.Empty(j.ContractTitle);
        }
        const int target=60;
        var hunt=Contracts.Get(target);
        Assert.Equal(target,j.ContractTier);
        Assert.True(Contracts.Enemy(target,Assert.Single(hunt.Pack(1,1,true))).Guardian);
        Assert.DoesNotContain(hunt.Wave(1),kind=>Contracts.Enemy(target,kind).Guardian);
        Assert.DoesNotContain(hunt.Wave(2),kind=>Contracts.Enemy(target,kind).Guardian);
        j.Travel(hunt.Realm);
        int tokens=j.ContractTokens(hunt.Realm);
        int coins=j.Coins;
        j.CreditContract(target,0,clean:true,detour:true);
        Assert.Empty(j.ContractTitle);
        Assert.Contains("Bounty +1 token",j.CreditContract(target,1,clean:false,detour:true));
        Assert.Empty(j.ContractTitle);
        j.CreditContract(target,2,clean:false,detour:true);
        Assert.Equal(tokens+2,j.ContractTokens(hunt.Realm));

        // A clean direct route cannot earn a guardian title from an elite.
        for(int step=0;step<3;step++)j.CreditContract(target,step,clean:true);
        Assert.Empty(j.ContractTitle);
        Assert.Equal(tokens+3,j.ContractTokens(hunt.Realm));

        // The repeat detour has already paid its one-time bounty, but can
        // still earn the first clean guardian title at the actual checkpoint.
        j.CreditContract(target,0,clean:true,detour:true);
        Assert.Contains("Untouched",j.CreditContract(target,1,clean:true,detour:true));
        Assert.Equal("Untouched",j.ContractTitle);
        Assert.Equal(tokens+3,j.ContractTokens(hunt.Realm));
        Assert.Empty(j.CreditContract(target,1,clean:true,detour:true));
        j=Reload(j);
        Assert.Equal("Untouched",j.ContractTitle);
        Assert.Equal(2,j.ContractStep(target));
        Assert.Equal(tokens+3,j.ContractTokens(hunt.Realm));
        Assert.Equal(coins,j.Coins);
        j.CreditContract(target,2,clean:true,detour:true);
        Assert.Equal(tokens+4,j.ContractTokens(hunt.Realm));
        j.CreditContract(target,0,clean:true,detour:true);
        Assert.DoesNotContain("Untouched",j.CreditContract(target,1,clean:true,detour:true));
        Assert.Equal("Untouched",j.ContractTitle);
        Assert.Equal(tokens+4,j.ContractTokens(hunt.Realm));
    }

    [Fact]
    public void RosterMatchesPlannerAcrossAllTiers()
    {
        // Totals over all 47 levels, one row per kind, generated from progression/model.js.
        int[] expectedHp = [32850,42703,147812,459855,39416,65692,164238,525550,36131,49270,180658,591243];
        int[] expectedHit = [3553,3198,7817,8528,4263,5330,7107,8883,3908,4263,8173,9238];
        var names = new HashSet<string>();
        for (int kind = 0; kind < 12; kind++)
        {
            int hp = 0, hit = 0, last = 0;
            for (int tier = 8; tier <= 100; tier += 2)
            {
                var e = Contracts.Enemy(tier, kind);
                Assert.Equal(kind, e.Kind);
                Assert.True(e.Hp > last);
                Assert.InRange(e.Warning, .8f, 1.4f);
                Assert.NotEmpty(e.Cue);
                Assert.True(e.Strength >= 2 * tier + 14);
                Assert.False(e.Elite && e.Guardian);
                last = e.Hp;
                hp += e.Hp;
                hit += e.Damage;
            }
            Assert.True(names.Add(Contracts.Enemy(8, kind).Name));
            Assert.Equal((expectedHp[kind], expectedHit[kind]), (hp, hit));
        }
        var elite = Contracts.Enemy(40, 6);
        Assert.Equal(("Seal Magistrate",2670,118,132), (elite.Name, elite.Hp, elite.Damage, elite.Strength));
        Assert.Equal(680, Contracts.Enemy(8, 2).Hp);
        Assert.Equal(45, Contracts.Enemy(8, 2).Damage);
    }

    [Fact]
    public void AllWavesHaveBoundedPacksAndNoGuardianAdds()
    {
        var names = new HashSet<string>();
        var waves = new HashSet<string>();
        var kinds = new HashSet<int>();
        for (int tier = 8; tier <= 100; tier += 2)
        {
            var c = Contracts.Get(tier);
            Assert.Equal(tier, c.Tier);
            Assert.True(names.Add(c.Name));
            Assert.NotEmpty(c.Objective);
            Assert.InRange(c.Realm, 0, 2);
            Assert.True(waves.Add(string.Join("/", Enumerable.Range(0,3).Select(n => string.Join(",", c.Wave(n).Order())))));
            for (int step = 0; step < 3; step++)
            {
                var pack = c.Wave(step);
                Assert.InRange(pack.Length, 1, 2);
                Assert.True(pack.Count(k => k is 1 or 4 or 9) <= 1);
                Assert.True(pack.Length == 1 || !pack.Any(k => Contracts.Enemy(tier, k).Guardian));
                kinds.UnionWith(pack);
                pack[0] = -1;
                Assert.NotEqual(-1, c.Wave(step)[0]);
            }
        }
        Assert.Equal(12, kinds.Count);
        Assert.Equal(new[] { 0, 1 }, Contracts.Get(8).Wave(1));
        Assert.Equal(new[] { 3, 7, 11 }, Enumerable.Range(0, 3).Select(n => Contracts.Get(100).Wave(n).Single()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void FirstClearsAloneReachCapAndPayOneTokenPerFinish(int route)
    {
        var j = AfterChoir(route);
        int coins = j.Coins;
        for (int tier = 8; tier <= 100; tier += 2)
        {
            Assert.Equal(tier, j.Level);
            Assert.Equal(tier, j.ContractTier);
            Assert.True(j.ContractUnlocked(tier));
            Assert.False(j.ContractUnlocked(tier + 2));
            Assert.False(j.ContractCleared(tier));
            Assert.Equal(tier == 100 ? 0 : 40 * tier + 100, j.ContractXp(tier));
            j.Travel(Contracts.Get(tier).Realm);
            int before = j.ContractTokens(j.Realm);
            for (int step = 0; step < 3; step++)
            {
                Assert.Equal(step, j.ContractStep(tier));
                Assert.NotEmpty(j.CreditContract(tier, step, clean:true));
                Assert.Empty(j.CreditContract(tier, step));
                Assert.Equal(before + (step == 2 ? 1 : 0), j.ContractTokens(j.Realm));
            }
            Assert.True(j.ContractCleared(tier));
            Assert.Equal(0, j.ContractStep(tier));
            Assert.Equal((0, coins), (j.Kills, j.Coins));
            Assert.Equal(tier >= 18, j.ContractTitle.Length > 0);
        }
        j = Reload(j);
        Assert.Equal((100,0,100), (j.Level, j.Xp, j.ContractTier));
        Assert.Equal(47, Enumerable.Range(0,3).Sum(j.ContractTokens));
        Assert.Equal(0, j.ContractXp(8));
        Assert.NotEmpty(j.ContractTitle);
        Assert.True(j.ContractCleared(100));
        Assert.True(j.OwnsBadge(1));
    }

    [Fact]
    public void ChampionLadderCompletionDistinguishesFirstClearFromOptionalRematches()
    {
        var j=AfterChoir(4);
        for(int tier=Contracts.First;tier<Contracts.Last;tier+=2)
        {
            j.Travel(Contracts.Get(tier).Realm);
            for(int step=0;step<3;step++)j.CreditContract(tier,step);
        }
        j.Travel(Contracts.Get(Contracts.Last).Realm);
        Assert.Equal(Contracts.Last,j.ContractTier);
        for(int step=0;step<2;step++)j.CreditContract(Contracts.Last,step);
        Assert.False(j.ContractLadderComplete);
        int tokens=j.ContractTokens(j.Realm);
        Assert.Contains("All 47 contracts complete",j.CreditContract(Contracts.Last,2,soloMs:0));
        Assert.True(j.ContractLadderComplete);
        Assert.Equal(tokens+1,j.ContractTokens(j.Realm));
        j=Reload(j);
        Assert.True(j.ContractLadderComplete);
        Assert.Equal("F2 · Optional solo champion time trial",j.ContractChampionGoal);
        for(int step=0;step<2;step++)j.CreditContract(Contracts.Last,step);
        string rematch=j.CreditContract(Contracts.Last,2,soloMs:61250);
        Assert.DoesNotContain("contracts complete",rematch);
        Assert.Contains("Best",rematch);
        Assert.Equal(tokens+2,j.ContractTokens(j.Realm));
        j=Reload(j);
        Assert.Equal(61250,j.ChampionBestMs);
        Assert.Contains((61.25f).ToString("0.00")+" s",j.ContractChampionGoal);
        Assert.Equal(100,j.ContractTier);
        Assert.Equal(0,j.ContractStep(100));
    }

    [Fact]
    public void CheckpointAndRepeatReceiptsSurviveDeathTravelAndReload()
    {
        var j = AfterChoir();
        Assert.Empty(j.CreditContract(8,0)); // Still in Hueco Mundo.
        j.Travel(0);
        int earned = Earned(j);
        Assert.Empty(j.CreditContract(8,2));
        Assert.NotEmpty(j.CreditContract(8,0));
        Assert.Equal(earned + 84, Earned(j));
        j = Reload(j);
        Assert.Empty(j.CreditContract(8,0));
        Assert.False(j.ContractUnlocked(10));
        Assert.NotEmpty(j.CreditContract(8,1));
        Assert.Equal(earned + 168, Earned(j));
        Assert.NotEmpty(j.CreditContract(8,2));
        Assert.Equal(earned + 420, Earned(j));
        Assert.Equal(168, j.ContractXp(8));
        Assert.NotEmpty(j.CreditContract(8,0));
        j.Travel(1);
        Assert.NotEmpty(j.CreditContract(10,0));
        Assert.Empty(j.CreditContract(8,1));
        j = Reload(j);
        Assert.Equal(1, j.ContractStep(10));
        j.Travel(0);
        Assert.Empty(j.CreditContract(8,0));
        Assert.NotEmpty(j.CreditContract(8,1));
        Assert.NotEmpty(j.CreditContract(8,2));
        Assert.Equal(earned + 420 + 168 + 100, Earned(j));
        Assert.Equal(2, j.ContractTokens(0));
        Assert.Equal(0, j.ContractTokens(1));
        Assert.Equal(10, j.ContractTier);
    }

    [Fact]
    public void BadgesCostRegionalTokensOnlyOnceAndDoNotAffectPower()
    {
        var j = AfterChoir();
        j.Travel(0);
        Assert.False(j.EquipBadge(1));
        for (int pass = 0; pass < 3; pass++)
        {
            Assert.False(j.EquipBadge(2));
            for (int step = 0; step < 3; step++) j.CreditContract(8,step);
        }
        Assert.Equal(1, j.ContractBadge);
        Assert.False(j.EquipBadge(4));
        Assert.True(j.EquipBadge(2));
        Assert.False(j.EquipBadge(3));
        int power = j.Power;
        j = Reload(j);
        Assert.Equal(2, j.ContractBadge);
        Assert.True(j.OwnsBadge(2));
        Assert.True(j.EquipBadge(0));
        Assert.True(j.EquipBadge(2));
        Assert.Equal(0, j.ContractTokens(0));
        Assert.Equal(power, j.Power);
    }

    [Fact]
    public void BadInputAndLegacySavesNeverBypassStoryOrWaveGates()
    {
        var newPlayer = new Journey();
        Assert.False(newPlayer.ContractUnlocked(8));
        Assert.Empty(newPlayer.CreditContract(8,0));
        var j = AfterChoir();
        j.Travel(0);
        foreach (int tier in new[] {int.MinValue,0,7,9,11,102,int.MaxValue})
        {
            Assert.False(j.ContractUnlocked(tier));
            Assert.Empty(j.CreditContract(tier,0));
            Assert.Equal(0, j.ContractXp(tier));
        }
        j = Reload(j, json =>
        {
            json["ContractReceipts"] = null;
            json["PurchasedBadges"] = 255;
            json["ContractBadge"] = 7;
            json["CleanGuardian"] = true;
        });
        Assert.Equal(8, j.ContractTier);
        Assert.Equal(0, j.ContractBadge);
        Assert.False(j.OwnsBadge(7));
        Assert.Empty(j.ContractTitle);
        j = Reload(j, json =>
        {
            var ledger = json["ContractReceipts"]!.AsArray();
            ledger[0] = 3;
            ledger[1] = -1;
            ledger[2] = 6;
        });
        Assert.Equal(10, j.ContractTier);
        Assert.False(j.ContractCleared(12));
        j = Reload(j, json => json.Remove("ContractReceipts"));
        Assert.Equal(8, j.ContractTier);
        Assert.True(j.CanPlayContract(8));
        Assert.Equal(875, Earned(j));
    }
}

namespace Adventure;

public sealed partial class Journey
{
    // Reward already reports XP, levels and unlocks. Measure the coins actually
    // granted by this action so a capped wallet never promises a larger payout.
    internal string WithFightCoins(int previousCoins, string notice)
    {
        int gain = Coins - previousCoins;
        return gain > 0 ? $"{notice} · +{gain} {(gain == 1 ? "coin" : "coins")}" : notice;
    }

    internal string SoloKillReward(bool boss = false)
    {
        int previousCoins = Coins;
        string notice = OpeningActive ? FinishOpeningFight() : Defeat(boss);
        return WithFightCoins(previousCoins, notice);
    }
}

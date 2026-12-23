namespace Adventure;

public sealed partial class Journey
{
    // Test mode lasts for this instance only. Neither archive accepts it.
    internal bool IsTestRun { get; private set; }
    internal void StartTestRun() => IsTestRun = true;

    internal void TestLevelUp(int levels)
    {
        if (!IsTestRun) return;
        for (int i = 0; i < levels && Level < LevelCap; i++)
            Reward(NextXp - Xp, 0, "");
    }

    internal void TestCoins()
    {
        if (IsTestRun) Reward(0, 500, "");
    }

    internal void TestSkipOpening()
    {
        if (!IsTestRun || !OpeningActive) return;
        if (Opening == OpeningStep.Briefing) AcceptOpening();
        if (Opening == OpeningStep.Hunt) FinishOpeningFight();
        if (Opening == OpeningStep.Echo) ReadStory(0);
        if (Opening == OpeningStep.Ambush) FinishOpeningFight();
        if (AcademyExam)
        {
            OriginStep = Origins[Route].Length;
            BellflowerRank = 1;
            ShikaiShown = true;
        }
        CrossOpening();
    }
}

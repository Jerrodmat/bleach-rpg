using Godot;

namespace Adventure;

public partial class Expedition
{
    const string TestLabel = "TEST · F10";

    void OpenAdmin()
    {
        if (duel || Online || OnlineBusy || j.Route == 0) return;
        var list = Menu(j.IsTestRun ? "Admin   /   Test session" : "Admin   /   Solo",
            $"{wardrobe.Name}   ·   {Journey.RouteName(j.Route)}   ·   Level {j.Level}   ·   {j.Coins} coins\n" +
            (j.IsTestRun
                ? "Saving and multiplayer are off. Leaving this session discards all test progress."
                : "Starting a test saves your checkpoint first. You can then experiment without changing your save."));
        panel!.Name = "AdminMenu";
        if (!j.IsTestRun)
        {
            Button(list, "Start test session", () =>
            {
                if (!SaveCharacter())
                {
                    Close();
                    Notify("Could not save checkpoint. Test session canceled.");
                    return;
                }
                saveAt = 0;
                j.StartTestRun();
                hud.PlayerName = TestLabel;
                OpenAdmin();
            });
            Button(list, "Back to game", Close);
            return;
        }

        Button(list, "Restore HP and spirit   /   Reset skill cooldowns", () =>
        {
            life = MaxLife;
            energy = 100;
            Array.Clear(cooldown);
            Array.Clear(extraCooldowns);
            Close();
            Notify("HP and spirit restored   ·   Skills ready");
        });
        if (j.ReleaseUnlocked && !Released)
            Button(list, "Fill release gauge", () =>
            {
                release.Land(true, false, false, false);
                Close();
                Notify("Release ready   ·   V");
            });
        void LevelUp(int count)
        {
            j.TestLevelUp(count);
            life = MaxLife;
            RefreshSkills();
            OpenAdmin();
        }
        Button(list, "Gain 1 level", () => LevelUp(1));
        Button(list, "Gain 5 levels", () => LevelUp(5));
        Button(list, "Add 500 coins", () => { j.TestCoins(); OpenAdmin(); });
        if (j.OpeningActive)
            Button(list, "Skip opening   /   Enter Karakura", () =>
            {
                j.TestSkipOpening();
                Close();
                Build();
                Notify("Test session   ·   Karakura Town");
            });
        Button(list, "Resume test", Close);
        Button(list, "Discard test and return to characters", EndTest);
    }

    void EndTest()
    {
        // Recreate the whole scene so combat, timers and preferences reset too.
        if (j.IsTestRun && GetTree().ReloadCurrentScene() != Error.Ok)
            Notify("Could not reload. Restart the game to leave testing.");
    }
}

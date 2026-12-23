namespace Adventure;

public partial class Expedition
{
    string MasteryName => Form switch
    {
        1 => "Inner World",
        2 => "Schrift",
        3 => "Hollow evolution",
        4 => "Fullbring",
        5 => "Resurrección",
        _ => ""
    };

    void OpenMastery()
    {
        if (duel) return;
        switch (Form)
        {
            case 1: OpenInnerWorld(); break;
            case 2: OpenSchrift(); break;
            case 3: OpenHollowEvolution(); break;
            case 4: OpenFullbring(); break;
            case 5: OpenArrancar(); break;
            default: Notify("Awaken with Nao to unlock mastery."); break;
        }
    }
}

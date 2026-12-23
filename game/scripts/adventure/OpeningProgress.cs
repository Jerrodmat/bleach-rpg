using System.Text.Json.Serialization;

namespace Adventure;

// None includes existing saves. A checkpoint records completed actions, never a live monster.
public enum OpeningStep { None, Briefing, Hunt, Echo, Ambush, Crossing }

public sealed partial class Journey
{
    [JsonInclude] public OpeningStep Opening { get; private set; }
    public bool OpeningActive => Opening != OpeningStep.None;
    public bool OpeningFight => Opening is OpeningStep.Hunt or OpeningStep.Ambush;
    public static int StartForm(int route) => route is 2 or 4 ? 0 : route;
    static int StartRealm(int route) => route switch { 1 => 1, 3 or 5 => 2, _ => 0 };
    public string OpeningPlace => StartRealm(Route) switch
    {
        1 => "Shin’ō Academy", 2 => "Hueco Mundo", _ => "Karakura High School"
    };

    public static Journey Begin(int route)
    {
        if (route < 1 || route > RouteCount) throw new ArgumentOutOfRangeException(nameof(route));
        return new Journey
        {
            Route = route, Realm = StartRealm(route), Awakened = StartForm(route) != 0,
            ArrancarSchema = route==5 ? 1 : 0,
            PlatformSchema = route==4 ? 1 : 0,
            Opening = route == 3 ? OpeningStep.Hunt : OpeningStep.Briefing
        };
    }

    bool ValidOpening() => Route > 0 && Enum.IsDefined(Opening) && Realm == StartRealm(Route)
        && Cleared == 0 && Training == 0 && Progress.All(n => n == 0)
        && (Route != 3 || Opening != OpeningStep.Briefing)
        && Pages == (Opening >= OpeningStep.Ambush ? 1 : 0)
        && Awakened == (StartForm(Route) != 0 || Opening >= OpeningStep.Ambush);

    public string OpeningTitle => AcademyExam ? "The name of the blade" : Route switch
    {
        1 => "The missing cadet", 2 => "After the last bell", 3 => "First hunger",
        4 => "The empty platform", _ => "The carver’s debt"
    };
    public string OpeningEnemy => AcademySpar ? "Bellflower’s shadow" : Opening == OpeningStep.Ambush
        ? ChosePower ? "Listening Hollow" : "Paper-eater Hollow"
        : Route switch { 1 => "Escaped training Hollow", 3 => "Stray Hollow", 5 => "Mask poacher", _ => "Schoolyard Hollow" };
    public string OpeningRelic => Route switch
    {
        1 => "cadet’s blade", 2 => "silver cross", 3 => "split mask", 4 => "broken bracelet", _ => "engraved tooth"
    };
    public string OpeningGuide => Route switch
    {
        1 => "Instructor Nao", 2 => "Iori", 4 => "Aya", _ => "Vela"
    };
    public string OpeningGoal => Opening switch
    {
        OpeningStep.Briefing => $"Speak to {OpeningGuide}",
        OpeningStep.Hunt => Route == 3 ? "Kill the Stray Hollow" : $"Defeat the {OpeningEnemy}",
        OpeningStep.Echo => $"Examine the {OpeningRelic}",
        OpeningStep.Ambush => $"Defeat the {OpeningEnemy}",
        OpeningStep.Crossing when AcademySpar => OriginStep==2 ? "On the ground, hold LMB for three hits. Or time RMB to parry, then LMB to counter." : OriginHint,
        OpeningStep.Crossing when AcademyLesson => "Speak to Nao for your Shikai exam",
        OpeningStep.Crossing when ShowShikai => "V   ·   Show Nao your Shikai",
        OpeningStep.Crossing when AcademyExam => "Graduate and enter Karakura",
        OpeningStep.Crossing => "Follow the echo to Karakura",
        _ => ""
    };

    public bool AcceptOpening()
    {
        if (Opening != OpeningStep.Briefing) return false;
        Opening = OpeningStep.Hunt;
        return true;
    }

    public string FinishOpeningFight() => FinishOpeningFight(false);

    private string FinishOpeningFight(bool rescued)
    {
        if (!OpeningFight) return "";
        bool first = Opening == OpeningStep.Hunt;
        Opening = first ? OpeningStep.Echo : OpeningStep.Crossing;
        return Reward(first ? 45 : 70, first ? 5 : 15+(rescued?RelicDrain.Prize:0),
            first ? "First hunt" : rescued ? "Relic protected   ·   Ambush cleared" : "Ambush cleared");
    }

    public string CrossOpening()
    {
        if (Opening != OpeningStep.Crossing || AcademyExam && (!ShikaiUnlocked || !ShikaiShown)) return "";
        Opening = OpeningStep.None;
        Realm = 0;
        Training = TrialGoal;
        return Reward(25, 5, CanEvolve ? $"Karakura Town   /   M to evolve into {NextStage} out of combat" : "Karakura Town");
    }
}

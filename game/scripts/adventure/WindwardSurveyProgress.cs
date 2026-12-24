using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Independent optional receipt. Existing saves lack this field and
    // deserialize to zero; no old Chronicle/quest bit or save ID is reused.
    // 0 unstarted, 1 accepted, 2 lower cairn, 3 upper cairn, 4 chart, 5 sample.
    [JsonInclude] private int WindwardSurveyReceipt { get; set; }
    internal int WindwardSurveyStage=>WindwardSurveyReceipt is >=0 and <=5?WindwardSurveyReceipt:-1;
    internal bool WindwardSurveyAllowed=>Route>0&&Realm==2&&Awakened&&!OpeningActive&&!IsDraftRehearsal&&WindwardSurveyStage>=0;
    internal bool WindwardSurveyComplete=>WindwardSurveyStage is 4 or 5;
    internal int WindwardSurveyChartMovement=>Math.Min(30,Math.Max(0,450-MovementScore));

    internal bool AdvanceWindwardSurvey(int expected)
    {
        if(!WindwardSurveyAllowed||expected is <0 or >2||WindwardSurveyStage!=expected)return false;
        WindwardSurveyReceipt=expected+1;
        return true;
    }

    internal string FinishWindwardSurvey(bool chart)
    {
        if(!WindwardSurveyAllowed||WindwardSurveyStage!=3)return "";
        // Set the durable, single-claim receipt before granting either path.
        WindwardSurveyReceipt=chart?4:5;
        int old=MovementXp;
        if(chart)RecordMovement(30);
        int gain=MovementXp-old;
        return Reward(20,chart?4:18,chart?$"Windward route chart · +{gain} movement · +4 coins":"Moonbone sample · +18 coins");
    }
}

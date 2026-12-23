using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    // Each survey has two field observations. A completed survey is permanent.
    // Neither a release timer nor an equipped school grants either form.
    [JsonInclude] private int SurveyRank { get; set; }
    [JsonInclude] private int SurveyMarks { get; set; }
    [JsonInclude] private bool SurveyAccepted { get; set; }

    internal bool CanSurvey => Route==2 && OriginComplete && !OpeningActive;
    internal bool FinalFormUnlocked => CanSurvey && SurveyRank is 1 or 2;
    internal bool VollstandigUnlocked => CanSurvey && SurveyRank==2;
    internal bool SurveyActive => CanSurvey && !VollstandigUnlocked && SurveyAccepted;
    internal string SurveyTitle => FinalFormUnlocked ? "The missing star" : "The broken compass";
    internal string SurveyForm => FinalFormUnlocked ? "Vollständig" : "Final Form";
    internal int SurveyCount => !SurveyActive ? 0 : (SurveyMarks & 1)+((SurveyMarks>>1)&1);
    internal int SurveyLetters => new[]{Schrift.Horizon,Schrift.Tithe,Schrift.Echo}
        .Count(letter=>SchriftCount(letter)==SchriftBook.Goal);
    internal int SurveyGate => FinalFormUnlocked?2:1;
    internal bool SurveyReady => SurveyActive && SurveyCount==2 && Cleared>=SurveyGate && SurveyLetters>=SurveyGate;

    internal bool BeginSurvey()
    {
        if(!CanSurvey || SurveyActive || VollstandigUnlocked)return false;
        SurveyAccepted=true;
        SurveyMarks=0;
        return true;
    }

    internal bool RecordSurveyHit(int slot,bool air,float distance,ReleaseState release)
    {
        if(!SurveyActive || !release.Active || release.FinalForm!=FinalFormUnlocked || release.Vollstandig ||
            distance<0 || !float.IsFinite(distance))return false;
        int mark=FinalFormUnlocked ? (Realm,slot) switch {
            (1,0) when air => 1,
            (2,1) when distance>=12 => 2,
            _ => 0
        } : slot switch {
            1 when distance>=10 => 1,
            2 => 2,
            _ => 0
        };
        if(mark==0 || (SurveyMarks & mark)!=0)return false;
        SurveyMarks|=mark;
        return true;
    }

    internal string SurveyShot(int mark) => (FinalFormUnlocked,mark) switch
    {
        (false,1)=>$"{KeyForArt(1)}   Star Arrow from 10 m or farther",
        (false,2)=>$"{KeyForArt(2)}   Arrow Rain within 6 m",
        (true,1)=>"Seireitei   ·   Space + LMB   Air shot",
        _=>$"Hueco Mundo   ·   {KeyForArt(1)}   Star Arrow from 12 m or farther"
    };

    internal string SurveyRequirements
    {
        get
        {
            string Shot(int n)=>((SurveyMarks & n)!=0?"✓":"◇")+"   "+SurveyShot(n);
            string action=!SurveyActive?"J   ·   Accept Iori’s survey before shooting.":
                SurveyReady?"J   ·   Return to Iori to chart the stars.":"Shots count across releases. Then chart the stars with Iori.";
            return $"Live hits in {(FinalFormUnlocked?"Final Form":"Reishi Storm")}   {SurveyCount}/2\n"+
                Shot(1)+"\n"+Shot(2)+$"\nSchrifts beyond Anchor   {Math.Min(SurveyLetters,SurveyGate)}/{SurveyGate}    ·    "+
                $"{Hunts[SurveyGate-1].Boss}   {(Cleared>=SurveyGate?1:0)}/1\n"+action;
        }
    }

    internal bool FinishSurvey(StarChart chart)
    {
        if(!SurveyReady || !chart.Complete || chart.Advanced!=FinalFormUnlocked)return false;
        SurveyRank=FinalFormUnlocked?2:1;
        SurveyAccepted=false;
        SurveyMarks=0;
        return true;
    }

    internal StoryGuide SurveyObjective(StoryGuide original,ReleaseState release)
    {
        if(!SurveyActive || StoryReady || original.Target==StoryTarget.Invader)return original;
        if(SurveyReady)return new(SurveyTitle,"J   ·   Chart the stars with Iori outside combat");
        if(SurveyCount==2)
        {
            if(SurveyLetters>=SurveyGate)return original;
            var next=new[]{Schrift.Horizon,Schrift.Tithe,Schrift.Echo}
                .Where(s=>SchriftCount(s)<SchriftBook.Goal).OrderByDescending(SchriftCount).First();
            int art=next==Schrift.Horizon?1:next==Schrift.Tithe?2:0;
            string key=art>0?KeyForArt(art):"Space + LMB";
            return RequireProofArt(new(SurveyTitle,key+"   ·   "+SchriftBook.Task(next),
                StoryTarget.Enemy,SchriftCount(next),SchriftBook.Goal),art);
        }
        int mark=FinalFormUnlocked && Realm==2 && (SurveyMarks&2)==0 ? 2 : (SurveyMarks&1)==0 ? 1 : 2;
        if(FinalFormUnlocked && Realm!=mark)
            return Cleared>=mark ? new(SurveyTitle,"Take the gate to "+RealmLabel(mark),StoryTarget.Gate,SurveyCount,2) : original;
        int required=FinalFormUnlocked?(mark==2?1:0):mark;
        var proof=RequireProofArt(new(SurveyTitle,SurveyShot(mark),StoryTarget.Enemy,SurveyCount,2),required);
        if(proof.BindArt>0)return proof; // bind before charging or entering release
        if(!release.Active && release.Charge<100)
            return original.Target is StoryTarget.Enemy or StoryTarget.Board ? new(SurveyTitle,"Charge the bow with live hits",StoryTarget.Enemy,release.Charge,100) : original;
        string shot=!release.Active ? "V   ·   Release your bow" :
            FinalFormUnlocked && !release.FinalForm ? "V   ·   Enter Final Form" : SurveyShot(mark);
        return new(SurveyTitle,shot,StoryTarget.Enemy,SurveyCount,2);
    }
}

// A single attempt belongs to the open map. Only the resulting form is saved.
internal sealed class StarChart(bool advanced)
{
    static readonly float[] North=[-.96f,.20f,1.12f];
    static readonly float[] Wings=[-.62f,.92f,-1.27f,.35f,0];
    public bool Advanced => advanced;
    public int Hits { get; private set; }
    public int Goal => (advanced?Wings:North).Length;
    public bool Complete => Hits==Goal;
    public float Target => (advanced?Wings:North)[Math.Min(Hits,Goal-1)];
    public float Tolerance => advanced?.18f:.24f;
    public float Angle { get; private set; }=-1.50f;
    int direction=1;
    public bool Aligned => Math.Abs(Angle-Target)<=Tolerance;
    public void Tick(float seconds)
    {
        if(Complete || !float.IsFinite(seconds) || seconds<=0)return;
        Angle+=direction*seconds*(advanced?1.45f:1.14f);
        if(Math.Abs(Angle)>=1.5f){Angle=Math.Clamp(Angle,-1.5f,1.5f);direction=Angle>0?-1:1;}
    }
    public bool Fire()
    {
        if(Complete)return false;
        if(!Aligned)
        {
            // A miss costs a sweep. Keep the stars the player already lit.
            direction=Target>0?1:-1;
            Angle=-1.5f*direction;
            return false;
        }
        Hits++;
        direction=Target>Angle?1:-1;
        return true;
    }
}

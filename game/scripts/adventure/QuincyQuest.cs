using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    void QuincyQuest()
    {
        if(!j.CanSurvey || j.VollstandigUnlocked)return;
        string story=j.FinalFormUnlocked ?
            "“Father plotted the bell from two skies. He fired from above the prison roofs, then measured the desert from a distance. Fly the same route in Final Form and we can draw his missing star.”" :
            "“When the needle broke, Father left me two ways to find north. A single arrow beyond the school gate, and rain falling straight down. Show me both while the cross is shining.”";
        if(j.SurveyReady)story=j.FinalFormUnlocked ?
            "“Lay the two maps over each other. Those five stars are the pinions of a wing. Follow my light and pull the sky open.”" :
            "“Your shots made the old compass twitch. Fix these three points in the sky and I can unfasten the seal on your bow.”";
        string keys=j.FinalFormUnlocked ? "Press V for Reishi Storm, then V again for Final Form." : "Press V with a full gauge to enter Reishi Storm.";
        var list=Menu(j.SurveyTitle,"Iori   /   "+j.SurveyForm+"\n\n"+story+"\n\n"+j.SurveyRequirements+
            "\n\n"+keys+" Earn a Schrift by landing three matching shots. Inspect the letters with M.");
        if(!j.SurveyActive)
            Button(list,"Accept Iori’s survey",()=>{
                if(!j.BeginSurvey())return;
                Close();
                Progress(j.SurveyTitle+"   ·   "+keys);
            });
        else if(j.SurveyReady)
            Button(list,"Chart the stars",OpenStarChart);
        else Button(list,"Schrift progress   ·   M",OpenSchrift);
        Button(list,"Back to Journey",JourneyOverview);
    }

    void OpenStarChart()
    {
        if(!j.SurveyReady || duel)return;
        if(Released || foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f)))
        {
            Close();
            Notify("Leave combat and let your release end to chart the stars.");
            return;
        }
        Close();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        var chart=new StarChart(j.FinalFormUnlocked);
        string title=j.SurveyForm;
        var stars=new SurveySky();
        panel=stars;
        menus.AddChild(stars);
        stars.Start(chart,title,()=>{
            audio.Play(AnimeSfxKind.KidoChime,1+chart.Hits*.08f);
            if(!j.FinishSurvey(chart))return;
            SaveJourney();
            var list=Menu(title+"   /   Earned",j.VollstandigUnlocked?
                "Iori   /   “The line ends at my house. Even with the whole sky to choose from, he drew a way home.”\n\nPress V in Final Form to unfold your wings. Your attacks deal 30% more damage and each confirmed basic attack or core art restores 5 SP." :
                "Iori   /   “North, at last. Father said a bow was a promise. You held it steady, even when the whole town turned beneath you.”\n\nPress V during Reishi Storm to enter Final Form. Shots gain 20% damage. Open J to take Iori’s next survey.");
            Button(list,"Return to the field",Close);
        });
    }
}

// Draw the survey on a fixed canvas so the aiming window is identical at every resolution.
internal sealed partial class SurveySky : Control
{
    StarChart chart=null!;
    Action onHit=null!;
    string title="";
    float flash;
    bool missed;
    static readonly Color Mint=new("87f2ed"), Gold=new("ffcf80"), Paper=new("eff8ff"), Blue=new("335c84");
    public void Start(StarChart model,string form,Action hit)
    {
        chart=model;title=form;onHit=hit;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter=MouseFilterEnum.Stop;
    }
    public override void _Process(double delta)
    {
        chart.Tick((float)delta);
        flash=Math.Max(0,flash-(float)delta);
        QueueRedraw();
    }
    public override void _Input(InputEvent e)
    {
        if(IsQueuedForDeletion() || chart.Complete)return;
        if(e is not InputEventKey {Pressed:true,Echo:false,Keycode:Key.Space} &&
           e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left})return;
        GetViewport().SetInputAsHandled();
        if(flash>.22f)return;
        flash=.40f;
        missed=!chart.Fire();
        if(!missed)onHit();
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("06101df5"));
        float scale=Mathf.Min(Size.X/1100,Size.Y/680);
        DrawSetTransform((Size-new Vector2(1100,680)*scale)/2,0,Vector2.One*scale);
        void Line(string text,float y,int size,Color color)=>DrawString(ThemeDB.FallbackFont,new(0,y),text,HorizontalAlignment.Center,1100,size,color);
        Vector2 center=new(550,483);
        Vector2 Ray(float angle,float length)=>center+Vector2.Up.Rotated(angle)*length;
        Line("IORI’S SURVEY     /     "+title.ToUpperInvariant(),53,18,Mint);
        Line($"Stars charted     {chart.Hits} / {chart.Goal}",99,29,Paper);
        for(int i=0;i<96;i++)DrawCircle(new(145+i*119%805,123+i*71%311),i%3==0?1.5f:.9f,new Color(Blue,.65f));
        for(int r=110;r<=330;r+=110)DrawArc(center,r,-Mathf.Pi,0,128,Blue,1.5f,true);
        for(int i=-15;i<=15;i++)DrawLine(Ray(i*.1f,i%5==0?305:320),Ray(i*.1f,339),Blue,2,true);
        Color ink=chart.Aligned?Mint:Gold;
        DrawArc(center,330,chart.Target-Mathf.Pi/2-chart.Tolerance,chart.Target-Mathf.Pi/2+chart.Tolerance,32,new Color(ink,.42f),13,true);
        var star=Ray(chart.Target,330);
        for(int i=0;i<4;i++)DrawLine(star,star+Vector2.Up.Rotated(i*Mathf.Pi/2)*17,ink,3,true);
        DrawCircle(star,6,Paper);
        var tip=Ray(chart.Angle,330);
        DrawLine(center,tip,new Color(Mint,.75f),3,true);
        DrawCircle(tip,9,Paper,false,3,true);
        DrawCircle(center,12,Mint,false,3,true);
        DrawArc(center,78,chart.Angle-2.65f,chart.Angle-.49f,48,Mint,3,true);
        Line(flash>0 ? missed?"Missed   ·   Try the next pass":"Star fixed" : chart.Aligned?"Fire now":"Follow the moving ring",550,24,flash>0&&missed?Gold:Mint);
        Line("Space or click when the ring enters the bright arc",602,21,Paper);
        Line("Esc   ·   Leave the chart and keep your field progress",643,16,new Color("a3b8ce"));
    }
}

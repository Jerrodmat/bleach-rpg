using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // Original local exploration activity, separate from Chronicle memories.
    // Explicitly opt-in and only if the actual terrain candidate exists.
    static readonly bool WindwardSurveyRequested=OS.GetCmdlineUserArgs().Contains("hueco-sandsea-survey");
    static readonly Vector3[] WindwardSurveyPoints=[new(640,0,448),new(664,5.172f,454),new(688,16.368f,460),new(706,22,452)];
    static readonly string[] WindwardSurveyNames=["West road survey station","Lower windward cairn","Upper windward cairn","Sandsea summit"];
    static readonly Color SurveyGold=new("f3d7aa"),SurveyMint=new("a0e9e5");
    bool windwardSurveyWorld;
    Node3D? windwardMarker;
    MeshInstance3D? windwardNeedle;
    Label3D? windwardLabel;
    int windwardShownStage=-1;

    bool WindwardSurveyReady=>windwardSurveyWorld&&j.WindwardSurveyAllowed&&!duel&&!Online&&!OnlineBusy&&!PartyJoined;
    bool WindwardSurveyQuiet=>WindwardSurveyReady&&!HasFieldActivity&&invader==null&&!Participating&&life>0&&CanReadHere;
    bool WindwardSurveyLanded=>body.IsOnFloor()&&!Flying&&!AirWalking;
    int WindwardSurveyPointIndex=>Math.Clamp(j.WindwardSurveyStage,0,3);
    Vector3 WindwardSurveyGoal=>WindwardSurveyPoints[WindwardSurveyPointIndex];
    string WindwardSurveyGoalName=>WindwardSurveyNames[WindwardSurveyPointIndex];
    bool NearWindwardSurvey()=>WindwardSurveyReady&&Near(WindwardSurveyGoal);
    bool WindwardSurveyHere(int expected)=>NearWindwardSurvey()&&WindwardSurveyQuiet&&WindwardSurveyLanded&&j.WindwardSurveyStage==expected;

    void BuildWindwardSurvey()
    {
        windwardSurveyWorld=WindwardSurveyRequested&&j.Realm==2&&world.GetNodeOrNull<MeshInstance3D>("SandseaTerrain_5_3")!=null;
        windwardMarker=null;windwardNeedle=null;windwardLabel=null;windwardShownStage=-1;
        if(!windwardSurveyWorld||!j.WindwardSurveyAllowed)return;
        // Small noncolliding local survey cairn. One reusable marker, owned
        // by normal worldActors lifetime, not by physical terrain or prop tiles.
        windwardMarker=new Node3D{Name="WindwardSurveyMarker",Visible=false};worldActors.AddChild(windwardMarker);
        var stone=new StandardMaterial3D{AlbedoColor=new Color("dedad3"),Roughness=.94f};
        var ink=new StandardMaterial3D{AlbedoColor=new Color("494656"),Roughness=.9f};
        var brass=Glow(SurveyGold);var mint=Glow(SurveyMint);
        MeshInstance3D Part(Mesh mesh,Material mat,Vector3 at)
        {var p=new MeshInstance3D{Mesh=mesh,MaterialOverride=mat,Position=at,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};windwardMarker.AddChild(p);return p;}
        Part(new CylinderMesh{Height=.26f,TopRadius=.36f,BottomRadius=.44f,RadialSegments=5},stone,new(0,.08f,0));
        Part(new CylinderMesh{Height=.83f,TopRadius=.19f,BottomRadius=.29f,RadialSegments=5},ink,new(0,.54f,0));
        Part(new CylinderMesh{Height=.17f,TopRadius=.39f,BottomRadius=.31f,RadialSegments=5},stone,new(0,.99f,0));
        Part(new TorusMesh{InnerRadius=.36f,OuterRadius=.43f,Rings=14,RingSegments=8},brass,new(0,1.1f,0));
        windwardNeedle=Part(new PrismMesh{Size=new(.26f,.55f,.24f)},mint,new(0,1.47f,0));
        windwardLabel=Actor.Label(windwardMarker,"Windward Survey",2.1f,SurveyGold);
        windwardLabel.VisibilityRangeEnd=50;windwardLabel.VisibilityRangeBegin=2;windwardLabel.FontSize=32;
        RefreshWindwardMarker();
    }

    void RefreshWindwardMarker()
    {
        if(!IsInstanceValid(windwardMarker))return;
        if(!WindwardSurveyReady){windwardMarker!.Hide();return;}
        int stage=j.WindwardSurveyStage;
        if(windwardShownStage!=stage)
        {
            windwardShownStage=stage;windwardMarker!.Position=WindwardSurveyGoal;
            windwardLabel!.Text=stage switch{0=>"◇ Windward Survey",1=>"◇ Lower cairn · E",2=>"◇ Upper cairn · E",3=>"◇ Summit · Choose reward",_=>"◆ Windward Survey complete"};
        }
        // Do not reveal a marker outside real player discovery range.
        windwardMarker!.Visible=body.Position.DistanceSquaredTo(WindwardSurveyGoal)<150*150;
    }

    void TickWindwardSurvey(float dt)
    {
        if(!IsInstanceValid(windwardMarker))return;
        RefreshWindwardMarker();
        if(!windwardMarker!.Visible)return;
        windwardNeedle!.Position=Vector3.Up*(1.47f+.12f*Mathf.Sin(WorldTime*2.3f));
        windwardNeedle.Rotation=Vector3.Up*(WorldTime*.58f);
    }

    string WindwardSurveyPrompt()
    {
        if(!NearWindwardSurvey())return "";
        if(!WindwardSurveyQuiet)return "Survey · Finish the current activity or leave combat";
        if(!WindwardSurveyLanded)return "Survey · Land beside the cairn";
        return j.WindwardSurveyStage switch{
            0=>"E Discover the Windward Survey",1=>"E Record the lower cairn",2=>"E Record the upper cairn",3=>"E Claim your survey reward",_=>"E Read the completed survey"};
    }

    bool InteractWindwardSurvey()
    {
        if(!NearWindwardSurvey())return false;
        int stage=j.WindwardSurveyStage;
        if(!WindwardSurveyHere(stage)){Notify(WindwardSurveyPrompt());return true;}
        if(stage==0)
        {
            var list=Menu("Windward Survey","A weathered route station points toward the high dunes. The old survey lines end at two cairns and a summit. Mark each in order to record a new safe approach. You may walk or fly, but land beside each marker before recording it. Choose your reward only after the summit.");
            Button(list,"Begin the survey",()=>{Close();if(!WindwardSurveyHere(0)||!j.AdvanceWindwardSurvey(0))return;WindwardSurveyAdvance("Survey begun · Follow the lower cairn");});
            Button(list,"Return to field",Close);return true;
        }
        if(stage is 1 or 2)
        {
            if(j.AdvanceWindwardSurvey(stage))WindwardSurveyAdvance(stage==1?"Lower cairn recorded · Continue toward the ridge":"Upper cairn recorded · Reach the summit");
            return true;
        }
        OpenWindwardSurveyReward(stage);return true;
    }

    void WindwardSurveyAdvance(string text)
    {
        // Same existing save authority as story activities; no movement,
        // encounter or reward is inferred from crossing a pin.
        Pulse(WindwardSurveyPoints[j.WindwardSurveyStage-1],1.4f,SurveyMint,.45f);
        audio.Play(AnimeSfxKind.KidoChime,1.05f,-9);Progress(text);
        RefreshWindwardMarker();TrackWindwardSurvey();
    }

    void OpenWindwardSurveyReward(int stage)
    {
        if(!WindwardSurveyHere(stage))return;
        if(j.WindwardSurveyComplete)
        {
            var done=Menu("Windward Survey","Route recorded. You chose the "+(stage==4?"route chart":"moonbone sample")+". This one-time survey is complete; the summit remains open for exploration.");
            Button(done,"Return to field",Close);return;
        }
        if(stage!=3)return;
        int move=j.WindwardSurveyChartMovement;
        string xp=j.Level<100?"+20 XP":"XP capped";
        var list=Menu("Windward Survey · Summit","Both cairns align with the summit. The surveyed route is complete. Choose ONE reward: record the high route for movement mastery, or collect a loose moonbone sample to sell. Both grant the same character XP; the survey cannot be rewarded again.");
        void Claim(bool chart)
        {
            Close();if(!WindwardSurveyHere(3))return;
            string reward=j.FinishWindwardSurvey(chart);if(reward.Length==0)return;
            if(townPin?.Point==WindwardSurveyGoal)townPin=null;
            Pulse(WindwardSurveyGoal,3.0f,SurveyMint,.8f);audio.Play(AnimeSfxKind.KidoChime,1.35f,-7);
            Progress(reward);RefreshWindwardMarker();OpenWindwardSurveyReward(j.WindwardSurveyStage);
        }
        Button(list,$"Route chart · +{move} movement · +4 coins · {xp}",()=>Claim(true));
        Button(list,$"Moonbone sample · +18 coins · {xp}",()=>Claim(false));
        Button(list,"Decide later",Close);
    }

    string WindwardSurveyMenuCaption()=>j.WindwardSurveyComplete?"Windward Survey · Complete":"Windward Survey · Southeast · "+Math.Max(0,j.WindwardSurveyStage-1)+"/3 · Track";
    string WindwardSurveyMapCaption()=>j.WindwardSurveyComplete?"Windward Survey · Complete":"Windward Survey · Mark next cairn";
    void TrackWindwardSurvey()
    {
        if(!WindwardSurveyReady)return;
        SetTownPin("Survey · "+WindwardSurveyGoalName,WindwardSurveyGoal);
    }

    // Near the active marker show the actual next action even after the
    // normal map pin's arrival clear. At distance the usual map pin owns
    // navigation; another activity or explicit unrelated pin wins as usual.
    bool WindwardSurveyHudHere()
    {
        if(!NearWindwardSurvey()||!WindwardSurveyQuiet||j.WindwardSurveyComplete||
           townPin is {} pin&&pin.Point!=WindwardSurveyGoal)return false;
        int stage=j.WindwardSurveyStage;
        trackedMapGoal=WindwardSurveyGoal;trackedMapName="Survey · "+WindwardSurveyGoalName;
        hud.Track(new("Windward Survey",WindwardSurveyPrompt()+"\nI or Z · Mark the next cairn",Done:Math.Max(0,stage-1),Total:3),BearingTo(WindwardSurveyGoal));
        hud.Stakes=hud.Reward=hud.PendingReleaseQuest="";
        if(IsInstanceValid(storyMarker))storyMarker!.Hide();
        return true;
    }
}

using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly Color WatchGold=new("ffe0a0"),WatchBlue=new("9ddef8"),WatchRestored=new("a5f2d9");
    Node3D? watchSightRoot,watchSightPair,watchSightLine,watchSightSeal;
    float watchSightHeld;
    static Vector3 WatchPoint(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    static System.Numerics.Vector3 WatchValue(Vector3 p)=>new(p.X,p.Y,p.Z);
    bool WatchSightLive=>j.Realm==1&&j.WatchSightAvailable&&!duel&&!Online&&!OnlineBusy;
    bool WatchSightQuiet=>WatchSightLive&&!HasFieldActivity&&invader==null&&CanReadHere;
    WatchSightRead WatchSightReading()=>WatchSightline.Read(WatchValue(body.Position),WatchValue(Forward));
    bool WatchSightClear()=>ClearTownPath(body.Position+Vector3.Up*.4f,WatchPoint(WatchSightline.NearEcho)-Vector3.Up)&&
        ClearTownPath(body.Position+Vector3.Up*.4f,WatchPoint(WatchSightline.FarEcho)-Vector3.Up);
    bool WatchSightGround=>body.IsOnFloor()&&!Flying&&!AirWalking;
    bool WatchSightStill=>body.GetRealVelocity().LengthSquared()<=.64f;

    void BuildWatchSightline()
    {
        watchSightRoot=watchSightPair=watchSightLine=watchSightSeal=null;watchSightHeld=0;
        if(!WatchSightLive||j.WatchSightStage==0)return;
        CreateWatchSightline();
    }

    void CreateWatchSightline()
    {
        if(!WatchSightLive||j.WatchSightStage==0||IsInstanceValid(watchSightRoot))return;
        watchSightRoot=new Node3D{Name="WatchSightline",Visible=false};
        worldActors.AddChild(watchSightRoot);
        watchSightPair=new Node3D{Name="EchoPair"};
        watchSightLine=new Node3D{Name="RestoredSightline",Visible=false};
        watchSightSeal=new Node3D{Name="WatchSeal",Visible=false};
        watchSightRoot.AddChild(watchSightPair);
        watchSightRoot.AddChild(watchSightLine);
        watchSightRoot.AddChild(watchSightSeal);
        void Part(Node3D root,Mesh mesh,Vector3 p,Color color,Vector3 rotation=default)
        {
            root.AddChild(new MeshInstance3D{Mesh=mesh,Position=p,MaterialOverride=Glow(color),
                Rotation=rotation,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        var near=WatchPoint(WatchSightline.NearEcho);var far=WatchPoint(WatchSightline.FarEcho);
        // Two rings plane-normal to the expected westward viewpoint.
        // The sizes reflect their distances, not a forced exact pixel overlap.
        var turn=Vector3.Back*(Mathf.Pi*.5f);
        Part(watchSightPair,new TorusMesh{InnerRadius=.45f,OuterRadius=.53f,Rings=32,RingSegments=8},near,WatchGold,turn);
        Part(watchSightPair,new TorusMesh{InnerRadius=1.20f,OuterRadius=1.35f,Rings=44,RingSegments=8},far,WatchBlue,turn);
        Part(watchSightPair,new SphereMesh{Radius=.10f,Height=.20f},near,WatchGold);
        Part(watchSightPair,new SphereMesh{Radius=.18f,Height=.36f},far,WatchBlue);
        var bridge=new MeshInstance3D{Name="JoinedEchoes",
            Mesh=new BoxMesh{Size=new(.045f,.045f,near.DistanceTo(far))},
            Position=(near+far)*.5f,Quaternion=new Quaternion(Vector3.Forward,(far-near).Normalized()),
            MaterialOverride=Glow(WatchRestored),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        watchSightLine.AddChild(bridge);
        var landing=WatchPoint(WatchSightline.Landing);
        Part(watchSightSeal,new TorusMesh{InnerRadius=.62f,OuterRadius=.70f,Rings=24,RingSegments=8},
            landing+Vector3.Up*.10f,WatchRestored);
        var label=Actor.Label(watchSightSeal,"◆ Watch signal restored",1.6f,WatchRestored);
        label.Position+=landing;label.VisibilityRangeEnd=18;label.FontSize=30;
    }

    void OfferWatchSightline(VBoxContainer list,int site)
    {
        if(site!=1||!WatchSightLive||!WatchSightQuiet)return;
        int step=j.WatchSightStage;
        Button(list,step==2?"Remember · "+WatchSightline.Title:step==1?
            "Return to the sightline":"Optional survey · "+WatchSightline.Title,OpenWatchSightline);
    }

    void OpenWatchSightline()
    {
        if(!WatchSightQuiet||NearVisit()!=1){Close();return;}
        int step=j.WatchSightStage;
        var list=Menu(WatchSightline.Title,step==2?
            "Two distant lights once carried a silent word to the returning watch. The joined signal is glowing on the ridge again.":
            "The old watch used two lights rather than a bell when silence mattered. Follow the west stair up Sōkyoku Hill to its broad landing. Hold Q to reveal the near gold and far blue echo. Move on the ridge until both bearings meet, face them and hold still. You need no flight, no combat and no exact map pin.\n\n"
            +"The Reikaku compass tells you when the echoes align. Restore the signal once for 48 XP and 20 coins.");
        if(step<2)Button(list,step==0?"Survey the ridge":"Mark the west stair",()=>{
            if(!WatchSightQuiet||NearVisit()!=1){Close();return;}
            if(j.WatchSightStage==0)
            {
                if(!j.AcceptWatchSightline())return;
                CreateWatchSightline();
                Progress("Watch survey accepted · Follow the west stair");
            }
            SetTownPin("Sōkyoku west stair",WatchPoint(WatchSightline.Approach));
        });
        Button(list,"Return to field",Close);
    }

    void TickWatchSightline(float dt)
    {
        if(!WatchSightLive||j.WatchSightStage==0)
        {
            watchSightHeld=0;if(IsInstanceValid(watchSightRoot))watchSightRoot!.Hide();return;
        }
        CreateWatchSightline();
        if(!IsInstanceValid(watchSightRoot))return;
        bool nearby=body.Position.DistanceSquaredTo(WatchPoint(WatchSightline.Landing))<=64*64;
        bool sensing=nearby&&panel==null&&Input.IsKeyPressed(Key.Q);
        bool complete=j.WatchSightStage==2;
        watchSightRoot!.Visible=nearby;
        watchSightPair!.Visible=nearby&&(complete||sensing);
        watchSightLine!.Visible=nearby&&complete;watchSightSeal!.Visible=nearby&&complete;
        if(complete||!sensing||!WatchSightQuiet||!WatchSightGround||!WatchSightStill)
        {watchSightHeld=0;return;}
        var read=WatchSightReading();
        if(!read.Paired||!read.Facing||!WatchSightClear()){watchSightHeld=0;return;}
        watchSightHeld+=dt;
        if(watchSightHeld<WatchSightline.ListenSeconds)return;
        string prize=j.CompleteWatchSightline();
        watchSightHeld=0;
        if(prize.Length==0)return;
        watchSightLine.Visible=watchSightSeal.Visible=true;
        Pulse(WatchPoint(WatchSightline.NearEcho),1.3f,WatchRestored,.9f);
        Pulse(WatchPoint(WatchSightline.FarEcho),2.5f,WatchRestored,.9f);
        audio.Play(AnimeSfxKind.KidoChime,1.28f,-9);
        // Do not clear a different quest or existing manual destination.
        if(townPin is {} pin&&pin.Name=="Sōkyoku west stair")townPin=null;
        Progress(prize);
    }

    void SenseWatchSightline()
    {
        if(!WatchSightLive||j.WatchSightStage!=1||
            body.Position.DistanceSquaredTo(WatchPoint(WatchSightline.Landing))>64*64)return;
        void Add(System.Numerics.Vector3 p,Color tone)
        {
            var delta=Flat(WatchPoint(p)-body.Position).Rotated(Vector3.Up,-yaw);
            hud.Signals.Add(new(new Vector2(delta.X,delta.Z),tone,true));
        }
        Add(WatchSightline.NearEcho,WatchGold);Add(WatchSightline.FarEcho,WatchBlue);
        var read=WatchSightReading();
        hud.WatchSightlineHint=!read.Ridge?"Climb west stair":!WatchSightQuiet?"Leave combat":
            !WatchSightGround?"Land on the ridge":!read.Paired?$"Echo split {read.Split:0}° · Move":
            !WatchSightClear()?"Sight blocked · Move":!read.Facing?"Turn toward both echoes":
            !WatchSightStill?"Stand still":
            $"Aligned · {Mathf.Clamp(watchSightHeld/WatchSightline.ListenSeconds,0,1)*100:0}%";
    }
}

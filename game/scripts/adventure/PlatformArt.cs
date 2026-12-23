using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    // West of the viaduct. Keep the 3.6 m interaction circle clear of both
    // the crane at (38,0,0) and the Silver Loom shelter at (48,0,-4).
    static readonly Vector3 PlatformSite = new(40.5f,0,-7.45f);
    Node3D? railPanel;
    Label3D railCaption = null!;
    MeshInstance3D panelLight = null!;
    Node3D? platformTrace;
    PlatformStage paintedStage;
    bool paintedEnding, heardPlatform, nearSignal;
    float firstPulse,autoPulseAt;
    bool autoPlatformPulse;
    readonly PlatformPulseProgress fieldPulse=new(),announcementPulse=new();

    void PlayPlatformNote()=>audio.Play(AnimeSfxKind.KidoChime,1.15f,-9);

    // Menus pause the solo world. Retire its pending audio owner before
    // waiting in a menu or leaving the scene; a held Q starts a fresh pair.
    void CancelPlatformFieldPulse()
    {
        nearSignal=autoPlatformPulse=false;
        fieldPulse.Reset();announcementPulse.Reset();
        if(!IsInstanceValid(railPanel))return;
        panelLight.Visible=true;
        railCaption.Text=paintedStage==PlatformStage.Blank?"01   /   Rail panel":"00   /   Platform zero";
    }
    int nextPrint;

    static MeshInstance3D RailBox(Node3D parent,Vector3 at,Vector3 size,Material finish)
    {
        var part = new MeshInstance3D { Position=at,Mesh=new BoxMesh { Size=size },MaterialOverride=finish };
        parent.AddChild(part);
        return part;
    }

    void BuildPlatform()
    {
        railPanel = platformTrace = null;
        nextPrint = 0;
        heardPlatform=false;CancelPlatformFieldPulse();
        if (j.Realm != 0 || j.Route != 4) return;
        railPanel = new Node3D { Name="PlatformZero",Position=PlatformSite,Visible=j.CanVisitPlatform };
        worldActors.AddChild(railPanel);
        var blue = new StandardMaterial3D { AlbedoColor=new Color("224779") };
        var dark = new StandardMaterial3D { AlbedoColor=new Color("17263c") };
        if(world.PlatformClueKit)PlatformClueArt.MountReader(railPanel);
        else{
            RailBox(railPanel,new(0,.48f,0),new(.35f,.96f,.29f),dark);
            RailBox(railPanel,new(0,1.35f,0),new(1.42f,1.09f,.34f),blue);
            RailBox(railPanel,new(0,1.32f,.18f),new(1.16f,.18f,.04f),dark);
        }
        panelLight = RailBox(railPanel,new(0,1.83f,.18f),new(1.45f,.055f,.045f),Glow(cyan));
        railPanel.AddChild(new Label3D { Text="01    /    SERVICE",PixelSize=.003f,FontSize=42,
            Position=new(0,1.62f,.19f),OutlineSize=0 });
        railCaption = Actor.Label(railPanel,"01   /   Rail panel",2.56f,cyan);
        railCaption.VisibilityRangeBegin = 0;
        RefreshPlatformArt();
    }

    void RefreshPlatformArt()
    {
        if (railPanel == null) return;
        paintedStage = j.Platform;
        paintedEnding = j.StoryChapter == Journey.StoryLength;
        platformTrace?.QueueFree();
        platformTrace = null;
        if (paintedStage == PlatformStage.Blank) return;
        var trace = new Node3D();
        platformTrace = trace;
        railPanel.AddChild(trace);
        var wet = Glow(new Color("3e8398"));
        var paper = Glow(new Color("ffd17e"));
        trace.AddChild(new Label3D { Text="00",FontSize=120,PixelSize=.009f,Position=new(2,.02f,1.1f),
            RotationDegrees=new(-90,0,0),OutlineSize=10,Modulate=new Color("ffedc6") });
        trace.AddChild(new MeshInstance3D { Mesh=new TorusMesh { InnerRadius=.98f,OuterRadius=1.02f },
            Position=new(0,.01f,1.15f),MaterialOverride=wet });
        if(world.PlatformClueKit)PlatformClueArt.MountPrints(trace,wet,PrintPosition(0),PrintPosition(1),PrintPosition(2));
        else for (int step=0;step<3;step++)
        {
            var pair = new Node3D { Position=PrintPosition(step) };
            trace.AddChild(pair);
            for (int side=-1;side<=1;side+=2)
            {
                RailBox(pair,new(-.09f,.024f,side*.13f),new(.09f,.025f,.1f),wet);
                RailBox(pair,new(.075f,.024f,side*.13f),new(.18f,.025f,.112f),wet);
            }
        }
        if (paintedStage == PlatformStage.Safe)
        {
            var ink = new StandardMaterial3D { AlbedoColor=new Color("422338") };
            if(world.PlatformClueKit)PlatformClueArt.MountLantern(trace,paper,ink);
            else{
                RailBox(trace,new(-.98f,1.84f,0),new(.7f,.065f,.1f),ink);
                RailBox(trace,new(-1.16f,1.33f,0),new(.5f,.86f,.47f),paper);
                for (int rim=-1;rim<=1;rim+=2)
                    RailBox(trace,new(-1.16f,1.33f+rim*.415f,0),new(.55f,.06f,.51f),ink);
            }
            trace.AddChild(new Label3D { Text=paintedEnding ? "Neri\n"+wardrobe.Name : "Neri",
                FontSize=42,PixelSize=.0013f,Position=new(-1.16f,1.33f,.245f),Modulate=new Color("442137"),OutlineSize=0 });
            trace.AddChild(new OmniLight3D { Position=new(-1.16f,1.25f,.38f),LightColor=new Color("ffb666"),OmniRange=3 });
        }
        if (paintedStage == PlatformStage.Joke)
        {
            // Repeat the chalk tally on the panel and on the west face of the
            // overhead 01 sign so it can be seen from the approach and up close.
            for (int i=0;i<(paintedEnding ? 5 : 4);i++)
            {
                float angle = i==4 ? 65 : i%2==0 ? -9 : 7;
                float offset = i==4 ? -.04f : i*.13f-.24f;
                var chalk = i==3 ? paper : wet;
                RailBox(trace,new(offset,1.04f,.19f),new(.04f,i==4?.57f:.25f,.02f),chalk).RotationDegrees=new(0,0,angle);
                RailBox(trace,new(44.5f-PlatformSite.X,6.45f,-3.7f-PlatformSite.Z+offset*2),new(.04f,i==4?1.13f:.58f,.073f),chalk).RotationDegrees=new(-angle,0,0);
            }
        }
    }

    static Vector3 PrintPosition(int step) => new(step-1,0,1.15f);

    void TickPlatform()
    {
        if (railPanel == null) return;
        if (paintedStage != j.Platform || paintedEnding != (j.StoryChapter == Journey.StoryLength)) RefreshPlatformArt();
        float gap = body.Position.DistanceSquaredTo(PlatformSite);
        railPanel.Visible = j.CanVisitPlatform && gap < 90*90;
        bool signal = j.SecondAnswer(0) && j.PlatformLeadReady && j.Platform == PlatformStage.Blank;
        bool sensing = signal && railPanel.Visible && gap < 14*14 && panel == null && Input.IsKeyPressed(Key.Q);
        if (sensing && !nearSignal)
        {
            firstPulse=time;fieldPulse.Reset();
            // Explicit Q takes ownership from an unfinished ambient pair.
            autoPlatformPulse=false;announcementPulse.Reset();
        }
        else if(!sensing&&nearSignal)fieldPulse.Reset();
        nearSignal=sensing;
        if (signal && !heardPlatform && panel == null && !MovementCombat && messageTime <= 0)
        {
            heardPlatform=true;
            Notify(Journey.Announcement);
            if(!sensing)
            {
                autoPulseAt=time;autoPlatformPulse=true;announcementPulse.Reset();
            }
        }
        if(autoPlatformPulse)
        {
            float age=time-autoPulseAt;
            if(!signal||panel!=null||MovementCombat||age>=PlatformPulseProgress.SecondEnd)
                autoPlatformPulse=false;
            else if(announcementPulse.Observe(age,false,out _))PlayPlatformNote();
        }
        if (!railPanel.Visible) return;
        if(sensing)
        {
            if(fieldPulse.Observe(time-firstPulse,true,out bool lit))PlayPlatformNote();
            panelLight.Visible=lit;
        }
        else panelLight.Visible=true;
        railCaption.Text = sensing ? "·  ·    Two short pulses" :
            paintedStage == PlatformStage.Blank ? "01   /   Rail panel" : "00   /   Platform zero";
        if (paintedStage == PlatformStage.Blank || panel != null) return;
        if (gap > 36) nextPrint = 0;
        if (nextPrint >= 3) return;
        var foot = PlatformSite + PrintPosition(nextPrint);
        if (body.Position.DistanceSquaredTo(foot) > .45f*.45f) return;
        nextPrint++;
        Pulse(foot,.33f,cyan);
        audio.Play(AnimeSfxKind.KidoChime,nextPrint == 2 ? 1.22f : .9f,-12);
        if (nextPrint == 3) Notify("A fourth step lands beside you.");
    }
}

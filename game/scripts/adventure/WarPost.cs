using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Node3D watch=null!;
    Label3D watchName=null!;
    MeshInstance3D pennant=null!;
    readonly MeshInstance3D[] westCircles=new MeshInstance3D[2];
    readonly Label3D[] westNames=new Label3D[2];
    StandardMaterial3D watchEnemy=null!,watchGold=null!,watchHome=null!,watchOpen=null!;
    (Banner Owner,int Seconds,int Near,int Far,int Threat)? shownWatch;

    void BuildWar()
    {
        ResetWar();
        westHeal=0;
        shownWatch=null;
        watch=new Node3D { Position=westPost };
        worldActors.AddChild(watch);
        watchEnemy=Glow(new Color("ee5358"));
        watchGold=Glow(new Color("ffc061"));
        watchHome=Glow(new Color("59dec7"));
        watchOpen=Glow(new Color("f4eacc"));
        var timber=new StandardMaterial3D { AlbedoColor=new Color("562e31") };
        var pole=new Node3D { Position=new(0,0,-3.5f) };
        watch.AddChild(pole);
        MeshInstance3D Bar(Vector3 size,Vector3 center,Material finish)
        {
            var mesh=new MeshInstance3D { Position=center, Mesh=new BoxMesh{Size=size},MaterialOverride=finish };
            pole.AddChild(mesh);
            return mesh;
        }
        Bar(new(.72f,.32f,.72f),new(0,.16f,0),timber);
        Bar(new(.12f,3.7f,.12f),new(0,1.85f,0),timber);
        Bar(new(1.36f,.08f,.08f),new(0,3.35f,0),watchGold);
        pennant=Bar(new(.98f,1.72f,.045f),new(0,2.43f,.1f),watchHome);
        var crest=Bar(new(.42f,.42f,.12f),new(0,2.61f,.1f),timber);
        crest.RotationDegrees=Vector3.Back*45;
        Bar(new(.98f,.12f,.08f),new(0,1.83f,.1f),timber);
        watchName=Actor.Label(pole,"",4,cyan);
        watchName.VisibilityRangeEnd=18;
        for (int i=0;i<2;i++)
        {
            var circle=westCircles[i]=new MeshInstance3D {
                Position=westRings[i]-westPost+Vector3.Up*.08f,
                Mesh=new TorusMesh { InnerRadius=WarCapture.Radius-.13f,OuterRadius=WarCapture.Radius,Rings=48,RingSegments=6 }
            };
            watch.AddChild(circle);
            var label=westNames[i]=Actor.Label(circle,"",1.3f,cyan);
            label.VisibilityRangeBegin=3.5f;
            label.VisibilityRangeEnd=19;
            label.FontSize=32;
        }
        ShowWar();
    }

    void ShowWar()
    {
        int wait=Mathf.Max(0,Mathf.CeilToInt(westHeal-time));
        var state=(j.WestOwner,wait,capture?.Percent(0)??-1,capture?.Percent(1)??-1,capture?.Contested??0);
        if (shownWatch==state) return;
        var before=shownWatch;
        shownWatch=state;
        watch.Visible=WarActive || j.WestHeld;
        if (!watch.Visible) return;
        pennant.MaterialOverride=WarActive?watchEnemy:j.WestOwner==Banner.Lantern?watchGold:watchHome;
        watchName.Text=WarActive?"Dusk patrol":j.WestBanner+(wait>0?
            $"   ·   {wait} s":"   ·   Supplies");
        if(FormationCitationBook.Enabled&&!WarActive&&j.FormationCitation(j.WestOwner)!=null)watchName.Text+="   ·   Citation";
        watchName.Modulate=WarActive?ember:cyan;
        for (int i=0;i<2;i++)
        {
            var ring=westCircles[i];
            ring.Visible=WarActive;
            if (capture==null) continue;
            int pct=capture.Percent(i);
            bool blocked=capture.Blocked(i);
            if (pct==100 && before is {} last && (i==0?last.Near:last.Far) is >=0 and <100)
            {
                Pulse(westRings[i],1.4f,cyan);
                audio.Play(AnimeSfxKind.KidoChime,1,-8);
            }
            ring.MaterialOverride=blocked?watchEnemy:pct==100?watchHome:watchOpen;
            westNames[i].Text=blocked?"Contested":pct==100?"Held":$"Hold   ·   {pct}%";
            westNames[i].Modulate=blocked?ember:pct==100?cyan:Colors.White;
        }
    }
}

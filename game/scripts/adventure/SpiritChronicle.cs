using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed record ChronicleMarker(Node3D Root,MeshInstance3D Sigil,Label3D Label,int Id,int Stage);
    readonly List<ChronicleMarker> chronicleMarkers=[];
    int chronicleScan=-1;
    float chronicleSeconds;
    static Vector3 ChroniclePoint(ChronicleSite site,int stage)
    {
        var p=site.Point(stage);
        return new(p.X,p.Y,p.Z);
    }
    bool ChronicleReady=>!duel&&!Online&&!OnlineBusy&&j.ChronicleOpen;
    bool ChronicleQuiet=>ChronicleReady&&!HasFieldActivity&&invader==null&&CanReadHere;
    Color ChronicleInk=>j.Realm switch{0=>new("ffcb8a"),1=>new("f2ac86"),_=>new("9bdfff")};
    static readonly Color ChronicleMint=new("85f3cd");
    static string ChronicleStatus(int stage)=>stage switch{
        0=>"Investigate",1=>"Sense the trace",2=>"Resolve the memory",_=>"Restored refuge"};

    void BuildChronicle()
    {
        ResetAquifer();
        chronicleMarkers.Clear();chronicleScan=-1;chronicleSeconds=0;
        if(!ChronicleReady)return;
        var pale=new StandardMaterial3D{AlbedoColor=new Color("293344"),Roughness=.86f};
        var ink=Glow(ChronicleInk);var mint=Glow(ChronicleMint);
        foreach(var site in SpiritChronicle.For(j.Realm))
        for(int s=0;s<3;s++)
        {
            var marker=new Node3D{Name=$"Chronicle_{site.Id}_{s}",Position=ChroniclePoint(site,s),Visible=false};
            worldActors.AddChild(marker);
            MeshInstance3D Shape(Mesh mesh,Material material,Vector3 at)
            {
                var part=new MeshInstance3D{Mesh=mesh,MaterialOverride=material,Position=at,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                marker.AddChild(part);return part;
            }
            Shape(new CylinderMesh{Height=.16f,TopRadius=.74f,BottomRadius=.92f,RadialSegments=6},pale,new(0,.11f,0));
            Shape(new TorusMesh{InnerRadius=.60f,OuterRadius=.75f,Rings=16,RingSegments=12},
                s==2?mint:ink,new(0,.21f,0));
            var sigil=Shape(new PrismMesh{Size=new(.54f,1.02f,.46f)},s==2?mint:ink,new(0,1.05f,0));
            if(s==2)
                Shape(new TorusMesh{InnerRadius=4.32f,OuterRadius=4.48f,Rings=32,RingSegments=8},
                    mint,new(0,.10f,0)).Name="RefugeCircle";
            var label=Actor.Label(marker,site.Name,1.98f,s==2?ChronicleMint:ChronicleInk);
            label.VisibilityRangeEnd=28;label.VisibilityRangeBegin=2;label.FontSize=32;
            chronicleMarkers.Add(new(marker,sigil,label,site.Id,s));
        }
    }

    ChronicleSite? NearChronicle()
    {
        if(!ChronicleReady)return null;
        foreach(var site in SpiritChronicle.For(j.Realm))
           if(Near(ChroniclePoint(site,j.ChronicleStage(site.Id))))return site;
        return null;
    }

    string ChroniclePrompt()
    {
        if(AquiferPrompt() is {Length:>0} spring)return spring;
        if(NearChronicle() is not {} site)return "";
        int stage=j.ChronicleStage(site.Id);
        if(!ChronicleQuiet)return "Chronicle · Leave combat to listen";
        return stage switch{
            0=>"E Investigate the echo · "+site.Name,
            1=>"Hold Q · Reikaku listen",
            2=>"E Resolve the memory · "+site.Name,
            _=>"E Remember · Restored refuge"};
    }

    void TickChronicle(float dt)
    {
        TickAquifer(dt);
        if(!ChronicleReady)
        {
            foreach(var m in chronicleMarkers)m.Root.Hide();
            chronicleScan=-1;chronicleSeconds=0;return;
        }
        if(chronicleMarkers.Count==0)BuildChronicle();
        bool sensing=panel==null&&Input.IsKeyPressed(Key.Q);
        var current=NearChronicle();
        if(current is {} site&&j.ChronicleStage(site.Id)==1&&sensing&&ChronicleQuiet)
        {
            if(chronicleScan!=site.Id){chronicleScan=site.Id;chronicleSeconds=0;}
            chronicleSeconds+=dt;
            if(chronicleSeconds>=.8f&&j.AdvanceChronicle(site.Id,1))
            {
                townPin=new(site.Name+" · Resolve",ChroniclePoint(site,2));
                Pulse(ChroniclePoint(site,1),2.1f,ChronicleInk,.65f);
                audio.Play(AnimeSfxKind.KidoChime,1.15f,-10);
                Progress("Memory heard · Follow the green pin and resolve it with E");
                chronicleScan=-1;chronicleSeconds=0;
            }
        }
        else {chronicleScan=-1;chronicleSeconds=0;}
        foreach(var m in chronicleMarkers)
        {
            int stage=j.ChronicleStage(m.Id);
            bool near=body.Position.DistanceSquaredTo(m.Root.Position)<100*100;
            bool shown=(stage==m.Stage || stage==3&&m.Stage==2)&&(m.Stage!=1||sensing||Near(m.Root.Position));
            m.Root.Visible=near&&shown;
            if(!m.Root.Visible)continue;
            m.Sigil.Position=Vector3.Up*(1.05f+.12f*Mathf.Sin(WorldTime*2.7f+m.Id));
            m.Sigil.Rotation=Vector3.Up*(WorldTime*.7f+m.Id);
            if(m.Stage==2 && m.Root.GetNodeOrNull<Node3D>("RefugeCircle") is {} circle)circle.Visible=stage==3;
            string name=SpiritChronicle.All[m.Id].Name;
            string label=stage switch{
                0=>"◇ "+name,1=>chronicleScan==m.Id?$"Listening {Mathf.Clamp(chronicleSeconds/.8f,0,1)*100:0}%":"Q   ·   Faint trace",
                2=>"◇ Resolve "+name,_=>"◆ Refuge · "+name};
            if(m.Label.Text!=label)m.Label.Text=label;
        }
    }

    void InteractChronicle()
    {
        if(InteractAquifer())return;
        if(NearChronicle() is not {} site||!ChronicleQuiet)return;
        int stage=j.ChronicleStage(site.Id);
        if(stage==1){Notify("Hold Q here to hear the memory");return;}
        OpenChronicleSite(site);
    }

    void OpenChronicleSite(ChronicleSite site,string retry="")
    {
        if(NearChronicle()?.Id!=site.Id||!ChronicleQuiet){Close();return;}
        int stage=j.ChronicleStage(site.Id);
        string bodyText=stage switch{
            0=>site.Clue+"\n\nA faint spiritual trace leads along this road. Hold Q at the trace to listen.",
            2=>site.Clue+"\n\n"+site.Memory+"\n\n"+retry+"What does this spirit need?",
            _=>site.Closure+"\n\nThis refuge now restores health and spirit outside combat. In quiet solo play, use its restored spirit paths to the realm gate and other earned local refuges."};
        var list=Menu("Spirit Chronicle   /   "+site.Name,bodyText);
        if(stage==0)
            Button(list,"Follow the trace",()=>{
                Close();
                if(!ChronicleQuiet||NearChronicle()?.Id!=site.Id||!j.AdvanceChronicle(site.Id,0))return;
                townPin=new(site.Name+" · Trace",ChroniclePoint(site,1));
                Progress("Trace recorded · Walk to the pin, then hold Q");
            });
        if(stage==2)
            for(int i=0;i<site.Choices.Length;i++)
            {
                int choice=i;
                Button(list,site.Choices[i],()=>{
                    Close();
                    if(!ChronicleQuiet||NearChronicle()?.Id!=site.Id||j.ChronicleStage(site.Id)!=2)return;
                    string gained=j.ResolveChronicle(site.Id,choice);
                    if(gained.Length==0){OpenChronicleSite(site,"That does not match the memory. Read the trace again.\n");return;}
                    townPin=null;
                    Pulse(ChroniclePoint(site,2),3.4f,ChronicleMint,.95f);
                    audio.Play(AnimeSfxKind.KidoChime,1.35f,-8);
                    Progress(gained);
                    OpenChronicleSite(site);
                });
            }
        if(stage==3&&site.Id==8)OfferAquifer(list,true);
        if(stage==3)OfferChroniclePaths(list,site.Id);
        Button(list,"Open outer atlas",OpenChronicle);
        Button(list,"Return to field",Close);
    }

    bool ChronicleRefuge(Vector3 at)
    {
        if(!ChronicleReady)return false;
        if(AquiferRefuge(at))return true;
        foreach(var site in SpiritChronicle.For(j.Realm))
            if(j.ChronicleStage(site.Id)==3&&at.DistanceSquaredTo(ChroniclePoint(site,2))<=4.5f*4.5f)
                return ChronicleQuiet;
        return false;
    }

    void SenseChronicle()
    {
        if(!ChronicleReady)return;
        var next=SpiritChronicle.For(j.Realm).Where(s=>j.ChronicleStage(s.Id)<3)
            .OrderBy(s=>body.Position.DistanceSquaredTo(ChroniclePoint(s,j.ChronicleStage(s.Id)))).FirstOrDefault();
        if(next==null)return;
        var diff=Flat(ChroniclePoint(next,j.ChronicleStage(next.Id))-body.Position).Rotated(Vector3.Up,-yaw);
        hud.Signals.Add(new(new Vector2(diff.X,diff.Z),ChronicleInk,true));
    }

    void OpenChronicle()
    {
        if(!ChronicleReady)
        {
            var intro=Menu("Spirit Chronicle","Awaken and finish the opening to follow the outer-district echoes. This optional chronicle currently uses your solo journey.");
            Button(intro,"Return",Close);return;
        }
        var sites=SpiritChronicle.For(j.Realm).ToArray();
        var list=Menu("Spirit Chronicle   /   "+j.RealmName,
            $"REGION   {j.ChronicleCount(j.Realm)}/3    ·    ALL REALMS   {j.ChronicleTotal}/9\n"+
            "Discover the roads beyond the crossing. Investigate with E, listen with Q, and interpret each memory. Restored echoes become safe refuges and local spirit paths. Use E at a restored refuge or realm gate to travel. Select a site here to track it.");
        var atlas=new Control{CustomMinimumSize=new(0,230),MouseFilter=Control.MouseFilterEnum.Ignore};
        list.AddChild(atlas);
        atlas.Draw+=()=>{
            var size=atlas.Size;
            if(size.X<10||size.Y<10)return;
            var mid=size*.5f;
            float scale=Mathf.Min(size.X-38,size.Y-25)/1024;
            Vector2 Project(Vector3 at)=>mid+new Vector2(at.X,at.Z)*scale;
            atlas.DrawRect(new(Vector2.Zero,size),new Color("111e2e"));
            for(int n=-4;n<=4;n++)
            {
                float offset=n*128*scale;
                var c=new Color("455467");
                atlas.DrawLine(new(mid.X+offset,mid.Y-512*scale),new(mid.X+offset,mid.Y+512*scale),c,n==0?2:1);
                atlas.DrawLine(new(mid.X-512*scale,mid.Y+offset),new(mid.X+512*scale,mid.Y+offset),c,n==0?2:1);
            }
            var font=ThemeDB.FallbackFont;
            atlas.DrawString(font,new(8,17),"N ↑   Outer roads",HorizontalAlignment.Left,-1,13,new Color("bed5df"));
            atlas.DrawCircle(mid,3,new Color("e5e8df"));
            atlas.DrawString(font,mid+new Vector2(7,4),"Crossing",HorizontalAlignment.Left,-1,12,new Color("e5e8df"));
            for(int i=0;i<sites.Length;i++)
            {
                var s=sites[i];int stage=j.ChronicleStage(s.Id);
                var p=Project(ChroniclePoint(s,stage));var c=stage==3?ChronicleMint:ChronicleInk;
                atlas.DrawCircle(p,9,c);atlas.DrawString(font,p+new Vector2(-4,4),(i+1).ToString(),HorizontalAlignment.Left,-1,13,new Color("112130"));
            }
            var raw=Project(body.Position);
            var here=raw.Clamp(new(8,22),size-new Vector2(8,8));
            atlas.DrawCircle(here,5,ChronicleMint,false,2,true);
            if(raw!=here)atlas.DrawString(font,new(8,size.Y-7),"You are beyond this atlas",HorizontalAlignment.Left,-1,12,ChronicleMint);
        };
        for(int i=0;i<sites.Length;i++)
        {
            var site=sites[i];int stage=j.ChronicleStage(site.Id);
            Button(list,$"{i+1}  ·  {site.Name}   /   {ChronicleStatus(stage)}",()=>
                SetTownPin(site.Name+" · "+ChronicleStatus(stage),ChroniclePoint(site,stage)));
        }
        OfferAquifer(list,false);
        Button(list,"Clear pin",()=>{townPin=null;Close();Notify("Map pin cleared");});
        Button(list,"Central map   ·   Z",OpenTownMap);
        Button(list,"Return to field",Close);
    }
}

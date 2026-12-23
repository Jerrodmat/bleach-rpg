using Godot;
namespace Adventure;

// Original stylized fūrin glass bell. This is presentation only: the
// actual Journey.ChimeStep and existing route own the earned sound.
internal partial class WindChimeArt:Node3D
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-wind-chime");
    internal const float GustPeriod=7.2f,AudibleRadius=18f;
    static ArrayMesh? shellMesh,strikerMesh,paperMesh;
    static StandardMaterial3D? glass,finish;
    static AudioStreamWav? clip;
    readonly Node3D shell=new(){Name="WindBellPivot"}, striker=new(){Name="WindStrikerPivot"},
        paper=new(){Name="WindPaperPivot"};
    readonly AudioStreamPlayer3D voice=new(){Name="EarnedGlassNote"};
    int step=-1,lastBucket=int.MinValue;
    bool eligibleBefore;
    ulong lastTick;
    internal int NotesPlayed {get;private set;}
    static readonly Color Sea=new("239b92"),Light=new("78dad0"),Dark=new("17655e"),
        Brass=new("dcaa59"),String=new("523a42"),Ink=new("7b302e"),Paper=new("fff1c4");

    public override void _Ready()
    {
        AddChild(shell);shell.AddChild(striker);striker.Position=new(0,-.23f,0);
        striker.AddChild(paper);paper.Position=new(0,-.345f,0);
        glass??=new(){VertexColorUseAsAlbedo=true,Roughness=.21f,Metallic=.22f};
        finish??=new(){VertexColorUseAsAlbedo=true,Roughness=.79f};
        shell.AddChild(new MeshInstance3D{Name="HollowGlassShell",Mesh=Cached(ref shellMesh,Shell),MaterialOverride=glass,VisibilityRangeEnd=55});
        striker.AddChild(new MeshInstance3D{Name="GlassClapper",Mesh=Cached(ref strikerMesh,Striker),MaterialOverride=finish,VisibilityRangeEnd=55});
        paper.AddChild(new MeshInstance3D{Name="WindPaperStrip",Mesh=Cached(ref paperMesh,PaperStrip),MaterialOverride=finish,VisibilityRangeEnd=55});
        clip??=TownAmbience.Bake(.94f,t=>
        {
            // Original inharmonic glass partials, rounded transient and
            // longer clear, dry decay. No copied recording or sample.
            float attack=Mathf.Min(1,t*100),a=Mathf.Exp(-4.6f*t),b=Mathf.Exp(-9.2f*t);
            return attack*(.49f*a*TownAmbience.Wave(1321,t)+.24f*a*TownAmbience.Wave(1773,t)+
                .14f*b*TownAmbience.Wave(2647,t)+.07f*b*TownAmbience.Wave(3431,t));
        });
        voice.Position=new(0,-.49f,0);voice.Stream=clip;voice.VolumeDb=-27;
        voice.MaxDistance=AudibleRadius;voice.UnitSize=3;voice.PanningStrength=.75f;
        voice.AttenuationModel=AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance;
        AddChild(voice);lastTick=Engine.GetPhysicsFrames();
    }

    internal void SetStage(int next)
    {
        if(step==next)return;
        step=next;lastBucket=int.MinValue;Silence();
    }

    internal void Silence()
    {
        eligibleBefore=false;
        if(voice.Playing)voice.Stop();
    }

    internal void Tick(float worldSeconds,float townSeconds,Vector3 listener,bool quiet)
    {
        lastTick=Engine.GetPhysicsFrames();
        float clock=Mathf.Max(0,worldSeconds);
        int bucket=Mathf.FloorToInt(clock/GustPeriod);
        float phase=clock-bucket*GustPeriod;
        float rain=TownPlan.Sky(townSeconds).Rain;
        // Actual local weather changes amplitude, not the clock or quest.
        float gust=Mathf.Exp(-2.4f*phase),weather=1+.70f*rain;
        shell.Rotation=new(weather*(.05f*Mathf.Sin(clock*2.2f)+.045f*gust),0,
            weather*(.11f*Mathf.Sin(clock*1.7f)+.09f*gust));
        // Independently delayed pendulum and paper on the same real hinge.
        striker.Rotation=new(.14f*Mathf.Sin(clock*2.2f-.65f)+.25f*gust,0,
            weather*.17f*Mathf.Sin(clock*1.7f-.9f));
        paper.Rotation=new(weather*.22f*Mathf.Sin(clock*2.9f-1.2f),0,
            weather*.26f*Mathf.Sin(clock*2.4f-1.4f));
        bool eligible=step==3&&Visible&&IsInsideTree()&&quiet&&
            GlobalPosition.DistanceSquaredTo(listener)<=AudibleRadius*AudibleRadius;
        // Entering a district or loading a completed save does not emit a
        // retroactive note. Only consecutive active/near frames crossing a
        // new gust edge can play. Missed edges and clock corrections drop.
        bool edge=eligible&&eligibleBefore&&lastBucket!=int.MinValue&&
            bucket==lastBucket+1&&phase<.20f;
        if(!eligible)Silence();
        else if(edge&&!voice.Playing)
        {
            // Logical count measures actual Play submissions, not listeners
            // or weapon cues; used by the native lifecycle fixture.
            voice.Play();NotesPlayed++;
        }
        lastBucket=bucket;eligibleBefore=eligible;
    }
    public override void _PhysicsProcess(double delta)
    {
        // Fails closed when the parent world no longer ticks (solo menus,
        // practice or interrupted combat); do not replay a queued edge.
        if(Engine.GetPhysicsFrames()>lastTick+1)Silence();
    }
    public override void _ExitTree()
    {
        voice.Stop();voice.Stream=null;eligibleBefore=false;
    }

    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Builder()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Tube(Vector3 center,(float Y,float R)[] rows,int sides,Color color,Vector2 tag,bool caps)
        {
            Vector3 P(int r,int k)=>center+new Vector3(rows[r].R*Mathf.Cos(k*Mathf.Tau/sides),rows[r].Y,
                rows[r].R*Mathf.Sin(k*Mathf.Tau/sides));
            for(int r=0;r<rows.Length-1;r++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var a=P(r,k);var b=P(r,j);var c=P(r+1,j);var d=P(r+1,k);
                var n=(a+b+c+d)*.25f-center;n.Y=0;
                Quad(a,b,c,d,n,k%2==0?color:color.Darkened(.10f),tag);
            }
            if(!caps)return;
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(center+Vector3.Up*rows[0].Y,P(0,k),P(0,j),Vector3.Up,color,tag);
                Tri(center+Vector3.Up*rows[^1].Y,P(rows.Length-1,k),P(rows.Length-1,j),Vector3.Down,color,tag);
            }
        }
        internal void Glass()
        {
            // Actual inner shell and open mouth. Top eyelet goes to the
            // physical hanging cord; lip joins both skins without a cap.
            (float Y,float R)[] outer=[(-.195f,.037f),(-.245f,.102f),(-.335f,.155f),(-.465f,.161f),(-.57f,.19f)];
            (float Y,float R)[] inner=[(-.208f,.025f),(-.257f,.086f),(-.345f,.141f),(-.472f,.147f),(-.57f,.172f)];
            const int sides=16;
            Vector3 P((float Y,float R)[] rows,int r,int k)=>new(rows[r].R*Mathf.Cos(k*Mathf.Tau/sides),rows[r].Y,
                rows[r].R*Mathf.Sin(k*Mathf.Tau/sides));
            foreach(bool inn in new[]{false,true})
            {
                var rows=inn?inner:outer;
                for(int r=0;r<4;r++)
                for(int k=0;k<sides;k++)
                {
                    int j=(k+1)%sides;var a=P(rows,r,k);var b=P(rows,r,j);var c=P(rows,r+1,j);var d=P(rows,r+1,k);
                    var n=(a+b+c+d)*.25f;n.Y=0;if(inn)n=-n;
                    Color tone=inn?Dark:k%4==0?Light:k%4==1?Sea.Lightened(.10f):Sea;
                    Quad(a,b,c,d,n,tone,new(inn?2:1,r));
                }
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Quad(P(outer,0,k),P(outer,0,j),P(inner,0,j),P(inner,0,k),Vector3.Up,Brass,new(3,0));
                Quad(P(outer,4,k),P(outer,4,j),P(inner,4,j),P(inner,4,k),Vector3.Down,Light,new(3,1));
            }
        }
        internal void Ribbon()
        {
            // Planar folded paper with a slight alternating cross-section.
            // Double faced for the actual roof and bridge walk angles.
            Vector3 P(int row,int side)
            {
                float t=row/6f;
                return new(side*(.074f-.012f*t),-.02f-.43f*t,.018f*Mathf.Sin(row*.9f)+side*.009f);
            }
            for(int r=0;r<6;r++)
            {
                var a=P(r,-1);var b=P(r,1);var c=P(r+1,1);var d=P(r+1,-1);
                Quad(a,b,c,d,Vector3.Back,Paper,new(5,r));Quad(a,b,c,d,Vector3.Forward,Paper.Darkened(.09f),new(5,r));
                if(r is 1 or 3 or 4)
                {
                    var l=a.Lerp(b,.28f)+Vector3.Back*.001f;var rr=a.Lerp(b,.72f)+Vector3.Back*.001f;
                    var ll=d.Lerp(c,.28f)+Vector3.Back*.001f;var rrr=d.Lerp(c,.72f)+Vector3.Back*.001f;
                    Quad(l,rr,rrr,ll,Vector3.Back,Ink,new(6,r));
                }
            }
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void Shell(Builder m)
    {
        m.Tube(Vector3.Zero,[(0,.008f),(-.195f,.008f)],8,String,new(0,0),true);
        m.Glass();
    }
    static void Striker(Builder m)
    {
        m.Tube(Vector3.Zero,[(0,.008f),(-.27f,.008f)],8,String,new(4,0),true);
        m.Tube(Vector3.Zero,[(-.25f,.021f),(-.275f,.043f),(-.31f,.049f),(-.345f,.021f)],10,Brass,new(4,1),true);
    }
    static void PaperStrip(Builder m)=>m.Ribbon();
    static ArrayMesh Cached(ref ArrayMesh? value,Action<Builder> make)
    {
        if(value==null){using var b=new Builder();make(b);value=b.Bake();}
        return value;
    }
}

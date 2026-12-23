using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    // Optional local movement presentation. The accepted step still owns
    // its existing origin ink, echo, audio, cost, movement and cooldown.
    bool kineticStepWakeEnabled=OS.GetCmdlineUserArgs().Contains("kinetic-step-wake");
    bool kineticStepCollect;
    int kineticStepRace;
    KineticStepWake? kineticStepWake;

    void BeginKineticStepWake()
    {
        kineticStepCollect=kineticStepWakeEnabled&&cinematic&&!duel&&Form is >=1 and <=5&&!elevatedStepInkPending;
        kineticStepRace=kineticStepCollect?Form:0;
    }

    void ClearKineticStepWake()
    {
        kineticStepCollect=false;kineticStepRace=0;
        kineticStepWake?.Retire();kineticStepWake=null;
    }

    void AdvanceKineticStepWake(Vector3 before,float dt)
    {
        if(!kineticStepWakeEnabled)return;
        if(!cinematic||duel){ClearKineticStepWake();return;}
        if(kineticStepWake!=null&&!kineticStepWake.Valid(worldActors))
        {kineticStepWake.Retire();kineticStepWake=null;}
        if(dodge<=0||Form!=kineticStepRace)kineticStepCollect=false;
        // Only actual post-MoveAndSlide displacement, never predicted reach
        // or a bridge across a blocked frame. Floor support is allowed;
        // wall/ceiling contacts and moving platforms leave no authored chord.
        if(kineticStepCollect&&dt>0&&!body.IsOnWall()&&!body.IsOnCeiling()&&
            FloorMotion.LengthSquared()<.01f)
        {
            Vector3 to=body.Position,delta=to-before;
            float len=delta.Length();
            if(float.IsFinite(len)&&len>=.07f&&len<=4.5f&&Flat(delta).Length()>=.45f*len)
            {
                kineticStepWake??=new KineticStepWake(worldActors);
                kineticStepWake.Add(before,to,kineticStepRace,SpiritTone,time);
            }
        }
        kineticStepWake?.Draw(time);
    }
}

// One reusable native mesh + fixed slots per local expedition. Vertices
// are the same actual submitted buffer the native fixture inspects.
// No cloned actor, particles, light, collision, target or scene ray.
internal sealed class KineticStepWake
{
    internal const int MaxSegments=24,MaxTrianglesPerSegment=10;
    internal const float Lifetime=.22f;
    internal readonly record struct Segment(Vector3 From,Vector3 To,int Race,Color Hue,float Born);
    internal readonly record struct Vertex(Vector3 Pos,Color Tone,int SegmentIndex);
    readonly Segment[] segments=new Segment[MaxSegments];
    readonly Vertex[] vertices=new Vertex[MaxSegments*MaxTrianglesPerSegment*3];
    internal readonly MeshInstance3D Node;
    internal readonly ImmediateMesh Mesh;
    readonly StandardMaterial3D paint;
    int count,vertexCount;
    internal int SegmentCount=>count;
    internal int VertexCount=>vertexCount;
    internal Segment SegmentAt(int index)=>segments[index];
    internal Vertex VertexAt(int index)=>vertices[index];

    static readonly Color Dark=new("191722"),White=new("f4f0ff"),Ice=new("a5ecff"),
        Hollow=new("ff855e"),Bone=new("f4e6d0"),Green=new("80ffd0");

    internal KineticStepWake(Node3D parent)
    {
        Mesh=new ImmediateMesh();
        paint=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        Node=new MeshInstance3D{Name="KineticStepWake",Mesh=Mesh,MaterialOverride=paint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};
        parent.AddChild(Node);
    }

    internal bool Valid(Node3D parent)=>GodotObject.IsInstanceValid(Node)&&!Node.IsQueuedForDeletion()&&Node.GetParent()==parent;
    internal void Retire()
    {
        count=vertexCount=0;
        if(GodotObject.IsInstanceValid(Node)&&!Node.IsQueuedForDeletion()){Node.Hide();Node.QueueFree();}
    }

    internal void Add(Vector3 from,Vector3 to,int race,Color hue,float now)
    {
        if(count==MaxSegments){Array.Copy(segments,1,segments,0,MaxSegments-1);count--;}
        segments[count++]=new(from,to,race,hue,now);
    }

    internal void Draw(float now)
    {
        if(!GodotObject.IsInstanceValid(Node)||Node.IsQueuedForDeletion())return;
        int live=0;
        for(int i=0;i<count;i++)if(now-segments[i].Born<Lifetime)segments[live++]=segments[i];
        count=live;vertexCount=0;
        if(Mesh.GetSurfaceCount()>0)Mesh.ClearSurfaces();
        if(count==0){Node.Hide();return;}
        for(int i=0;i<count;i++)Paint(i,now);
        if(vertexCount==0){Node.Hide();return;}
        Mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles,paint);
        for(int i=0;i<vertexCount;i++){
            var v=vertices[i];Mesh.SurfaceSetColor(v.Tone);Mesh.SurfaceAddVertex(v.Pos);
        }
        Mesh.SurfaceEnd();Node.Show();
    }

    void Triangle(int i,Vector3 a,Vector3 b,Vector3 c,Color color,float aa,float bb,float cc)
    {
        if(vertexCount+3>vertices.Length)return;
        vertices[vertexCount++]=new(a,new Color(color,aa),i);
        vertices[vertexCount++]=new(b,new Color(color,bb),i);
        vertices[vertexCount++]=new(c,new Color(color,cc),i);
    }

    // A tapered strip whose axis projection is exactly inside the sampled
    // segment. All height/side offsets are orthogonal to the actual sweep.
    void Stroke(int i,Vector3 from,Vector3 path,Vector3 right,Vector3 up,
        float start,float end,float side,float height,float slope,float width,Color color,float alpha)
    {
        Vector3 a=from+path*start+right*side+up*height;
        Vector3 b=from+path*Mathf.Lerp(start,end,.48f)+right*(side+slope*.48f)+up*height;
        Vector3 c=from+path*end+right*(side+slope)+up*height;
        var edge=up*width;
        Triangle(i,a,b-edge,b+edge,color,alpha*.12f,alpha,alpha);
        Triangle(i,b-edge,c,b+edge,color,alpha,0,alpha);
    }

    void Paint(int i,float now)
    {
        Segment s=segments[i];
        Vector3 path=s.To-s.From;float len=path.Length();if(len<.07f)return;
        Vector3 axis=path/len,right=axis.Cross(Vector3.Up).Normalized(),up=right.Cross(axis).Normalized();
        float fade=1-Mathf.SmoothStep(.025f,Lifetime,Mathf.Max(0,now-s.Born));
        Vector3 from=s.From;
        switch(s.Race)
        {
            case 1: // Shunpo: paired dark brush lips and white feather.
                for(int side=-1;side<=1;side+=2){
                    Stroke(i,from,path,right,up,0,1,side*.26f,.91f,side*.025f,.044f,Dark,fade*.78f);
                    Stroke(i,from,path,right,up,.06f,.96f,side*.26f,.92f,side*.025f,.016f,White.Lerp(s.Hue,.16f),fade*.95f);
                }
                break;
            case 3: // Sonido: broken hot gashes either side, no cloned actor.
            case 5: // Arrancar Sonido: distinct pale bone edge and skew.
                float skew=s.Race==3?.09f:-.13f;
                Color core=(s.Race==3?Hollow:Bone).Lerp(s.Hue,.26f);
                Stroke(i,from,path,right,up,0,.44f,-.28f,.88f,skew,.058f,Dark,fade*.85f);
                Stroke(i,from,path,right,up,.04f,.41f,-.28f,.89f,skew,.022f,core,fade);
                Stroke(i,from,path,right,up,.56f,1,.31f,.97f,-skew,.052f,Dark,fade*.85f);
                Stroke(i,from,path,right,up,.59f,.98f,.31f,.98f,-skew,.018f,core,fade);
                break;
            case 2: // Hirenkyaku: low pale twin rails and a planar reishi diamond.
                Color ice=Ice.Lerp(s.Hue,.20f);
                Stroke(i,from,path,right,up,0,1,-.28f,.16f,0,.029f,ice,fade*.87f);
                Stroke(i,from,path,right,up,0,1,.28f,.16f,0,.029f,ice,fade*.87f);
                Vector3 a=from+path*.28f+up*.14f,b=from+path*.72f+up*.14f;
                Vector3 m=from+path*.5f+up*.14f;
                Triangle(i,a,m+right*.14f,m-right*.14f,ice,0,fade*.40f,fade*.40f);
                Triangle(i,m+right*.14f,b,m-right*.14f,ice,fade*.40f,0,fade*.40f);
                break;
            case 4: // Bringer Light: short prismatic shards, not icy rails.
                Color green=Green.Lerp(s.Hue,.22f);
                Stroke(i,from,path,right,up,.08f,.92f,0,.42f,.10f,.028f,green,fade*.82f);
                for(int k=0;k<3;k++){
                    float t=.12f+k*.23f,side=k==1?-.22f:.22f;
                    var shardA=from+path*t+right*side+up*.28f;
                    var shardB=from+path*(t+.19f)+right*(side*.72f)+up*.32f;
                    var c=from+path*(t+.10f)+right*(side*.60f)+up*.43f;
                    Triangle(i,shardA,shardB,c,green,fade*.85f,0,fade*.65f);
                }
                break;
        }
    }
}

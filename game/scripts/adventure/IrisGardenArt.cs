using Godot;
namespace Adventure;

// Original garden architecture and the already-earned homecoming memory.
// Physical planks/grade, posts, building, lighting and pond remain owned by WorldArt.
internal static class IrisGardenArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-iris-garden");
    static ArrayMesh? bridge,pavilion,memory;
    static StandardMaterial3D? wood,dew;
    static readonly Color Red=new("a54636"), Vermilion=new("c6533c"), Cedar=new("663b32"),
        Ink=new("2a303a"), Gold=new("e0aa61"), Tile=new("424d5b"), Ridge=new("697081"),
        Shoji=new("b48051"), Wet=new("85846b"), Child=new("999176");
    sealed class Build:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Build()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Box(Vector3 p,Vector3 size,Color col,Vector2 tag)
        {
            var e=size*.5f;
            Vector3 P(int x,int y,int z)=>p+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,Vector3.Forward,col,tag);Quad(f,g,h,i,Vector3.Back,col,tag);
            Quad(a,f,i,d,Vector3.Left,col.Darkened(.10f),tag);Quad(b,g,h,c,Vector3.Right,col.Darkened(.10f),tag);
            Quad(d,c,h,i,Vector3.Up,col.Lightened(.08f),tag);Quad(a,b,g,f,Vector3.Down,col.Darkened(.20f),tag);
        }
        internal void Sweep(Vector3[] points,Vector3[] cross,Vector3 lateral,Color col,Vector2 tag)
        {
            var centers=points;
            Vector3 P(int row,int k)=>centers[row]+Vector3.Up*cross[k].Y+lateral*cross[k].Z;
            // Used for bridge X axis only: vertical and side thickness are
            // kept unchanged even at the old steep ends.
            for(int row=0;row<centers.Length-1;row++)
            for(int k=0;k<cross.Length;k++)
            {
                int j=(k+1)%cross.Length;
                var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                Quad(a,b,c,d,(a+b+c+d)*.25f-(centers[row]+centers[row+1])*.5f,k==2?col.Lightened(.12f):col,tag);
            }
            for(int k=0;k<cross.Length;k++)
            {
                int j=(k+1)%cross.Length;
                Tri(centers[0],P(0,k),P(0,j),Vector3.Left,col.Darkened(.1f),tag);
                Tri(centers[^1],P(centers.Length-1,k),P(centers.Length-1,j),Vector3.Right,col.Darkened(.1f),tag);
            }
        }
        internal void Beam(Vector3 a,Vector3 b,float width,Color col,Vector2 tag)
        {
            var axis=(b-a).Normalized();
            var u=axis.Cross(Mathf.Abs(axis.Y)>.95f?Vector3.Back:Vector3.Up).Normalized()*width*.5f;
            var v=axis.Cross(u).Normalized()*width*.5f;
            Vector3[] offsets=[-u-v,u-v,u+v,-u+v];
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Quad(a+offsets[k],a+offsets[j],b+offsets[j],b+offsets[k],offsets[k]+offsets[j],col,tag);
            }
            Quad(a+offsets[0],a+offsets[1],a+offsets[2],a+offsets[3],-axis,col.Darkened(.16f),tag);
            Quad(b+offsets[0],b+offsets[1],b+offsets[2],b+offsets[3],axis,col.Lightened(.08f),tag);
        }
        internal void Roof()
        {
            // Continuous original hip profile replacing the former stack
            // of seven horizontal slabs; old roof base collider stays.
            (float Y,float X,float Z,float C)[] rings=[
                (4.38f,8.28f,4.86f,.35f),(4.56f,8.28f,4.86f,.35f),
                (4.81f,7.78f,4.01f,.30f),(5.23f,7.12f,2.92f,.24f),
                (5.73f,6.46f,1.54f,.18f),(6.13f,5.62f,.17f,.09f)];
            Vector3 Point(int r,int k)
            {
                var a=rings[r];float x=a.X,z=a.Z,c=a.C;
                Vector2[] p=[new(-x+c,-z),new(x-c,-z),new(x,-z+c),new(x,z-c),
                    new(x-c,z),new(-x+c,z),new(-x,z-c),new(-x,-z+c)];
                var q=p[k];
                return new(q.X,a.Y+(r<2?.16f*Mathf.Pow(Mathf.Abs(q.X)/x,6):0),-15+q.Y);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                var a=Point(row,k);var b=Point(row,j);var c=Point(row+1,j);var d=Point(row+1,k);
                var n=(a+b+c+d)*.25f-new Vector3(0,rings[row].Y-1,-15);
                if(row==0)n.Y=0;
                Quad(a,b,c,d,n,row==0?Cedar:k%2==0?Tile:Tile.Darkened(.16f),new(3,row));
            }
            // Bottom and narrow ridge are closed. Caps fit within the old
            // visible slab envelope, keeping weather/lighting unmodified.
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Tri(new(0,4.38f,-15),Point(0,k),Point(0,j),Vector3.Down,Ink,new(3,-1));
                Tri(new(0,6.13f,-15),Point(5,k),Point(5,j),Vector3.Up,Tile,new(3,6));
            }
            for(int s=-1;s<=1;s+=2)
            for(int i=-17;i<=17;i++)
            {
                float f=i/18f;var tag=new Vector2(4,s*20+i);
                for(int r=1;r<5;r++)
                {
                    Vector3 R(int k)
                    {
                        var q=rings[k];return new(f*(q.X-q.C),q.Y+.045f+(k==1?.16f*Mathf.Pow(Mathf.Abs(f),6):0),-15+s*q.Z);
                    }
                    Beam(R(r),R(r+1),.095f,i%4==0?Ridge:Tile.Lightened(.075f),tag);
                }
            }
            // Hip seams run to actual four clipped corners and visibly
            // distinguish the roof from a pile of increasingly small boxes.
            for(int k=0;k<8;k+=2)
                for(int r=1;r<5;r++)Beam(Point(r,k)+Vector3.Up*.05f,Point(r+1,k)+Vector3.Up*.05f,.16f,Ridge,new(5,k));
            Box(new(0,6.19f,-15),new(11.46f,.13f,.37f),Ridge,new(6,0));
            foreach(int s in new[]{-1,1})
                Box(new(s*5.69f,6.17f,-15),new(.19f,.18f,.47f),Ink,new(6,s));
        }
        internal void Foot(Vector3 p,float w,float length,bool left,Color col,Vector2 tag)
        {
            var ang=(left?-.13f:.13f);
            Vector3 P(float x,float z)=>p+new Vector3(x,0,z).Rotated(Vector3.Up,ang);
            // Offset heel, arch and separate forefoot, readable human
            // prints rather than round marker dots. Negative Z leads to tea.
            Vector2[] edge=[new(-.37f,.48f),new(.24f,.49f),new(.42f,.25f),new(.25f,.02f),
                new(.46f,-.22f),new(.42f,-.43f),new(.07f,-.51f),new(-.46f,-.37f),new(-.47f,-.13f),new(-.25f,.12f)];
            for(int k=0;k<edge.Length;k++)
            {
                var a=edge[k];var b=edge[(k+1)%edge.Length];
                Tri(p,P(a.X*w,a.Y*length),P(b.X*w,b.Y*length),Vector3.Up,col,tag);
            }
        }
        internal ArrayMesh Mesh()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void BuildBridge(Build m)
    {
        float Y(int i)=>1.39f-.0227f*i*i;
        for(int i=-8;i<=8;i++)
        {
            float x=-14+i*.77f,y=Y(i);var tag=new Vector2(0,i);
            m.Box(new(x,y,0),new(.78f,.19f,3.2f),Red.Lightened(i%3*.025f),tag);
            // Endgrain border inset in each plank, no deck protrusion.
            foreach(int s in new[]{-1,1})
                m.Box(new(x,y+.097f,s*1.40f),new(.75f,.004f,.027f),Cedar,tag);
        }
        Vector3[] C(int s,float y,float z)=>Enumerable.Range(-8,17).Select(i=>new Vector3(-14+i*.77f,Y(i)+y,s*z)).ToArray();
        Vector3[] c=[new(0,-.055f,-.065f),new(0,-.065f,.035f),new(0,-.035f,.065f),
            new(0,.04f,.065f),new(0,.065f,.035f),new(0,.055f,-.065f)];
        foreach(int s in new[]{-1,1})
        {
            m.Sweep(C(s,.96f,1.5f),c,Vector3.Back,Vermilion,new(1,s));
            // Narrow visible arched apron within the planks' old side.
            Vector3[] apron=[new(0,-.14f,-.055f),new(0,-.14f,.055f),new(0,.08f,.055f),new(0,.08f,-.055f)];
            m.Sweep(C(s,-.06f,1.53f),apron,Vector3.Back,Cedar,new(2,s));
            for(int i=-8;i<=8;i+=2)
            {
                float x=-14+i*.77f,y=Y(i),z=s*1.5f;var tag=new Vector2(7,s*12+i);
                m.Box(new(x,y+.48f,z),new(.14f,1.2f,.14f),Vermilion,tag);
                m.Box(new(x,y+1.055f,z),new(.18f,.105f,.18f),Cedar,tag);
                m.Box(new(x,y+1.12f,z),new(.18f,.12f,.19f),Gold,tag);
            }
        }
    }
    static void BuildPavilion(Build m)
    {
        m.Roof();
        for(int i=-3;i<=3;i++)
        {
            float x=1.96f*i;var tag=new Vector2(8,i);
            // Existing glowing shoji backing remains at -13.06. Frames
            // gain dimensional border and subtly lowered center rail.
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(x+s*.925f,2.38f,-12.95f),new(.075f,2.91f,.10f),Cedar,tag);
                m.Box(new(x,2.38f+s*1.425f,-12.95f),new(1.91f,.078f,.10f),Cedar,tag);
            }
            for(int n=-2;n<=2;n++)m.Box(new(x+n*.29f,2.38f,-12.96f),new(.04f,2.81f,.065f),Shoji,tag);
            for(int n=-2;n<=2;n++)m.Box(new(x,2.38f+n*.46f,-12.94f),new(1.82f,.045f,.062f),Shoji,tag);
            m.Box(new(x,1.22f,-12.91f),new(1.80f,.09f,.11f),Cedar,tag);
        }
        m.Box(new(0,3.89f,-12.91f),new(13.58f,.115f,.15f),Cedar,new(9,0));
    }
    static void BuildMemory(Build m)
    {
        // Actual existing epilogue describes two sets of footprints. These
        // are subtle, non-interactive, authored marks on existing pathway,
        // not a new objective or tracking system. Positions are Homecoming-local.
        Vector3 Offset(Vector3 p)=>p-new Vector3(1.88f,.681f,-11.62f);
        foreach(int pair in new[]{0,1})
        for(int i=0;i<11;i++)
        {
            bool left=i%2==0;float side=left?-1:1;
            float z=-3.6f-i*(pair==0?.69f:.52f)-(pair==1?.8f:0);
            float x=(pair==0?1.27f:2.18f)+side*(pair==0?.105f:.078f);
            m.Foot(Offset(new(x,.054f,z)),pair==0?.13f:.095f,pair==0?.275f:.192f,left,pair==0?Wet:Child,new(10,pair));
        }
        // Both paths end at the raised existing veranda (no collision).
        foreach(int pair in new[]{0,1})
            m.Foot(Offset(new(pair==0?1.37f:2.28f,.686f,-11.30f)),pair==0?.13f:.095f,
                pair==0?.275f:.192f,true,pair==0?Wet:Child,new(10,pair));
    }
    static ArrayMesh Cached(ref ArrayMesh? value,Action<Build> make)
    {
        if(value==null){using var b=new Build();make(b);value=b.Mesh();}
        return value;
    }
    static StandardMaterial3D Material()=>wood??=new(){VertexColorUseAsAlbedo=true,Roughness=.94f};
    internal static void MountBridge(Node owner,Transform3D pose)=>owner.AddChild(new MeshInstance3D
    {Name="IrisArchedBridge",Transform=pose,Mesh=Cached(ref bridge,BuildBridge),MaterialOverride=Material()});
    internal static void MountPavilion(Node owner,Transform3D pose)=>owner.AddChild(new MeshInstance3D
    {Name="IrisTeaPavilion",Transform=pose,Mesh=Cached(ref pavilion,BuildPavilion),MaterialOverride=Material()});
    internal static void MountMemory(Node owner)=>owner.AddChild(new MeshInstance3D
    {
        Name="HomecomingDew",Mesh=Cached(ref memory,BuildMemory),
        MaterialOverride=dew??=new(){VertexColorUseAsAlbedo=true,Roughness=.96f},
        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
    });
}

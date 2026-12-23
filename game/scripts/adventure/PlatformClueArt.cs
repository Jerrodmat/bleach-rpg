using Godot;
namespace Adventure;

// Original station art for the already-authoritative Fullbring Platform
// Zero story. The existing 01 text, receiver pulse, actual clue position,
// 00 trace, choice/ending and light remain owned by the old systems.
internal static class PlatformClueArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("platform-clue-kit");
    static ArrayMesh? sign,reader,prints,lamp,frame;
    static StandardMaterial3D? paint;
    static readonly Color Navy=new("224779"), Enamel=new("1c3455"), Edge=new("617788"),
        Dark=new("17263c"), Mint=new("36d2bc"), Steel=new("a5b0b6"), Black=new("15202d");
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Builder()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Box(Vector3 p,Vector3 size,Color col,Vector2 tag)
        {
            var e=size*.5f;Vector3 P(int x,int y,int z)=>p+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,Vector3.Forward,col,tag);Quad(f,g,h,i,Vector3.Back,col,tag);
            Quad(a,f,i,d,Vector3.Left,col.Darkened(.10f),tag);Quad(b,g,h,c,Vector3.Right,col.Darkened(.10f),tag);
            Quad(d,c,h,i,Vector3.Up,col.Lightened(.08f),tag);Quad(a,b,g,f,Vector3.Down,col.Darkened(.14f),tag);
        }
        internal static Vector3[] Rect(float cy,float w,float h,float cut,float z)
        {
            float x=w*.5f,y=h*.5f;
            Vector2[] p=[new(-x+cut,-y),new(x-cut,-y),new(x,-y+cut),new(x,y-cut),
                new(x-cut,y),new(-x+cut,y),new(-x,y-cut),new(-x,-y+cut)];
            return p.Select(q=>new Vector3(q.X,q.Y+cy,z)).ToArray();
        }
        internal void Face(Vector3[] p,Vector3 n,Color col,Vector2 tag)
        {
            var center=p.Aggregate(Vector3.Zero,(a,b)=>a+b)/p.Length;
            for(int i=0;i<p.Length;i++)Tri(center,p[i],p[(i+1)%p.Length],n,col,tag);
        }
        internal void Connect(Vector3[] a,Vector3[] b,float cy,Vector3 face,Color col,Vector2 tag)
        {
            for(int i=0;i<a.Length;i++){
                int j=(i+1)%a.Length;
                var n=face==Vector3.Zero?(a[i]+a[j]+b[i]+b[j])*.25f-new Vector3(0,cy,(a[i].Z+b[i].Z)*.5f):face;
                Quad(a[i],a[j],b[j],b[i],n,col,tag);
            }
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static ArrayMesh Sign()
    {
        using var b=new Builder();
        var rear=Builder.Rect(0,9,1.46f,.12f,-.08f);
        var lip=Builder.Rect(0,9,1.46f,.12f,.045f);
        var bevel=Builder.Rect(0,8.78f,1.23f,.10f,.08f);
        var interior=Builder.Rect(0,8.56f,1.04f,.08f,.055f);
        b.Face(rear,Vector3.Forward,Dark,new(0,0));
        b.Connect(rear,lip,0,Vector3.Zero,Enamel,new(0,1));
        b.Connect(lip,bevel,0,Vector3.Back,Edge,new(0,2));
        b.Connect(bevel,interior,0,Vector3.Back,Dark,new(0,3));
        b.Face(interior,Vector3.Back,Navy,new(0,4));
        // The actual old stripe silhouette; remains below the old 01
        // label and outside the clue's existing chalk stamp location.
        b.Box(new(0,-.58f,.11f),new(9,.13f,.1f),Mint,new(1,0));
        return b.Bake();
    }
    static ArrayMesh Reader()
    {
        using var b=new Builder();
        b.Box(new(0,.07f,0),new(.35f,.14f,.29f),Dark,new(0,0));
        b.Box(new(0,.55f,0),new(.245f,.82f,.22f),Enamel,new(0,1));
        b.Box(new(0,.88f,0),new(.345f,.16f,.285f),Dark,new(0,2));
        var rear=Builder.Rect(1.35f,1.42f,1.09f,.10f,-.17f);
        var edge=Builder.Rect(1.35f,1.42f,1.09f,.10f,.105f);
        var bevel=Builder.Rect(1.35f,1.30f,.94f,.07f,.17f);
        b.Face(rear,Vector3.Forward,Dark,new(1,0));
        b.Connect(rear,edge,1.35f,Vector3.Zero,Enamel,new(1,1));
        b.Connect(edge,bevel,1.35f,Vector3.Back,Edge,new(1,2));
        b.Face(bevel,Vector3.Back,Navy,new(1,3));
        // Dark recessed ticket mouth bounded by four raised lips, rather
        // than a uniform blue box. The existing 01 label and pulse stay.
        for(int s=-1;s<=1;s+=2)
        {
            b.Box(new(0,1.32f+s*.0675f,.175f),new(1.16f,.035f,.05f),Edge,new(2,s));
            b.Box(new(s*.555f,1.32f,.175f),new(.05f,.10f,.05f),Dark,new(2,s));
            b.Box(new(s*.52f,1.04f,.176f),new(.055f,.055f,.009f),Steel,new(4,s));
        }
        b.Box(new(0,1.32f,.176f),new(1.04f,.078f,.007f),Black,new(3,0));
        b.Box(new(0,1.02f,.174f),new(.58f,.055f,.008f),Enamel,new(4,0));
        return b.Bake();
    }
    static ArrayMesh Prints(Vector3[] positions)
    {
        using var b=new Builder();
        // Six tiny real sole silhouettes, separate heel and toe portions.
        // Local forward is east (+X), exactly as the old marks across the
        // pavement. Same existing PrintPosition anchors and proximity.
        Vector2[] heel=[new(-.135f,-.031f),new(-.124f,-.044f),new(-.066f,-.042f),new(-.043f,-.025f),
            new(-.043f,.023f),new(-.066f,.041f),new(-.124f,.038f),new(-.135f,.025f)];
        Vector2[] toe=[new(-.029f,-.035f),new(.021f,-.045f),new(.073f,-.055f),new(.126f,-.049f),
            new(.155f,-.025f),new(.165f,.008f),new(.146f,.039f),new(.102f,.054f),new(.034f,.045f),new(-.027f,.030f)];
        for(int i=0;i<positions.Length;i++)foreach(int s in new[]{-1,1})
        {
            var at=positions[i]+new Vector3(0,.030f,s*.13f);
            Vector3[] Sole(Vector2[] p)=>p.Select(q=>at+new Vector3(q.X,0,q.Y*s)).ToArray();
            b.Face(Sole(heel),Vector3.Up,Colors.White,new(i,s<0?0:1));
            b.Face(Sole(toe),Vector3.Up,Colors.White,new(i,s<0?0:1));
        }
        return b.Bake();
    }
    static void Lantern(Builder body,Builder f)
    {
        const int sides=16;
        Vector3 center=new(-1.16f,0,0);
        (float Y,float X,float Z)[] rows=[(.915f,.215f,.199f),(1.035f,.241f,.216f),
            (1.18f,.25f,.232f),(1.33f,.25f,.235f),(1.48f,.247f,.23f),(1.655f,.228f,.214f),(1.745f,.215f,.199f)];
        Vector3 R(int k,int n)=>new(Mathf.Cos(k*Mathf.Tau/n),0,Mathf.Sin(k*Mathf.Tau/n));
        Vector3 P(int row,int k,int n,float extra=0)
        {
            var r=R(k,n);var a=rows[row];
            return center+new Vector3(r.X*(a.X+extra),a.Y,r.Z*(a.Z+extra));
        }
        for(int row=0;row<rows.Length-1;row++)
        for(int k=0;k<sides;k++){
            int j=(k+1)%sides;
            body.Quad(P(row,k,sides),P(row,j,sides),P(row+1,j,sides),P(row+1,k,sides),R(k,sides)+R(j,sides),
                Colors.White,new(0,row));
        }
        int last=rows.Length-1;
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;
            body.Tri(center+Vector3.Up*rows[0].Y,P(0,k,sides),P(0,j,sides),Vector3.Down,Colors.White,new(0,0));
            body.Tri(center+Vector3.Up*rows[last].Y,P(last,k,sides),P(last,j,sides),Vector3.Up,Colors.White,new(0,last));
        }
        // Exact old top/bottom envelope and hanger. Thin paper ribs add
        // dimensional character while keeping Neri's old label in front.
        foreach(float y in new[]{.915f,1.745f})
        {
            Vector3 Ring(float yy,float x,float z,int k)
            {var r=R(k,sides);return center+new Vector3(r.X*x,yy,r.Z*z);}
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;float lo=y-.03f,hi=y+.03f;
                var tag=new Vector2(1,y<1?0:1);
                f.Quad(Ring(lo,.275f,.255f,k),Ring(lo,.275f,.255f,j),Ring(hi,.275f,.255f,j),Ring(hi,.275f,.255f,k),
                    R(k,sides)+R(j,sides),Colors.White,tag);
                f.Quad(Ring(lo,.20f,.18f,k),Ring(lo,.20f,.18f,j),Ring(hi,.20f,.18f,j),Ring(hi,.20f,.18f,k),
                    -R(k,sides)-R(j,sides),Colors.White,tag);
                foreach(float q in new[]{lo,hi})f.Quad(Ring(q,.275f,.255f,k),Ring(q,.275f,.255f,j),
                    Ring(q,.20f,.18f,j),Ring(q,.20f,.18f,k),q==hi?Vector3.Up:Vector3.Down,Colors.White,tag);
            }
        }
        f.Box(new(-.98f,1.84f,0),new(.7f,.065f,.1f),Colors.White,new(2,0));
        f.Box(new(-1.16f,1.795f,0),new(.04f,.045f,.045f),Colors.White,new(2,1));
        for(int k=0;k<6;k++)
        for(int row=0;row<rows.Length-1;row++)
        {
            var r=R(k,6);var t=new Vector3(-r.Z,0,r.X)*.006f;
            var a=P(row,k,6,.003f);var b=P(row+1,k,6,.003f);
            f.Quad(a-t,a+t,b+t,b-t,r,Colors.White,new(3,k));
        }
    }
    static StandardMaterial3D Paint()=>paint??=new StandardMaterial3D{
        VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.75f};
    static MeshInstance3D Add(Node3D parent,string name,Mesh mesh,Material material,Transform3D pose,bool flat=false)
    {
        var n=new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=material,Transform=pose};
        if(flat)n.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        parent.AddChild(n);return n;
    }
    internal static void MountSign(StaticBody3D owner,int side,Transform3D pose)=>
        Add(owner,side<0?"PlatformStationSignWest":"PlatformStationSignEast",sign??=Sign(),Paint(),pose);
    internal static void MountReader(Node3D owner)=>Add(owner,"PlatformTicketReader",reader??=Reader(),Paint(),Transform3D.Identity);
    internal static void MountPrints(Node3D owner,Material wet,params Vector3[] points)=>
        Add(owner,"PlatformWetSoles",prints??=Prints(points),wet,Transform3D.Identity,true);
    internal static void MountLantern(Node3D owner,Material paper,Material ink)
    {
        if(lamp==null||frame==null)
        {
            using var b=new Builder();using var f=new Builder();Lantern(b,f);
            lamp=b.Bake();frame=f.Bake();
        }
        Add(owner,"PlatformPaperLantern",lamp,paper,Transform3D.Identity);
        Add(owner,"PlatformLanternRibs",frame,ink,Transform3D.Identity);
    }
}

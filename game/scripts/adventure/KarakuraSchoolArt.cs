using Godot;
namespace Adventure;

// Original architecture of the actual Karakura High School. The old
// solid body, facade glass submissions, roof, outdoor stair and landing
// remain unchanged. Only these two static surfaces replace old trim.
internal static class KarakuraSchoolArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-karakura-school");
    static ArrayMesh? classroom,clockEntry;
    static readonly Color Tile=new("354761"), Rail=new("334355"), Ink=new("242338"),
        Stone=new("b8b3ad"), Plaster=new("e1d8c3"), Sash=new("dfe7df"),
        Terra=new("ca8f72"), Door=new("345064"), Bronze=new("82786c"), Ivory=new("fff6dc");
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Builder()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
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
        internal void Box(Vector3 p,Vector3 size,Color col,Vector2 tag,Basis? rotation=null)
        {
            var e=size*.5f;var basis=rotation??Basis.Identity;
            Vector3 P(int x,int y,int z)=>p+basis*(e*new Vector3(x,y,z));
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,-basis.Z,col,tag);Quad(f,g,h,i,basis.Z,col,tag);
            Quad(a,f,i,d,-basis.X,col.Darkened(.09f),tag);Quad(b,g,h,c,basis.X,col.Darkened(.09f),tag);
            Quad(d,c,h,i,basis.Y,col.Lightened(.07f),tag);Quad(a,b,g,f,-basis.Y,col.Darkened(.18f),tag);
        }
        internal void Panel(float x,float y,float w,float h,float z,Color col,Vector2 tag)
        {
            Vector3 P(int s,int r)=>new(x+s*w*.5f,y+r*h*.5f,z);
            Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Back,col,tag);
        }
        internal void Bay(float x,float y,int side,int id)
        {
            // Existing glass face is exactly z +/-8.62m. The chamfered
            // jamb rises ahead of it, creating genuine occluded reveal
            // depth without shifting or replacing any of the 92 panes.
            var tag=new Vector2(1,id);
            Vector3[] Ring(float w,float h,float z)=>[
                new(x-w*.5f,y-h*.5f,side*z),new(x+w*.5f,y-h*.5f,side*z),
                new(x+w*.5f,y+h*.5f,side*z),new(x-w*.5f,y+h*.5f,side*z)];
            var a=Ring(1.64f,1.85f,8.57f);var b=Ring(1.64f,1.85f,8.79f);
            var c=Ring(1.43f,1.64f,8.79f);var d=Ring(1.43f,1.64f,8.625f);
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                var n=i switch {0=>Vector3.Down,1=>Vector3.Right,2=>Vector3.Up,_=>Vector3.Left};
                Quad(a[i],a[j],b[j],b[i],n,Rail.Darkened(.17f),tag);
                Quad(b[i],b[j],c[j],c[i],Vector3.Back*side,i==0?Bronze:Rail,tag);
                Quad(c[i],c[j],d[j],d[i],-n,i==0?Stone.Darkened(.16f):Ink,tag);
            }
            // A real slender metal transom at the original shared belt
            // height. All panes keep their old shader-controlled rooms.
            Box(new(x,y+.37f,side*8.735f),new(1.43f,.045f,.075f),Bronze,new(2,id));
        }
        internal void Clock()
        {
            // Exact old center, overall diameter and face depth. Longer,
            // finer circumferential silhouette with a true recessed dial;
            // old hand endpoints retained, not a new game clock.
            const int sides=48;
            (float R,float Z)[] rings=[(1.715f,8.90f),(1.715f,9.10f),(1.67f,9.19f),(1.59f,9.19f),(1.56f,9.165f)];
            Vector3 P(int row,int k)
            {
                float angle=k*Mathf.Tau/sides;var r=rings[row];
                return new(r.R*Mathf.Sin(angle),10+r.R*Mathf.Cos(angle),r.Z);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                var normal=row<2?(a+b)*.5f-new Vector3(0,10,a.Z):Vector3.Back;
                Quad(a,b,c,d,normal,row==2?Bronze:row==3?Ink:Rail,new(5,row));
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(new(0,10,8.90f),P(0,k),P(0,j),Vector3.Forward,Ink,new(5,4));
                Tri(new(0,10,9.165f),P(4,k),P(4,j),Vector3.Back,Ivory,new(5,5));
            }
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.Tau/12;
                var dir=new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                var p=new Vector3(0,10,9.185f)+dir*1.36f;
                Box(p,new(i%3==0?.085f:.048f,.21f,.035f),Ink,new(6,i),
                    new Basis(Vector3.Back,-angle));
            }
            // Actual old clock hands, not an invented time or interaction.
            Hand(new(0,10,9.22f),new(.52f,10.59f,9.22f),.12f,new(7,0));
            Hand(new(0,10,9.22f),new(-1.02f,10.4f,9.22f),.08f,new(7,1));
            Box(new(0,10,9.245f),new(.17f,.17f,.055f),Bronze,new(7,2));
        }
        internal void Hand(Vector3 a,Vector3 b,float width,Vector2 tag)
        {
            var d=b-a;float angle=Mathf.Atan2(-d.X,d.Y);
            Box((a+b)*.5f,new(width,d.Length(),.048f),Ink,tag,new Basis(Vector3.Back,angle));
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void Classrooms(Builder m)
    {
        for(int floor=0;floor<4;floor++)
        {
            float y=1.75f+floor*3.22f;
            // Old visible volumes below the real shader panes, preserved
            // at identical centers and extents as the original box bands.
            m.Box(new(0,y,0),new(40.13f,1.94f,14.2f),Tile,new(0,floor));
            m.Box(new(0,y,0),new(39.13f,1.94f,17.12f),Tile,new(0,floor));
            m.Box(new(0,y-1.26f,0),new(40.37f,.28f,17.45f),Stone,new(0,floor));
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=-11;j<=11;j++)
                {
                    int id=floor*46+(side==1?23:0)+j+11;
                    m.Bay(j*1.69f,y,side,id);
                }
                // Continuous dimensional classroom sills and shadowed
                // spandrel on both real facades, not floating trim.
                m.Box(new(0,y-.985f,side*8.76f),new(39.72f,.23f,.52f),Plaster,new(3,floor));
                m.Box(new(0,y-1.115f,side*8.83f),new(39.72f,.075f,.40f),Stone,new(3,floor));
                m.Box(new(0,y+1.04f,side*8.70f),new(39.72f,.14f,.37f),Stone,new(3,floor));
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            // A hierarchy of three-window classroom bays, and heavier
            // original-width corner returns. Old glazing remains visible.
            for(int j=-9;j<=9;j+=3)
            {
                float x=(j+.5f)*1.69f;
                m.Box(new(x,6.55f,side*8.73f),new(.155f,12.55f,.31f),Stone,new(4,side*12+j));
            }
            foreach(int end in new[]{-1,1})
                m.Box(new(end*19.68f,6.55f,side*8.63f),new(.62f,12.65f,.36f),Plaster,new(4,end*24+side));
        }
        m.Box(new(0,12.79f,0),new(40.57f,.42f,17.6f),Rail,new(4,0));
        m.Box(new(0,12.95f,0),new(40.63f,.09f,17.66f),Stone,new(4,1));
    }
    static void Entry(Builder m)
    {
        // Actual original clock strip and five closed entrance glass
        // panels. Ceramic and concrete values shape the approach instead
        // of inventing a walkable interior in the solid school body.
        m.Box(new(0,6.45f,8.76f),new(5.88f,12.9f,.26f),Terra,new(8,0));
        for(int col=0;col<12;col++)
        for(int row=0;row<26;row++)
        {
            float x=-2.695f+col*.49f,y=.25f+row*.49f;
            int v=(col*13+row*7+col*row*3)%9;
            var tint=Terra.Lerp(Plaster,(v%3)*.022f).Darkened(v*.009f);
            m.Panel(x,y,.483f,.483f,8.902f,tint,new(9,col));
        }
        foreach(int s in new[]{-1,1})
        {
            m.Box(new(s*2.90f,6.45f,8.87f),new(.12f,12.9f,.24f),Stone,new(10,s));
            m.Box(new(s*2.67f,1.55f,9.10f),new(.37f,3.10f,.58f),Terra.Darkened(.18f),new(10,s));
            m.Box(new(s*2.67f,.18f,9.10f),new(.42f,.36f,.61f),Stone,new(10,s*2));
        }
        m.Box(new(0,1.4f,9.01f),new(4.82f,2.8f,.28f),Ink,new(11,0));
        for(int i=-2;i<=2;i++)
        {
            float x=i*.9f;var tag=new Vector2(11,i+3);
            m.Box(new(x,1.49f,9.21f),new(.81f,2.41f,.11f),Door.Lightened(Mathf.Abs(i)*.04f),tag);
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(x+s*.4f,1.49f,9.286f),new(.043f,2.43f,.045f),Bronze,tag);
                m.Box(new(x,1.49f+s*1.20f,9.286f),new(.82f,.05f,.045f),Bronze,tag);
            }
            m.Box(new(x,1.13f,9.30f),new(.81f,.075f,.047f),Rail,tag);
            if(i is -1 or 1)m.Box(new(x-i*.29f,1.4f,9.32f),new(.036f,.38f,.066f),Stone,tag);
        }
        // Same old canopy width/depth/height, faceted edge and dark soffit
        // make a closed vestibule read strongly without new lighting.
        m.Box(new(0,3.16f,9.52f),new(7,.35f,1.91f),Rail,new(12,0));
        m.Box(new(0,3.29f,10.39f),new(6.76f,.09f,.19f),Stone,new(12,1));
        m.Box(new(0,3.005f,9.56f),new(6.76f,.04f,1.75f),Ink,new(12,2));
        m.Box(new(0,2.95f,8.99f),new(5.45f,.11f,.23f),Stone,new(12,3));
        m.Clock();
    }
    internal static void Mount(Node owner,Transform3D pose,Material existingWall)
    {
        if(classroom==null||clockEntry==null)
        {
            using var a=new Builder();using var b=new Builder();
            Classrooms(a);Entry(b);classroom=a.Bake();clockEntry=b.Bake();
        }
        owner.AddChild(new MeshInstance3D{Name="KarakuraSchoolClassroom",Mesh=classroom,MaterialOverride=existingWall,Transform=pose});
        owner.AddChild(new MeshInstance3D{Name="KarakuraSchoolClockEntry",Mesh=clockEntry,MaterialOverride=existingWall,Transform=pose});
    }
}

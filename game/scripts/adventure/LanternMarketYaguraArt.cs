using Godot;
namespace Adventure;

// Original Japanese summer-festival yagura, the visual end of the existing
// lantern avenue. The actual old taiko stamp, Hollow trail, posts/roof/deck
// solid shapes, rear ramp and all lantern lights remain unchanged.
internal static class LanternMarketYaguraArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("lantern-market-yagura");
    static ArrayMesh? art;
    static StandardMaterial3D? paint;
    static readonly Color Ink=new("242338"), Tile=new("354761"), Ridge=new("526477"),
        Vermilion=new("b94135"), Red=new("c63436"), Rice=new("f6e8cd"),
        Wood=new("6a3930"), Brass=new("c99758"), Hide=new("ffdeab"), Barrel=new("a33923");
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
            Quad(a,f,i,d,Vector3.Left,col.Darkened(.12f),tag);Quad(b,g,h,c,Vector3.Right,col.Darkened(.12f),tag);
            Quad(d,c,h,i,Vector3.Up,col.Lightened(.07f),tag);Quad(a,b,g,f,Vector3.Down,col.Darkened(.20f),tag);
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void Roof(Builder b)
    {
        // Continuous gently upturned hipped ceramic roof within the old
        // 9.47m plates / 8.055m apex; the existing solid beam at y5.82
        // and 4 original support posts are not replaced.
        (float Y,float W,float C,float Flare)[] rows=[
            (5.97f,4.735f,.20f,.15f),(6.13f,4.735f,.22f,.19f),
            (6.38f,4.42f,.23f,.16f),(6.78f,3.57f,.18f,.12f),
            (7.19f,2.62f,.16f,.08f),(7.53f,1.74f,.14f,.04f),
            (7.83f,.91f,.08f,.02f),(8.055f,.23f,.06f,0)];
        Vector3 P(int r,int k)
        {
            var a=rows[r];float w=a.W,c=a.C;
            Vector2[] q=[new(-w+c,-w),new(0,-w),new(w-c,-w),new(w,-w+c),new(w,0),new(w,w-c),
                new(w-c,w),new(0,w),new(-w+c,w),new(-w,w-c),new(-w,0),new(-w,-w+c)];
            var p=q[k];
            return new(p.X,a.Y+(k%3==1?0:a.Flare),-14+p.Y);
        }
        for(int r=0;r<rows.Length-1;r++)
        for(int k=0;k<12;k++)
        {
            int j=(k+1)%12;
            var a=P(r,k);var c=P(r,j);var d=P(r+1,j);var e=P(r+1,k);
            var normal=(a+c+d+e)*.25f-new Vector3(0,rows[r].Y-.65f,-14);
            b.Quad(a,c,d,e,normal,r==0?Ink:k%3==0?Tile.Darkened(.15f):Tile,new(0,r));
        }
        for(int k=0;k<12;k++)
        {
            int j=(k+1)%12;
            b.Tri(new(0,rows[0].Y,-14),P(0,k),P(0,j),Vector3.Down,Wood,new(0,0));
            b.Tri(new(0,rows[^1].Y,-14),P(rows.Length-1,k),P(rows.Length-1,j),Vector3.Up,Ridge,new(0,7));
        }
        // Tapered tile ridges attached to the actual curved faces, not
        // stacked boxes. Fitted face strips follow the same roof surface.
        Vector3 Face(int row,int face,float t)
        {
            int center=face*3+1;
            var a=P(row,center);var p=P(row,center+(t<0?-1:1));
            return a.Lerp(p,Mathf.Abs(t))+Vector3.Up*.02f;
        }
        for(int face=0;face<4;face++)for(int col=-4;col<=4;col++)
        for(int row=1;row<6;row++)
        {
            float t=col*.19f,w=.017f;
            var a=Face(row,face,t-w);var c=Face(row,face,t+w);
            var d=Face(row+1,face,t+w);var e=Face(row+1,face,t-w);
            b.Quad(a,c,d,e,Vector3.Up,col%2==0?Ridge:Ridge.Darkened(.16f),new(1,face*9+col+4));
        }
        // Four timber groups just below the existing solid beam. No new
        // obstacle across the original center approach or stage landing.
        int id=0;
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
        {
            var at=new Vector3(x*3.6f,5.57f,-14+z*3.6f);
            b.Box(at,new(.72f,.21f,.72f),Wood,new(2,id));
            b.Box(at+Vector3.Up*.18f,new(1.13f,.15f,.94f),Vermilion,new(2,id++));
        }
    }
    static void Curtains(Builder b)
    {
        // Four outer stage skirt faces within the existing 8.15m skirt,
        // with an actual visible rear opening where the original ramp rises.
        for(int side=0;side<4;side++)
        {
            var n=side switch{0=>Vector3.Back,1=>Vector3.Forward,2=>Vector3.Right,_=>Vector3.Left};
            var across=new Vector3(n.Z,0,-n.X);
            for(int i=-6;i<=6;i++)
            {
                if(side==1&&Math.Abs(i)<=2)continue;
                Color col=i%2==0?Red:Rice;
                var at=new Vector3(0,0,-14)+n*4.04f+across*(i*.61f);
                Vector3 P(int k,bool upper)
                {
                    float[] x=[-.305f,-.102f,.102f,.305f];float[] fold=[0,.033f,0,.032f];
                    return at+across*x[k]+n*fold[k]+Vector3.Up*(upper?1.32f:.08f);
                }
                for(int k=0;k<3;k++)
                    b.Quad(P(k,false),P(k+1,false),P(k+1,true),P(k,true),n,
                        k==1?col.Darkened(.13f):col,new(3,side*13+i+6));
            }
        }
    }
    static void Taiko(Builder b)
    {
        const int n=24;
        var center=new Vector3(0,3,-14);
        // Exact former barrel maximum diameter, curved stave silhouette,
        // ink hoop and taut hide heads. Existing solid 2.14x2.8x2.12m
        // drum collider/old stand are unchanged.
        (float Z,float R,Color C)[] rows=[
            (-1.08f,1.09f,Hide),(-1.03f,1.22f,Ink),(-.92f,1.22f,Ink),(-.76f,1.11f,Barrel),
            (-.45f,1.13f,Barrel),(0,1.16f,Barrel),(.45f,1.13f,Barrel),(.76f,1.11f,Barrel),
            (.92f,1.22f,Ink),(1.03f,1.22f,Ink),(1.08f,1.09f,Hide)];
        Vector3 R(int k,int sides)=>new(Mathf.Cos(k*Mathf.Tau/sides),Mathf.Sin(k*Mathf.Tau/sides),0);
        Vector3 P(int row,int k)=>center+Vector3.Back*rows[row].Z+R(k,n)*rows[row].R;
        for(int row=0;row<rows.Length-1;row++)
        for(int k=0;k<n;k++)
        {
            int j=(k+1)%n;
            var col=rows[row].C==Barrel?Barrel.Darkened(.11f*(k%4)/3):rows[row].C;
            b.Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),R(k,n)+R(j,n),col,new(4,row));
        }
        for(int k=0;k<n;k++)
        {
            int j=(k+1)%n;
            b.Tri(center+Vector3.Forward*1.08f,P(0,k),P(0,j),Vector3.Forward,Hide,new(5,0));
            b.Tri(center+Vector3.Back*1.08f,P(rows.Length-1,k),P(rows.Length-1,j),Vector3.Back,Hide,new(5,1));
        }
        int id=0;
        foreach(int s in new[]{-1,1})for(int k=0;k<16;k++)
        {
            Vector3 axis=Vector3.Back*s;
            var at=center+axis*1.08f+R(k,16)*.97f;
            Vector3 Tip(float depth,float r,int i)=>at+axis*depth+R(i,6)*r;
            for(int i=0;i<6;i++)
            {
                int j=(i+1)%6;
                b.Quad(Tip(0,.055f,i),Tip(0,.055f,j),Tip(.025f,.053f,j),Tip(.025f,.053f,i),
                    R(i,6)+R(j,6),Wood,new(6,id));
                b.Tri(Tip(.025f,.053f,i),Tip(.025f,.053f,j),at+axis*.05f,axis,Brass,new(6,id));
            }
            id++;
        }
    }
    internal static void Mount(StaticBody3D owner,Transform3D pose)
    {
        if(art==null)
        {
            using var b=new Builder();Roof(b);Curtains(b);Taiko(b);art=b.Bake();
        }
        paint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.82f};
        owner.AddChild(new MeshInstance3D{Name="LanternMarketYagura",Mesh=art,MaterialOverride=paint,Transform=pose});
    }
}

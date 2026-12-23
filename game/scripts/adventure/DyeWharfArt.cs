using Godot;
namespace Adventure;

// Game-original artisan yard for the existing Rukongai watch-cloth story.
// Only visuals: the old four rack post/eight vat physical shapes and all
// cloth wind, dyes, guide and proof/menu remain with their existing owners.
internal static class DyeWharfArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("rukongai-watch-weave");
    static ArrayMesh? yard;
    static StandardMaterial3D? paint;
    static readonly Color Cedar=new("70452f"), Edge=new("a47748"), Ash=new("392d29"),
        Iron=new("272b2d"), Brass=new("b08149"), Inner=new("392d28");
    static readonly string[] Dye=["235b90","c24343","26857a","e8a24e","5c4789","a13866","397385"];
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Builder()=>t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Beam(Vector3 a,Vector3 b,float wide,float deep,Color col,Vector2 tag)
        {
            var axis=(b-a).Normalized();var u=axis.Cross(Mathf.Abs(axis.Y)>.95f?Vector3.Back:Vector3.Up).Normalized()*deep*.5f;
            var v=axis.Cross(u).Normalized()*wide*.5f;
            Vector3[] q=[-u-v,u-v,u+v,-u+v];
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Quad(a+q[k],a+q[j],b+q[j],b+q[k],q[k]+q[j],k==1?col.Lightened(.13f):col,tag);
            }
            Quad(a+q[0],a+q[1],a+q[2],a+q[3],-axis,col.Darkened(.16f),tag);
            Quad(b+q[0],b+q[1],b+q[2],b+q[3],axis,col.Lightened(.08f),tag);
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static void Rack(Builder b)
    {
        // One continuous chamfered loom beam, within the old top span
        // +/-20.22 and original y7.345..7.785. Existing cloth hooks stay.
        Vector2[] yz=[new(7.345f,-.09f),new(7.345f,.09f),new(7.40f,.12f),new(7.63f,.12f),
            new(7.68f,.215f),new(7.785f,.165f),new(7.785f,-.165f),new(7.68f,-.215f),
            new(7.63f,-.12f),new(7.40f,-.12f)];
        Vector3 P(float x,int k)=>new(x,yz[k].X,-8.45f+yz[k].Y);
        for(int k=0;k<yz.Length;k++)
        {
            int j=(k+1)%yz.Length;
            var outward=(P(0,k)+P(0,j))*.5f-new Vector3(0,7.56f,-8.45f);
            b.Quad(P(-20.22f,k),P(20.22f,k),P(20.22f,j),P(-20.22f,j),outward,
                k is 4 or 5 or 6?Edge:k is 0 or 2 or 8?Ash:Cedar,new(0,k));
            b.Tri(new(-20.22f,7.56f,-8.45f),P(-20.22f,k),P(-20.22f,j),Vector3.Left,Edge,new(0,k));
            b.Tri(new(20.22f,7.56f,-8.45f),P(20.22f,k),P(20.22f,j),Vector3.Right,Edge,new(0,k));
        }
        int id=0;
        for(int s=-1;s<=1;s+=2)
        for(int i=0;i<2;i++)
        {
            float x=s*(6.12f+i*12.45f);
            foreach(int sign in new[]{-1,1})
                b.Beam(new(x,5.62f,-8.65f),new(x+sign*1.72f,7.46f,-8.65f),.20f,.18f,Cedar,new(1,id));
            b.Beam(new(x,7.28f,-8.65f),new(x,7.65f,-8.65f),.37f,.34f,Ash,new(1,id));
            // One fitted brass peg through the real support, not a new post.
            b.Beam(new(x,7.30f,-8.86f),new(x,7.30f,-8.44f),.095f,.11f,Brass,new(1,id));
            id++;
        }
    }
    static void Vat(Builder b,float x,float z,int row,int id)
    {
        // Existing vat radius<=1.16 m, top y1.43, solid collider stays.
        // Shaped staves, three original iron bands, genuine hollow upper
        // lip and lower dye surface. The existing stirring staff remains.
        (float Y,float R,Color C)[] rings=[
            (0,.98f,Ash),(.12f,1.04f,Cedar),(.22f,1.16f,Iron),(.33f,1.16f,Cedar),
            (.68f,1.16f,Iron),(.79f,1.16f,Cedar),(1.14f,1.16f,Iron),(1.25f,1.16f,Cedar),
            (1.35f,1.12f,Edge),(1.43f,1.14f,Edge)];
        const int sides=16;
        var center=new Vector3(x,0,z);
        Vector3 Rad(int i)=>new(Mathf.Cos(i*Mathf.Tau/sides),0,Mathf.Sin(i*Mathf.Tau/sides));
        Vector3 P(float y,float r,int k)=>center+Vector3.Up*y+Rad(k)*r;
        for(int r=0;r<rings.Length-1;r++)
        for(int k=0;k<sides;k++){
            int j=(k+1)%sides;var a=rings[r];var n=rings[r+1];
            Color col=a.C==Iron?Iron:a.C.Darkened(.16f*(k%4)/3);
            b.Quad(P(a.Y,a.R,k),P(a.Y,a.R,j),P(n.Y,n.R,j),P(n.Y,n.R,k),Rad(k)+Rad(j),col,new(2,id));
        }
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;
            b.Quad(P(1.43f,1.14f,k),P(1.43f,1.14f,j),P(1.43f,.98f,j),P(1.43f,.98f,k),
                Vector3.Up,Edge,new(3,id));
            b.Quad(P(1.43f,.98f,k),P(1.43f,.98f,j),P(1.31f,.98f,j),P(1.31f,.98f,k),
                -Rad(k)-Rad(j),Inner,new(3,id));
            b.Tri(center+Vector3.Up*1.31f,P(1.31f,.98f,k),P(1.31f,.98f,j),Vector3.Up,
                new Color(Dye[(row+2)%7]).Darkened(.10f+.03f*(k%3)),new(4,id));
            b.Tri(center,P(0,.98f,k),P(0,.98f,j),Vector3.Down,Ash,new(2,id));
        }
    }
    internal static void Mount(StaticBody3D owner,Transform3D pose)
    {
        if(yard==null)
        {
            using var b=new Builder();Rack(b);
            int id=0;for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++)
                Vat(b,s*(7.46f+2.84f*i),-4.13f,i,id++);
            yard=b.Bake();
        }
        paint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.83f};
        owner.AddChild(new MeshInstance3D{Name="RukongaiWatchWeaveYard",Transform=pose,Mesh=yard,MaterialOverride=paint});
    }
}

using Godot;
namespace Adventure;

// Original dimensional receiver dishes for the real Hilltop transmitter.
// Preserves the physical tower, service roof and existing rotating owner.
internal static class HillRelayDishArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("hill-relay-dish");
    static ArrayMesh? structure,signal;
    static StandardMaterial3D? metal;
    internal static readonly Color Dormant=new("40515d"),Restored=new("8cf5d1");
    static readonly Color Slate=new("354653"), Zinc=new("c2c9c8"), White=new("efe8d6"),
        Shade=new("74838d"), Red=new("bb4d38"), Brass=new("be935b");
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
        internal void Beam(Vector3 a,Vector3 b,float width,float depth,Color col,Vector2 tag)
        {
            var axis=(b-a).Normalized();
            var u=axis.Cross(Mathf.Abs(axis.Y)>.95f?Vector3.Back:Vector3.Up).Normalized()*depth*.5f;
            var v=axis.Cross(u).Normalized()*width*.5f;
            Vector3[] q=[-u-v,u-v,u+v,-u+v];
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Quad(a+q[k],a+q[j],b+q[j],b+q[k],q[k]+q[j],k==1?col.Lightened(.10f):col,tag);
            }
            Quad(a+q[0],a+q[1],a+q[2],a+q[3],-axis,col,tag);
            Quad(b+q[0],b+q[1],b+q[2],b+q[3],axis,col,tag);
        }
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static Vector3 Radial(int k,int sides)=>new(0,Mathf.Cos(k*Mathf.Tau/sides),Mathf.Sin(k*Mathf.Tau/sides));
    static void Receiver(Builder b,Builder feed,int s)
    {
        int id=s>0?1:0;
        Vector3 Axis=Vector3.Right*s;
        float Parabola(float r)=>5.54f+.54f*(r/1.24f)*(r/1.24f);
        const int sides=24;
        float[] radii=[.31f,.68f,1.01f,1.24f];
        Vector3 P(float r,int k,bool back=false)=>Axis*(Parabola(r)-(back?.075f:0))+Radial(k,sides)*r;
        // Visible dished concavity, continuous rear skin and seam. The front
        // opens out along the same 13m rotor span, rather than a flat paddle.
        foreach(bool back in new[]{false,true})
        {
            var tag=new Vector2(back?2:1,id);
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Vector3 n=back?-Axis:Axis;
                b.Tri(P(0,k,back),P(radii[0],k,back),P(radii[0],j,back),n,
                    back?Shade:Zinc,tag);
                for(int r=0;r<radii.Length-1;r++)
                {
                    Color col=back?Shade.Darkened(.07f*(k%3)):r==0?Zinc:k%4==0?White.Darkened(.10f):White;
                    b.Quad(P(radii[r],k,back),P(radii[r+1],k,back),P(radii[r+1],j,back),P(radii[r],j,back),n,col,tag);
                }
            }
        }
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;
            b.Quad(P(1.24f,k),P(1.24f,j),P(1.24f,j,true),P(1.24f,k,true),
                Radial(k,sides)+Radial(j,sides),k%6==0?Red:Slate,new(3,id));
        }
        // Original painted support arm and rear reinforcement. These ribs
        // are real dimensional steel, not shader lines on a billboard.
        for(int k=0;k<8;k++)
        {
            var radial=Radial(k,8);
            b.Beam(Axis*5.39f+radial*.19f,Axis*5.94f+radial*1.19f,.054f,.077f,Slate,new(4,id));
        }
        for(int k=0;k<3;k++)
        {
            var radial=Radial(k,3);
            b.Beam(Axis*6.03f+radial*1.08f,Axis*6.36f+radial*.19f,.052f,.073f,Zinc,new(4,id));
        }
        // Sealed central feed at the true parabola focus side. Its housing
        // remains physical-looking but has no collider or interaction.
        (float X,float R,Color Tint)[] shell=[(6.19f,.18f,Slate),(6.34f,.34f,Red),(6.45f,.32f,Brass)];
        Vector3 S(int row,int k)=>Axis*shell[row].X+Radial(k,12)*shell[row].R;
        for(int k=0;k<12;k++)
        {
            int j=(k+1)%12;
            for(int r=0;r<2;r++)b.Quad(S(r,k),S(r,j),S(r+1,j),S(r+1,k),
                Radial(k,12)+Radial(j,12),shell[r].Tint,new(5,id));
            b.Tri(Axis*shell[0].X,S(0,k),S(0,j),-Axis,Slate,new(5,id));
            b.Tri(Axis*shell[2].X,S(2,k),S(2,j),Axis,Shade,new(5,id));
        }
        // Two small attached lens faces in the same rotating assembly. A
        // single shared emission material changes only after actual repair.
        const float lensX=6.461f;
        Vector3 Glass(float r,int k)=>Axis*lensX+Radial(k,16)*r;
        for(int k=0;k<16;k++)
        {
            int j=(k+1)%16;
            feed.Tri(Axis*lensX,Glass(.225f,k),Glass(.225f,j),Axis,Colors.White,new(6,id));
            feed.Quad(Glass(.265f,k),Glass(.305f,k),Glass(.305f,j),Glass(.265f,j),Axis,Colors.White,new(7,id));
        }
    }
    internal static MeshInstance3D Mount(Node3D parent,bool restored)
    {
        if(structure==null||signal==null)
        {
            using var b=new Builder();using var f=new Builder();
            b.Beam(new(-5.58f,0,0),new(5.58f,0,0),.24f,.32f,Slate,new(0,0));
            foreach(int s in new[]{-1,1})
            {
                b.Beam(new(s*5.03f,0,0),new(s*5.55f,0,0),.42f,.38f,Red,new(0,s>0?1:0));
                Receiver(b,f,s);
            }
            structure=b.Bake();signal=f.Bake();
        }
        metal??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.67f,Metallic=.17f};
        parent.AddChild(new MeshInstance3D{Name="HillRelayDishMetal",Mesh=structure,MaterialOverride=metal,
            VisibilityRangeEnd=142});
        var feed=new MeshInstance3D{Name="HillRelaySignalFeed",Mesh=signal,VisibilityRangeEnd=142,
            MaterialOverride=new StandardMaterial3D{Roughness=.42f},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(feed);SetSignal(feed,restored);return feed;
    }
    internal static void SetSignal(MeshInstance3D feed,bool restored)
    {
        var m=(StandardMaterial3D)feed.MaterialOverride!;
        m.AlbedoColor=restored?Restored:Dormant;
        m.EmissionEnabled=restored;
        m.Emission=Restored;m.EmissionEnergyMultiplier=.82f;
    }
}

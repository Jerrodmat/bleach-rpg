using Godot;

namespace Adventure;

// Original civil-engineering art for the one story/map-pin crossing.
// Render only. The actual slab, foundations, rails and bank physics remain
// the literal WorldArt colliders; neighboring bridges are not affected.
internal static class RiverBridgeArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-karakura-bridge");
    static ArrayMesh? bridge,markings;
    static StandardMaterial3D? paint;
    static readonly Color Red=new("a93831"), RedLip=new("d86649"), RedShadow=new("6a282b"),
        Cream=new("d9ccc0"), Concrete=new("aaa6a0"), Charcoal=new("293944"),
        Brass=new("ba9666"), White=new("e8ddc7"), Lane=new("d5b76c");

    sealed class MeshBuilder:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal MeshBuilder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,Vector2 tag)
        {Tri(a,b,c,outward,tint,tag);Tri(a,c,d,outward,tint,tag);}
        internal void Box(Vector3 p,Vector3 size,Color tint,Vector2 tag,Basis? turn=null)
        {
            var e=size*.5f;var basis=turn??Basis.Identity;
            Vector3 P(int x,int y,int z)=>p+basis*(e*new Vector3(x,y,z));
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,-basis.Z,tint,tag);Quad(f,g,h,i,basis.Z,tint,tag);
            Quad(a,f,i,d,-basis.X,tint.Darkened(.12f),tag);Quad(b,g,h,c,basis.X,tint.Darkened(.12f),tag);
            Quad(d,c,h,i,basis.Y,tint.Lightened(.11f),tag);Quad(a,b,g,f,-basis.Y,tint.Darkened(.2f),tag);
        }
        internal void Bar(Vector3 a,Vector3 b,float thickness,float depth,Color tint,Vector2 tag)
        {
            var dir=(b-a).Normalized();var up=Vector3.Back.Cross(dir).Normalized();
            Box((a+b)*.5f,new(a.DistanceTo(b),thickness,depth),tint,tag,new Basis(dir,up,Vector3.Back));
        }
        // Tapered contiguous eight-sided concrete or lamp rings, closed at both
        // ends. Small corner cuts carry real highlights instead of flat blocks.
        internal void Chamfer(float x,float z,(float Y,float W,float D,Color C)[] rings,float bevel,Vector2 tag)
        {
            Vector3 Point(int row,int k)
            {
                var a=rings[row];float w=a.W*.5f,d=a.D*.5f,e=Mathf.Min(bevel,Mathf.Min(w,d)*.40f);
                Vector2[] p=[new(-w+e,-d),new(w-e,-d),new(w,-d+e),new(w,d-e),
                    new(w-e,d),new(-w+e,d),new(-w,d-e),new(-w,-d+e)];
                return new(x+p[k].X,a.Y,z+p[k].Y);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=Point(row,k);var b=Point(row,j);var c=Point(row+1,j);var d=Point(row+1,k);
                var outwards=(a+b+c+d)*.25f-new Vector3(x,(a.Y+b.Y+c.Y+d.Y)*.25f,z);
                Quad(a,b,c,d,outwards,rings[row].C,tag);
            }
            int last=rings.Length-1;
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Tri(new(x,rings[0].Y,z),Point(0,k),Point(0,j),Vector3.Down,rings[0].C,tag);
                Tri(new(x,rings[last].Y,z),Point(last,k),Point(last,j),Vector3.Up,rings[last].C,tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    static void Span(MeshBuilder body,int side)
    {
        float z=7.85f*side;var t=new Vector2(side,1);
        // Entire fascia stays within the original old -0.635..-0.005m box.
        body.Box(new(0,-.32f,z),new(52,.61f,.46f),RedShadow,t);
        body.Box(new(0,-.085f,z),new(52,.145f,.53f),Cream,t);
        body.Box(new(0,-.587f,z),new(52,.086f,.50f),Red,t);
        // Two real continuous chord lines with curved graduated diagonal
        // steel gussets, contained inside the old deck-side envelope.
        for(int bay=0;bay<13;bay++)
        {
            float x=-26+bay*4;
            var f=new Vector2(side,2);
            Vector3 P(float u,float y)=>new(x+u,y,z+.242f*side);
            body.Bar(P(.12f,-.53f),P(1.17f,-.28f),.076f,.032f,RedLip,f);
            body.Bar(P(1.17f,-.28f),P(2,-.215f),.076f,.032f,RedLip,f);
            body.Bar(P(2,-.215f),P(2.83f,-.28f),.076f,.032f,RedLip,f);
            body.Bar(P(2.83f,-.28f),P(3.88f,-.53f),.076f,.032f,RedLip,f);
        }
        // The existing solid rail is 1.10m high. Diagonal braces live
        // within that collidable envelope, not a new crossing obstacle.
        var rail=new Vector2(side,3);
        body.Box(new(0,1.082f,z),new(52,.12f,.155f),RedLip,rail);
        body.Box(new(0,.997f,z),new(52,.105f,.125f),Red,rail);
        body.Box(new(0,.105f,z),new(52,.135f,.135f),RedShadow,rail);
        for(int j=0;j<=13;j++)
        {
            float x=-26+j*4;
            body.Box(new(x,.57f,z),new(.11f,1.07f,.135f),Red,rail);
            body.Box(new(x,.157f,z),new(.17f,.24f,.15f),RedShadow,rail);
            body.Box(new(x,1.005f,z),new(.16f,.12f,.15f),RedShadow,rail);
        }
        for(int j=0;j<13;j++)
        {
            float x=-26+j*4;
            body.Bar(new(x+.13f,.21f,z),new(x+2,.91f,z),.082f,.102f,Red,rail);
            body.Bar(new(x+2,.91f,z),new(x+3.87f,.21f,z),.082f,.102f,Red,rail);
            body.Bar(new(x+.13f,.91f,z),new(x+2,.21f,z),.067f,.09f,RedShadow,rail);
            body.Bar(new(x+2,.21f,z),new(x+3.87f,.91f,z),.067f,.09f,RedShadow,rail);
            body.Box(new(x+2,.56f,z),new(.073f,.78f,.096f),Red,rail);
        }
        // A low vermilion enamel cartouche and three simple curved river-wave
        // emblems. No unsupported proper name or copied anime/city lettering.
        var badge=new Vector2(side,4);
        body.Box(new(0,.57f,z),new(2.28f,.60f,.148f),Charcoal,badge);
        body.Box(new(0,.57f,z+.086f*side),new(2.15f,.48f,.031f),Cream,badge);
        for(int k=-1;k<=1;k++)
        for(int j=0;j<6;j++)
        {
            Vector3 P(int i)=>new(k*.59f-.24f+i*.08f,.57f+.07f*Mathf.Sin(i*Mathf.Tau/6),z+.107f*side);
            body.Bar(P(j),P(j+1),.037f,.012f,Red,badge);
        }
        // Existing six light positions and translucent luminous box remain.
        // Posts have dimensional octagonal bases and tapered cap housing.
        for(int i=-1;i<=1;i++)
        {
            float x=i*24;var lamp=new Vector2(side,5);
            body.Chamfer(x,z,[(0,.26f,.26f,Charcoal),(.20f,.26f,.26f,Charcoal),
                (.29f,.16f,.16f,Charcoal),(3.92f,.14f,.14f,Charcoal),(4.01f,.25f,.25f,Brass)],.045f,lamp);
            body.Box(new(x,4.035f,z),new(.62f,.09f,.62f),Charcoal,lamp);
            body.Chamfer(x,z,[(4.77f,.72f,.72f,Charcoal),(4.88f,.72f,.72f,Charcoal),
                (4.91f,.54f,.54f,RedShadow)],.09f,lamp);
        }
    }

    static void Foundation(MeshBuilder body,int side)
    {
        var tag=new Vector2(side,6);
        // Entire pier remains in the original 1.6×3.3×14 physical footprint.
        body.Chamfer(side*12,0,[(-3.65f,1.6f,14,Charcoal),(-3.3f,1.6f,14,Concrete),
            (-3.02f,1.38f,13.68f,Concrete),(-1.02f,1.38f,13.68f,Cream),
            (-.76f,1.6f,14,Cream),(-.35f,1.6f,14,Concrete)],.16f,tag);
    }

    static void Road(MeshBuilder m)
    {
        void Stripe(float x,float z,float width,float depth,Color c,Vector2 tag)
        {
            Vector3 P(float a,float b)=>new(x+a*width*.5f,.013f,z+b*depth*.5f);
            m.Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Up,c,tag);
        }
        // Direct actual paint, no new collision or fictitious curb. Both
        // sidewalk guide edges and the dashed roadway center are continuous
        // with the existing pedestrian/road axes.
        for(int side=-1;side<=1;side+=2)
        {
            Stripe(0,side*5.65f,51.7f,.09f,White,new(side,7));
            Stripe(0,side*5.81f,51.7f,.037f,Lane,new(side,7));
            for(int i=-2;i<=2;i++)Stripe(i*10,side*.18f,3.22f,.10f,Lane,new(side,8));
            for(int i=-1;i<=1;i++)
            {
                Stripe(side*23.4f,i*1.22f,1.86f,.30f,White,new(side,9));
            }
        }
    }

    internal static void Mount(StaticBody3D owner,Vector3 center)
    {
        if(bridge==null||markings==null)
        {
            using var body=new MeshBuilder();using var road=new MeshBuilder();
            foreach(int s in new[]{-1,1}){Span(body,s);Foundation(body,s);}
            Road(road);bridge=body.Bake();markings=road.Bake();
        }
        paint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            Roughness=.9f,Metallic=0};
        owner.AddChild(new MeshInstance3D{Name="Karakura_RiverBridgeSculpt",Mesh=bridge,Position=center,MaterialOverride=paint});
        owner.AddChild(new MeshInstance3D{Name="Karakura_RiverBridgeRoadPaint",Mesh=markings,Position=center,MaterialOverride=paint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}

using Godot;

namespace Adventure;

// Original dimensional torii for the actual lower and upper West Shrine
// gates, not new lore or a new shrine. Canonical size 1; old local scale,
// exact four colliders, center plaques/stairs/hall/stamp stay in WorldArt.
internal static class WestShrineToriiArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("west-shrine-torii");
    static ArrayMesh? geometry;
    static StandardMaterial3D? material;
    static readonly Color Vermilion=new("c93129"),Ink=new("242338"),Gold=new("fcb34a"),
        Rope=new("dfb56d"),Paper=new("f6e8cd");

    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,Vector2 tag)
        { Tri(a,b,c,outward,tint,tag);Tri(a,c,d,outward,tint,tag); }
        internal void Post(int side)
        {
            const int n=16;float x=3.5f*side;
            (float Y,float R,Color C)[] rows=[
                (0,.42f,Ink),(.09f,.42f,Ink),(.15f,.404f,Ink),(1.16f,.404f,Ink),
                (1.16f,.435f,Gold),(1.29f,.435f,Gold),(1.29f,.38f,Vermilion),
                (6.35f,.38f,Vermilion),(6.4f,.38f,Vermilion)];
            Vector2 tag=new(1,side);
            Vector3 P(int i,int j)
            {
                var row=rows[i];float a=j*Mathf.Tau/n;
                return new(x+row.R*Mathf.Cos(a),row.Y,row.R*Mathf.Sin(a));
            }
            for(int i=0;i<rows.Length-1;i++)
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;float a=(j+.5f)*Mathf.Tau/n;
                Vector3 normal=new(Mathf.Cos(a),0,Mathf.Sin(a));
                if(rows[i].Y==rows[i+1].Y)normal=rows[i+1].R>rows[i].R?Vector3.Down:Vector3.Up;
                var c=rows[i].Y==rows[i+1].Y&&i==3?Gold:rows[i].C;
                Quad(P(i,j),P(i,k),P(i+1,k),P(i+1,j),normal,c.Darkened(j%4==2?.045f:0),tag);
            }
            int top=rows.Length-1;
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                Tri(new(x,rows[0].Y,0),P(0,j),P(0,k),Vector3.Down,Ink,tag);
                Tri(new(x,rows[top].Y,0),P(top,j),P(top,k),Vector3.Up,Vermilion,tag);
            }
        }
        // One continuously upturned roof member and an ink cap above it,
        // with a genuine eight-edge profile. Preserve old central widths,
        // heights and depths, and old curvature sample points at each i.
        static float Curve(float x)
        {
            float i=Math.Clamp((Mathf.Abs(x)-3.3f)/.52f,0,4);
            return .023f*i*i;
        }
        internal void Beam(float[] xs,float center,float height,float depth,float bevel,bool curved,Color tone,Vector2 tag)
        {
            float a=height*.5f,b=depth*.5f;Vector2[] profile=[
                new(-a+bevel,-b),new(a-bevel,-b),new(a,-b+bevel),new(a,b-bevel),
                new(a-bevel,b),new(-a+bevel,b),new(-a,b-bevel),new(-a,-b+bevel)];
            Vector3 P(int i,int j)=>new(xs[i],center+(curved?Curve(xs[i]):0)+profile[j].X,profile[j].Y);
            for(int i=0;i<xs.Length-1;i++)
            for(int j=0;j<8;j++)
            {
                int k=(j+1)%8;var p=profile[j]+profile[k];var normal=new Vector3(0,p.X,p.Y);
                var c=j switch{2=>tone.Lightened(.045f),6=>tone.Darkened(.17f),1 or 3=>tone.Lightened(.035f),_=>tone};
                Quad(P(i,j),P(i,k),P(i+1,k),P(i+1,j),normal,c,tag);
            }
            int last=xs.Length-1;
            for(int j=0;j<8;j++)
            {
                int k=(j+1)%8;
                Tri(new(xs[0],center+(curved?Curve(xs[0]):0),0),P(0,j),P(0,k),Vector3.Left,tone.Darkened(.075f),tag);
                Tri(new(xs[last],center+(curved?Curve(xs[last]):0),0),P(last,j),P(last,k),Vector3.Right,tone.Darkened(.075f),tag);
            }
        }
        // Smooth cord exactly through the old seven light rope points.
        internal void Cord()
        {
            const int rings=25,n=12;Vector2 tag=new(4,0);
            Vector3 C(int i){float x=-3+i*.25f;return new(x,4.52f+x*x*.039f,0);}
            Vector3 Tangent(int i)=>new Vector3(1,C(i).X*.078f,0).Normalized();
            Vector3 P(int i,int j)
            {
                float a=j*Mathf.Tau/n;
                var t=Tangent(i);var up=new Vector3(-t.Y,t.X,0);
                return C(i)+.06f*(up*Mathf.Cos(a)+Vector3.Back*Mathf.Sin(a));
            }
            for(int i=0;i<rings-1;i++)
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                var normal=(P(i,j)+P(i,k)-2*C(i)).Normalized();
                Quad(P(i,j),P(i,k),P(i+1,k),P(i+1,j),normal,
                    (i+j)%4==0?Rope.Darkened(.12f):Rope,tag);
            }
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                Tri(C(0),P(0,j),P(0,k),-Tangent(0),Rope,tag);
                Tri(C(rings-1),P(rings-1,j),P(rings-1,k),Tangent(rings-1),Rope,tag);
            }
        }
        internal void Fold(int i)
        {
            float h=4.52f+i*i*.039f;Vector2 tag=new(5,i);
            // Original top point and left-stepped tail. Tiny actual
            // opposing folds fit within the two old paper-box extents.
            (float Dy,float Dx,float Z)[] rows=[
                (.01f,0,.003f),(-.17f,0,-.013f),(-.34f,-.045f,.014f),
                (-.46f,-.12f,-.010f),(-.705f,-.12f,.012f)];
            Vector3 P(int r,int j)
            {
                var p=rows[r];return new(i+p.Dx+(j is 0 or 3?-.11f:.11f),h+p.Dy,p.Z+(j<2?-.006f:.006f));
            }
            for(int r=0;r<rows.Length-1;r++)
            for(int j=0;j<4;j++)
            {
                int k=(j+1)%4;var norm=j switch{0=>Vector3.Forward,1=>Vector3.Right,2=>Vector3.Back,_=>Vector3.Left};
                var col=j%2==1?Paper.Darkened(.2f):r%2==0?Paper:Paper.Darkened(.17f);
                Quad(P(r,j),P(r,k),P(r+1,k),P(r+1,j),norm,col,tag);
            }
            int last=rows.Length-1;
            for(int j=0;j<4;j++)
            {
                int k=(j+1)%4;
                Tri(new(i+rows[0].Dx,h+rows[0].Dy,rows[0].Z),P(0,j),P(0,k),Vector3.Up,Paper,tag);
                Tri(new(i+rows[last].Dx,h+rows[last].Dy,rows[last].Z),P(last,j),P(last,k),Vector3.Down,Paper,tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal static void Mount(StaticBody3D owner,Transform3D pose,bool upper)
    {
        if(geometry==null)
        {
            using var m=new Surface();
            m.Post(-1);m.Post(1);
            float[] positive=[3.125f,3.3f,3.56f,3.82f,4.08f,4.34f,4.6f,4.86f,5.12f,5.38f,5.66f];
            var roof=positive.Reverse().Select(x=>-x).Concat(new[]{0f}).Concat(positive).ToArray();
            m.Beam(roof,6.41f,.48f,.85f,.045f,true,Vermilion,new(2,0));
            m.Beam(roof,6.73f,.23f,1.07f,.033f,true,Ink,new(2,1));
            m.Beam([-4.7f,-4.6f,0,4.6f,4.7f],5.2f,.34f,.45f,.038f,false,Vermilion,new(3,0));
            m.Cord();
            foreach(int i in new[]{-3,-1,1,3})m.Fold(i);
            geometry=m.Bake();
        }
        material??=new StandardMaterial3D{
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.87f};
        owner.AddChild(new MeshInstance3D{Name=upper?"WestShrineToriiUpper":"WestShrineToriiLower",
            Transform=pose,Mesh=geometry,MaterialOverride=material});
    }
}

using Godot;

namespace Adventure;

// Original sandstone surfaces for the existing, walkable Las Noches rear
// overlooks. The actual deck boxes, ramp shapes, piers, old lamp caps and
// towers stay entirely owned by WorldArt.NochesTerrace.
internal static class NochesTerraceArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("noches-terrace-sculpt");
    readonly record struct Palette(Color Ivory,Color Ash,Color Dusk,Color Void);
    sealed record Pair(ArrayMesh Deck,ArrayMesh Steps);
    static readonly Dictionary<Palette,Pair> cache=[];
    readonly record struct Ring(float Y,float W,float D,float Chamfer,float Groove,Color Tint);

    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-11f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());
            tool.SetColor(tint.SrgbToLinear());tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,Vector2 tag)
        { Tri(a,b,c,outward,tint,tag);Tri(a,c,d,outward,tint,tag); }

        // One continuous eight-facet slab or sixteen-facet pier profile.
        // The latter includes real inward vertical rebates on both broad
        // faces. No new protrusions beyond the old visual/collider boxes.
        static Vector2[] Profile(Ring r,bool pier)
        {
            float a=r.W*.5f,b=r.D*.5f,q=r.Chamfer;
            if(!pier)return [new(-a+q,-b),new(a-q,-b),new(a,-b+q),new(a,b-q),
                new(a-q,b),new(-a+q,b),new(-a,b-q),new(-a,-b+q)];
            float g=r.Groove;
            return [new(-a+q,-b),new(-a*.38f,-b),new(-a*.30f,-b+g),new(a*.30f,-b+g),
                new(a*.38f,-b),new(a-q,-b),new(a,-b+q),new(a,b-q),
                new(a-q,b),new(a*.38f,b),new(a*.30f,b-g),new(-a*.30f,b-g),
                new(-a*.38f,b),new(-a+q,b),new(-a,b-q),new(-a,-b+q)];
        }
        internal void Stack(float x,float z,Ring[] rings,bool pier,Vector2 tag)
        {
            var corners=rings.Select(r=>Profile(r,pier)).ToArray();
            Vector3 P(int i,int k)=>new(x+corners[i][k].X,rings[i].Y,z+corners[i][k].Y);
            int count=corners[0].Length;
            for(int i=0;i<rings.Length-1;i++)
            for(int k=0;k<count;k++)
            {
                int l=(k+1)%count;
                var edge=corners[i][l]-corners[i][k];
                Vector3 n=new(edge.Y,0,-edge.X);
                if(Mathf.IsEqualApprox(rings[i].Y,rings[i+1].Y))
                    n=rings[i+1].W>rings[i].W?Vector3.Down:Vector3.Up;
                bool recess=pier&&k is 2 or 10;
                var color=rings[i].Tint.Darkened(recess && rings[i].Groove>.001f?.31f:k%2==1?.045f:0);
                Quad(P(i,k),P(i,l),P(i+1,l),P(i+1,k),n,color,tag);
            }
            int top=rings.Length-1;
            for(int k=0;k<count;k++)
            {
                int l=(k+1)%count;
                Tri(new(x,rings[0].Y,z),P(0,k),P(0,l),Vector3.Down,rings[0].Tint,tag);
                Tri(new(x,rings[top].Y,z),P(top,k),P(top,l),Vector3.Up,rings[top].Tint,tag);
            }
        }
        internal void Stair(float center,int side,Palette p)
        {
            // Same 36 half-meter treads and old top heights, each with a
            // shallow shaved front edge (no increase in the old envelope).
            // Only one connected outer shell; never render the old buried
            // box faces under each successive stone tread.
            var tag=new Vector2(3,side);
            float lo=center-4.5f,hi=center+4.5f;
            float previous=0;var profile=new List<Vector2>{new(-234,0)};
            Vector3 P(float x,float y,float z)=>new(x,y,z);
            for(int i=0;i<36;i++)
            {
                float z=-234+.5f*i,y=8*(i+.5f)/36, bevel=.018f,z1=z+.035f,z2=z+.5f;
                var tone=i%6==0?p.Ash:p.Ivory;
                Quad(P(lo,previous,z),P(hi,previous,z),P(hi,y-bevel,z),P(lo,y-bevel,z),
                    Vector3.Forward,tone.Darkened(.16f),tag);
                Quad(P(lo,y-bevel,z),P(hi,y-bevel,z),P(hi,y,z1),P(lo,y,z1),
                    new(0,1,-1),tone.Lightened(.075f),tag);
                // The thin lighter nosing and the full walking top are one
                // beveled surface, not a second coincident topper.
                Quad(P(lo,y,z1),P(hi,y,z1),P(hi,y,z2),P(lo,y,z2),Vector3.Up,tone,tag);
                profile.Add(new(z,y-bevel));profile.Add(new(z1,y));profile.Add(new(z2,y));
                previous=y;
            }
            Quad(P(lo,0,-216),P(hi,0,-216),P(hi,previous,-216),P(lo,previous,-216),Vector3.Back,p.Ivory,tag);
            Quad(P(lo,0,-234),P(hi,0,-234),P(hi,0,-216),P(lo,0,-216),Vector3.Down,p.Dusk,tag);
            // Triangulate each closed side polygon as one connected cap
            // with exactly the same boundary vertices as the tread shell.
            profile.Add(new(-216,0));var points=profile.ToArray();
            var cap=Geometry2D.TriangulatePolygon(points);
            if(cap.Length!=3*(points.Length-2))throw new InvalidOperationException("Terrace stair polygon");
            foreach(float x in new[]{lo,hi})
            for(int i=0;i<cap.Length;i+=3)
            {
                var a=points[cap[i]];var b=points[cap[i+1]];var c=points[cap[i+2]];
                Vector3 V(Vector2 q)=>new(x,q.Y,q.X);
                Tri(V(a),V(b),V(c),x<center?Vector3.Left:Vector3.Right,p.Ivory.Darkened(.09f),tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }
    internal static void Mount(StaticBody3D owner,Material plaster,string ivory,string ash,string dusk,string dark)
    {
        var p=new Palette(new(ivory),new(ash),new(dusk),new(dark));
        if(!cache.TryGetValue(p,out var pair))
        {
            using var deck=new Surface();using var stairs=new Surface();
            foreach(int s in new[]{-1,1})
            {
                // The original main deck 40x8x16 and its stone edge wash.
                // All added outlines stay within the old trim extents,
                // and the cap's actual visible top stays 8.01 m.
                deck.Stack(s*33,-208,
                [
                    new(0,39.98f,15.98f,.14f,0,p.Ash),
                    new(.22f,40,16,.14f,0,p.Ash),
                    new(.52f,40,16,.14f,0,p.Ivory),
                    new(.65f,39.88f,15.88f,.14f,0,p.Ivory.Darkened(.08f)),
                    new(6.39f,39.88f,15.88f,.14f,0,p.Ivory),
                    new(6.44f,40.2f,16.2f,.16f,0,p.Void),
                    new(6.93f,40.2f,16.2f,.16f,0,p.Void),
                    new(6.98f,40,16,.15f,0,p.Ash),
                    new(7.76f,40,16,.15f,0,p.Ivory),
                    new(7.89f,40.3f,16.26f,.14f,0,p.Ash),
                    new(7.97f,40.3f,16.26f,.14f,0,p.Ash),
                    new(8.01f,40.2f,16.16f,.14f,0,p.Ash.Lightened(.09f))
                ],false,new(1,s));
                stairs.Stair(s*26,s,p);
                for(int j=0;j<4;j++)
                {
                    float x=(17+j*10)*s,h=j*2+8,top=8+h;
                    deck.Stack(x,-202,
                    [
                        new(8,1.3f,2,.075f,0,p.Ash),
                        new(8.24f,1.27f,1.97f,.085f,0,p.Ivory),
                        new(8.48f,1.14f,1.82f,.065f,.035f,p.Ash),
                        new(8.77f,1.13f,1.81f,.063f,.105f,p.Ivory),
                        new(top-1.18f,1.12f,1.80f,.063f,.105f,p.Ivory),
                        new(top-1.0f,1.22f,1.90f,.075f,.045f,p.Ash),
                        new(top-.8f,1.29f,1.99f,.075f,0,p.Ivory),
                        new(top-.2f,1.29f,1.99f,.075f,0,p.Ivory),
                        new(top,1.22f,1.92f,.075f,0,p.Ash)
                    ],true,new(2,s*(j+1)));
                }
            }
            cache[p]=pair=new(deck.Bake(),stairs.Bake());
        }
        owner.AddChild(new MeshInstance3D{Name="NochesTerraceDeckStone",Mesh=pair.Deck,MaterialOverride=plaster});
        owner.AddChild(new MeshInstance3D{Name="NochesTerraceStairStone",Mesh=pair.Steps,MaterialOverride=plaster});
    }
}

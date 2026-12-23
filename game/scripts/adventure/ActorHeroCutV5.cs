using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Deliberate Dusk-only vertical slice, additive to and distinct from V4.
    // The selected look, animation, rig, weapon, physics and saves never move.
    internal static bool HeroCutV5Enabled=OS.GetCmdlineUserArgs().Contains("hero-cut-v5");
    readonly bool heroCutV5;
    bool SelectHeroCutV5(Look? look)=>HeroCutV5Enabled&&useSkeleton&&!heroAtelier2&&
        !beast&&race==1&&!female&&MangaEyeArtEnabled&&HeroUniformSculptEnabled&&look is {Hair:12,Outfit:7};
    static ArrayMesh? galeV5;
    readonly record struct LockKnot(Vector3 P,float W,float D);
    static Vector2[] GaleSection=[
        new(-1,0),new(-.90f,.15f),new(-.67f,.40f),new(-.33f,.72f),new(.04f,1),
        new(.32f,.74f),new(.61f,.39f),new(.84f,.15f),new(1,0),new(.76f,-.43f),
        new(.30f,-.60f),new(-.27f,-.61f),new(-.66f,-.48f),new(-.89f,-.24f)];

    // The previous seven flat cross sections were the most visible jagged
    // shelf in actual native portrait review. Keep their intentional silhouette
    // and replace 4-point linear wedges with 14-point curved tapering lofts,
    // welded indexed rings and smooth outward normals. UV is strand space.
    static Mesh SculptGaleV5()
    {
        if(galeV5!=null&&GodotObject.IsInstanceValid(galeV5))return galeV5;
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var indices=new List<int>();
        void Lock(Vector3 outward,params LockKnot[] guide)
        {
            LockKnot G(int k)=>guide[Mathf.Clamp(k,0,guide.Length-1)];
            LockKnot Sample(float f){
                f=Mathf.Clamp(f,0,guide.Length-1);int i=Math.Min((int)f,guide.Length-2);float t=f-i;
                var a=G(i-1);var b=G(i);var c=G(i+1);var d=G(i+2);
                float S(float p,float q,float r,float s)=>q+.5f*t*(r-p+t*(2*p-5*q+4*r-s+t*(3*q-3*r+s-p)));
                var p=new Vector3(S(a.P.X,b.P.X,c.P.X,d.P.X),S(a.P.Y,b.P.Y,c.P.Y,d.P.Y),S(a.P.Z,b.P.Z,c.P.Z,d.P.Z));
                return new(p+new Vector3(0,0,.004f),Mathf.Max(0,S(a.W,b.W,c.W,d.W))*.67f,
                    Mathf.Max(0,S(a.D,b.D,c.D,d.D))*.60f);
            }
            int rings=(guide.Length-1)*5+1, sides=GaleSection.Length;
            int first=vertices.Count;
            // Generate every non-terminal ring and the terminal point. The
            // near root cap is buried within the existing crown.
            for(int i=0;i<rings-1;i++){
                float t=(float)i/(rings-1),f=t*(guide.Length-1);
                var p=Sample(f);var along=(Sample(f+.06f).P-Sample(f-.06f).P).Normalized();
                var across=along.Cross(outward).Normalized();var up=across.Cross(along).Normalized();
                for(int j=0;j<sides;j++){
                    var q=GaleSection[j];
                    var prev=GaleSection[(j+sides-1)%sides];var next=GaleSection[(j+1)%sides];
                    var edge=next-prev;
                    // Cross-section tangent normal includes unequal width/depth.
                    var n=(across*(edge.Y*Mathf.Max(.0005f,p.D))-up*(edge.X*Mathf.Max(.0005f,p.W))).Normalized();
                    var v=across*(q.X*Mathf.Max(.0005f,p.W))+up*(q.Y*Mathf.Max(.0005f,p.D));
                    if(n.Dot(v)<0)n=-n;
                    vertices.Add(p.P+v);normals.Add(n);uv.Add(new((q.X+1)*.5f,t));
                }
            }
            int tip=vertices.Count;var tipPoint=Sample(guide.Length-1f).P;
            vertices.Add(tipPoint);normals.Add((tipPoint-Sample(guide.Length-1.06f).P).Normalized());uv.Add(new(.5f,1));
            int root=vertices.Count;vertices.Add(Sample(0).P);
            normals.Add((Sample(0).P-Sample(.06f).P).Normalized());uv.Add(new(.5f,0));
            void Tri(int a,int b,int c){
                var cross=(vertices[b]-vertices[a]).Cross(vertices[c]-vertices[a]);
                if(cross.LengthSquared()<=1e-14f)return;
                var n=normals[a]+normals[b]+normals[c];
                // Godot faces are clockwise viewed from the exterior.
                if(cross.Dot(n)>0)(b,c)=(c,b);
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            for(int j=0;j<sides;j++){
                int k=(j+1)%sides;Tri(root,first+j,first+k);
                for(int i=1;i<rings-1;i++){
                    int a=first+(i-1)*sides,b=first+i*sides;
                    Tri(a+j,a+k,b+j);Tri(a+k,b+k,b+j);
                }
                int last=first+(rings-2)*sides;Tri(last+j,last+k,tip);
            }
        }
        var front=Vector3.Forward;var crest=new Vector3(0,.85f,.6f);
        Lock(front,new(new(-.076f,.264f,-.065f),.019f,.012f),new(new(-.105f,.215f,-.172f),.064f,.028f),
            new(new(-.152f,.086f,-.217f),.032f,.018f),new(new(-.17f,-.07f,-.192f),0,0));
        Lock(front,new(new(-.043f,.277f,-.037f),.026f,.015f),new(new(-.03f,.213f,-.215f),.072f,.032f),
            new(new(.041f,.124f,-.263f),.038f,.019f),new(new(.049f,.047f,-.237f),0,0));
        Lock(front,new(new(.021f,.286f,-.031f),.019f,.012f),new(new(.073f,.227f,-.206f),.059f,.025f),
            new(new(.135f,.154f,-.226f),.047f,.020f),new(new(.198f,.086f,-.185f),0,0));
        Lock(front,new(new(.07f,.249f,.006f),.026f,.017f),new(new(.143f,.186f,-.13f),.054f,.023f),
            new(new(.187f,.068f,-.149f),.035f,.018f),new(new(.188f,-.048f,-.14f),0,0));
        Lock(crest,new(new(-.072f,.217f,.025f),.047f,.033f),new(new(-.124f,.28f,.066f),.061f,.032f),
            new(new(-.191f,.323f,.143f),0,0));
        Lock(crest,new(new(-.006f,.229f,.071f),.059f,.04f),new(new(.016f,.3f,.092f),.06f,.034f),new(new(.058f,.356f,.22f),0,0));
        Lock(crest,new(new(.056f,.225f,.085f),.049f,.029f),new(new(.139f,.281f,.137f),.055f,.029f),
            new(new(.215f,.315f,.219f),0,0));
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return galeV5=mesh;
    }
}

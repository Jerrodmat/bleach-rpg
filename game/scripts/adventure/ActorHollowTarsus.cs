using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Original visual study, not a form, mutation, animation or save flag.
    internal static bool HollowTarsusV9Enabled=OS.GetCmdlineUserArgs().Contains("hollow-tarsus-v9");
    bool hollowTarsusV9;
    static readonly ArrayMesh?[] hollowShins=new ArrayMesh?[2],hollowFeet=new ArrayMesh?[2],
        hollowNails=new ArrayMesh?[2],hollowCarapaces=new ArrayMesh?[2];
    // All geometry stays in the existing foot/shin joint-local space. Index
    // topology, weighted normal streams and closed caps survive BindSurface.
    sealed class TarsusSculpt
    {
        readonly List<Vector3> points=[];
        readonly List<int> faces=[];
        public int Add(Vector3 p){points.Add(p);return points.Count-1;}
        public void Tri(int a,int b,int c)
        {
            if((points[c]-points[a]).Cross(points[b]-points[a]).LengthSquared()<1e-14f)
                throw new InvalidOperationException("Degenerate tarsus face");
            faces.Add(a);faces.Add(b);faces.Add(c);
        }
        public void Ring(int first,int second,int sides)
        {
            for(int i=0;i<sides;i++){
                int n=(i+1)%sides;
                Tri(first+i,second+i,first+n);Tri(first+n,second+i,second+n);
            }
        }
        public void Cap(int start,Vector2[] outline,bool top)
        {
            var ids=Geometry2D.TriangulatePolygon(outline);
            if(ids.Length!=(outline.Length-2)*3)throw new InvalidOperationException("Invalid tarsus cap polygon");
            for(int i=0;i<ids.Length;i+=3){
                int a=ids[i],b=ids[i+1],c=ids[i+2];
                // Godot front faces clockwise; a positive XZ area points UP
                // in Godot normal convention, irrespective of triangulator.
                float area=(outline[b]-outline[a]).Cross(outline[c]-outline[a]);
                if((area>0)!=top)(b,c)=(c,b);
                Tri(start+a,start+b,start+c);
            }
        }
        public ArrayMesh Bake()
        {
            var normals=new Vector3[points.Count];
            for(int k=0;k<faces.Count;k+=3){
                int a=faces[k],b=faces[k+1],c=faces[k+2];var n=(points[c]-points[a]).Cross(points[b]-points[a]);
                normals[a]+=n;normals[b]+=n;normals[c]+=n;
            }
            for(int i=0;i<normals.Length;i++)normals[i]=normals[i].Normalized();
            var data=new Godot.Collections.Array();data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=points.ToArray();data[(int)Mesh.ArrayType.Normal]=normals;
            data[(int)Mesh.ArrayType.Index]=faces.ToArray();
            var m=new ArrayMesh();m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);return m;
        }
        // Closed loft along any curved centerline. The normal frame is
        // constructed from actual adjacent sections, not rigid cylinders.
        public void Horn(Vector3[] center,Vector2[] cross,int sides=14)
        {
            int start=points.Count;
            for(int i=0;i<center.Length-1;i++){
                var axis=(center[Math.Min(i+1,center.Length-1)]-center[Math.Max(0,i-1)]).Normalized();
                // Project one stable lateral frame onto the curve. Unlike
                // cross(Up,axis) this cannot reverse at a vertical knee crest.
                var a=(Vector3.Right-axis*axis.Dot(Vector3.Right)).Normalized();
                if(a.LengthSquared()<.01f)a=(Vector3.Up-axis*axis.Dot(Vector3.Up)).Normalized();
                var b=axis.Cross(a).Normalized();
                for(int j=0;j<sides;j++){
                    float t=Mathf.Tau*j/sides;
                    Add(center[i]+a*(cross[i].X*Mathf.Cos(t))+b*(cross[i].Y*Mathf.Sin(t)));
                }
                if(i>0)Ring(start+(i-1)*sides,start+i*sides,sides);
            }
            int cap=Add(center[0]);int tip=Add(center[^1]);int last=start+(center.Length-2)*sides;
            for(int j=0;j<sides;j++){
                int n=(j+1)%sides;Tri(cap,start+j,start+n);Tri(last+j,tip,last+n);
            }
        }
    }
    static Vector2[] TarsusOutline(int side) =>
    [
        // Rear pad to three deep digit separation valleys. This is one
        // connected, anatomically broad paw, not intersecting spheres.
        new(0,.100f),new(.055f,.091f),new(.082f,.057f),new(.087f,.016f),
        new(.099f,-.049f),new(.128f,-.109f),new(.145f,-.160f),
        new(.141f,-.205f),new(.124f,-.242f),new(.105f,-.255f),
        new(.086f,-.249f),new(.070f,-.203f), // right toe then interdigital valley
        new(.055f,-.242f),new(.032f,-.280f),new(0,-.284f),
        new(-.032f,-.275f),new(-.053f,-.239f),new(-.066f,-.201f),
        new(-.088f,-.247f),new(-.113f,-.261f),new(-.134f,-.245f),
        new(-.144f,-.209f),new(-.145f,-.161f),new(-.126f,-.112f),
        new(-.097f,-.049f),new(-.087f,.016f),new(-.082f,.057f),new(-.055f,.091f)
    ];
    static ArrayMesh HollowPaw(int side)
    {
        int idx=side>0?1:0;
        if(hollowFeet[idx] is {} m&&GodotObject.IsInstanceValid(m))return m;
        var b=new TarsusSculpt();var outline=TarsusOutline(side);int n=outline.Length;
        Vector2[] local(int ring)=>outline.Select(p=>{
            float z=p.Y,x=p.X;
            // Low pads retain exact -.120 sole, +.100 heel, -.284 center
            // digit tip. Widen only across X; keep ankle inside old collar.
            return ring switch{
                0=>new Vector2(x*.92f,z),
                1=>new Vector2(x,z),
                2=>new Vector2(x*.92f,z*.94f+.003f),
                3=>new Vector2(x*.63f,z*.52f+.019f),
                _=>new Vector2(x*.46f,z*.34f+.021f)};
        }).ToArray();
        for(int r=0;r<5;r++){
            var outlineR=local(r);
            for(int j=0;j<n;j++){
                var p=outlineR[j];float forward=Mathf.SmoothStep(.02f,.24f,-outline[j].Y);
                float y=r switch{0=>-.120f,1=>-.093f,2=>Mathf.Lerp(-.020f,-.057f,forward),
                    3=>Mathf.Lerp(.026f,-.018f,forward),_=>.060f};
                b.Add(new(p.X,y,p.Y));
            }
            if(r>0)b.Ring((r-1)*n,r*n,n);
        }
        b.Cap(0,local(0),false);b.Cap(4*n,local(4),true);
        return hollowFeet[idx]=b.Bake();
    }
    static ArrayMesh HollowPawNails(int side)
    {
        int idx=side>0?1:0;
        if(hollowNails[idx] is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        var b=new TarsusSculpt();
        for(int k=-1;k<=1;k++){
            float x=k*.108f,end=k==0?-.284f:k>0?-.255f:-.261f;
            float lift=k==0?.008f:0;
            b.Horn([
                new(x*.72f,-.048f,-.141f),new(x*.90f,-.029f,-.187f),
                new(x,-.041f-lift,end+.032f),new(x*.98f,-.091f,end)
            ],[new(.032f,.025f),new(.030f,.024f),new(.018f,.013f),Vector2.Zero]);
        }
        return hollowNails[idx]=b.Bake();
    }
    static ArrayMesh HollowShin(int side)
    {
        int idx=side>0?1:0;
        if(hollowShins[idx] is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        // A convex calf, narrow dry tendon, and outward knee seat. This
        // replaces the boot-shin itself, with the same old joint extents.
        return hollowShins[idx]=Profile(28,
            new(.048f,0,0),new(.037f,.092f,.098f,.006f),
            new(-.015f,.114f,.111f,.008f,.003f*side),
            new(-.084f,.116f,.100f,.020f,.009f*side),
            new(-.142f,.089f,.087f,.020f,.010f*side),
            new(-.205f,.068f,.078f,.009f,.007f*side),
            new(-.254f,.062f,.066f,.003f),new(-.293f,.067f,.067f),
            new(-.315f,.057f,.059f),new(-.315f,0,0));
    }
    static ArrayMesh HollowTarsusShell(int side)
    {
        int idx=side>0?1:0;
        if(hollowCarapaces[idx] is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        var b=new TarsusSculpt();
        // Two lateral biological shells track the anterior edge of the
        // actual shin, behind the already-authored face-on knee plates.
        // Raised ridges give the animal tarsus a knife-cut contour without
        // adding a new joint, foot height, or stage-specific overlay.
        for(int s=-1;s<=1;s+=2){
            float x=s;
            b.Horn([
                new(x*.075f,.008f,.017f),
                new(x*.103f,-.058f,-.013f),
                new(x*.106f,-.136f,-.019f),
                new(x*.073f,-.225f,.004f),
                new(x*.071f,-.282f,.032f)
            ],[new(.043f,.031f),new(.051f,.035f),new(.041f,.030f),new(.027f,.021f),Vector2.Zero]);
        }
        return hollowCarapaces[idx]=b.Bake();
    }
    void MakeHollowPaw(Node3D foot,int side,Material hide,Material bone)
    {
        Part(foot,hide,HollowPaw(side),default).Name="HollowTarsusPawV9";
        Part(foot,bone,HollowPawNails(side),default).Name="HollowTarsusNailsV9";
    }
}

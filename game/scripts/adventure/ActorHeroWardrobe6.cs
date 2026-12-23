using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // This is a visual pattern/limb art study, not a saved wardrobe field.
    // Composes the already tested V4 fit explicitly; old coats remain exact.
    internal static bool HeroWardrobe6Enabled=OS.GetCmdlineUserArgs().Contains("hero-wardrobe-v6");
    bool heroWardrobe6;
    static ShaderMaterial WardrobePaint(ShaderMaterial source,int detail)
    {
        var own=(ShaderMaterial)source.Duplicate();
        own.SetShaderParameter("hero_wardrobe_detail",detail);
        return own;
    }
    static float WardrobeBell(float x)=>Mathf.Exp(-x*x);
    // A tactile rolled overlap, cut from one cloth rather than a floating
    // border. Inner sewing edge, outer return, knot and neck seat stay pinned.
    static Vector3 WardrobeLapel(Vector3 p,float u,float t,int side)
    {
        if(u<=0||u>=1.6f)return p;
        float fit=Mathf.SmoothStep(0,.08f,t)*(1-Mathf.SmoothStep(.82f,1,t));
        float lip=WardrobeBell((u-.19f)/.14f)-.25f*WardrobeBell((u-.47f)/.075f);
        float fold=WardrobeBell((u-.74f)/.19f)-.34f*WardrobeBell((u-.96f)/.065f);
        float ridge=.011f*lip+.008f*fold;
        return p+new Vector3(side*.006f*Mathf.Sin(u/1.6f*Mathf.Pi)*fit,
            -.0028f*lip*fit,-ridge*fit);
    }
    static Vector3 WardrobeHem(Vector3 p,float fraction,int side)
    {
        // The original lowest lip is fraction zero. Fold inward, then up,
        // returning the inner face; never lower the former foot-contact plane.
        float roll=Mathf.SmoothStep(0,.64f,fraction);
        p.X=Mathf.Lerp(p.X,side*.018f,.075f*roll);
        p.Z*=1-.076f*roll;
        p.Y+=.028f*Mathf.SmoothStep(.16f,1,fraction);
        return p;
    }
    static Vector3 WardrobeCuff(Vector3 p,float u,float fraction,int side)
    {
        // Outer opening stays in the old location. Additional roll only
        // inside the broad hanging rear, clear of the actual wrist/grip.
        float rear=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.Tau)),2);
        float roll=Mathf.SmoothStep(0,.72f,fraction)*rear;
        p.X=Mathf.Lerp(p.X,side*.014f,.025f*roll);
        p.Z=Mathf.Lerp(p.Z,.102f,.032f*roll);
        p.Y+=.009f*roll;
        return p;
    }

    // Indexed sculpt shells with continuous topology and smooth native
    // normals. Reuse original joint-local attachment dimensions.
    sealed class WardrobeMesh
    {
        readonly List<Vector3> vertices=[];
        readonly List<Vector2> uv=[];
        readonly List<int> indices=[];
        public int Add(Vector3 p,Vector2 t){int i=vertices.Count;vertices.Add(p);uv.Add(t);return i;}
        public void Bridge(int[] a,int[] b,bool reverse=false)
        {
            int count=Math.Max(a.Length,b.Length);
            void Tri(int i,int j,int k){
                if(i==j||j==k||k==i||(vertices[j]-vertices[i]).Cross(vertices[k]-vertices[i]).LengthSquared()<1e-14f)return;
                if(reverse)(j,k)=(k,j);
                indices.Add(i);indices.Add(j);indices.Add(k);
            }
            for(int i=0;i<count;i++){
                int j=(i+1)%count;
                int a0=a[i%a.Length],a1=a[j%a.Length],b0=b[i%b.Length],b1=b[j%b.Length];
                Tri(a0,a1,b0);Tri(a1,b1,b0);
            }
        }
        public ArrayMesh Finish()
        {
            using var st=new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);st.SetSmoothGroup(0);
            for(int i=0;i<vertices.Count;i++){st.SetUV(uv[i]);st.AddVertex(vertices[i]);}
            foreach(int i in indices)st.AddIndex(i);
            st.GenerateNormals();return st.Commit();
        }
    }

    static ArrayMesh WardrobeHandMesh(int side,params Ring[] rings)
    {
        var m=new WardrobeMesh();int[]? last=null;
        for(int k=0;k<rings.Length;k++){
            var r=rings[k];int n=r.W<=0||r.D<=0?1:20;
            var loop=new int[n];float t=(rings[0].Y-r.Y)/Mathf.Max(.0001f,rings[0].Y-rings[^1].Y);
            for(int j=0;j<n;j++){
                float a=Mathf.Tau*j/n;
                loop[j]=m.Add(new(r.X+r.W*Mathf.Cos(a),r.Y,r.Z+r.D*Mathf.Sin(a)),
                    new(.5f+.5f*side*Mathf.Cos(a),t));
            }
            if(last!=null)m.Bridge(last,loop,true);
            last=loop;
        }
        return m.Finish();
    }

    static readonly ArrayMesh?[] tailoredPalms=new ArrayMesh?[2];
    static readonly ArrayMesh?[,] tailoredDigits=new ArrayMesh?[2,5];
    static Mesh WardrobePalm(int side)
    {
        int i=side>0?1:0;
        if(tailoredPalms[i] is {} cached&&GodotObject.IsInstanceValid(cached))return cached;
        // The wrist and cuff seat retain the original upper profile. At
        // the palm, dorsum flattens, the thumb saddle fills the inner edge,
        // and metacarpals fan slightly toward the five original knuckles.
        return tailoredPalms[i]=WardrobeHandMesh(side,
            new(.107f,.049f,.051f,.026f),new(.088f,.048f,.054f,.020f),
            new(.063f,.049f,.059f,.009f,.008f*side),
            new(.044f,.043f,.065f,.003f,.012f*side),
            new(.022f,.046f,.074f,0,.018f*side),
            new(.005f,.043f,.079f,-.001f,.024f*side),
            new(-.012f,.034f,.077f,0,.027f*side),
            new(-.026f,.026f,.071f,0,.031f*side),
            new(-.033f,.017f,.063f,0,.032f*side),new(-.038f,0,0,0,.032f*side));
    }
    static Mesh WardrobeDigit(int side,int finger,float len,float r)
    {
        int i=side>0?1:0;
        if(tailoredDigits[i,finger] is {} cached&&GodotObject.IsInstanceValid(cached))return cached;
        // The joint centres and fingertip lengths are not changed. More
        // deliberate phalange silhouettes, broad contact pads and flatter
        // dorsal tips avoid the previous round twig-like fingers.
        float w=r*(finger==4?.92f:.96f);
        return tailoredDigits[i,finger]=WardrobeHandMesh(side,
            new(.018f,0,0),new(0,w,r),new(-.14f*len,w*.91f,r*.91f),
            new(-.29f*len,w*.84f,r*.85f),new(-.42f*len,w*.95f,r*.91f),
            new(-.51f*len,w*.84f,r*.82f),new(-.65f*len,w*.78f,r*.77f),
            new(-.75f*len,w*.85f,r*.80f),new(-.86f*len,w*.75f,r*.73f),
            new(-.925f*len,w*.63f,r*.60f),new(-.975f*len,w*.40f,r*.42f),new(-len,0,0));
    }

    static readonly ArrayMesh?[] tailoredTabi=new ArrayMesh?[2],tailoredTies=new ArrayMesh?[2];
    static ArrayMesh? tailoredSole;
    static float FootHeight(float s)=>s>=0?s:-Mathf.Pow(-s,.56f);
    static int[] WardrobeFootRing(WardrobeMesh m,FootRing r,int n=32,int branch=0)
    {
        if(r.W<=0||r.H<=0)return [m.Add(new(r.X,r.Y,r.Z),new(.5f,Mathf.Clamp((.1f-r.Z)/.384f,0,1)))];
        var loop=new int[n];
        for(int i=0;i<n;i++){
            // At the divided vamp, 16 outer arc spans plus 8 inner
            // spans join each toe. The normal body uses a full even ring.
            float a=branch==0?Mathf.Tau*i/n:(branch<0?.5f*Mathf.Pi:1.5f*Mathf.Pi)+
                (i<=16?Mathf.Pi*i/16:Mathf.Pi+Mathf.Pi*(i-16)/8);
            var p=new Vector3(r.X+r.W*Mathf.Cos(a),r.Y+r.H*FootHeight(Mathf.Sin(a)),r.Z);
            loop[i]=m.Add(p,new(Mathf.Clamp(.5f+p.X/.21f,0,1),Mathf.Clamp((.1f-r.Z)/.384f,0,1)));
        }
        return loop;
    }
    static Mesh WardrobeTabi(int side)
    {
        int i=side>0?1:0;
        if(tailoredTabi[i] is {} cached&&GodotObject.IsInstanceValid(cached))return cached;
        var m=new WardrobeMesh();int[]? last=null;
        FootRing[] body=[new(.092f,0,-.035f,0,0),new(.079f,0,-.026f,.059f,.055f),
            new(.022f,0,-.023f,.079f,.077f),new(-.063f,0,-.047f,.087f,.052f),
            new(-.106f,0,-.058f,.087f,.041f),new(-.145f,0,-.071f,.084f,.032f)];
        foreach(var r in body){var loop=WardrobeFootRing(m,r);if(last!=null)m.Bridge(last,loop);last=loop;}
        var split=last!;
        // One connected vamp: both toe bridges share the same full
        // outer ring and the seven actual central seam vertices. No
        // disconnected bulb-shaped toe meshes overlap each other.
        var center=new int[7];
        for(int j=0;j<7;j++)center[j]=m.Add(new(0,Mathf.Lerp(-.103f,-.039f,(j+1)/8f),-.145f),new(.5f,.638f));
        foreach(int branch in new[]{-1,1}){
            var ring=branch<0?split.Skip(8).Take(17).Concat(center).ToArray():
                split.Skip(24).Concat(split.Take(9)).Concat(center.Reverse()).ToArray();
            bool large=branch==-side;
            FootRing[] toes=large?
                [new(-.177f,branch*.043f,-.073f,.040f,.028f),new(-.218f,branch*.046f,-.077f,.037f,.024f),
                 new(-.251f,branch*.047f,-.082f,.026f,.019f),new(-.269f,branch*.047f,-.085f,.013f,.011f),
                 new(-.276f,branch*.046f,-.085f,0,0)]:
                [new(-.177f,branch*.045f,-.073f,.039f,.027f),new(-.210f,branch*.047f,-.079f,.035f,.022f),
                 new(-.239f,branch*.049f,-.084f,.024f,.015f),new(-.251f,branch*.049f,-.085f,.010f,.009f),
                 new(-.255f,branch*.048f,-.085f,0,0)];
            foreach(var r in toes){var loop=WardrobeFootRing(m,r,24,branch);m.Bridge(ring,loop);ring=loop;}
        }
        return tailoredTabi[i]=m.Finish();
    }
    static Mesh WardrobeSole()
    {
        if(tailoredSole is {} cached&&GodotObject.IsInstanceValid(cached))return cached;
        var m=new WardrobeMesh();int[]? last=null;
        // Preserve original -0.120 sole plane and heel/toe extremes.
        // Narrower waist and a real flattened bevel read as a woven sandal.
        FootRing[] rings=[new(.100f,0,-.102f,0,0),new(.085f,0,-.102f,.067f,.014f),
            new(.027f,0,-.102f,.079f,.018f),new(-.051f,0,-.102f,.087f,.018f),
            new(-.121f,0,-.102f,.096f,.018f),new(-.180f,0,-.102f,.100f,.018f),
            new(-.233f,-.003f,-.102f,.079f,.017f),new(-.270f,-.005f,-.102f,.043f,.011f),
            new(-.284f,-.008f,-.102f,0,0)];
        foreach(var r in rings){var loop=WardrobeFootRing(m,r,24);if(last!=null)m.Bridge(last,loop);last=loop;}
        return tailoredSole=m.Finish();
    }
    static Mesh WardrobeTies(int side)
    {
        int i=side>0?1:0;
        if(tailoredTies[i] is {} cached&&GodotObject.IsInstanceValid(cached))return cached;
        var m=new WardrobeMesh();
        void Strap(Vector3[] spine,float width)
        {
            int[]? last=[m.Add(spine[0],new(.5f,0))];
            for(int k=0;k<spine.Length;k++){
                var p=spine[k];var dir=(spine[Math.Min(k+1,spine.Length-1)]-spine[Math.Max(k-1,0)]).Normalized();
                var across=dir.Cross(Vector3.Up).Normalized();
                if(across.LengthSquared()<.1f)across=Vector3.Right;
                float t=(float)k/(spine.Length-1);var ring=new int[8];
                for(int j=0;j<8;j++){
                    float a=Mathf.Tau*j/8;
                    ring[j]=m.Add(p+across*(width*Mathf.Cos(a))+Vector3.Up*(.003f*Mathf.Sin(a)),new(.5f+.5f*Mathf.Cos(a),t));
                }
                if(last!=null)m.Bridge(last,ring);last=ring;
            }
            m.Bridge(last!,[m.Add(spine[^1],new(.5f,1))]);
        }
        foreach(int sign in new[]{-1,1})Strap([new(.089f*sign,-.093f,-.048f),new(.078f*sign,-.026f,-.075f),
            new(.042f*sign,-.021f,-.111f),new(-side*.005f,-.033f,-.151f)],.0135f);
        Strap([new(-side*.005f,-.033f,-.151f),new(0,-.043f,-.187f),new(0,-.072f,-.226f),new(0,-.097f,-.257f)],.0075f);
        return tailoredTies[i]=m.Finish();
    }
}

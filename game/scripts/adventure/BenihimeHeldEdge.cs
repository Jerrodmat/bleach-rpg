using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The physical Benihime remains in the actual hand socket in Shikai
    // and Bankai. The Bankai avatar and ward have independent owners.
    // Original dimensional interpretation of a straight, slanted cutting
    // edge, curved grip and crimson tassel; no imported show/game assets.
    void BenihimeHeldEdge()
    {
        var v=new List<Vector3>();
        var c=new List<Color>();
        var ix=new List<int>();
        var black=new Color("27242b");
        var iron=new Color("41414b");
        var steel=new Color("b5bbc0");
        var silver=new Color("f7e7cd");
        var wrap=new Color("a8a49d");
        var red=new Color("ae203d");
        var crimson=new Color("e65353");
        void V(Vector3 p,Color pigment){v.Add(p);c.Add(pigment);}
        void T(int a,int b,int d){ix.Add(a);ix.Add(b);ix.Add(d);}
        void Q(int a,int b,int d,int e){T(a,b,d);T(a,d,e);}
        void Connect(int start,int rows,int sides)
        {
            for(int r=0;r<rows-1;r++)
            for(int i=0;i<sides;i++)
            {
                int a=start+r*sides+i,b=start+r*sides+(i+1)%sides;
                Q(a,b,b+sides,a+sides);
            }
            int end=start+(rows-1)*sides;
            for(int i=1;i<sides-1;i++)
            {T(start,start+i+1,start+i);T(end,end+i,end+i+1);}
        }
        // A continuous eight-sided blade with straight spine and true bevel.
        // Last row is an oblique chisel, not a curved/needle-like katana tip.
        // Its longest edge meets the existing 1.43m / +.106 trace locus.
        float[] heights=[.145f,.215f,.53f,.91f,1.22f,1.37f];
        for(int r=0;r<heights.Length;r++)
        {
            float y=heights[r],x=r==0?.015f:r==heights.Length-1?.013f:.021f;
            float width=r==0?.87f:1f;
            float H(float z)=>r==heights.Length-1?y+.073f*(z/.106f):y;
            float spine=-.070f*width,heel=-.030f*width,bevel=.057f*width,edge=.106f*width;
            V(new(0,H(spine),spine),iron);
            V(new(x,H(heel),heel),black.Lightened(.13f));
            V(new(x,H(bevel-.014f),bevel-.014f),black.Lightened(.20f));
            V(new(x*.92f,H(bevel),bevel),steel);
            V(new(0,H(edge),edge),silver);
            V(new(-x*.92f,H(bevel),bevel),steel);
            V(new(-x,H(bevel-.014f),bevel-.014f),black.Lightened(.20f));
            V(new(-x,H(heel),heel),black.Lightened(.13f));
        }
        Connect(0,heights.Length,8);

        // Narrow collar, folded grip and pommel. Ring profiles are ellipses
        // in X/Z; gently bent toward the end rather than hovering beside hand.
        void Loft((float Y,float Z,float W,float D)[] rows,Color material,int sides=8)
        {
            int n=v.Count;
            for(int r=0;r<rows.Length;r++)for(int i=0;i<sides;i++)
            {
                var row=rows[r];float a=i*Mathf.Tau/sides;
                V(new(row.W*Mathf.Cos(a),row.Y,row.Z+row.D*Mathf.Sin(a)),
                    i%4==0?material.Lightened(.17f):material);
            }
            Connect(n,rows.Length,sides);
        }
        Loft([(.105f,0,.052f,.062f),(.145f,0,.052f,.067f),(.173f,0,.033f,.059f)],iron);
        Loft([(-.32f,-.106f,.035f,.037f),(-.265f,-.075f,.046f,.046f),
            (-.16f,-.029f,.048f,.046f),(-.07f,-.007f,.049f,.047f),(.025f,0,.047f,.046f),
            (.105f,0,.045f,.045f)],black);
        Loft([(-.35f,-.129f,.027f,.03f),(-.327f,-.115f,.043f,.041f),
            (-.295f,-.098f,.043f,.041f)],iron);
        // Actual light folded binding around the diagonal/straight grip.
        // Thin continuous fitted bands, no oversized gold ornaments.
        for(int k=0;k<5;k++)
        {
            float y=.053f-k*.064f;
            float z=y<-.07f?-.007f+(y+.07f)*.35f:0;
            Loft([(y-.016f,z,.0475f,.047f),(y,z,.052f,.051f),(y+.013f,z+.003f,.0475f,.047f)],wrap);
        }
        // Thick cord knot at real pommel, then split strands. The tassel is
        // one short authored silhouette, kept local to the held weapon.
        void Bar(Vector3 a,Vector3 b,float r0,float r1,Color pigment)
        {
            var axis=(b-a).Normalized();
            var u=axis.Cross(Mathf.Abs(axis.Dot(Vector3.Back))<.95f?Vector3.Back:Vector3.Up).Normalized();
            var w=axis.Cross(u).Normalized();
            int n=v.Count;
            const int sides=6;
            for(int j=0;j<2;j++)for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.Tau/sides;
                V((j==0?a:b)+(j==0?r0:r1)*(u*Mathf.Cos(angle)+w*Mathf.Sin(angle)),
                    i%3==0?pigment.Lightened(.16f):pigment);
            }
            Connect(n,2,sides);
        }
        var knot=new Vector3(0,-.355f,-.135f);
        Bar(new(0,-.33f,-.118f),knot,.019f,.022f,red);
        Bar(knot,new(0,-.398f,-.169f),.025f,.018f,crimson);
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*.012f;
            var a=new Vector3(x*.36f,-.397f,-.169f);
            var b=new Vector3(x*.86f,-.46f-.008f*(i%2),-.187f-.008f*i);
            var d=new Vector3(x*1.25f,-.508f+.011f*Mathf.Abs(i-2),-.207f-.008f*i);
            Bar(a,b,.009f,.0085f,i%2==0?red:crimson);
            Bar(b,d,.0085f,.003f,i%2==0?red:crimson);
        }
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=v.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=c.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=ix.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        // Change() queues the previous weapon mesh before Sculpt; take
        // only our retired named mesh out of the socket now so a same-frame
        // resculpt never inherits an autogenerated duplicate owner name.
        foreach(var old in weapon.GetChildren())
            if(old.Name=="Canon_Benihime_HeldEdge"&&old.IsQueuedForDeletion())
                weapon.RemoveChild(old);
        weapon.AddChild(new MeshInstance3D{
            Name="Canon_Benihime_HeldEdge",Mesh=mesh,
            MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=48});
    }
}

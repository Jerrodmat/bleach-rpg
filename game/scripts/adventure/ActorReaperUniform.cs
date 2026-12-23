using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // A visual-only, launch-scoped A/B. This never becomes a wardrobe or network field.
    internal static bool HeroUniformSculptEnabled = !OS.GetCmdlineUserArgs().Contains("classic-shihakusho");
    bool heroUniformSculpt;

    // Original shoe volumes, joint-local. All retain the old -0.12m sole
    // plane and 0.28m forefoot so existing IK and grip do not change.
    readonly record struct FootRing(float Z,float X,float Y,float W,float H);
    static readonly ArrayMesh?[] tabiSocks=new ArrayMesh?[2], tabiTies=new ArrayMesh?[2];
    static ArrayMesh? tabiSole;
    static ArrayMesh ShoeMesh(Action<SurfaceTool> draw)
    {
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        draw(st);
        st.GenerateNormals();
        return st.Commit();
    }
    static void ShoeTri(SurfaceTool st,Vector3 a,Vector3 b,Vector3 c)
    {
        if((b-a).Cross(c-a).LengthSquared()<1e-14f)return;
        st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);
    }
    static void ShoeBody(SurfaceTool st,params FootRing[] rings)
    {
        // The nondegenerate collapsed end rings form closed fans. Smooth
        // cross sections sit above the flatter bevel of the rattan sole.
        const int sides=16;
        Vector3 Point(FootRing r,int index)
        {
            float a=Mathf.Tau*(index%sides)/sides;
            return new(r.X+r.W*Mathf.Cos(a),r.Y+r.H*Mathf.Sin(a),r.Z);
        }
        for(int n=1;n<rings.Length;n++)
        for(int i=0;i<sides;i++)
        {
            var a=Point(rings[n-1],i);var b=Point(rings[n-1],i+1);
            var c=Point(rings[n],i);var d=Point(rings[n],i+1);
            ShoeTri(st,a,b,c);ShoeTri(st,b,d,c);
        }
    }
    static ArrayMesh TabiMesh(int side)
    {
        int idx=side>0?1:0;
        if(tabiSocks[idx] is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        return tabiSocks[idx]=ShoeMesh(st=>{
            // The ankle and instep form one body. Two joined toes extend
            // from the vamp, separated by a real opening in the front.
            ShoeBody(st,new(.092f,0,-.035f,0,0),new(.079f,0,-.026f,.061f,.058f),
                new(.022f,0,-.023f,.082f,.083f),new(-.072f,0,-.045f,.094f,.056f),
                new(-.137f,0,-.064f,.093f,.043f),new(-.177f,0,-.074f,.055f,.024f),new(-.184f,0,-.078f,0,0));
            ShoeBody(st,new(-.115f,-side*.046f,-.065f,0,0),new(-.143f,-side*.047f,-.065f,.047f,.040f),
                new(-.192f,-side*.049f,-.071f,.045f,.037f),new(-.246f,-side*.048f,-.079f,.035f,.028f),
                new(-.269f,-side*.046f,-.081f,.020f,.020f),new(-.276f,-side*.046f,-.082f,0,0));
            ShoeBody(st,new(-.116f,side*.048f,-.065f,0,0),new(-.144f,side*.051f,-.066f,.044f,.039f),
                new(-.193f,side*.055f,-.072f,.042f,.034f),new(-.230f,side*.052f,-.080f,.032f,.027f),
                new(-.248f,side*.049f,-.082f,.017f,.018f),new(-.255f,side*.048f,-.083f,0,0));
        });
    }
    static ArrayMesh WarajiSole()
    {
        if(tabiSole is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        return tabiSole=ShoeMesh(st=>{
            ShoeBody(st,new(.100f,0,-.102f,0,0),new(.085f,0,-.102f,.070f,.015f),
                new(.034f,0,-.102f,.085f,.018f),new(-.092f,0,-.102f,.099f,.018f),
                new(-.180f,0,-.102f,.102f,.018f),new(-.239f,0,-.102f,.087f,.016f),
                new(-.278f,-.005f,-.102f,.041f,.010f),new(-.284f,-.010f,-.102f,0,0));
        });
    }
    static ArrayMesh WarajiTies(int side)
    {
        int idx=side>0?1:0;
        if(tabiTies[idx] is {} mesh&&GodotObject.IsInstanceValid(mesh))return mesh;
        return tabiTies[idx]=ShoeMesh(st=>{
            // The V thong follows the high instep to the gap. The flat
            // broad upper face reads as woven cloth rather than a wire.
            foreach(int across in new[]{-1,1})
            {
                Vector3[] spine=[new(.090f*across,-.080f,-.049f),new(.078f*across,-.024f,-.075f),
                    new(.042f*across,-.009f,-.111f),new(-side*.006f,-.021f,-.154f)];
                void Ribbon(Vector3[] points,float width)
                {
                    Vector3 Across(int n)=>(points[Math.Min(points.Length-1,n+1)]-
                        points[Math.Max(0,n-1)]).Cross(Vector3.Up).Normalized()*width;
                    for(int n=1;n<points.Length;n++)
                    {
                        Vector3 a=points[n-1],b=points[n],w0=Across(n-1),w1=Across(n);
                        ShoeTri(st,a-w0,b-w1,a+w0);
                        ShoeTri(st,b-w1,b+w1,a+w0);
                    }
                }
                Ribbon(spine,.013f);
            }
            // Toe post descends into the real split, not across the two toes.
            Vector3[] post=[new(-side*.006f,-.021f,-.154f),new(side*.001f,-.037f,-.190f),
                new(side*.001f,-.063f,-.234f),new(side*.001f,-.097f,-.257f)];
            for(int n=1;n<post.Length;n++){
                Vector3 a=post[n-1],b=post[n],w=Vector3.Right*.010f;
                ShoeTri(st,a-w,b-w,a+w);ShoeTri(st,b-w,b+w,a+w);
            }
        });
    }
    void ReaperTabi(Node3D foot,int side,Material linen)
    {
        Part(foot,linen,heroWardrobe6?WardrobeTabi(side):TabiMesh(side),default).Name="TabiSock";
        var solePaint=Dye(new("97764c"));var tiePaint=Dye(new("30232f"));
        if(heroWardrobe6){
            solePaint.SetShaderParameter("hero_wardrobe_detail",5);
            tiePaint.SetShaderParameter("hero_wardrobe_detail",5);
        }
        Part(foot,solePaint,heroWardrobe6?WardrobeSole():WarajiSole(),default).Name="WarajiSole";
        Part(foot,tiePaint,heroWardrobe6?WardrobeTies(side):WarajiTies(side),default).Name="WarajiTies";
    }
}

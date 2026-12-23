using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Whole-character original art study; launch scoped, no save/network
    // field. Keep the older full-atelier comparison and classic fallbacks.
    internal static bool HeroCutV4Enabled=OS.GetCmdlineUserArgs().Contains("hero-cut-v4");
    readonly bool heroCutV4;
    bool HeroWideEye=>heroPortraitV3||(heroCutV4&&!female);

    bool SelectHeroCutV4(Look? look)=>HeroCutV4Enabled&&useSkeleton&&!heroAtelier2&&
        !beast&&race==1&&MangaEyeArtEnabled&&HeroUniformSculptEnabled&&
        look is {Outfit:7 or Look.Academy};

    static readonly Dictionary<string,Mesh> HeroCutMeshes=new();

    // Original atelier mesh topology, UVs and vertex group colours are
    // retained. Shape changes are in joint space and never scale the rig.
    // The normal transport keeps the continuous painted planes on the mesh.
    static Mesh HeroCutWarp(string id,Mesh source,Func<Vector3,Vector3> fit)
    {
        if(HeroCutMeshes.TryGetValue(id,out var cached))return cached;
        if(source.GetSurfaceCount()!=1)return source;
        using var data=source.SurfaceGetArrays(0);
        var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        if(p.Length==0||n.Length!=p.Length)return source;
        const float h=.0005f;
        for(int i=0;i<p.Length;i++)
        {
            var v=p[i];var w=fit(v);
            Vector3 D(Vector3 a)=>(fit(v+a*h)-fit(v-a*h))/(2*h);
            var j=new Basis(D(Vector3.Right),D(Vector3.Up),D(Vector3.Back));
            if(Mathf.Abs(j.Determinant())>.001f)n[i]=(j.Inverse().Transposed()*n[i]).Normalized();
            p[i]=w;
        }
        data[(int)Mesh.ArrayType.Vertex]=p;
        data[(int)Mesh.ArrayType.Normal]=n;
        data[(int)Mesh.ArrayType.Tangent]=default(Variant);
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        return HeroCutMeshes[id]=mesh;
    }

    static float CutBell(float x)=>Mathf.Exp(-x*x);

    Mesh? HeroCutGarment(string id,Mesh? source)
    {
        if(!heroCutV4||source==null)return source;
        if(id is "MaleTorso" or "FemaleTorso")
            return HeroCutWarp(id+":cut4",source,p=>{
                // Broad rib/shoulder plane and distinct rear shoulder blade
                // rather than a pinched cylinder. Keep the neck, lapel sew
                // line on the central front, waist wrap and hem exact.
                float shoulder=CutBell((p.Y-.568f)/.082f);
                float ribs=CutBell((p.Y-.398f)/.115f);
                float bound=Mathf.SmoothStep(.17f,.28f,p.Y)*(1-Mathf.SmoothStep(.655f,.72f,p.Y));
                float side=Mathf.SmoothStep(.10f,.225f,Mathf.Abs(p.X));
                float front=Mathf.SmoothStep(-.15f,-.10f,p.Z);
                float back=Mathf.SmoothStep(.023f,.14f,p.Z);
                float blade=CutBell((Mathf.Abs(p.X)-.105f)/.057f)*CutBell((p.Y-.51f)/.115f);
                return new Vector3(p.X*(1+bound*side*(.13f*shoulder+.085f*ribs)),
                    p.Y,
                    p.Z*(1+bound*(.08f*shoulder+.05f*ribs)*Mathf.Max(front,side))
                       +bound*back*.017f*blade);
            });
        if(id is "MaleSleeve" or "FemaleSleeve")
            return HeroCutWarp(id+":cut4",source,p=>{
                // The union of the shoulder seam and fitted under-sleeve
                // stays seated beneath the separate draped sleeve. Taper at
                // the actual elbow and leave the original terminal cuff.
                float pad=CutBell((p.Y+.045f)/.071f)*(1-Mathf.SmoothStep(-.005f,.058f,p.Y));
                float tuck=CutBell((p.Y+.175f)/.064f);
                return new Vector3(p.X*(1+.12f*pad-.045f*tuck),p.Y,
                    p.Z*(1+.065f*pad-.035f*tuck));
            });
        return source;
    }

    Mesh HeroCutHead(Mesh source)
    {
        if(!heroCutV4)return source;
        return HeroCutWarp((female?"female":"male")+(heroCutV5?":face5":":face4"),source,p=>{
            // Stronger deliberate cheek, brow and nose planes. The width
            // cut is owned by FaceShape; this only sculpts local depth.
            // Crown, ear and eyelid anchors remain in their old x/y positions.
            float face=1-Mathf.SmoothStep(-.155f,-.09f,p.Z);
            float outside=1-Mathf.SmoothStep(.132f,.167f,Mathf.Abs(p.X));
            float cheek=CutBell((Mathf.Abs(p.X)-.105f)/.040f)*CutBell((p.Y+.058f)/.037f);
            float brow=CutBell((Mathf.Abs(p.X)-.071f)/.036f)*CutBell((p.Y-.033f)/.018f);
            float hollow=CutBell((Mathf.Abs(p.X)-.087f)/.043f)*CutBell((p.Y+.098f)/.031f);
            if(heroCutV5){
                // Orbital furrow and cheek plane stay continuous. A little
                // less brow overhang and hollow depth reduce harsh nose/eye
                // contrast while preserving the existing ink projection.
                float lid=CutBell((Mathf.Abs(p.X)-.077f)/.043f)*CutBell((p.Y-.006f)/.018f);
                return new Vector3(p.X,p.Y,p.Z-face*outside*(.007f*cheek+.003f*brow-.0018f*hollow-.0025f*lid));
            }
            return new Vector3(p.X,p.Y,p.Z-face*outside*(.010f*cheek+.005f*brow-.004f*hollow));
        });
    }

    Mesh HeroCutHair(int style,string layer,Mesh source)
    {
        if(!heroCutV4)return source;
        return HeroCutWarp("Hair"+style+":"+layer+(heroCutV5&&layer=="Glint"?":cut5":":cut4"),source,p=>{
            // Keep the actual scalp/part, facial locks, ear clips, ponytail
            // roots and ties. Crown tips sweep rearward in a stronger single
            // mass; the long lower curtain separates away from the neck.
            bool back=layer=="Back";
            bool longer=style is 2 or 3 or 6 or 11 or 13;
            float top=Mathf.SmoothStep(.205f,.34f,p.Y);
            float behind=Mathf.SmoothStep(-.10f,.04f,p.Z);
            float drop=back&&longer?Mathf.SmoothStep(.10f,.40f,-p.Y):0;
            float edge=Mathf.SmoothStep(.12f,.23f,Mathf.Abs(p.X));
            float y=p.Y-top*.037f;
            float x=p.X*(1+.085f*top+.105f*drop*edge);
            float z=p.Z+top*behind*.036f+drop*.026f;
            return new Vector3(x,y,z);
        });
    }

    // Six broad asymmetric knife facets; no trigonometric pipe-like fine
    // channels. CPU shape and shader bridge use exactly this same curve.
    static float HeroCutKnife(float phase)
    {
        float f=Mathf.PosMod(phase,Mathf.Tau)/Mathf.Tau;
        return Mathf.SmoothStep(.035f,.23f,f)*(1-Mathf.SmoothStep(.27f,.94f,f));
    }
    static float HeroCutPleatPhase(float a,float t,int side)=>6*a+.27f*Mathf.Sin(3*a)+.16f*t+.12f*side;
    static Vector2 HeroCutHakamaEase(float a,float t,int side)
    {
        float ease=Mathf.SmoothStep(.12f,.63f,t);
        return ease*new Vector2(.026f+.052f*Mathf.Max(0,side*Mathf.Cos(a)),.028f+.012f*Mathf.Abs(Mathf.Sin(a)));
    }

    void HeroCutPaint(ShaderMaterial material)
    {
        if(heroCutV4)material.SetShaderParameter("hero_cut_v4",true);
    }
}

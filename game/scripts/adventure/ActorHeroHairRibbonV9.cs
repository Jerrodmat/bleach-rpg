using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Saved Hair08 only. Three head-space layers and five tie-local tail
    // meshes are an atomic bundle. Original TieHair remains the owner of
    // the same parent, knot, bands, five delayed tail locks and cloth bows.
    internal static bool HeroHairRibbonV9Enabled=OS.GetCmdlineUserArgs().Contains("hero-hair-ribbon-v9");
    const string HeroHairRibbonV9Path="res://models/atelier-hair-ribbon-v9.glb";
    static readonly string[] HairRibbonV9Parts=["Hair08Crown","Hair08Back","Hair08Glint","Hair08Tail0","Hair08Tail1","Hair08Tail2","Hair08Tail3","Hair08Tail4"];
    static readonly Lazy<Dictionary<string,Mesh>?> HeroHairRibbonV9Meshes=new(()=>LoadRibbonV9(HeroHairRibbonV9Path));
    bool? heroHairRibbonV9;
    bool ribbonTailV9Applied;
    bool HeroHairRibbonV9Active {
        get {
            if(!heroHairRibbonV9.HasValue)heroHairRibbonV9=HeroHairRibbonV9Enabled&&heroCutV4&&!heroCutV5&&haircut==8&&
                Sculpt("Hair08Crown")!=null&&Sculpt("Hair08Back")!=null&&Sculpt("Hair08Glint")!=null&&HeroHairRibbonV9Meshes.Value!=null;
            return heroHairRibbonV9.Value;
        }
    }
    static Dictionary<string,Mesh>? LoadRibbonV9(string path)
    {
        var result=LoadHeroHairV6(path,HairRibbonV9Parts);
        if(result==null)return null;
        // These are the exact native TieHair local-root and terminal points.
        // Reject even a well-formed imported mesh if the original attachment
        // or five originally staggered terminal guides have drifted.
        for(int j=0;j<5;j++){
            int i=j-2;
            float offset=i switch{-2=>.142f,-1=>-.053f,1=>.067f,2=>.106f,_=>0};
            float length=.129f+.595f*(1-.056f*i*i);
            using var arrays=result[$"Hair08Tail{j}"].SurfaceGetArrays(0);
            var p=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if(!p.Any(v=>v.DistanceTo(new(0,.073f,.023f))<.0003f)||
                !p.Any(v=>v.DistanceTo(new(.058f,-length,.29f+offset))<.0003f))return null;
        }
        return result;
    }
    // Same V4 short-cap local fit, separate original asset/cache. Tail
    // geometry is already tie-local and MUST NOT use this head-space warp.
    Mesh HeroHairRibbonV9Fit(string layer)
    {
        var m=HeroHairRibbonV9Meshes.Value![$"Hair08{layer}"];
        return HeroCutWarp($"Hair08:{layer}:ribbon9",m,p=>{
            float top=Mathf.SmoothStep(.205f,.34f,p.Y);
            float behind=Mathf.SmoothStep(-.10f,.04f,p.Z);
            return new Vector3(p.X*(1+.085f*top),p.Y-top*.037f,p.Z+top*behind*.036f);
        });
    }
    static Material HeroHairRibbonV9Paint(Material paint)
    {
        if(paint is not ShaderMaterial old)return paint;
        var strand=(ShaderMaterial)old.Duplicate();
        strand.SetShaderParameter("hero_hair_ribbon_v9",true);
        strand.NextPass=Stroke(.91f);
        return strand;
    }
}

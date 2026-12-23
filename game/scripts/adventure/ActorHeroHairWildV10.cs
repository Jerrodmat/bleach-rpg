using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Original upright Wild Crest silhouette, separate opt-in saved Hair04.
    // Soul Reaper V4 scope only; never silently apply to Hollow/other forms.
    internal static bool HeroHairWildV10Enabled=OS.GetCmdlineUserArgs().Contains("hero-hair-wild-v10");
    const string HeroHairWildV10Path="res://models/atelier-hair-wild-crest-v10.glb";
    static readonly string[] HairWildV10Parts=["Hair04Crown","Hair04Back","Hair04Glint"];
    static readonly Lazy<Dictionary<string,Mesh>?> HeroHairWildV10Meshes=new(()=>LoadHeroHairV6(HeroHairWildV10Path,HairWildV10Parts));
    bool? heroHairWildV10;
    bool HeroHairWildV10Active {
        get {
            if(!heroHairWildV10.HasValue)heroHairWildV10=HeroHairWildV10Enabled&&heroCutV4&&!heroCutV5&&haircut==4&&HeroHairWildV10Meshes.Value!=null;
            return heroHairWildV10.Value;
        }
    }
    // Existing short-cut V4 fit and native morph pipeline. New authored
    // upright flames are geometry, not change to head size or skeleton.
    Mesh HeroHairWildV10Fit(string layer)
    {
        var m=HeroHairWildV10Meshes.Value![$"Hair04{layer}"];
        return HeroCutWarp($"Hair04:{layer}:wild10",m,p=>{
            float top=Mathf.SmoothStep(.205f,.34f,p.Y);
            float behind=Mathf.SmoothStep(-.10f,.04f,p.Z);
            return new Vector3(p.X*(1+.085f*top),p.Y-top*.037f,p.Z+top*behind*.036f);
        });
    }
    static Material HeroHairWildV10Paint(Material paint)
    {
        if(paint is not ShaderMaterial old)return paint;
        var strand=(ShaderMaterial)old.Duplicate();
        strand.SetShaderParameter("hero_hair_wild_v10",true);
        strand.NextPass=Stroke(.92f);
        return strand;
    }
}

using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Original Frost Sweep hero sculpt. Separate from Gale V5 and Moon
    // Cascade V6; never a saved field or character-mechanics change.
    internal static bool HeroHairFrostV7Enabled=OS.GetCmdlineUserArgs().Contains("hero-hair-frost-v7");
    const string HeroHairFrostV7Path="res://models/atelier-hair-frost-v7.glb";
    static readonly string[] HairFrostV7Parts=["Hair05Crown","Hair05Back","Hair05Glint"];
    static readonly Lazy<Dictionary<string,Mesh>?> HeroHairFrostV7Meshes=new(()=>LoadHeroHairV6(HeroHairFrostV7Path,HairFrostV7Parts));
    bool? heroHairFrostV7;
    bool HeroHairFrostV7Active {
        get {
            if(!heroHairFrostV7.HasValue)heroHairFrostV7=HeroHairFrostV7Enabled&&heroCutV4&&!heroCutV5&&haircut==5&&HeroHairFrostV7Meshes.Value!=null;
            return heroHairFrostV7.Value;
        }
    }
    // Same local V4 head fit (Frost Sweep is a short cut); separate mesh
    // cache from the original, Dawn and Dusk. The silhouette is in the asset.
    Mesh HeroHairFrostV7Fit(string layer)
    {
        var m=HeroHairFrostV7Meshes.Value![$"Hair05{layer}"];
        return HeroCutWarp($"Hair05:{layer}:frost7",m,p=>{
            float top=Mathf.SmoothStep(.205f,.34f,p.Y);
            float behind=Mathf.SmoothStep(-.10f,.04f,p.Z);
            return new Vector3(p.X*(1+.085f*top),p.Y-top*.037f,p.Z+top*behind*.036f);
        });
    }
    static Material HeroHairFrostV7Paint(Material paint)
    {
        if(paint is not ShaderMaterial old)return paint;
        var strand=(ShaderMaterial)old.Duplicate();
        strand.SetShaderParameter("hero_hair_frost_v7",true);
        strand.NextPass=Stroke(.92f);
        return strand;
    }
}

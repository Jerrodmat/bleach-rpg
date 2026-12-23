using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Optional material-only experiment. No saved or replicated flag. The
    // actual head reference diameter comes from existing Figure fitting.
    internal static bool HeroHairDistanceV8Enabled=OS.GetCmdlineUserArgs().Contains("hero-hair-distance-v8");
    bool heroHairDistanceV8;
    void ApplyHairDistanceV8(ShaderMaterial hair,ShaderMaterial sheen)
    {
        heroHairDistanceV8=HeroHairDistanceV8Enabled&&heroCutV4;
        if(!heroHairDistanceV8)return;
        float span=.42f*figure.Head;
        foreach(var m in new[]{hair,sheen}){
            m.SetShaderParameter("hero_hair_distance_v8",true);
            m.SetShaderParameter("hero_hair_reference_span",span);
        }
        // Existing crown/glint paint clones and the bound nape clone preserve
        // these exact values. No new draw pass, dynamic camera setter or mesh.
    }
}

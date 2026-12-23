using Godot;
using Shadow = Godot.GeometryInstance3D.ShadowCastingSetting;

namespace Adventure;

internal sealed partial class Actor
{
    internal static readonly StringName SocietySunKey = "society_sun";
    const string PortraitShader = "res://shaders/portrait.gdshader";
    const string CourtShader = "res://shaders/portrait_society.gdshader";
    Vector3 fieldSun;
    List<MeshInstance3D>? fineDetails;

    // Only the larger masses need to cast the character's silhouette.
    // Measure in world units to account for scaled limbs, heads and bosses.
    static bool IsFineDetail(MeshInstance3D part)
    {
        if (part.CastShadow != Shadow.On || !part.Visible || part.Mesh is not (ArrayMesh or PrimitiveMesh)) return false;
        var extent = part.GetAabb().Size * part.GlobalBasis.Scale;
        return extent != Vector3.Zero && extent.LengthSquared() < .11f * .11f;
    }

    // The mount's world distinguishes field actors from the creator and icons.
    // Only party avatars outlive their world, so revisit them once on crossing.
    internal void RefreshFieldLight(bool initial = false)
    {
        var env = Root.IsInsideTree() ? Root.GetWorld3D().Environment : null;
        var sun = env != null ? env.GetMeta(SocietySunKey, Vector3.Zero).AsVector3() : Vector3.Zero;
        bool ink = race == 1 && !beast;
        if (sun == fieldSun && !(initial && ink)) return;
        // Preserve membership across crossings. An animated wrist can change
        // a sword fitting's world scale after its first measurement.
        bool measure = sun != Vector3.Zero && fineDetails == null;
        if (measure) fineDetails = [];
        fieldSun = sun;
        var shader = GD.Load<Shader>(sun == Vector3.Zero ? PortraitShader : CourtShader);
        HashSet<ShaderMaterial> seen = [];
        foreach (var child in Root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D part) continue;
            if (measure && IsFineDetail(part)) fineDetails!.Add(part);
            if (part.MaterialOverride is not ShaderMaterial dye ||
                !seen.Add(dye) || dye.Shader?.ResourcePath is not (PortraitShader or CourtShader)) continue;
            if (initial && ink) dye.SetShaderParameter("reaper_ink", true);
            if (dye.Shader != shader) dye.Shader = shader;
            if (sun != Vector3.Zero) dye.SetShaderParameter(SocietySunKey, sun);
            if (dye.NextPass is ShaderMaterial outline && outline.Shader?.ResourcePath == "res://shaders/portrait_ink.gdshader")
                outline.SetShaderParameter(SocietySunKey, sun);
        }
        if (fineDetails != null)
            foreach (var part in fineDetails)
                if (GodotObject.IsInstanceValid(part)) part.CastShadow = sun == Vector3.Zero ? Shadow.On : Shadow.Off;
    }
}

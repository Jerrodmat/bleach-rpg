using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Original visual A/B. Never a progression/save/party flag.
    internal static bool HakkaRevealArtEnabled = !OS.GetCmdlineUserArgs().Contains("classic-hakka");
    readonly record struct FrostDye(ShaderMaterial Paint,Color Original,Color Frozen,
        Variant Piping,Variant Academy,bool FrostPiping,bool FrostAcademy);
    readonly List<FrostDye> hakkaDyes=[];
    bool hakkaFrozen;

    void CaptureHakkaFrost()
    {
        if(!HakkaRevealArtEnabled || Visual.Race!=1 || !Visual.Bankai ||
            Visual.Equipped?.Name!="Winter Veil")return;
        // Only the actual base actor's local clothing, hair and skin
        // materials. Imported meshes remain immutable. Keep the assigned
        // material objects so cloth springs, painted bangs and field-light
        // shader updates retain their existing ownership. No weapon or FX.
        var unique=new HashSet<ShaderMaterial>();
        foreach(var node in actor.Rig.VisualRoot.FindChildren("*","MeshInstance3D",true,false))
        {
            if(node is not MeshInstance3D mesh || actor.Rig.WeaponSocket.IsAncestorOf(mesh) ||
                (actor.TwinBladeSocket is {} twin&&twin.IsAncestorOf(mesh)) ||
                mesh.MaterialOverride is not ShaderMaterial mat || !unique.Add(mat) ||
                mat.Shader?.ResourcePath is not ("res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader") ||
                mat.GetShaderParameter("glow").AsSingle()>.15f)continue;
            int kind=mat.GetShaderParameter("surface_kind").AsInt32();
            if(kind is <0 or >2)continue;
            var old=mat.GetShaderParameter("pigment");
            if(old.VariantType!=Variant.Type.Color)continue;
            Color original=old.AsColor();
            float lum=original.R*.213f+original.G*.715f+original.B*.072f;
            var color=kind switch
            {
                1=>original.Lerp(new Color("eff9ff"),.94f),
                2=>original.Lerp(new Color("eaf3f9"),.65f),
                _=>new Color("dfebf1").Lerp(new Color("f9ffff"),Mathf.Clamp(lum*.85f,0,1))
            };
            color.A=original.A;
            var piping=mat.GetShaderParameter("piping");
            var academy=mat.GetShaderParameter("academy_blue");
            hakkaDyes.Add(new(mat,original,color,piping,academy,
                kind==0&&mat.GetShaderParameter("panel").AsInt32()>0&&piping.VariantType==Variant.Type.Color,
                kind==0&&academy.VariantType==Variant.Type.Bool&&academy.AsBool()));
        }
    }

    void MoveHakkaFrost(float open)
    {
        if(hakkaDyes.Count==0)return;
        // Freeze during the white-out, hold throughout the actual Bankai,
        // and yield as it folds. Only two transitions, never dozens of
        // shader parameter submissions every frame.
        bool frozen=ending?hakkaFrozen&&open>.35f:open>=.62f;
        if(frozen==hakkaFrozen)return;
        hakkaFrozen=frozen;
        PaintHakkaFrost(frozen);
    }

    void PaintHakkaFrost(bool frozen)
    {
        foreach(var dye in hakkaDyes)
        {
            if(!GodotObject.IsInstanceValid(dye.Paint))continue;
            dye.Paint.SetShaderParameter("pigment",frozen?dye.Frozen:dye.Original);
            if(dye.FrostPiping)
            {
                if(frozen)dye.Paint.SetShaderParameter("piping",new Color("e3f3ff"));
                else dye.Paint.SetShaderParameter("piping",dye.Piping);
            }
            if(dye.FrostAcademy)
            {
                if(frozen)dye.Paint.SetShaderParameter("academy_blue",false);
                else dye.Paint.SetShaderParameter("academy_blue",dye.Academy);
            }
        }
    }

    void RestoreHakkaFrost()
    {
        if(hakkaFrozen)PaintHakkaFrost(false);
        hakkaFrozen=false;
        hakkaDyes.Clear();
    }
}

using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Presentation of the accepted Ryūjin Jakka -> Zanka no Tachi
    // transition. This is heat compression into the already-authored
    // burnt katana, not a new West armor or damage effect.
    internal static bool ZankaHeatCondensationEnabled=OS.GetCmdlineUserArgs().Contains("zanka-heat-condensation");
    internal readonly record struct ZankaHeatSnapshot(ArrayMesh Flame,Vector3 Scale,float Flutter);
    const float ZankaHeatDuration=.43f;
    static readonly Vector3 ZankaHeatTip=new(0,1.475f,.135f);
    static Shader? zankaHeatShader;
    static Shader ZankaHeatShader=>zankaHeatShader??=new Shader{Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform float flutter=.045;
        uniform vec3 edge_tip=vec3(0.,1.475,.135);
        varying float rise;
        varying float grain;
        void vertex(){
            rise=UV.x;grain=UV.y;
            // At phase zero the original Shikai material's displacement
            // and full native flame envelope are preserved.
            float sway=flutter*smoothstep(.03,.78,rise);
            VERTEX.x+=sway*sin(TIME*10.+grain*21.-rise*12.);
            VERTEX.z+=sway*cos(TIME*9.+grain*17.-rise*10.);
            float pull=smoothstep(.08,.92,phase);
            // Contract the real tongue geometry towards the tip on the
            // new charred edge. No world-space target or damage footprint.
            VERTEX=mix(VERTEX,edge_tip,pull);
        }
        void fragment(){
            float f=.72+.28*sin(TIME*11.+grain*23.-rise*18.);
            vec3 fire=mix(COLOR.rgb,vec3(1.,.64,.18),f*.08);
            ALBEDO=fire;
            EMISSION=fire*(.27+.24*f);
            ALPHA=COLOR.a*(.73+.27*f)*(1.-smoothstep(.82,1.,rise)*.48)
                *(1.-smoothstep(.36,1.,phase));
        }
        """};
    MeshInstance3D? zankaHeat;
    ShaderMaterial? zankaHeatPaint;
    Vector3 zankaHeatInitialScale;
    internal ZankaHeatSnapshot? CaptureZankaHeat()
    {
        if(!ZankaHeatCondensationEnabled||ending||Stage!=Manifestation.Shikai||
            Visual.Race!=1||Visual.Equipped?.Name!="Ember Compass"||!weapon.IsVisibleInTree())return null;
        var flame=weapon.GetNodeOrNull<MeshInstance3D>("Canon_Ryujin_LivingFlame");
        if(flame==null||!flame.IsVisibleInTree()||flame.Mesh is not ArrayMesh source||
            flame.MaterialOverride is not ShaderMaterial paint||paint.Shader!=JakkaLivingFire)return null;
        // Retain only a reference to the actual live immutable mesh and
        // local size. The previous scene/rig/material is not retained.
        return new(source,weapon.Scale*flame.Scale,paint.GetShaderParameter("flutter").AsSingle());
    }

    internal void BeginZankaHeatCondensation(ZankaHeatSnapshot heat)
    {
        if(!ZankaHeatCondensationEnabled||ending||Stage!=Manifestation.Bankai||
            Visual.Race!=1||Visual.Equipped?.Name!="Ember Compass"||elapsed>=.001f||
            weapon.GetNodeOrNull<MeshInstance3D>("Canon_Zanka_CharredEdge")==null)return;
        ClearZankaHeatCondensation();
        zankaHeatInitialScale=heat.Scale;
        zankaHeatPaint=new ShaderMaterial{Shader=ZankaHeatShader};
        zankaHeatPaint.SetShaderParameter("flutter",heat.Flutter);
        zankaHeatPaint.SetShaderParameter("edge_tip",ZankaHeatTip);
        zankaHeat=new MeshInstance3D{
            Name="Canon_Zanka_HeatCondensation",Mesh=heat.Flame,MaterialOverride=zankaHeatPaint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=48,ExtraCullMargin=.12f
        };
        weapon.AddChild(zankaHeat);
        MoveZankaHeatCondensation();
    }

    void MoveZankaHeatCondensation()
    {
        if(zankaHeat==null)return;
        if(!GodotObject.IsInstanceValid(zankaHeat)||ending||Stage!=Manifestation.Bankai||elapsed>=ZankaHeatDuration)
        {
            ClearZankaHeatCondensation();
            return;
        }
        float phase=Mathf.Clamp(elapsed/ZankaHeatDuration,0,1);
        float pull=Mathf.SmoothStep(.08f,.92f,phase);
        // Initial size equals the previous currently visible weapon,
        // then converges to the actual new held weapon without modifying it.
        zankaHeat.Scale=zankaHeatInitialScale.Lerp(weapon.Scale,pull)/weapon.Scale;
        zankaHeatPaint!.SetShaderParameter("phase",phase);
    }

    void ClearZankaHeatCondensation()
    {
        if(GodotObject.IsInstanceValid(zankaHeat))
        {
            zankaHeat!.Hide();
            zankaHeat.QueueFree();
        }
        zankaHeat=null;
        zankaHeatPaint=null;
    }
}

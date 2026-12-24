using Godot;

namespace Adventure;

// Original artist-authored visualization of Complete Hypnosis, not canon extra
// attack or physically shattering sword. Only opted-in Shikai activation replaces
// the generic pair of body-level effects. Existing blade-local veil, combat cue,
// resources and release clock have their original independent owners.
internal static class KyokaWaterMirrorArt
{
    const string MeshPath="res://models/kyoka-water-mirror/KyokaWaterMirrorField.res";
    const string ShaderPath="res://shaders/kyoka_water_mirror.gdshader";
    const float Duration=.90f; // original longer transient Accent lifetime
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("kyoka-water-mirror-vfx");
    static ArrayMesh? source;
    static Shader? paint;

    internal static bool TryDraw(Node3D parent,Vector3 from,Vector3 forward)
    {
        if(!Enabled||!GodotObject.IsInstanceValid(parent)||parent.IsQueuedForDeletion())return false;
        if(source==null)
        {
            if(!ResourceLoader.Exists(MeshPath)||!ResourceLoader.Exists(ShaderPath))return false;
            source=ResourceLoader.Load<ArrayMesh>(MeshPath);
            paint=ResourceLoader.Load<Shader>(ShaderPath);
        }
        if(source==null||paint==null||source.GetSurfaceCount()!=1)return false;
        // Immutable data shared; one unique material and transient node per accepted cast.
        // No new collision, timers in combat, hit volumes, audio, or network state.
        var dir=new Vector3(forward.X,0,forward.Z);
        dir=dir.LengthSquared()>.001f?dir.Normalized():Vector3.Forward;
        Vector3 right=dir.Cross(Vector3.Up).Normalized();
        var mat=new ShaderMaterial{Shader=paint};
        mat.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{Name="Canon_Kyoka_WaterMirror",Mesh=source,MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=.75f};
        parent.AddChild(fx,true);
        fx.GlobalTransform=new Transform3D(new Basis(right,Vector3.Up,-dir),from);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,Duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
        return true;
    }
}

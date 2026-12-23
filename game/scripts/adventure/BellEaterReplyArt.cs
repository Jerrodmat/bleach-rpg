using Godot;

namespace Adventure;

// Normal Bell Eater paired impact. A single short planar stencil visualizes
// exactly the PRIOR committed Retreat disc / Gather ring, at its locked
// altitude. The shader is presentation only, not an attack or hitbox.
internal static class BellEaterReplyArt
{
    static readonly Shader Ink=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
        uniform bool gather;
        uniform bool reply;
        uniform float radius;
        uniform float inner;
        uniform float phase=0.0;
        varying vec2 local;
        void vertex(){local=VERTEX.xz;}
        void fragment(){
            float r=length(local);
            if(r>radius || (gather&&r<inner))discard;
            float wave=gather?mix(radius,inner,phase):mix(0.,radius,phase);
            float lip=1.-smoothstep(.045,.18,abs(r-wave));
            float compass=1.-smoothstep(.01,.1,abs(sin(atan(local.y,local.x+.00001)*8.+r*.7)));
            float pulse=1.-smoothstep(0.,.85,phase);
            vec3 tint=reply?vec3(.92,.52,1.):vec3(1.,.66,.22);
            ALBEDO=mix(tint*.46,vec3(1.,.94,.78),max(lip,.3*compass));
            EMISSION=tint*(.2+.65*lip);
            ALPHA=(.25+.5*lip+.12*compass)*pulse;
        }
        """};
    internal static void Draw(Node3D owner,Vector3 center,RaidPhase committed,bool reply)
    {
        if(committed is not (RaidPhase.Gather or RaidPhase.Retreat))return;
        bool gather=committed==RaidPhase.Gather;
        float radius=gather?SignatureProgress.Radius:RaidProgress.RetreatRadius;
        var mat=new ShaderMaterial{Shader=Ink};
        mat.SetShaderParameter("gather",gather);
        mat.SetShaderParameter("reply",reply);
        mat.SetShaderParameter("radius",radius);
        mat.SetShaderParameter("inner",gather?RaidProgress.GatherInnerRadius:0);
        var impact=new MeshInstance3D{Name="BellEater_PairedImpact",Position=center+Vector3.Up*.13f,
            Mesh=new PlaneMesh{Size=Vector2.One*(radius*2)},MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        owner.AddChild(impact);
        var fade=impact.CreateTween();
        fade.TweenMethod(Callable.From<float>(phase=>mat.SetShaderParameter("phase",phase)),0f,1f,.3f);
        fade.TweenCallback(Callable.From(impact.QueueFree));
    }
}

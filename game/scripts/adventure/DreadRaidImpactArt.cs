using Godot;

namespace Adventure;

// Committed Dread wave and solo Silent chorus impact. Their warning and
// authoritative damage stay unchanged. Both use the previous committed
// beat's danger mask, not a new view or an unrelated full-circle torus.
internal static class DreadRaidImpactArt
{
    static readonly Shader Impact=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform int shape;
        uniform int realm;
        uniform int beat;
        uniform float radius;
        uniform float retreat_radius;
        uniform float gather_inner;
        uniform float bar;
        uniform float refuge_size;
        uniform vec2 band;
        uniform float return_disc;
        uniform vec2 c1;
        uniform vec2 c2;
        uniform vec2 c3;
        uniform float phase=0.0;
        varying vec2 point;
        void vertex(){point=VERTEX.xz;}
        void fragment(){
            float r=length(point);
            float d=r-radius;
            vec3 tone=vec3(1.,.71,.28);
            if(shape==0)d=r-retreat_radius;
            else if(shape==1)d=max(d,gather_inner-r);
            else if(shape==3){
                if(realm==0){
                    d=band.x==0.?r-band.y:max(r-band.y,band.x-r);
                    if(return_disc>0.)d=min(d,r-return_disc);
                }else if(realm==1){
                    vec2 lane=beat==0?point:vec2(point.x+point.y,point.x-point.y)*.70710678;
                    d=max(d,min(abs(lane.x),abs(lane.y))-bar);
                    tone=vec3(1.,.50,.91);
                }else{
                    float nearest=min(distance(point,c1),min(distance(point,c2),distance(point,c3)));
                    d=max(d,refuge_size-nearest);
                    tone=vec3(.97,.83,.58);
                }
            }
            // Never draw inside the real safe sector, refuge or central
            // gathering pocket. The width and radius are passed from logic.
            if(d>0.)discard;
            float lip=1.-smoothstep(.04,.16,abs(d));
            float fracture=1.-smoothstep(.02,.09,abs(fract((point.x+point.y)*.69+phase*.8)-.5));
            float flash=1.-smoothstep(.0,.40,phase);
            ALBEDO=mix(vec3(.39,.035,.018),tone,max(lip,.38*fracture+.46*flash));
            EMISSION=tone*(.10+.21*lip);
            ALPHA=(.25+.32*flash+.31*lip)*(1.-smoothstep(.32,1.,phase));
        }
        """};

    internal static void Draw(Node3D parent,Vector3 center,int realm,RaidPhase phase,int beat)
    {
        int shape=phase switch{RaidPhase.Retreat=>0,RaidPhase.Gather=>1,RaidPhase.Seals=>2,RaidPhase.Echo=>3,_=>-1};
        if(shape<0)return;
        DrawMask(parent,center,realm,shape,beat,"DreadRaid_Impact");
    }

    // The ordinary Hueco guardian has the same planar refuge exclusion.
    // Its actual vertical damage band remains owned by SignatureProgress.
    internal static void DrawChorusSignature(Node3D parent,Vector3 center,int beat)=>
        DrawMask(parent,center,2,3,beat,"Guardian_SilentChorusImpact");

    static void DrawMask(Node3D parent,Vector3 center,int realm,int shape,int beat,string name)
    {
        var mat=new ShaderMaterial{Shader=Impact};
        mat.SetShaderParameter("shape",shape);mat.SetShaderParameter("realm",realm);mat.SetShaderParameter("beat",beat);
        mat.SetShaderParameter("radius",SignatureProgress.Radius);
        mat.SetShaderParameter("retreat_radius",RaidProgress.RetreatRadius);
        mat.SetShaderParameter("gather_inner",RaidProgress.GatherInnerRadius);
        mat.SetShaderParameter("bar",SignatureProgress.Bar);
        mat.SetShaderParameter("refuge_size",SignatureProgress.Shelter);
        var band=SignatureProgress.Band(beat,TollPattern.Returning);
        mat.SetShaderParameter("band",new Vector2(band.Inner,band.Outer));
        mat.SetShaderParameter("return_disc",band.Disc);
        for(int i=0;i<3;i++)
        {
            var pos=SignatureProgress.Refuge(beat,i);
            mat.SetShaderParameter("c"+(i+1),new Vector2(pos.X,pos.Y));
        }
        mat.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{Name=name,Position=center+Vector3.Up*.135f,
            Mesh=new PlaneMesh{Size=Vector2.One*(SignatureProgress.Radius*2)},MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenProperty(mat,"shader_parameter/phase",1f,.30f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

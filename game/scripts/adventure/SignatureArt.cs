using Godot;
using BleachRpg.GodotGame.Audio;
using static Adventure.SignatureProgress;

namespace Adventure;

public partial class Expedition
{
    readonly Shader signatureShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never;
        uniform int stage;
        uniform int beat;
        uniform float radius;
        uniform float bar;
        uniform float refuge_size;
        uniform vec2 band;
        uniform float return_disc;
        uniform bool show_path;
        uniform vec2 c1;
        uniform vec2 c2;
        uniform vec2 c3;
        uniform float progress;
        varying vec2 point;
        void vertex(){point=VERTEX.xz;}
        void fragment(){
            float r=length(point);
            if(r>radius+.10)discard;
            float d=r-radius;
            float relief=100.0;
            float guide=0.0;
            vec3 accent=vec3(1.,.64,.12);
            if(stage==0){
                d=beat==0?r-band.y:max(r-band.y,band.x-r);
                if(return_disc>0.)d=min(d,r-return_disc);
                if(show_path && r>.1){
                    // Repeat a chevron every 15 degrees. Their tips point at
                    // the edge to cross, from both sides on the returning toll.
                    float arc=abs(fract(atan(point.y,point.x)*3.8197186+.5)-.5);
                    float side=arc*r*.2617994;
                    float to_edge=beat==0?band.y-r:band.x-r;
                    if(return_disc>0. && r<return_disc)to_edge=return_disc-r;
                    float tip=.34-.16*progress;
                    if(d<0. && side<.36)
                        guide=1.-smoothstep(.045,.105,abs(to_edge-tip-side*1.15));
                    if(return_disc>0. && r>return_disc && r<band.x && arc<.34){
                        float gap=min(r-return_disc,band.x-r);
                        guide=1.-smoothstep(.045,.095,abs(gap-.25));
                    }
                }
            }else if(stage==1){
                vec2 lane=beat==0?point:vec2(point.x+point.y,point.x-point.y)*.70710678;
                d=max(d,min(abs(lane.x),abs(lane.y))-bar);
                accent=vec3(1.,.60,.95);
            }else{
                relief=min(distance(point,c1),min(distance(point,c2),distance(point,c3)))-refuge_size;
                d=max(d,-relief);
                accent=vec3(.96,.83,.57);
            }
            if(d>.095 && relief>0. && guide<=0.)discard;
            float edge=1.-smoothstep(.03,.095,abs(d));
            float front=1.-smoothstep(.0,.12,abs(r-radius*progress));
            float stripe=1.-smoothstep(.20,.25,fract((point.x+point.y)*1.8));
            float pulse=.5+.5*sin(progress*16.);
            float intensity=max(edge,max(front,.5*progress*pulse));
            vec3 fill=relief<=0.?vec3(.03,.77,.58):vec3(.97,.045,.018);
            vec3 warning=mix(fill,relief<=0.?vec3(.63,1.,.94):accent,intensity);
            ALBEDO=mix(warning,vec3(1.),guide);
            ALPHA=d>.095 && relief>0.?guide:max(guide,clamp(.21+.2*progress+.08*stripe+.72*intensity,.15,.96));
        }
        """};

    MeshInstance3D CreateSigil(Node3D parent)
    {
        var surface=new ShaderMaterial{Shader=signatureShader};
        surface.SetShaderParameter("stage",j.Realm);
        surface.SetShaderParameter("radius",SignatureProgress.Radius);
        surface.SetShaderParameter("bar",Bar);
        surface.SetShaderParameter("refuge_size",Shelter);
        var sigil=new MeshInstance3D{
            Mesh=new PlaneMesh{Size=Vector2.One*23},MaterialOverride=surface,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(sigil);
        return sigil;
    }

    static void ShapeSigil(ShaderMaterial paint,int beat,TollPattern pattern)
    {
        paint.SetShaderParameter("beat",beat);
        var band=Band(beat,pattern);
        paint.SetShaderParameter("band",new Vector2(band.Inner,band.Outer));
        paint.SetShaderParameter("return_disc",band.Disc);
        paint.SetShaderParameter("show_path",pattern!=TollPattern.Classic);
        for(int i=0;i<3;i++){
            var p=Refuge(beat,i);
            paint.SetShaderParameter("c"+(i+1),new Vector2(p.X,p.Y));
        }
    }

    void PaintSignature(Foe f,bool changed)
    {
        if(f.Sigil==null){
            f.Sigil=CreateSigil(worldActors);
            changed=true;
        }
        int beat=f.SignatureBeat;
        var paint=(ShaderMaterial)f.Sigil.MaterialOverride;
        f.Sigil.Position=(Guest?f.Destination:f.A.Pos)+Vector3.Up*.12f;
        if(changed){
            ShapeSigil(paint,beat,Toll);
            if(TracingToll)GD.Print($"[toll {time:F2}] warning={beat+1} duration={Seconds(0,beat):F2} footprint={Band(beat,Toll)}");
            if(!ReturningToll && f.A.Pos.DistanceSquaredTo(body.Position)<32*32)
                audio.Play(AnimeSfxKind.KidoChime,.68f+.22f*beat,-7);
        }
        float left=f.SignatureUntil-WorldTime-Remaining(j.Realm,beat+1);
        paint.SetShaderParameter("progress",Mathf.Clamp(1-left/Seconds(j.Realm,beat),0,1));
    }

    void SignatureImpact(Foe f,int beat)
    {
        var center=Guest?f.Destination:f.A.Pos;
        f.A.Swing=.3f;
        if(center.DistanceSquaredTo(body.Position)>36*36)return;
        // This one real, audible Returning Toll phase impact belongs to
        // the three physical bronze bells, not an artificial body-contact
        // sound for the players who avoided it. Hurt below is independent.
        // Legacy footprint/classic, replica/party and every other boss keep
        // precisely the old pair or single cue. The same impact time and
        // all old visible rings stay authoritative.
        bool bell=j.Realm==0&&Toll==TollPattern.Returning&&!Guest&&!Online&&!OnlineBusy&&
            !PartyJoined&&PartyMembers.Count<=1&&!duel&&!inDojo&&!j.OpeningActive&&
            !ContractActive&&!RaidActive&&!WarActive&&!Participating&&f.Boss&&
            f.SignatureLocked&&f.SignatureBeat==beat&&audio.PlayReturningTollBell(beat);
        if(!bell)audio.Play(j.Realm==1?AnimeSfxKind.SwordSlash:AnimeSfxKind.HitImpact,.75f+.15f*beat,-7);
        if(j.Realm==0){
            var band=Band(beat,Toll);
            Pulse(center,band.Outer*.5f,new Color("ffae42"),.19f);
            if(band.Disc>0)Pulse(center,band.Disc*.5f,new Color("ffae42"),.19f);
            if(ReturningToll&&!bell)audio.Play(AnimeSfxKind.KidoChime,beat switch {0=>.8f,1=>1.04f,_=>1.36f},-5);
        }else if(j.Realm==1){
            for(int i=0;i<2;i++){
                var ray=Vector3.Right.Rotated(Vector3.Up,(beat+2*i)*Mathf.Pi/4)*SignatureProgress.Radius;
                Beam(center-ray,center+ray,new Color("ff9dec"),.28f);
            }
        }else if(!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1){
            // The mint circles are safe, not the points of impact. Paint
            // exactly the committed floor outside the three real refuges.
            DreadRaidImpactArt.DrawChorusSignature(worldActors,center,beat);
        }else{
            for(int i=0;i<3;i++){
                var p=Refuge(beat,i);
                Pulse(center+new Vector3(p.X,0,p.Y),Shelter*.5f,cyan,.24f);
            }
        }
    }
}

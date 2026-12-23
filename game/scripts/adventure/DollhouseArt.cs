using Godot;

namespace Adventure;

// Original Dollhouse-inspired spectral toy architecture. This is not a
// literal captive NPC, new stun or wall collider. The actual Hold/Snare and
// Cross/Burst continue to belong to SchoolCombat.
internal static class DollhouseArt
{
    static readonly Color Rose=new("fa7ab4"), Cream=new("fff0d8"), Pink=new("c73776"),
        Ink=new("25172f"), Plum=new("734560"), Gold=new("ffd090");
    static readonly Shader Timed=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 impact_position=vec3(0.);
        uniform float cast_range=0.;
        uniform bool finale=false;
        varying float fade;
        varying float layer;
        void vertex(){
            layer=UV2.x;
            float age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            if(layer<1.5){
                // Compact floor-anchored gathering, then a small final
                // inward closing beat. No expansion beyond the baked floor.
                float gather=smoothstep(0.,.23,phase);
                float close=smoothstep(.38,.65,phase);
                VERTEX.xz=impact_position.xz+(VERTEX.xz-impact_position.xz)
                    *mix(.42,1.,gather)*(1.-.08*close);
                VERTEX.y=impact_position.y-1.1+(VERTEX.y-impact_position.y+1.1)
                    *mix(.12,1.,gather);
            }
            fade=smoothstep(0.,.045,age)*(1.-smoothstep(layer>1.5?.27:.52,1.,age));
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*mix(.12,.22,step(1.5,layer))*fade;
            ALPHA=COLOR.a*fade;
        }
        """};

    sealed class Miniature:IDisposable
    {
        readonly SurfaceTool mesh=new();
        public Miniature()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>mesh.Dispose();
        void V(Vector3 p,Color c,float born,float end,int layer)
        {mesh.SetColor(c.SrgbToLinear());mesh.SetUV(new(born,end));mesh.SetUV2(new(layer,0));mesh.AddVertex(p);}
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color paint,float born,float end,int layer=0)
        {V(a,paint,born,end,layer);V(b,paint,born,end,layer);V(c,paint,born,end,layer);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color paint,float born,float end,int layer=0)
        {Tri(a,b,c,paint,born,end,layer);Tri(a,c,d,paint,born,end,layer);}
        public void Box(Vector3 c,Vector3 x,Vector3 y,Vector3 z,Color paint,float born,float end,int layer=0)
        {
            Vector3 P(float a,float b,float d)=>c+x*a+y*b+z*d;
            Quad(P(-1,-1,-1),P(1,-1,-1),P(1,1,-1),P(-1,1,-1),paint,born,end,layer);
            Quad(P(1,-1,1),P(-1,-1,1),P(-1,1,1),P(1,1,1),paint.Darkened(.18f),born,end,layer);
            Quad(P(-1,-1,1),P(-1,-1,-1),P(-1,1,-1),P(-1,1,1),paint.Darkened(.26f),born,end,layer);
            Quad(P(1,-1,-1),P(1,-1,1),P(1,1,1),P(1,1,-1),paint.Darkened(.14f),born,end,layer);
            Quad(P(-1,1,-1),P(1,1,-1),P(1,1,1),P(-1,1,1),paint.Lightened(.18f),born,end,layer);
            Quad(P(-1,-1,1),P(1,-1,1),P(1,-1,-1),P(-1,-1,-1),paint.Darkened(.34f),born,end,layer);
        }
        public void Strut(Vector3 a,Vector3 b,Vector3 normal,float width,float depth,Color paint,float born,float end,int layer=0)
        {
            var direction=(b-a).Normalized();var side=normal.Cross(direction).Normalized();
            if(side.LengthSquared()<.01f)side=Vector3.Right;
            Box((a+b)*.5f,side*width,(b-a)*.5f,direction.Cross(side)*depth,paint,born,end,layer);
        }
        public void Roof(Vector3 c,Vector3 across,Vector3 normal,float w,float h,float d,float born)
        {
            Vector3 P(float x,float y,float z)=>c+across*x+Vector3.Up*y+normal*z;
            var a=P(-w,0,-d);var b=P(w,0,-d);var t=P(0,h,-d);
            var q=P(w,0,d);var p=P(-w,0,d);var u=P(0,h,d);
            Tri(a,b,t,Cream,born,.90f,1);Tri(q,p,u,Plum,born,.90f,1);
            Quad(a,t,u,p,Rose,born,.90f,1);Quad(t,b,q,u,Pink,born,.90f,1);
            Quad(b,a,p,q,Ink,born,.90f,1);
            Strut(t,u,Vector3.Up,.024f,.025f,Gold,born,.90f,1);
        }
        public ArrayMesh Finish(){mesh.GenerateNormals();return mesh.Commit();}
    }

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float range,int id,bool paired)
    {
        bool finale=id==12;
        var hit=to-from;
        if(id is not (11 or 12)||range<=0||!float.IsFinite(hit.X+hit.Y+hit.Z))return;
        var axis=new Vector3(hit.X,0,hit.Z).Normalized();
        if(axis.LengthSquared()<.01f)axis=new Vector3(fallback.X,0,fallback.Z).Normalized();
        if(axis.LengthSquared()<.01f)axis=Vector3.Forward;
        var side=axis.Cross(Vector3.Up);
        var floor=hit-Vector3.Up*1.10f;
        using var art=new Miniature();
        // The decorative facade is always centered on the admitted primary
        // and does not represent a new target or collision object.
        void Gate(Vector3 foot,Vector3 x,Vector3 n,float w,float height,float born,bool little)
        {
            float depth=little?.063f:.11f;
            Vector3 P(float a,float y,float z=0)=>foot+x*a+Vector3.Up*y+n*z;
            foreach(int s in new[]{-1,1})
            {
                art.Box(P(s*w,height*.46f),x*(w*.105f),Vector3.Up*(height*.46f),n*depth,Plum,born,.91f);
                art.Box(P(s*w,height*.46f,-depth*.55f),x*(w*.056f),Vector3.Up*(height*.40f),n*(depth*.59f),Cream,born+.04f,.91f);
                art.Box(P(s*w,height*.92f),x*(w*.15f),Vector3.Up*(height*.075f),n*(depth*1.4f),Gold,born+.06f,.91f);
            }
            art.Box(P(0,height*.94f),x*(w*1.13f),Vector3.Up*(height*.065f),n*(depth*1.1f),Ink,born+.04f,.91f);
            art.Box(P(0,height*.985f),x*(w*1.12f),Vector3.Up*(height*.032f),n*(depth*1.15f),Cream,born+.08f,.90f);
            art.Roof(P(0,height*1.015f),x,n,w*1.19f,height*.29f,depth*1.6f,born+.07f);
            // Small solid inset heart clasp: both lobes and a faceted
            // lower point, entirely above the open passage.
            Vector3 m=P(0,height*.74f,-depth*.22f);
            var a=m-x*w*.14f+Vector3.Up*(height*.055f);
            var b=m+x*w*.14f+Vector3.Up*(height*.055f);
            var tip=m-Vector3.Up*(height*.105f);
            art.Box(a,x*(w*.11f),Vector3.Up*(height*.066f),n*(depth*.55f),Rose,born+.10f,.90f,1);
            art.Box(b,x*(w*.11f),Vector3.Up*(height*.066f),n*(depth*.55f),Rose,born+.10f,.90f,1);
            art.Strut(a,tip,n,w*.073f,depth*.50f,Gold,born+.10f,.90f,1);
            art.Strut(b,tip,n,w*.073f,depth*.50f,Gold,born+.10f,.90f,1);
        }

        // Floor effects are deliberately constrained separately from the
        // vertical decorative architecture. Godot points convert to the
        // same 3D foot offsets used by SchoolPlay.Contains.
        bool Inside(Vector3 p,Area area)=>SchoolPlay.Contains(area,
            new(hit.X,hit.Y,hit.Z),new(p.X,p.Y,p.Z),range,.003f);
        void Strip(Vector3 a,Vector3 b,Vector3 w,Color tint,Area area)
        {
            if(!new[]{a-w,a+w,b+w,b-w}.All(p=>Inside(p,area)))return;
            // Floor glow height .10 is presentation only; geometry
            // admission is measured at the exact underlying foot plane.
            Vector3 Lift(Vector3 p)=>p-Vector3.Up*1f;
            art.Quad(Lift(a-w),Lift(a+w),Lift(b+w),Lift(b-w),tint,0,.90f,2);
        }

        if(!finale)
        {
            Gate(floor-axis*.20f,side,axis,.58f,1.78f,.015f,true);
            // A real cross through the aim. Thin local strips accent the
            // authored full ground line without doubling it at long range.
            Vector3 actual=hit.LengthSquared()>.001f?hit.Normalized():axis;
            foreach(var dir in new[]{actual,side})
            {
                var w=dir.Cross(Vector3.Up).Normalized()*.045f;
                if(w.LengthSquared()<.0001f)w=side*.045f;
                for(int i=-8;i<8;i++)
                    Strip(hit+dir*(i*.25f),hit+dir*((i+1)*.25f),w,new Color(Rose,.75f),Area.Cross);
            }
        }
        else
        {
            // Four dimensional toy-house entrances ring the victim, not
            // a planar outline. Each side keeps a clear opening; the actual
            // target remains visible at center. Paired cast gets brighter
            // perimeter, not longer reach or any extra hit.
            for(int i=0;i<4;i++)
            {
                var n=axis.Rotated(Vector3.Up,i*Mathf.Pi/2);
                var x=n.Cross(Vector3.Up);
                var foot=hit+n*1.87f;
                const float width=.96f;
                // All architectural floor extents must be inside both real
                // spheres. At an extreme edge, legitimately clipped sides
                // are omitted instead of inventing reach.
                if(!new[]{foot+x*1.20f+n*.19f,foot-x*1.20f+n*.19f,
                    foot+x*1.20f-n*.19f,foot-x*1.20f-n*.19f}.All(p=>Inside(p,Area.Burst)))continue;
                Gate(foot-Vector3.Up*1.10f,x,n,width,2.10f,.015f+i*.012f,false);
            }
            // A real 2.6 m target-local perimeter, clipped against total
            // range via the same 3D predicate. Ground art is not fake hit
            // feedback: actual damage and Hold have a separate owner.
            for(int i=0;i<64;i++)
            {
                float a=i*Mathf.Tau/64,b=(i+1)*Mathf.Tau/64;
                Vector3 P(float t,float r)=>hit+(axis*Mathf.Cos(t)+side*Mathf.Sin(t))*r;
                var pts=new[]{P(a,2.54f),P(a,2.6f),P(b,2.6f),P(b,2.54f)};
                if(pts.All(p=>Inside(p,Area.Burst)))
                    art.Quad(pts[0]-Vector3.Up,pts[1]-Vector3.Up,pts[2]-Vector3.Up,pts[3]-Vector3.Up,
                        new Color(i%8==0?Cream:Rose,paired?.88f:.65f),0,.90f,2);
            }
            // The central heart-lock miniature still provides one visual
            // focal point if the outer cage is clipped by total reach.
            Gate(floor-axis*.12f,side,axis,.49f,1.44f,.01f,true);
        }
        var mat=new ShaderMaterial{Shader=Timed};
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("impact_position",hit);
        mat.SetShaderParameter("cast_range",range);mat.SetShaderParameter("finale",finale);
        var cue=new MeshInstance3D{Name="FullbringSignature_PocketRoom",Mesh=art.Finish(),MaterialOverride=mat,
            Position=from+Vector3.Up*1.1f,ExtraCullMargin=3,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(cue);
        var tween=cue.CreateTween().SetProcessMode(Tween.TweenProcessMode.Idle);
        tween.TweenMethod(Callable.From<float>(p=>mat.SetShaderParameter("phase",p)),0f,1f,finale?.67f:.49f);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}

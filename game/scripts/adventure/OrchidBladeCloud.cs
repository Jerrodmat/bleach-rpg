using Godot;

namespace Adventure;

// Original Senbonzakura brushwork: the dominating static diamonds are
// replaced by thin paired glints flowing through three staggered ribbons.
// This is only the old ordinary signature layer. Kageyoshi ranks, persistent
// streams, accepted-contact fork, secondary Accent and damage stay separate.
internal static class OrchidBladeCloud
{
    static readonly Shader Flow=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 travel=vec3(0.);
        uniform vec3 pivot=vec3(0.);
        uniform float bankai=0.;
        varying float envelope;
        varying float gleam;
        void vertex(){
            float life=clamp((phase-UV.x)/max(.02,UV.y-UV.x),0.,1.);
            envelope=smoothstep(0.,.07,life)*(1.-smoothstep(.32,1.,life));
            float lane=UV2.x;
            float seed=UV2.y;
            // Every blade shares its lane and seed across both facets.
            // Three ordered bands travel together, with differential
            // eddies instead of a frozen cloud or one rigid rotating hoop.
            float spin=phase*(1.22+.31*lane+.41*bankai);
            float eddy=.11*sin(phase*11.+seed*6.2831853)*sin(phase*3.14159265);
            float a=spin+eddy;
            float cs=cos(a),sn=sin(a);
            vec2 p=VERTEX.xz-pivot.xz;
            float fan=1.-.17*sin(phase*3.14159265)*(.72+.28*lane);
            VERTEX.xz=pivot.xz+vec2(p.x*cs-p.y*sn,p.x*sn+p.y*cs)*fan;
            VERTEX.y+=.13*sin(phase*6.2831853+seed*6.2831853)*sin(phase*3.14159265);
            // Same original aim translation and arrival phase. This never
            // follows a foe, produces a new contact or extends the hit.
            VERTEX+=travel*(smoothstep(0.,.32,phase)-1.);
            gleam=.88+.12*sin(phase*15.+seed*19.73);
        }
        void fragment(){
            ALBEDO=COLOR.rgb*gleam;
            EMISSION=COLOR.rgb*.16*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};
    static readonly Color Pink=new("f288b4"),Ivory=new("ffdfeb"),Edge=new("ac407e"),Shadow=new("6e2e5e");
    static float Seed(int i)=>((i*73+41)%211)/210f;

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float radius,
        bool release,bool bankai,bool finisher)
    {
        if(!GodotObject.IsInstanceValid(parent))return;
        // Values exactly mirror the previous SchoolSignatures Orchid layer.
        // Keep its world origin, aimed center, spread, stage/lifetime and
        // original near-target travel; only the individual blade art changes.
        var d=to-from;
        var forward=new Vector3(d.X,0,d.Z);
        if(forward.LengthSquared()<.01f)forward=new(fallback.X,0,fallback.Z);
        float reach=release?1.85f:Mathf.Clamp(forward.Length(),1.4f,20f);
        float spread=release?1.47f:radius>0?Mathf.Clamp(radius*.63f,.95f,3.4f):1.73f;
        if(finisher)spread*=1.13f;
        float z=release||radius>0?0:reach*.82f;
        Vector3 travelDirection=forward.Normalized();
        if(forward.LengthSquared()<.001f)forward=Vector3.Forward;
        else forward=forward.Normalized();
        Vector3 right=forward.Cross(Vector3.Up).Normalized();
        Vector3 pivot=forward*z;
        Vector3 travel=!release&&radius<=0?travelDirection*z:Vector3.Zero;
        int count=bankai?128:54,trailCount=bankai?12:6;
        float strength=bankai?1.16f:1f;
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        // Exact legacy vertex ceilings: peak 80*9+20*6=840;
        // Shikai 34*9+9*6=360. The density comes from smaller blades,
        // not adding overdraw, a particle emitter, or per-petal objects.
        void Vertex(Vector3 p,Color pigment,float born,float lane,float seed)
        {
            st.SetColor(pigment.SrgbToLinear());st.SetUV(new(born,1f));
            st.SetUV2(new(lane,seed));st.AddVertex(p);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color ink,float born,float lane,float seed)
        {Vertex(a,ink,born,lane,seed);Vertex(b,ink,born,lane,seed);Vertex(c,ink,born,lane,seed);}
        for(int i=0;i<count;i++)
        {
            int lane=i%3;
            int inLane=(count-lane+2)/3;
            float t=(i/3+.5f)/inLane;
            float q=Seed(i+9);
            // Layer ordered blade paths into a thin curved, rising current.
            // Space the three filaments with slight non-periodic scatter,
            // not huge slabs or a screen-sized pink energy disc.
            float a=-1.42f+4.90f*t+lane*.54f+(q-.5f)*.19f;
            float r=spread*Mathf.Min(.98f,.24f+.58f*t+.075f*lane+.045f*(q-.5f));
            float h=-.40f+t*1.91f+lane*.17f+.19f*Mathf.Sin(a*1.7f)+(Seed(i+4)-.5f)*.21f;
            Vector3 radial=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
            Vector3 tangent=(right*-Mathf.Sin(a)+forward*Mathf.Cos(a)+Vector3.Up*.20f).Normalized();
            Vector3 normal=tangent.Cross(new Vector3(.24f,1,.13f)).Normalized();
            if(normal.LengthSquared()<.01f)normal=right;
            Vector3 c=pivot+radial*r+Vector3.Up*h;
            float size=(.035f+.029f*Seed(i+7))*strength;
            Vector3 tip=c+tangent*size*1.34f,heel=c-tangent*size*.81f;
            Vector3 edge=c+normal*size*.32f+Vector3.Up*size*.075f;
            Vector3 face=c-normal*size*.27f-Vector3.Up*size*.045f;
            // Two slender discontinuous steel facets, visibly pink rather
            // than giant flower diamonds. A light cutting edge is deliberate.
            float born=.025f+t*.14f+lane*.035f+q*.04f;
            Color aInk=new Color(Pink.Lerp(Ivory,q*.67f),.88f);
            Color bInk=new Color(Edge.Lerp(Shadow,q*.52f),.82f);
            Tri(tip,edge,heel,aInk,born,lane,q);
            Tri(tip,heel,face,bInk,born,lane,q);
            // Short broken streaks only in the narrow current. Same total
            // triangle budget as the replaced old static ribbons.
            int row=i/3,trailPerLane=trailCount/3;
            if(row*trailPerLane/inLane!=(row+1)*trailPerLane/inLane)
            {
                var back=heel-tangent*size*(2.2f+1.1f*q);
                var glint=new Color(Ivory,.50f);
                Tri(back-normal*.003f,back+normal*.003f,heel+normal*.009f,glint,born,lane,q);
                Tri(back-normal*.003f,heel+normal*.009f,heel-normal*.009f,glint,born,lane,q);
            }
        }
        var mat=new ShaderMaterial{Shader=Flow};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("travel",travel);
        mat.SetShaderParameter("pivot",pivot);
        mat.SetShaderParameter("bankai",bankai?1f:0f);
        var fx=new MeshInstance3D{
            Name="OrchidFlowPetals",Mesh=st.Commit(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            // Keep the aimed translating layer alive for its entire route.
            ExtraCullMargin=Mathf.Max(3,travel.Length()+2)
        };
        parent.AddChild(fx,true);
        fx.GlobalPosition=from+Vector3.Up*(release?.69f:1.05f);
        float duration=release?(bankai?.83f:.61f):bankai?.69f:.49f;
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

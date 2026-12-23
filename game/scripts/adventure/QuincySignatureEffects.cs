using Godot;

namespace Adventure;

/// <summary>Original, timed attack drawings for the two priority Quincy schools.
/// The mirrored paths and fate marks reflect their real school conditions;
/// visuals never add a hit, target, resource mutation or collision.</summary>
internal static class QuincySignatureEffects
{
    internal static bool Has(string? key)=>key is "Polar Shift" or "Forked Future";
    static readonly Color Ice=new("57d8ff"),White=new("f0fbff"),Blue=new("18629e");
    static readonly Color Crimson=new("ef4658"),Blood=new("8d1734"),Ink=new("210d20"),Gold=new("eab8a1");
    static readonly Shader Timed = new() { Code = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
        uniform float phase=0.0;
        varying float envelope;
        void vertex() {
            float p=clamp((phase-UV.x)/max(.03,UV.y-UV.x),0.,1.);
            envelope=smoothstep(0.,.075,p)*(1.-smoothstep(.4,1.,p));
        }
        void fragment() {
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.12;
            ALPHA=COLOR.a*envelope;
        }
        """ };

    // Camera-facing ribbons are joined at authored endpoints; the outline
    // and bright centre use the same geometry so the shapes read as inked.
    sealed class Art : IDisposable
    {
        readonly SurfaceTool tool=new();
        readonly Vector3 facing,right,view;
        public Art(Vector3 direction,Vector3 cameraForward)
        {
            facing=direction.LengthSquared()>.0001f?direction.Normalized():Vector3.Forward;
            right=facing.Cross(Vector3.Up).Normalized();
            if(right.LengthSquared()<.001f)right=Vector3.Right;
            view=cameraForward.LengthSquared()>.001f?cameraForward.Normalized():Vector3.Back;
            tool.Begin(Mesh.PrimitiveType.Triangles);
        }
        public Vector3 P(float x,float y,float z)=>right*x+Vector3.Up*y+facing*z;
        void V(Vector3 v,Color color,float begin,float end)
        {
            tool.SetColor(color.SrgbToLinear());
            tool.SetUV(new(begin,end));
            tool.AddVertex(v);
        }
        public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color,float begin,float end)
        {V(a,color,begin,end);V(b,color,begin,end);V(c,color,begin,end);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float begin,float end)
        {Triangle(a,b,c,tint,begin,end);Triangle(a,c,d,tint,begin,end);}
        public void Ribbon(Vector3 a,Vector3 b,float wa,float wb,Color color,float begin=0,float end=1)
        {
            if(a.DistanceSquaredTo(b)<.000001f)return;
            var across=view.Cross(b-a).Normalized();
            if(across.LengthSquared()<.001f)across=right;
            Quad(a-across*wa,a+across*wa,b+across*wb,b-across*wb,color,begin,end);
        }
        public void Brush(Vector3 a,Vector3 b,float wa,float wb,Color dark,Color core,float begin=0,float end=1)
        {
            Ribbon(a,b,wa*1.24f,wb*1.24f,dark,begin,end);
            Ribbon(a+view*.014f,b+view*.014f,wa,wb,core,begin,end);
        }
        public void Arrow(float x,float y,float initial,float goal,float width,Color dark,Color core,float born,bool backwards)
        {
            float sign=backwards?-1:1;
            var tip=P(x*.20f,y,goal);
            var neck=P(x*.23f,y,goal-sign*.45f);
            var tail=P(x,y,initial);
            var midpoint=P(x*.64f,y,Mathf.Lerp(initial,goal,.5f));
            Brush(tail,midpoint,width*.40f,width,dark,core,born,.86f);
            Brush(midpoint,neck,width,width*.62f,dark,core,born+.06f,.90f);
            Brush(neck,tip,width*2.4f,0,dark,White,born+.11f,.96f);
            // Three slim arrowhead vanes, not a round beam.
            for(int i=-1;i<=1;i+=2)
                Brush(P(x*.30f+i*.21f,y,goal-sign*.85f),tip,width*.6f,0,dark,core,born+.11f,.96f);
        }
        public void Eye(float x,float y,float z,float size,float born)
        {
            var c=P(x,y,z);
            Vector3 Q(float a,float b)=>c+right*(a*size)+Vector3.Up*(b*size);
            // Rhombus with black centre, blood-red dual stroke, white slit.
            Triangle(Q(-1,0),Q(0,.60f),Q(1,0),Ink,born,.94f);
            Triangle(Q(-1,0),Q(1,0),Q(0,-.60f),Ink,born,.94f);
            Brush(Q(-1,0),Q(0,.60f),.014f,.032f,Blood,Crimson,born,.98f);
            Brush(Q(0,.60f),Q(1,0),.032f,.014f,Blood,Crimson,born,.98f);
            Brush(Q(1,0),Q(0,-.60f),.014f,.027f,Blood,Crimson,born,.98f);
            Brush(Q(0,-.60f),Q(-1,0),.027f,.014f,Blood,Crimson,born,.98f);
            Brush(Q(0,-.38f),Q(0,.39f),.031f,.031f,Crimson,Gold,born+.03f,.98f);
            Ribbon(Q(-.33f,0),Q(.33f,0),.013f,.013f,Crimson,born+.02f,.92f);
        }
        public ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal static void Draw(Node3D parent,string name,Vector3 from,Vector3 to,
        Vector3 forward,Vector3 cameraForward,int id,bool peak)
    {
        if(!Has(name) || id is not (11 or 12))return;
        bool finale=id==12,royal=name=="Forked Future";
        var direction=to-from;
        if(direction.LengthSquared()<.001f)direction=forward;
        var reach=Mathf.Clamp((to-from).Length(),1.1f,20f);
        using var art=new Art(direction,cameraForward);
        if(!royal)
        {
            // Mirror Arrow: white-blue arrow with mirrored afterimages.
            float width=finale?.12f:.065f;
            art.Arrow(0,0,0,reach,width,Blue,Ice,0,false);
            foreach(int s in new[]{-1,1})
            {
                float x=s*(finale?.92f:.37f);
                art.Arrow(x,finale?.31f:.11f,.24f,reach,width*.66f,Blue,Ice,.06f,false);
                if(finale)
                {
                    // Reverse Injury: opposing fletch paths return from the
                    // mark toward the archer as the bounded healing resolves.
                    art.Arrow(x*.78f,-.31f,reach,.05f,width*.45f,Blue,White,.15f,true);
                    var left=art.P(x*.72f,-.63f,reach-.1f);
                    var top=art.P(-x*.30f,.75f,reach-.1f);
                    art.Brush(left,top,.022f,0,Blue,White,.13f,.97f);
                }
            }
            if(finale && peak)
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.Tau/5;
                    art.Brush(art.P(Mathf.Cos(a)*.15f,Mathf.Sin(a)*.15f,reach),
                        art.P(Mathf.Cos(a)*1.03f,Mathf.Sin(a)*1.03f,reach),.033f,0,Blue,Ice,.23f,.97f);
                }
        }
        else
        {
            // First Omen: foresight eyes mark the incoming branch. Chosen
            // Ending: narrow tracks collapse on the marked foe, ink edges
            // and pointed crimson fissures rather than a generic glow.
            int count=finale?5:3;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)(count-1),x=(t-.5f)*(finale?2.55f:1.40f);
                float y=(i%2==0?.60f:-.18f),z=reach*(.76f+.20f*t);
                art.Eye(x,y,z,finale?.36f:.24f,.04f+.06f*i);
                var end=art.P(x*.15f,0,reach);
                var start=art.P(x,y,z-reach*.28f);
                var kink=art.P(x*.65f,y*.50f,Mathf.Lerp(z,reach,.48f));
                art.Brush(start,kink,.04f,finale?.13f:.07f,Ink,Crimson,.10f+.04f*i,.86f);
                art.Brush(kink,end,finale?.13f:.07f,0,Ink,Crimson,.14f+.035f*i,.96f);
            }
            var tip=art.P(0,0,reach);
            art.Brush(art.P(0,0,0),tip,finale?.066f:.035f,0,Ink,Blood,0,.79f);
            if(finale && peak)
                art.Eye(0,1.17f,reach,.69f,.28f);
        }

        var material=new ShaderMaterial{Shader=Timed};
        material.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D{
            Name=royal?"QuincySignature_Almighty":"QuincySignature_Antithesis",
            Position=from+Vector3.Up*1.10f,Mesh=art.Bake(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=4
        };
        parent.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(p=>material.SetShaderParameter("phase",p)),0f,1f,finale?.72f:.46f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

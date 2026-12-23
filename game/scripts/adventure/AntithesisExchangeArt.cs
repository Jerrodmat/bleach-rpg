using Godot;

namespace Adventure;

// Pure presentation of a successfully committed two-point injury exchange.
// The caller has already allocated the existing integer damage + real heal.
// No entry from generic cast art, target searches, hitboxes or delayed events.
internal static class AntithesisExchangeArt
{
    static readonly Color Ink=new("22233c"), Amethyst=new("a488f7"), Violet=new("6859bb"),
        Ice=new("80e3ff"), White=new("f3fcff"), Blue=new("206da5");
    static readonly Shader Timed=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 target_offset=vec3(0.);
        uniform float return_damage=0.;
        uniform float restored_hp=0.;
        uniform bool peak=false;
        varying float age;
        varying float layer;
        varying float position_in_lane;
        varying float fade;
        void vertex(){
            layer=UV2.x;
            position_in_lane=UV2.y;
            age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            fade=smoothstep(0.,.045,age)*(1.-smoothstep(.46,1.,age));
            if(layer<1.5){
                vec3 c=layer<.5?vec3(0.):target_offset;
                // Both actual endpoints are already visibly born at the
                // transaction tick. Paired mirrored facets gather inward.
                float reveal=mix(1.,.66,smoothstep(.28,.92,age));
                VERTEX=c+(VERTEX-c)*reveal;
            }
        }
        void fragment(){
            float rim=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),1.6);
            float bright=1.;
            if(layer>1.5&&layer<3.5){
                // One opposite-flowing highlight along each matte lane;
                // no delayed projectile or second contact is displayed.
                float direction=layer<2.5?position_in_lane:1.-position_in_lane;
                bright=.35+.65*exp(-24.*pow(direction-clamp(phase*2.2,0.,1.),2.));
            }
            float weight=layer<1.5?(layer<.5?restored_hp:return_damage):
                ((layer==2.||layer==4.)?return_damage:restored_hp);
            float share=clamp(weight/max(1.,return_damage+restored_hp),0.,1.);
            vec3 ink=mix(COLOR.rgb,vec3(.85,.95,1.),rim*.12);
            ALBEDO=ink;
            EMISSION=ink*(peak?.24:.19)*bright*fade;
            ALPHA=COLOR.a*fade*bright*mix(.72,1.,share);
        }
        """};

    sealed class Exchange : IDisposable
    {
        readonly SurfaceTool mesh=new();
        public Exchange()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>mesh.Dispose();
        void V(Vector3 p,Color c,float start,float end,int layer,float along)
        {mesh.SetColor(c.SrgbToLinear());mesh.SetUV(new(start,end));mesh.SetUV2(new(layer,along));mesh.AddVertex(p);}
        public void T(Vector3 a,Vector3 b,Vector3 c,Color tint,float start,float end,int layer,float u=0,float v=0,float w=0)
        {V(a,tint,start,end,layer,u);V(b,tint,start,end,layer,v);V(c,tint,start,end,layer,w);}
        public void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float start,float end,int layer,float u,float v)
        {T(a,b,c,tint,start,end,layer,u,u,v);T(a,c,d,tint,start,end,layer,u,v,v);}
        public void Crystal(Vector3 bottom,Vector3 top,Vector3 side,Vector3 depth,float width,float thick,
            Color ink,Color color,float start,float end,int layer,float along)
        {
            // Closed eight-face faceted lozenge. Actual 3D depth, not
            // camera-facing slashes. Positive width/depth preserve volume.
            var center=bottom.Lerp(top,.46f);
            Vector3[] middle=[center+side*width,center+depth*thick,center-side*width,center-depth*thick];
            for(int i=0;i<4;i++)
            {
                int k=(i+1)%4;
                T(bottom,middle[k],middle[i],i%2==0?ink:color,start,end,layer,along,along,along);
                T(top,middle[i],middle[k],i%2==0?color:White,start,end,layer,along,along,along);
            }
        }
        public ArrayMesh Finish(){mesh.GenerateNormals();return mesh.Commit();}
    }

    internal static void Draw(Node3D world,Vector3 playerFeet,Vector3 foeFeet,Vector3 fallback,
        int returnDamage,float heal,bool peak)
    {
        // Only the true positive allocation can create a visual.
        var hit=foeFeet-playerFeet;
        if(returnDamage<=0||heal<=0||!float.IsFinite(heal+hit.X+hit.Y+hit.Z))return;
        float length=hit.Length();
        var axis=length>.001f?hit/length:fallback.Normalized();
        if(axis.LengthSquared()<.01f)axis=Vector3.Forward;
        var side=axis.Cross(Vector3.Up).Normalized();
        if(side.LengthSquared()<.001f)side=Vector3.Right;
        var up=side.Cross(axis).Normalized();
        using var art=new Exchange();

        // Two matched open reishi lenses frame the actual two people. The
        // rose-violet target receives the wound; blue-white source gets
        // the recovery. No solid full-screen glass or fake armor.
        float lens=peak?.88f:.72f;
        int count=peak?8:6;
        void Lens(Vector3 center,int layer,int sign,Color dark,Color light)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.Tau/count+sign*.18f;
                Vector3 radial=side*Mathf.Cos(a)+up*Mathf.Sin(a);
                Vector3 tangent=-side*Mathf.Sin(a)+up*Mathf.Cos(a);
                // Distinct open faceted braces point inward toward each
                // actual torso; opposite axial pitch forms a mirrored pair.
                var outer=center+radial*lens-axis*(sign*.075f);
                var inner=center+radial*(lens*.64f)+axis*(sign*.10f);
                art.Crystal(outer,inner,tangent,axis,lens*.115f,.082f,
                    dark,light,-.055f,.80f,layer,0);
                // A second opposing facet extends the open angular frame
                // circumferentially without occupying the actor silhouette.
                var a0=center+radial*(lens*.98f)+tangent*(lens*.12f);
                var a1=center+radial*(lens*.87f)+tangent*(lens*.27f);
                art.Crystal(a0,a1,radial,axis,lens*.043f,.053f,
                    light,White,-.045f,.74f,layer,0);
            }
        }
        Lens(Vector3.Zero,0,-1,Blue,Ice);
        Lens(hit,1,1,Violet,Amethyst);

        // Two separated curved transfer traces (four closed real tube
        // sides each). No line sweeps enemies, and no visual projectile
        // remains capable of applying damage. Both point to actual pair.
        float bow=Mathf.Min(length*.26f,peak?.79f:.59f);
        Vector3 Lane(float t,int sign)=>hit*t+side*(sign*bow*Mathf.Sin(t*Mathf.Pi))+
            up*(sign*bow*.31f*Mathf.Sin(t*Mathf.Tau));
        void Trace(int sign,int layer,Color tone,Color arrow)
        {
            const int steps=12,sides=4;
            Vector3 P(int i,int n)
            {
                float t=i/(float)steps,a=(n%sides)*Mathf.Tau/sides;
                var tangent=(Lane(Mathf.Min(1,t+.01f),sign)-Lane(Mathf.Max(0,t-.01f),sign)).Normalized();
                var x=tangent.Cross(up).Normalized();if(x.LengthSquared()<.01f)x=side;
                var z=x.Cross(tangent).Normalized();
                float w=.016f+.028f*Mathf.Sin(t*Mathf.Pi);
                return Lane(t,sign)+(x*Mathf.Cos(a)+z*Mathf.Sin(a))*w;
            }
            for(int i=0;i<steps;i++)for(int n=0;n<sides;n++)
                art.Q(P(i,n),P(i,n+1),P(i+1,n+1),P(i+1,n),new Color(n%2==0?tone:arrow,.66f),
                    -.035f,.63f,layer,i/(float)steps,(i+1)/(float)steps);
            for(int n=1;n<sides-1;n++)
            {
                art.T(P(0,0),P(0,n+1),P(0,n),tone,-.035f,.63f,layer,0,0,0);
                art.T(P(steps,0),P(steps,n),P(steps,n+1),tone,-.035f,.63f,layer,1,1,1);
            }
            // Three directional faceted reishi chevrons on each trace.
            // Their stagger simply traces the completed instantaneous
            // transaction, not another new arrow reaching a target.
            bool outbound=sign>0;
            for(int i=0;i<3;i++)
            {
                float t=outbound?.23f+i*.25f:.77f-i*.25f;
                var tangent=(Lane(Mathf.Min(1,t+.02f),sign)-Lane(Mathf.Max(0,t-.02f),sign)).Normalized();
                var n=tangent.Cross(up).Normalized();if(n.LengthSquared()<.01f)n=side;
                var z=n.Cross(tangent).Normalized();
                var point=Lane(t,sign);
                float span=Mathf.Min(.24f,length*.10f);
                float s=outbound?1:-1;
                art.Crystal(point-tangent*(span*.52f*s),point+tangent*(span*.82f*s),
                    n,z,.068f,.053f,tone,arrow,.015f+i*.055f,.72f,layer+2,t);
            }
        }
        // Collocated actor feet still get the true two endpoint accents, but
        // no invalid tube, arbitrary direction or phantom travel.
        if(length>.12f){Trace(1,2,Violet,Amethyst);Trace(-1,3,Blue,Ice);}

        var mat=new ShaderMaterial{Shader=Timed};
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("target_offset",hit);
        mat.SetShaderParameter("return_damage",(float)returnDamage);
        mat.SetShaderParameter("restored_hp",heal);mat.SetShaderParameter("peak",peak);
        var cue=new MeshInstance3D{Name="AntithesisExchange",Mesh=art.Finish(),MaterialOverride=mat,
            Position=playerFeet+Vector3.Up*1.10f,ExtraCullMargin=2,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        world.AddChild(cue);
        var tween=cue.CreateTween();
        tween.TweenMethod(Callable.From<float>(p=>mat.SetShaderParameter("phase",p)),0f,1f,.76f);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}

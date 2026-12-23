using Godot;

namespace Adventure;

// Segunda Lanza is one immediate energy-spear contact, not a delayed projectile
// hit or another Cero beam. All following geometry is an authored afterimage.
internal static class SegundaLanzaArt
{
    static readonly Color Jade=new("38ffa1"), White=new("ecfff3"), Pine=new("125b48"), Ink=new("081f25");
    static readonly Shader Timed=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 impact_position=vec3(0.);
        uniform float cast_range=0.;
        varying float envelope;
        varying float layer;
        void vertex(){
            layer=UV2.x;
            float p=clamp((phase-UV.x)/max(.02,UV.y-UV.x),0.,1.);
            envelope=smoothstep(0.,.045,p)*(1.-smoothstep(.27,1.,p));
            if(layer<.5){
                // The physical impression is already at actual contact
                // when phase=0. It dissolves inward, never travels as a
                // second apparently damaging projectile.
                VERTEX=impact_position+(VERTEX-impact_position)*mix(1.,.72,smoothstep(.12,.9,p));
            }else if(layer<1.5){
                // A sharp after-trace follows the spear, not a sustained
                // full-width beam or a second hit event.
                VERTEX=impact_position+(VERTEX-impact_position)*mix(1.,.15,smoothstep(.0,.90,p));
            }else if(layer<3.5){
                VERTEX=impact_position+(VERTEX-impact_position)*mix(.30,1.,smoothstep(0.,.70,p));
            }
        }
        void fragment(){
            float rim=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),1.8);
            vec3 c=mix(COLOR.rgb,vec3(.85,1.,.90),rim*(layer<.5?.18:.06));
            ALBEDO=c;
            EMISSION=c*(layer<.5?.26:.14)*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};

    sealed class InkMesh:IDisposable
    {
        readonly SurfaceTool mesh=new();
        public InkMesh()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>mesh.Dispose();
        void V(Vector3 p,Color c,float start,float end,int layer)
        {mesh.SetColor(c.SrgbToLinear());mesh.SetUV(new(start,end));mesh.SetUV2(new(layer,0));mesh.AddVertex(p);}
        public void T(Vector3 a,Vector3 b,Vector3 c,Color paint,float start,float end,int layer)
        {V(a,paint,start,end,layer);V(b,paint,start,end,layer);V(c,paint,start,end,layer);}
        public void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color paint,float start,float end,int layer)
        {T(a,b,c,paint,start,end,layer);T(a,c,d,paint,start,end,layer);}
        public ArrayMesh Finish(){mesh.GenerateNormals();return mesh.Commit();}
    }

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float range)
    {
        var hit=to-from;
        float length=hit.Length();
        if(!float.IsFinite(length)||range<=0)return;
        var axis=length>.001f?hit/length:fallback.Normalized();
        if(axis.LengthSquared()<.01f)axis=Vector3.Forward;
        var side=axis.Cross(Vector3.Up).Normalized();
        if(side.LengthSquared()<.01f)side=Vector3.Right;
        var up=side.Cross(axis).Normalized();
        using var art=new InkMesh();

        // Compact double-ended spear volume, faceted green-black shoulders
        // and white energy ridge. Its tapered tip is precisely at the real
        // selected contact. No stretched wand from hand to victim.
        const int sides=8;
        float span=Mathf.Min(2.8f,Mathf.Max(.015f,length*.90f));
        float[] t=[0,.13f,.27f,.41f,.60f,.74f,.87f,1];
        float[] r=[.003f,.19f,.070f,.047f,.050f,.082f,.26f,.003f];
        float width=Mathf.Clamp(length*.28f,.015f,1f);
        Vector3 P(int row,int n)
        {
            float a=(n%sides)*Mathf.Tau/sides;
            return hit-axis*(span*(1-t[row]))+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*r[row]*width;
        }
        Color Tone(int n)=>n switch {0=>White,1=>Jade,2=>Pine,3=>Ink,4=>Pine,5=>Jade,6=>White,_=>Jade};
        for(int row=0;row<t.Length-1;row++)for(int n=0;n<sides;n++)
            art.Q(P(row,n),P(row,n+1),P(row+1,n+1),P(row+1,n),Tone(n),-.05f,.54f,0);
        for(int n=1;n<sides-1;n++)
        {
            art.T(P(0,0),P(0,n+1),P(0,n),Pine,-.05f,.54f,0);
            int end=t.Length-1;art.T(P(end,0),P(end,n),P(end,n+1),White,-.05f,.54f,0);
        }

        // Four narrow broken after-traces with individual dimensional kinks.
        // Start behind the real contact and collapse toward its exact point.
        for(int spiral=0;spiral<4;spiral++)for(int i=0;i<16;i++)
        {
            Vector3 Trace(int step)
            {
                float u=step/16f;
                float a=spiral*Mathf.Pi/2+u*Mathf.Tau*1.55f+((step&1)==0?.22f:-.22f);
                float rad=Mathf.Min(.20f,length*.12f)*Mathf.Sin(u*Mathf.Pi);
                return hit*u+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*rad;
            }
            var a=Trace(i);var b=Trace(i+1);var w=(b-a).Cross(axis).Normalized();
            if(w.LengthSquared()<.01f)w=side;
            w*=Mathf.Min(.013f,length*.025f);
            art.Q(a-w,a+w,b+w,b-w,new Color(spiral%2==0?Jade:White,.68f),-.035f,.36f,1);
        }

        // Preserve the established two conspicuous immediate rings and
        // their exact timing channels. On the extreme outer edge nudge the
        // rings at most 0.12m inward so their entire volume remains in reach.
        float setback=Mathf.Min(.12f,length*.06f);
        var ringCenter=hit-axis*(length>range-.15f?setback:0);
        float ceiling=Mathf.Sqrt(Mathf.Max(0,range*range-ringCenter.LengthSquared()));
        void Ring(float radius,float thickness,Color hue,float end)
        {
            radius=Mathf.Max(.004f,Mathf.Min(radius,ceiling*.995f));
            float inside=Mathf.Max(radius*.65f,radius-thickness);
            Vector3 R(float a,float rr)=>ringCenter+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*rr;
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.Tau/24,b=(i+1)*Mathf.Tau/24;
                art.Q(R(a,inside),R(a,radius),R(b,radius),R(b,inside),hue,-.04f,end,3);
            }
        }
        Ring(1.84f,.08f,Jade,.81f);
        Ring(.82f,.11f,White,.33f);

        bool Fits(Vector3 p)=>(p-hit).Length()<=2.6f&&p.Length()<=range+.002f;
        // Real 3D pressure splinters around the hit (not a flat explosion
        // card). Near boundary skip fragments outside either actual sphere.
        for(int i=0;i<22;i++)
        {
            float y=1-2*(i+.5f)/22;
            float angle=i*2.399963f;
            float xy=Mathf.Sqrt(Mathf.Max(0,1-y*y));
            var n=side*(Mathf.Cos(angle)*xy)+up*(Mathf.Sin(angle)*xy)+axis*y;
            var aside=n.Cross(axis).Normalized();if(aside.LengthSquared()<.01f)aside=side;
            var normal=aside.Cross(n);
            float reach=1.62f+.68f*((i*47%103)/103f);
            var a=hit+n*.24f;
            var b=hit+n*(reach*.55f)+aside*.105f;
            var c=hit+n*(reach*.55f)+normal*.085f;
            var d=hit+n*reach;
            if(!new[]{a,b,c,d}.All(Fits))continue;
            float start=-.035f+i*.002f;
            art.T(a,b,c,Pine,start,.84f,2);
            art.T(a,d,b,Jade,start,.84f,2);
            art.T(a,c,d,White,start,.84f,2);
            art.T(b,d,c,Jade,start,.84f,2);
        }

        // White initial compact impact cross on exact primary. This exists
        // in addition to the born rings, even at a glancing range edge.
        float spark=Mathf.Min(.23f,Mathf.Max(.04f,length*.15f));
        foreach(var n in new[]{side,up,-side,-up})
        {
            var a=hit-axis*.018f;var b=a+n*spark;
            var c=a+n*spark*.43f+axis.Cross(n)*.032f;
            if(Fits(a)&&Fits(b)&&Fits(c))art.T(hit,c,b,White,-.05f,.25f,2);
        }

        // Actual local 2.6m floor perimeter. Vertices test the same Burst
        // predicate before presentation elevation, including overall range.
        for(int i=0;i<64;i++)
        {
            float a=i*Mathf.Tau/64,b=(i+1)*Mathf.Tau/64;
            Vector3 R(float t,float rr)=>hit+new Vector3(Mathf.Cos(t)*rr,0,Mathf.Sin(t)*rr);
            var pts=new[]{R(a,2.54f),R(a,2.6f),R(b,2.6f),R(b,2.54f)};
            if(!pts.All(p=>SchoolPlay.Contains(Area.Burst,new(hit.X,hit.Y,hit.Z),
                new(p.X,p.Y,p.Z),range,.002f)))continue;
            art.Q(pts[0]-Vector3.Up,pts[1]-Vector3.Up,pts[2]-Vector3.Up,pts[3]-Vector3.Up,
                new Color(Jade,.68f),-.04f,.90f,4);
        }

        var mat=new ShaderMaterial{Shader=Timed};
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("impact_position",hit);
        mat.SetShaderParameter("cast_range",range);
        var cue=new MeshInstance3D{Name="ArrancarSignature_BlackAntlers",Mesh=art.Finish(),MaterialOverride=mat,
            Position=from+Vector3.Up*1.10f,ExtraCullMargin=3,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(cue);
        var tween=cue.CreateTween();
        tween.TweenMethod(Callable.From<float>(p=>mat.SetShaderParameter("phase",p)),0f,1f,.96f);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}

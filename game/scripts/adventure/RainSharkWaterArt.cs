using Godot;

namespace Adventure;

// Harribel's other existing school: La Gota / Cascada. The point art
// stays on one real aim; the game-original wide finale matches the
// existing authoritative 60-degree Fan, not Flood Shark's target Burst.
internal static class RainSharkWaterArt
{
    static readonly Shader Water=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_prepass_alpha,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform bool finale=false;
        uniform float cast_range=0.;
        varying float age;
        varying float channel;
        varying float fade;
        varying float grain;
        void vertex(){
            channel=UV2.x;
            grain=UV2.y;
            age=clamp((phase-UV.x)/max(.025,UV.y-UV.x),0.,1.);
            if(channel<1.5){
                // Homothetic expansion along the whole real cone: even
                // animated leading droplets stay within the same reach
                // and half angle. No visual projectile owns a hit event.
                float travel=smoothstep(.005,.33,phase);
                VERTEX*=mix(.035,1.,travel);
            }
            fade=smoothstep(0.,.05,age)*(1.-smoothstep(channel>1.5?.25:.42,1.,age));
        }
        void fragment(){
            float rim=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),2.);
            float flow=.5+.5*sin(grain*31.-phase*(18.+cast_range*.12));
            vec3 ink=COLOR.rgb;
            if(channel<1.5)ink=mix(ink,vec3(.70,.92,1.),.11*rim+.075*flow);
            ALBEDO=ink;
            EMISSION=ink*(channel<1.5?(finale?.18:.13):.22)*fade;
            ALPHA=COLOR.a*fade;
        }
        """};
    static readonly Color Deep=new("17395e"),WaterBlue=new("2387bb"),
        Cyan=new("49c4ec"),Foam=new("e1fcff");

    sealed class Spray : IDisposable
    {
        readonly SurfaceTool mesh=new();
        public Spray()=>mesh.Begin(Mesh.PrimitiveType.Triangles);
        public void Dispose()=>mesh.Dispose();
        void V(Vector3 p,Color c,float born,float death,int channel,float k)
        {
            mesh.SetColor(c.SrgbToLinear());mesh.SetUV(new(born,death));
            mesh.SetUV2(new(channel,k));mesh.AddVertex(p);
        }
        public void T(Vector3 a,Vector3 b,Vector3 c,Color paint,float born,float death,int channel,float k=0)
        {V(a,paint,born,death,channel,k);V(b,paint,born,death,channel,k);V(c,paint,born,death,channel,k);}
        public void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color paint,float born,float death,int channel,float k=0)
        {T(a,b,c,paint,born,death,channel,k);T(a,c,d,paint,born,death,channel,k);}
        public void Loft(Vector3[] centers,Vector3 across,Vector3 up,float[] widths,float[] depths,
            float born,float end,int channel,float alpha)
        {
            const int sides=6;
            Vector3 P(int r,int i)
            {
                float a=(i%sides)*Mathf.Tau/sides;
                return centers[r]+across*(widths[r]*Mathf.Cos(a))+up*(depths[r]*Mathf.Sin(a));
            }
            Color C(int i)=>new(i is 1 or 2?Cyan:i==3?Foam:i==4?WaterBlue:Deep,alpha);
            for(int r=0;r<centers.Length-1;r++)for(int i=0;i<sides;i++)
                Q(P(r,i),P(r,i+1),P(r+1,i+1),P(r+1,i),C(i),born,end,channel,r/(float)(centers.Length-1));
            for(int i=1;i<sides-1;i++)
            {
                int r=centers.Length-1;
                T(P(0,0),P(0,i+1),P(0,i),new Color(Deep,alpha),born,end,channel);
                T(P(r,0),P(r,i),P(r,i+1),new Color(Cyan,alpha),born,end,channel,1);
            }
        }
        public ArrayMesh Finish(){mesh.GenerateNormals();return mesh.Commit();}
    }

    internal static void Draw(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,int id,float range,bool peak)
    {
        if(id is not (11 or 12)||!GodotObject.IsInstanceValid(parent))return;
        bool finale=id==12;
        Vector3 aim=to-from;
        float length=aim.Length();
        if(!float.IsFinite(length)||range<=0)return;
        Vector3 axis=length>.001f?aim/length:fallback.Normalized();
        if(axis.LengthSquared()<.01f)axis=Vector3.Forward;
        length=Mathf.Clamp(length,.25f,range);
        Vector3 side=axis.Cross(Vector3.Up).Normalized();
        if(side.LengthSquared()<.01f)side=Vector3.Right;
        Vector3 up=side.Cross(axis).Normalized();
        Vector3 Lane(float angle)=>axis*Mathf.Cos(angle)+side*Mathf.Sin(angle);
        Vector3 Across(float a)=>side*Mathf.Cos(a)-axis*Mathf.Sin(a);
        using var art=new Spray();

        void Drop(Vector3 direction,Vector3 across,float terminal,float span,float width,float shift,float born)
        {
            // Closed teardrop with bulky middle, sharply tapered rear/tip.
            // Every lane is a genuine water volume viewed at chase angle.
            span=Mathf.Min(span,terminal*.78f);
            float[] t=[0,.22f,.55f,.82f,1];
            float[] w=[.045f,.33f,1,.61f,.028f];
            Vector3[] centers=t.Select(q=>direction*(terminal-span+span*q)+across*shift).ToArray();
            art.Loft(centers,across,up,w.Select(x=>x*width).ToArray(),
                w.Select(x=>x*width*.72f).ToArray(),born,.79f,0,peak?.86f:.78f);
        }
        if(!finale)
        {
            float end=length*.995f;
            float span=Mathf.Min(.72f,.17f*length);
            for(int i=0;i<3;i++)
                Drop(axis,side,end-span*1.20f*i,span,
                    Mathf.Min(.17f-.025f*i,length*.17f),0,.01f*i);
            // Two fine transparent pressure traces share the same one
            // target axis. Not a secondary swept arc or any extra victims.
            foreach(int s in new[]{-1,1})
            {
                var a=axis*(end*.025f)+side*(s*.012f);
                var b=axis*(end*.88f)+side*(s*Mathf.Min(.072f,length*.075f));
                art.Q(a-up*.009f,a+up*.009f,b+up*.014f,b-up*.014f,
                    new Color(Cyan,.52f),0,.73f,1);
            }
        }
        else
        {
            // Seven pressure lances spread across the whole accepted fan.
            // The inner tubes remain thin near the hand, then swell and
            // taper into individual water-dart heads. Empty lanes are
            // water pressure, never fabricated victim impact marks.
            const int n=7;
            for(int i=0;i<n;i++)
            {
                float a=Mathf.DegToRad(Mathf.Lerp(-25f,25f,i/(float)(n-1)));
                var direction=Lane(a);var across=Across(a);
                float end=range*(.91f+.035f*Mathf.Cos(a*3f));
                float[] t=[.025f,.12f,.29f,.48f,.72f,.93f];
                float[] widths=[.012f,.036f,.074f,.105f,.076f,.018f];
                var centers=t.Select(q=>direction*(end*q)).ToArray();
                art.Loft(centers,across,up,widths,widths.Select(x=>x*.65f).ToArray(),.01f,.82f,1,.49f);
                Drop(direction,across,end,1.68f,peak?.19f:.16f,0,.009f*i);
            }
            // Immediate transparent pressure perimeter in the exact 3D
            // 60-degree aim plane. Original ground ShowFootprint remains.
            const int steps=32;
            float half=Mathf.Pi/6;
            for(int i=0;i<steps;i++)
            {
                var a=Lane(Mathf.Lerp(-half,half,i/(float)steps));
                var b=Lane(Mathf.Lerp(-half,half,(i+1)/(float)steps));
                art.Q(a*(range-.035f),a*range,b*range,b*(range-.035f),
                    new Color(Cyan,.26f),0,.54f,2);
            }
            foreach(int s in new[]{-1,1})
            {
                var a=Lane(s*half);var b=Lane(s*(half-.012f));
                art.Q(a*.055f,a*range,b*range,b*.055f,
                    new Color(Cyan,.23f),0,.54f,2);
            }
        }
        // The single admitted primary aim gets a restrained immediate
        // local ripple, even before the travelling ink reaches full scale.
        // It is not a late hit, nor an effect on unconfirmed rim victims.
        float r=Mathf.Min(.14f,length*.13f),d=length-r*.9f;
        Vector3 center=axis*d;
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.Tau/8,b=(i+1)*Mathf.Tau/8;
            Vector3 E(float t,float rad)=>center+side*(Mathf.Cos(t)*rad)+up*(Mathf.Sin(t)*rad);
            art.Q(E(a,r*.76f),E(a,r),E(b,r),E(b,r*.76f),new Color(Foam,.64f),0,.43f,3);
        }
        var mat=new ShaderMaterial{Shader=Water};
        mat.SetShaderParameter("phase",0f);mat.SetShaderParameter("finale",finale);
        mat.SetShaderParameter("cast_range",range);
        var fx=new MeshInstance3D{Name=$"AQSupplemental_RainShark_{id}",Mesh=art.Finish(),
            MaterialOverride=mat,ExtraCullMargin=range+.5f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(fx,true);fx.GlobalPosition=from+Vector3.Up*1.10f;
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,finale?.88f:.62f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

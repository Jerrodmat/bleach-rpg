using Godot;
using System;

namespace Adventure;

/// <summary>
/// Stage-aware, presentation-only Zanpakuto effects. Geometry is generated once per
/// cast, and the GPU animates it; the combat system remains the sole hit authority.
/// All meshes and shaders are original, and no assets are loaded from the network.
/// </summary>
internal static partial class ZanInkCinematics
{
    const float Tau=Mathf.Tau;
    static readonly Shader Paint=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.0;
        uniform vec3 flight=vec3(0.);
        uniform bool moving=false;
        uniform float swirl=0.;
        uniform float lift=0.;
        varying float fade;
        varying vec2 brush;
        void vertex(){
            float age=clamp((phase-UV.x)/max(0.025,UV.y-UV.x),0.0,1.0);
            fade=smoothstep(0.,.055,age)*(1.-smoothstep(.44,1.,age));
            brush=UV2;
            if(abs(swirl)>0.001){
                float angle=swirl*phase;
                float cs=cos(angle),sn=sin(angle);
                VERTEX.xz=vec2(VERTEX.x*cs-VERTEX.z*sn,VERTEX.x*sn+VERTEX.z*cs);
            }
            VERTEX.y+=lift*smoothstep(.12,1.,phase);
            if(moving){
                // Fast launch, decelerating tail. This is strictly visual motion.
                float distance_progress=1.-pow(1.-smoothstep(.025,.56,phase),2.);
                VERTEX+=flight*(distance_progress-1.);
            }
        }
        void fragment(){
            float gain=.86+.14*sin(brush.y*57.+phase*9.);
            ALBEDO=COLOR.rgb*gain;
            EMISSION=COLOR.rgb*(.26+.28*fade);
            ALPHA=COLOR.a*fade;
        }
        """};

    readonly record struct Frame(Vector3 Forward,Vector3 Right,Vector3 Up)
    {
        public Vector3 At(float x,float y,float z)=>Right*x+Up*y+Forward*z;
        public static Frame Make(Vector3 direction,Vector3 fallback)
        {
            var f=direction.LengthSquared()>.0001f?direction.Normalized():fallback.Normalized();
            if(f.LengthSquared()<.01f)f=Vector3.Forward;
            var r=f.Cross(Vector3.Up).Normalized();
            if(r.LengthSquared()<.01f)r=Vector3.Right;
            return new(f,r,r.Cross(f).Normalized());
        }
    }

    sealed class PaintMesh:IDisposable
    {
        readonly SurfaceTool surface=new();
        int triangles;
        public PaintMesh()=>surface.Begin(Mesh.PrimitiveType.Triangles);
        public int Triangles=>triangles;
        public void Dispose()=>surface.Dispose();
        // SurfaceTool retains the last color/UV until changed. Set them
        // before the first vertex (which establishes the mesh format),
        // then only when a primitive's paint or timing actually changes.
        // UV2 still varies at each corner. Keep the native builder and
        // per-cast ownership; no extra managed arrays or shared geometry.
        bool hasFace;
        Color lastInk;
        Vector2 lastTiming;
        void Face(Color ink,float start,float end)
        {
            var timing=new Vector2(start,end);
            if(!hasFace || !lastInk.Equals(ink))
            {
                surface.SetColor(ink.SrgbToLinear());
                lastInk=ink;
            }
            if(!hasFace || !lastTiming.Equals(timing))
            {
                surface.SetUV(timing);
                lastTiming=timing;
            }
            hasFace=true;
        }
        void Vertex(Vector3 point,Vector2 brush)
        {
            surface.SetUV2(brush);
            surface.AddVertex(point);
        }
        void TriangleVertices(Vector3 a,Vector3 b,Vector3 c)
        {
            triangles++;
            Vertex(a,new(0,0));Vertex(b,new(1,.5f));Vertex(c,new(.5f,1));
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color,float start,float end)
        {
            Face(color,start,end);
            TriangleVertices(a,b,c);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ink,float start,float end)
        {
            Face(ink,start,end);
            TriangleVertices(a,b,c);TriangleVertices(a,c,d);
        }
        public void Ribbon(Vector3 a,Vector3 b,Vector3 side,float w0,float w1,Color ink,float start,float end)
        {
            Quad(a-side*w0,a+side*w0,b+side*w1,b-side*w1,ink,start,end);
        }
        public ArrayMesh Bake()=>surface.Commit();
    }

    static Color Alpha(Color c,float a)=>new(c,a);
    static float Hash(int i)=>((i*73+41)%211)/210f;
    static Vector3 Ring(Frame f,float a,float radius,float y,float z=0)=>f.At(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius+z);
    static void Arc(PaintMesh p,Frame f,float radius,float elevation,float width,Color ink,float begin,float end,float start=0,float span=Tau)
    {
        const int count=52;
        for(int i=0;i<count;i++)
        {
            float a=start+span*i/count,b=start+span*(i+1)/count;
            p.Quad(Ring(f,a,radius-width,elevation),Ring(f,a,radius+width,elevation),
                Ring(f,b,radius+width,elevation),Ring(f,b,radius-width,elevation),ink,begin,end);
        }
    }
    static void Spawn(Node3D parent,PaintMesh mesh,Vector3 position,float duration,Vector3 travel=default,float swirl=0f,float lift=0f,string name="ZanInkFx",float delay=0)
    {
        if(mesh.Triangles==0 || !GodotObject.IsInstanceValid(parent))return;
        using var qa=QaPhaseTape.Measure(QaPhase.InkMeshSpawn);
        var mat=new ShaderMaterial{Shader=Paint};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("flight",travel);
        mat.SetShaderParameter("moving",travel.LengthSquared()>.0001f);
        mat.SetShaderParameter("swirl",swirl);
        mat.SetShaderParameter("lift",lift);
        var fx=new MeshInstance3D{
            Name=name,Mesh=mesh.Bake(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin=Mathf.Max(3,travel.Length()+2)};
        parent.AddChild(fx,true);
        fx.GlobalPosition=position;
        // Transient parent-bound tween cleans automatically when an arena is freed.
        var tween=fx.CreateTween();
        if(delay>0)tween.TweenInterval(delay);
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }

    internal static void Jujisho(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback)
    {
        // The left horizontal cut appears first; the vertical right cut
        // joins it into one traveling cross. One mesh/effect, no hit logic.
        Frame f=Frame.Make(to-from,fallback);
        Vector3 start=from+Vector3.Up*1.08f,target=to+Vector3.Up*1.08f;
        using var cross=new PaintMesh();
        Color rim=new("f6df9c"), core=new("fff5dc"), ink=new("503e31");
        const int segments=40;
        Vector3 Point(float t,float band,bool vertical)
        {
            float bell=Mathf.Sin(t*Mathf.Pi);
            float along=Mathf.Lerp(-1.65f,1.65f,t);
            float height=(.20f*bell+.15f*band*bell);
            return vertical?f.At(-height,along,.045f-.13f*bell):f.At(along,height,-.13f*bell);
        }
        void Strip(bool vertical,float width,Color c,float begin,float end)
        {
            for(int i=0;i<segments;i++)
            {
                float a=i/(float)segments,b=(i+1f)/segments;
                cross.Quad(Point(a,-width,vertical),Point(a,width,vertical),
                    Point(b,width,vertical),Point(b,-width,vertical),c,begin,end);
            }
        }
        Strip(false,1.7f,Alpha(ink,.76f),.018f,.87f);
        Strip(false,1.3f,Alpha(rim,.96f),.028f,.88f);
        Strip(false,.73f,Alpha(core,1f),.038f,.86f);
        Strip(true,1.75f,Alpha(ink,.8f),.15f,.91f);
        Strip(true,1.33f,Alpha(rim,1f),.16f,.92f);
        Strip(true,.73f,Alpha(core,1f),.17f,.91f);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.Tau/8;
            var ray=f.At(Mathf.Cos(a),Mathf.Sin(a),0);
            var edge=ray.Cross(f.Forward).Normalized();
            cross.Ribbon(ray*.08f,ray*.62f,edge,.066f,0,Alpha(core,.75f),.39f,.80f);
        }
        Spawn(parent,cross,target,.68f,target-start,name:"ZanJujishoFx");
    }

    internal static void Getsuga(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float radius,bool release,bool bankai,bool finisher,bool inkWave=false)
    {
        using var qa=QaPhaseTape.Measure(QaPhase.GetsugaBuild);
        Frame f=Frame.Make(new(to.X-from.X,to.Y-from.Y,to.Z-from.Z),fallback);
        Color hue=new(bankai?"ee263f":"57b8f4"),edge=new(bankai?"ff838e":"c9f5ff"),core=new(bankai?"16101e":"ecfcff"),ink=new("17111f");
        float mass=bankai?1.33f:1f;
        float width=(release?1.35f:radius>0?Mathf.Clamp(radius*.56f,1.35f,3.5f):1.75f)*mass*(finisher?1.13f:1f);
        Vector3 root=from+Vector3.Up*1.10f;
        Vector3 target=release || radius>0?root:to+Vector3.Up*1.10f;
        float duration=release?(bankai?1.0f:.82f):(bankai?.72f:.58f);

        // A tiny compression halo signals the power source; it never obscures the actor.
        using(var charge=new PaintMesh())
        {
            for(int i=0;i<17;i++)
            {
                float a=Hash(i)*Tau;
                Vector3 outer=Ring(f,a,1.3f*mass,-.45f+Hash(i+3)*1.1f);
                Vector3 inner=outer*.28f;
                charge.Ribbon(outer,inner,f.Up,.028f*mass,.006f,Alpha(edge,.68f),.006f+Hash(i+5)*.045f,.28f);
            }
            Arc(charge,f,1.10f*mass,-.93f,.026f,Alpha(hue,.65f),0,.52f);
            Arc(charge,f,1.51f*mass,-.93f,.016f,Alpha(edge,.72f),.10f,.58f,.34f,Tau*.73f);
            Spawn(parent,charge,root,duration);
        }

        if(bankai&&inkWave)
            BlackGetsugaWave(parent,f,width,target,duration,release||radius>0?Vector3.Zero:target-root,finisher);
        else using(var wave=new PaintMesh())
        {
            // A moving three-dimensional crescent: the black Bankai core is
            // opaque enough to retain a bold ink silhouette, including in daylight.
            // An open trailing lip and broken painted edge give it brush texture.
            const int segments=70;
            Vector3 Point(float t,float band,float rear=0)
            {
                float bell=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.Pi)),.70f);
                float chip=(Mathf.Sin(t*89f)*.041f+Mathf.Sin(t*47f)*.032f)*bell;
                float y=width*(.33f*bell+.59f*(t-.5f))+(width*.28f*band+chip)*bell;
                return f.At(Mathf.Lerp(-width,width,t),y,-width*(.29f*bell+rear));
            }
            void Band(float lo,float hi,Color c,float start,float end,float rear=0)
            {
                for(int i=0;i<segments;i++)
                {
                    float a=i/(float)segments,b=(i+1)/(float)segments;
                    wave.Quad(Point(a,lo,rear),Point(a,hi,rear),Point(b,hi,rear),Point(b,lo,rear),c,start,end);
                }
            }
            Band(-1.23f,1.26f,Alpha(hue,.17f),.025f,.82f,.045f);
            Band(-1.08f,1.10f,Alpha(ink,.84f),.035f,.84f);
            Band(-.88f,.95f,Alpha(hue,.97f),.035f,.80f,-.018f);
            Band(-.67f,.68f,Alpha(core,1),.042f,.81f,-.047f);
            Band(.67f,.84f,Alpha(edge,.92f),.044f,.75f,-.062f);
            Band(-.87f,-.71f,Alpha(edge,.74f),.046f,.65f,-.055f);
            // A partial ribbon behind the leading cut. Offset in actual space,
            // not a second flat duplicate; gaps read like shredded spiritual energy.
            for(int i=0;i<36;i++)
            {
                if(i%7==0 || i%7==6)continue;
                float a=i/36f,b=(i+.82f)/36f;
                wave.Quad(Point(a,.62f,.26f),Point(a,.83f,.25f),Point(b,1.1f,.25f),Point(b,.61f,.26f),
                    Alpha(hue,.54f),.11f,.86f);
            }
            for(int i=0;i<22;i++)
            {
                float t=.06f+Hash(i)*.88f;
                Vector3 a=Point(t,1.12f,.04f),b=Point(Mathf.Min(.99f,t+.02f+Hash(i+5)*.08f),1.45f,.39f);
                wave.Ribbon(a,b,f.Up,.035f*mass,.001f,Alpha(edge,.80f),.08f+Hash(i)*.08f,.92f);
            }
            if(finisher)
            {
                for(int i=0;i<38;i++)
                {
                    float a=i/38f,b=(i+1)/38f;
                    wave.Quad(Point(a,-.12f,.68f)*.91f,Point(a,.21f,.68f)*.91f,
                        Point(b,.21f,.68f)*.91f,Point(b,-.12f,.68f)*.91f,Alpha(hue,.68f),.14f,.91f);
                }
            }
            Spawn(parent,wave,target,duration,release||radius>0?Vector3.Zero:target-root);
        }

        if(!release)
        {
            using var burst=new PaintMesh();
            Contact(burst,f,width*.75f,hue,edge,ink,.37f,bankai,crystal:false);
            if(radius>0)Arc(burst,f,Mathf.Clamp(radius,.75f,9.0f),-.98f,.028f,Alpha(hue,.54f),.25f,.91f);
            Spawn(parent,burst,target,duration);
        }
    }

    static void Contact(PaintMesh p,Frame f,float radius,Color hue,Color edge,Color ink,float begin,bool strong,bool crystal)
    {
        // The hard cross is very short-lived; shards carry the remainder of the impact.
        // Render a sparse rim, not a solid disc, so the boss' next attack stays visible.
        int n=strong?28:17;
        for(int i=0;i<n;i++)
        {
            float a=Tau*(i/(float)n)+Hash(i)*.14f;
            Vector3 direction=(f.Right*Mathf.Cos(a)+f.Up*Mathf.Sin(a)+f.Forward*((Hash(i+2)-.5f)*.72f)).Normalized();
            Vector3 side=f.Forward.Cross(direction).Normalized();
            if(side.LengthSquared()<.01f)side=f.Up;
            float length=radius*(.44f+Hash(i+3)*.58f),w=(crystal?.13f:.053f)*radius*(.45f+Hash(i+2)*.48f);
            Vector3 inner=direction*length*.37f,outer=direction*length+f.At(0,(crystal?.12f:0),0);
            float b=begin+.025f*Hash(i+8);
            p.Tri(inner-side*w,outer,inner+side*w,Alpha(ink,.65f),b,b+.32f);
            p.Tri(inner-side*w*.7f,outer*.92f,inner+side*w*.7f,Alpha(crystal?hue:edge,.95f),b+.015f,b+.46f);
            if(crystal)
                p.Tri(inner,outer*.73f+side*w,outer,Alpha(edge,.90f),b+.02f,b+.60f);
        }
        for(int k=0;k<2;k++)
        {
            float a=.62f+k*Mathf.Pi*.5f;
            Vector3 ray=(f.Right*Mathf.Cos(a)+f.Up*Mathf.Sin(a))*radius*.92f;
            Vector3 cross=f.Forward.Cross(ray).Normalized();
            p.Tri(-cross*.07f*radius,ray,cross*.07f*radius,Alpha(edge,.93f),begin,begin+.18f);
            p.Tri(-cross*.07f*radius,-ray*.82f,cross*.07f*radius,Alpha(edge,.93f),begin,begin+.18f);
        }
    }

    internal static void Hyorinmaru(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float radius,bool release,bool bankai,bool finisher)
    {
        Frame f=Frame.Make(to-from,fallback);
        Color ice=new("61c8ee"),white=new("daffff"),mid=new("378bb9"),dark=new("25496d");
        float power=bankai?1.38f:1f;
        Vector3 root=from+Vector3.Up*1.1f;
        Vector3 target=release||radius>0?root:to+Vector3.Up*1.1f;
        float duration=release?(bankai?1.14f:.92f):(bankai?.88f:.73f);
        bool field=!release&&radius>0;

        using(var charge=new PaintMesh())
        {
            float ring=1.05f*power;
            Arc(charge,f,ring,-.94f,.027f,Alpha(white,.80f),0,.65f);
            Arc(charge,f,ring*1.47f,-.94f,.018f,Alpha(ice,.75f),.12f,.80f,.35f,Tau*.74f);
            for(int i=0;i<10;i++)
            {
                float a=i*Tau/10,ell=.58f+Hash(i)*.45f;
                Vector3 p=Ring(f,a,ring*.77f,-.84f);
                IceSpire(charge,p,Vector3.Up*ell*power+f.Forward*.11f,.09f*power,f,ice,white,mid,.02f+i*.009f,.55f);
            }
            Spawn(parent,charge,root,duration);
        }

        if(!field)
        {
            using var serpent=new PaintMesh();
            // A complete cross-section crystal serpent, not a billboard.
            // The head at the leading edge lunges forward and the taper trails behind.
            float length=release?(bankai?4.6f:3.75f):Mathf.Clamp(from.DistanceTo(to)*.54f,3.15f,7.0f)*power;
            float headZ=release?length*.35f:0;
            Vector3 P(float t)
            {
                float sweep=Mathf.Sin(t*Tau*1.18f)*(.43f+.14f*t)*power;
                float arch=(Mathf.Sin(t*Mathf.Pi)*.63f+.33f*t)*power;
                return f.At(sweep,arch,headZ-length*(1-t));
            }
            const int count=35,sides=8;
            Vector3 Cross(float t,int k)
            {
                float a=Tau*k/sides;
                float r=(.045f+.235f*Mathf.Pow(t,.65f))*power;
                return P(t)+f.Right*(Mathf.Cos(a)*r)+f.Up*(Mathf.Sin(a)*r*.88f);
            }
            for(int i=0;i<count;i++)
            {
                float t=i/(float)count,u=(i+1)/(float)count;
                float b=.018f+t*.16f;
                for(int side=0;side<sides;side++)
                {
                    Color c=side switch {0 or 5=>mid,1 or 2=>white,3 or 4=>ice,_=>dark};
                    float brightness=.87f+.13f*Hash(i+side);
                    serpent.Quad(Cross(t,side),Cross(t,side+1),Cross(u,side+1),Cross(u,side),
                        Alpha(c.Darkened(1-brightness),.96f),b,.93f);
                }
                if(i%2==1)
                {
                    float s=(.16f+.26f*t)*power;
                    Vector3 a=P(t)+f.Up*.10f*power,bp=P(u)+f.Up*.13f*power;
                    serpent.Tri(a,bp,a+f.Up*s-f.Forward*.15f,Alpha(white,.97f),b,.94f);
                    serpent.Tri(a,bp,a+f.Up*s-f.Forward*.15f+f.Right*.065f,Alpha(ice,.75f),b,.94f);
                }
                // Serrated blue ribbons flow from the mane to the tail.
                if(i%3!=0)
                {
                    float r=(.14f+.19f*t)*power;
                    serpent.Ribbon(P(t)+f.Up*r,P(u)+f.Up*r,f.Right,r*.56f,r*.38f,Alpha(ice,.42f),b+.025f,.97f);
                }
            }
            Vector3 head=P(1);
            float h=.66f*power;
            Vector3 H(float x,float y,float z)=>head+f.At(x*h,y*h,z*h);
            float birth=.10f;
            // Angled brow, snout, cheek facets, deep set eyes and a separate jaw.
            serpent.Quad(H(-.70f,.15f,-.34f),H(-.42f,.52f,.18f),H(.42f,.52f,.18f),H(.70f,.15f,-.34f),Alpha(ice,.98f),birth,.90f);
            serpent.Quad(H(-.42f,.52f,.18f),H(.42f,.52f,.18f),H(.32f,.16f,.92f),H(-.32f,.16f,.92f),white,birth,.90f);
            for(int k=-1;k<=1;k+=2)
            {
                float s=k;
                serpent.Quad(H(s*.70f,.15f,-.34f),H(s*.42f,.52f,.18f),H(s*.32f,.16f,.92f),H(s*.56f,-.13f,.36f),ice,birth,.89f);
                serpent.Tri(H(s*.56f,-.13f,.36f),H(s*.32f,.16f,.92f),H(s*.22f,-.12f,.98f),dark,birth,.90f);
                serpent.Tri(H(s*.44f,.25f,.22f),H(s*.35f,.25f,.58f),H(s*.47f,.13f,.46f),new("111c35"),birth,.90f);
                serpent.Tri(H(s*.43f,.235f,.32f),H(s*.37f,.235f,.50f),H(s*.43f,.17f,.44f),new("f8f5d1"),birth+.02f,.86f);
                serpent.Tri(H(s*.57f,.18f,-.23f),H(s*.76f,.79f,-.62f),H(s*.35f,.45f,-.05f),white,birth,.92f);
                serpent.Tri(H(s*.65f,.03f,-.13f),H(s*1.06f,.40f,-.41f),H(s*.48f,.24f,.16f),mid,birth,.92f);
                serpent.Tri(H(s*.34f,-.06f,.87f),H(s*.13f,-.24f,1f),H(s*.36f,-.24f,.77f),white,birth,.90f);
            }
            serpent.Quad(H(-.32f,.16f,.92f),H(.32f,.16f,.92f),H(.22f,-.12f,.98f),H(-.22f,-.12f,.98f),ice,birth,.89f);
            serpent.Quad(H(-.4f,-.17f,.29f),H(.4f,-.17f,.29f),H(.21f,-.35f,.88f),H(-.21f,-.35f,.88f),white,birth,.88f);
            // Whiskers and tapering crystalline side fins.
            for(int k=-1;k<=1;k+=2)
            {
                Vector3 a=H(k*.31f,-.05f,.86f),b=H(k*.87f,-.13f,.53f),c=H(k*1.45f,.06f,-.04f);
                serpent.Ribbon(a,b,f.Up,.025f*power,.018f*power,white,birth+.015f,.97f);
                serpent.Ribbon(b,c,f.Up,.018f*power,.001f,Alpha(ice,.87f),birth+.035f,.97f);
            }
            Vector3 flight=release?Vector3.Zero:(target-root)*.79f;
            Spawn(parent,serpent,target,duration,flight);
        }

        using(var impact=new PaintMesh())
        {
            // Sennnen Hyoro/ice field: crystal formation occupies the real wave
            // radius, with narrow low-opacity rings that do not cover telegraphs.
            float outer=field?Mathf.Clamp(radius,.9f,9f):1.75f*power;
            int n=field?(bankai?24:16):bankai?14:9;
            for(int i=0;i<n;i++)
            {
                float a=i*2.399963f,rr=outer*(.36f+.58f*Hash(i+4));
                Vector3 origin=Ring(f,a,rr,-.93f);
                Vector3 rise=Vector3.Up*((.45f+Hash(i+3)*1.25f)*power*(field?1.4f:1f))
                    +f.At(Mathf.Cos(a)*.28f,0,Mathf.Sin(a)*.28f)*power;
                IceSpire(impact,origin,rise,(.09f+.10f*Hash(i+1))*power,f,ice,white,mid,.35f+Hash(i)*.15f,.98f);
            }
            Arc(impact,f,outer,-.93f,.024f,Alpha(white,.70f),.30f,.91f);
            if(!release)Contact(impact,f,1.36f*power,ice,white,dark,.41f,bankai,crystal:true);
            // Distinct slow-falling flakes and snow-star silhouettes.
            for(int i=0;i<(bankai?22:12);i++)
            {
                Vector3 p=Ring(f,i*2.399963f,outer*Hash(i+6),-.25f+2.0f*Hash(i+3));
                for(int axis=0;axis<3;axis++)
                {
                    float angle=axis*Mathf.Pi/3+i*.31f;
                    Vector3 ray=f.At(Mathf.Cos(angle),Mathf.Sin(angle),0)*(.065f+.10f*Hash(i+1));
                    impact.Ribbon(p-ray,p+ray,f.Forward.Cross(ray).Normalized(),.007f,.007f,Alpha(white,.88f),.34f+Hash(i)*.18f,.99f);
                }
            }
            Spawn(parent,impact,target,duration);
        }
    }


    // Sparse secondary silhouettes for the remaining seven featured schools.
    // They augment the existing unique signature, never replace its gameplay timing.
    internal static void Accent(Node3D parent,string name,Vector3 from,Vector3 to,Vector3 fallback,float radius,bool release,bool peak,bool finisher)
    {
        Frame f=Frame.Make(to-from,fallback);
        Frame floor=Frame.Make(new(to.X-from.X,0,to.Z-from.Z),fallback);
        Vector3 root=from+Vector3.Up*1.10f;
        Vector3 target=release||radius>0?root:to+Vector3.Up*1.1f;
        float strength=peak?1.32f:1f;
        float spread=(radius>0?Mathf.Clamp(radius*.65f,1.15f,3.5f):1.55f)*strength;
        float duration=release?.90f:peak?.74f:.57f;
        using var p=new PaintMesh();

        switch(name)
        {
            case "Orchid Rain": // Senbonzakura: pink-metal petals in a moving formation.
            {
                Color rose=new("f288bc"),white=new("fff0f7"),shade=new("8f3f78");
                int petals=peak?100:60;
                for(int i=0;i<petals;i++)
                {
                    float a=i*2.399963f;
                    float r=spread*(.40f+Hash(i)*.78f),y=-.68f+Hash(i+4)*2.65f;
                    Vector3 c=Ring(floor,a,r,y);
                    Vector3 tangent=floor.At(-Mathf.Sin(a),.14f,Mathf.Cos(a)).Normalized();
                    Vector3 cross=tangent.Cross(new Vector3(.35f,1,.21f)).Normalized();
                    float size=(.045f+Hash(i+7)*.082f)*strength;
                    Vector3 tip=c+tangent*size*1.45f,tail=c-tangent*size;
                    Vector3 left=c-cross*size*.62f,right=c+cross*size*.62f;
                    p.Tri(tip,left,tail,Alpha(rose,.93f),.04f+Hash(i+3)*.21f,.96f);
                    p.Tri(tip,right,tail,Alpha(i%5==0?white:shade,.91f),.04f+Hash(i+3)*.21f,.96f);
                    if(i%4==0)p.Ribbon(c-tangent*size*3f,tail,cross,.005f,.011f,Alpha(white,.56f),.10f,.88f);
                }
                Arc(p,floor,spread,.02f,.014f,Alpha(rose,.63f),.13f,.95f,0,Tau*.83f);
                Spawn(parent,p,target,duration,release||radius>0?Vector3.Zero:(target-root)*.45f,swirl:peak?2.18f:1.28f,lift:.27f);
                return;
            }
            case "Winter Veil": // Rukia: whitened moon-cold ground, unlike a blue dragon.
            {
                Color cold=new("faf8ef"),silver=new("b4d9f0"),smoke=new("8795ab");
                float field=radius>0?Mathf.Clamp(radius,.9f,8.5f):spread;
                for(int i=0;i<(peak?28:12);i++)
                {
                    float a=i*2.399963f,rr=field*(.55f+.39f*Hash(i));
                    Vector3 c=Ring(floor,a,rr,-.97f);
                    float h=(peak?1.7f:.49f)*(.55f+Hash(i+2)*.67f);
                    IceSpire(p,c,Vector3.Up*h,.075f*strength,floor,cold,cold,smoke,.12f+Hash(i)*.17f,.95f);
                }
                for(int k=0;k<3;k++)Arc(p,floor,field*(.33f+.31f*k),-.948f,.025f,Alpha(cold,.82f),.06f+k*.07f,.93f);
                for(int i=0;i<(peak?28:13);i++)
                {
                    Vector3 center=Ring(floor,i*2.399963f,field*Hash(i+2),-.30f+Hash(i+4)*2.60f);
                    for(int branch=0;branch<3;branch++)
                    {
                        float angle=branch*Mathf.Pi/3+i*.19f;
                        Vector3 ray=floor.At(Mathf.Cos(angle),Mathf.Sin(angle),0)*(.055f+Hash(i)*.14f);
                        p.Ribbon(center-ray,center+ray,floor.Forward.Cross(ray).Normalized(),.008f,.008f,Alpha(silver,.9f),.15f+Hash(i)*.18f,.98f);
                    }
                }
                Spawn(parent,p,target,duration,lift:.12f);
                return;
            }
            case "Spine Whip": // Segmented bone edge and red energy between links.
            {
                Color bone=new("f7deac"),red=new("ad362d"),shadow=new("543837");
                float length=release?3.0f:radius>0?spread:Mathf.Clamp(root.DistanceTo(target),1.5f,20f);
                int links=peak?18:12;
                Vector3 P(float t)=>f.At(Mathf.Sin(t*Tau*1.25f)*(.40f+.25f*strength),.10f+Mathf.Sin(t*Mathf.Pi)*.58f,length*t);
                for(int i=0;i<links;i++)
                {
                    float a=i/(float)links,b=(i+.77f)/links;
                    Vector3 start=P(a),end=P(b),m=(start+end)*.5f;
                    float w=.13f*strength;
                    p.Tri(start-f.Right*w,m+f.Up*w,end-f.Right*w,Alpha(bone,.96f),.018f+a*.22f,.88f);
                    p.Quad(start+f.Right*w,start+f.Up*w,end+f.Up*w,end+f.Right*w,Alpha(shadow,.91f),.018f+a*.22f,.88f);
                    if(i<links-1)p.Ribbon(end,P((i+1)/(float)links),f.Up,.022f,.026f,Alpha(red,.94f),.04f+a*.23f,.92f);
                }
                Spawn(parent,p,root,duration);
                return;
            }
            case "Viper Reed": // A single narrow, instantaneous pressure axis, never a broad beam.
            {
                float length=release?2.0f:Mathf.Clamp(from.DistanceTo(to),1.4f,20f);
                Color steel=new("d8f5ff"),dark=new("262b36");
                for(int i=0;i<(peak?14:7);i++)
                {
                    float a=i*Tau/(peak?14:7);
                    Vector3 side=f.At(Mathf.Cos(a),Mathf.Sin(a),0);
                    Vector3 start=f.At(0,.34f,length*.11f)+side*(.42f+Hash(i)*.31f);
                    Vector3 end=f.At(0,.34f,length*.89f)+side*.13f;
                    p.Ribbon(start,end,f.Forward.Cross(side).Normalized(),.008f,.003f,Alpha(i%4==0?dark:steel,.78f),.017f,.61f);
                }
                Spawn(parent,p,root,duration);
                if(!release)
                {
                    using var needleImpact=new PaintMesh();
                    Contact(needleImpact,f,.60f*strength,steel,steel,dark,.20f,peak,false);
                    Spawn(parent,needleImpact,target,duration);
                }
                return;
            }
            case "Red Loom": // Benihime fine stitching; actual Shikai ward lives on the caster.
            {
                // The main SchoolSignatures red cutting pattern still depicts
                // the attack. Do not draw a second protective shield on the foe.
                if(!release && !peak && !finisher)return;
                Color red=new("bd2642"),ivory=new("f5d0a9");
                float width=spread*.88f;
                int n=peak?11:7;
                for(int i=0;i<n;i++)
                {
                    float x=(i/(float)(n-1)-.5f)*width*2;
                    float height=Mathf.Sqrt(Mathf.Max(.02f,1f-(x/Mathf.Max(width,.01f))*(x/Mathf.Max(width,.01f))))*.85f*strength;
                    Vector3 a=f.At(x,-.62f,0),b=f.At(x,.24f+height,.05f);
                    p.Ribbon(a,b,f.Right,.012f,.018f,Alpha(red,.92f),.06f+i*.016f,.91f);
                    if(peak)
                    {
                        for(int k=0;k<3;k++)
                        {
                            Vector3 c=f.At(x-.12f,-.43f+k*.49f,.045f),d=f.At(x+.12f,-.28f+k*.49f,.06f);
                            p.Ribbon(c,d,f.Up,.013f,.014f,Alpha(ivory,.80f),.18f+k*.03f,.95f);
                        }
                    }
                }
                for(int k=0;k<n-1;k++)
                {
                    float a=(k/(float)(n-1)-.5f)*width*2,b=((k+1)/(float)(n-1)-.5f)*width*2;
                    p.Ribbon(f.At(a,-.62f,0),f.At(b,-.62f,0),f.Up,.028f,.028f,Alpha(red,.9f),.06f,.91f);
                }
                Spawn(parent,p,target,duration);
                return;
            }
            case "Still Mirror": // Canon Shikai; peak remains the game's fan-only variant.
            {
                Color glass=new("bbebee"),shade=new("416584");
                for(int i=0;i<(peak?9:5);i++)
                {
                    float a=i*2.399963f;
                    Vector3 c=Ring(floor,a,spread*.71f,.25f+Hash(i)*.9f);
                    Vector3 u=floor.At(Mathf.Cos(a),.02f,Mathf.Sin(a))*(.26f+.13f*Hash(i));
                    Vector3 v=Vector3.Up*(.42f+.22f*Hash(i+3));
                    float b=.07f+Hash(i)*.13f;
                    p.Tri(c-u-v,c+u-v*.5f,c+u+v,Alpha(shade,.27f),b,.91f);
                    p.Tri(c-u-v,c+u+v,c-u+v*.5f,Alpha(glass,.24f),b,.93f);
                    p.Ribbon(c-u-v,c+u+v,floor.Forward,.009f,.014f,Alpha(glass,.74f),b,.91f);
                }
                Spawn(parent,p,target,duration,swirl:.62f,lift:.22f);
                return;
            }
            case "Ember Compass": // Ryujin Jakka's fire vs Zanka no Tachi's restrained heat.
            {
                Color flame=new("f26a2e"),hot=new("ffdc91"),ash=new("504145");
                if(peak)
                {
                    // A glint at the blade and sparse ash, not flames engulfing the screen.
                    for(int i=0;i<23;i++)
                    {
                        Vector3 a=Ring(floor,i*2.399963f,spread*Hash(i),-.89f+Hash(i+2)*.80f);
                        Vector3 b=a+floor.At((Hash(i+3)-.5f)*.30f,.48f+Hash(i+4)*.68f,.08f);
                        p.Ribbon(a,b,floor.Right,.018f,.003f,Alpha(i%3==0?hot:ash,.80f),.09f+Hash(i)*.25f,.95f);
                    }
                    Arc(p,floor,spread*.94f,-.94f,.016f,Alpha(hot,.65f),.18f,.88f,.25f,Tau*.8f);
                }
                else for(int i=0;i<24;i++)
                {
                    float a=i*2.399963f;
                    Vector3 basePos=Ring(floor,a,spread*(.45f+.5f*Hash(i)),-.90f);
                    Vector3 mid=basePos+floor.At(Mathf.Cos(a)*.20f,.62f+Hash(i+1)*.57f,Mathf.Sin(a)*.20f);
                    Vector3 tip=mid+Vector3.Up*(.28f+Hash(i+7)*.72f);
                    Vector3 side=floor.At(Mathf.Sin(a),0,-Mathf.Cos(a))*.16f;
                    p.Tri(basePos-side,basePos+side,mid,Alpha(flame,.93f),.05f+Hash(i)*.13f,.89f);
                    p.Tri(basePos-side*.42f,mid+side*.28f,tip,Alpha(hot,.86f),.08f+Hash(i)*.13f,.91f);
                }
                Spawn(parent,p,target,duration,swirl:peak?0:.34f,lift:peak?.42f:.12f);
                return;
            }
        }
    }

    static void IceSpire(PaintMesh p,Vector3 foot,Vector3 rise,float width,Frame f,Color ice,Color highlight,Color blue,float birth,float end)
    {
        // Hexagonal facets and a tapered point read as a crystal from every direction.
        Vector3 center=foot+rise*.65f,tip=foot+rise;
        for(int i=0;i<6;i++)
        {
            float a=Tau*i/6,b=Tau*(i+1)/6;
            Vector3 va=f.Right*Mathf.Cos(a)+f.Forward*Mathf.Sin(a);
            Vector3 vb=f.Right*Mathf.Cos(b)+f.Forward*Mathf.Sin(b);
            Color c=i switch {0 or 1=>highlight,2 or 3=>ice,_=>blue};
            p.Quad(foot+va*width,foot+vb*width,center+vb*width*.7f,center+va*width*.7f,Alpha(c,.87f),birth,end);
            p.Tri(center+va*width*.7f,center+vb*width*.7f,tip,Alpha(c.Lightened(.18f),.93f),birth+.025f,end);
        }
    }
}

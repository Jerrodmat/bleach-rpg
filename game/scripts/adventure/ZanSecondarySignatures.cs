using Godot;
using System;

namespace Adventure;

/// <summary>
/// Eight secondary Zanpakuto art identities. Each effect traces the existing
/// cast only: no collider, resource change, skill clocks, status, saves or AI.
/// Unrevealed Bankai names stay unrevealed.
/// </summary>
internal static partial class ZanSecondarySignatures
{
    internal static bool Has(string? name)=>(name is
        "Hornet Moon" or "Wild Cleaver" or "Shadow Play" or "Backwards Sun" or
        "Gold Miasma" or "Scarlet Bath" or "Iron Regent" or "Twin Rivers") || HasMore(name) || HasRoyal(name) || HasManga(name) || HasFinalBlades(name);

    static readonly Color Ink=new("1b1521"), Paper=new("fff2dc");
    const float Tau=Mathf.Tau;
    static readonly Shader Paint=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.0;
        uniform vec3 flight=vec3(0.);
        varying float opacity;
        varying float grain;
        void vertex(){
            float t=clamp((phase-UV.x)/max(.035,UV.y-UV.x),0.,1.);
            opacity=smoothstep(0.,.05,t)*(1.-smoothstep(.53,1.,t));
            grain=UV2.y;
            float mode=UV2.x;
            if(mode>.5&&mode<1.5){
                VERTEX.xz*=mix(.40,1.,smoothstep(0.,.65,t));
            }else if(mode>1.5&&mode<2.5){
                VERTEX.xz*=mix(1.27,1.,smoothstep(0.,.72,t));
            }else if(mode>2.5&&mode<3.5){
                VERTEX.y+=.38*smoothstep(.12,1.,t);
            }else if(mode>3.5&&mode<4.5){
                float progress=1.-pow(1.-smoothstep(.025,.52,phase),2.);
                VERTEX+=flight*(progress-1.);
            }else if(mode>4.5&&mode<5.5){
                float a=.77*phase;
                float c=cos(a),s=sin(a);
                VERTEX.xz=vec2(VERTEX.x*c-VERTEX.z*s,VERTEX.x*s+VERTEX.z*c);
            }
            else if(mode>5.5&&mode<6.5){
                VERTEX.y-=.52*smoothstep(.03,.72,t);
            }
        }
        void fragment(){
            ALBEDO=COLOR.rgb*(.94+.06*sin(grain*63.+phase*8.));
            EMISSION=COLOR.rgb*.18*opacity;
            ALPHA=COLOR.a*opacity;
        }
        """};

    readonly record struct Frame(Vector3 F,Vector3 R,Vector3 U)
    {
        public Vector3 P(float x,float y,float z)=>R*x+U*y+F*z;
        public Vector3 Circle(float a,float r,float y,Vector3 center=default)
            =>center+P(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
        public static Frame Make(Vector3 delta,Vector3 fallback,bool horizontal=false)
        {
            if(horizontal){delta.Y=0;fallback.Y=0;}
            Vector3 f=delta.LengthSquared()>.0001f?delta.Normalized():fallback.Normalized();
            if(f.LengthSquared()<.01f)f=Vector3.Forward;
            Vector3 r=f.Cross(Vector3.Up).Normalized();
            if(r.LengthSquared()<.01f)r=Vector3.Right;
            return new(f,r,r.Cross(f).Normalized());
        }
    }

    sealed class Art:IDisposable
    {
        readonly SurfaceTool st=new();
        readonly Vector3 view;
        public readonly Frame Frame;
        public int Faces {get;private set;}
        public Art(Frame f,Vector3 cameraForward)
        {
            Frame=f;
            view=cameraForward.LengthSquared()>.01f?cameraForward.Normalized():Vector3.Back;
            st.Begin(Mesh.PrimitiveType.Triangles);
        }
        void V(Vector3 v,Color color,float born,float end,int motion,float seed)
        {
            st.SetColor(color.SrgbToLinear());
            st.SetUV(new(born,end));
            st.SetUV2(new(motion,seed));
            st.AddVertex(v);
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color,float born=0,float end=.94f,int motion=0,float seed=0)
        {
            if(Faces>=1600)return;
            Faces++;
            V(a,color,born,end,motion,seed);V(b,color,born,end,motion,seed);V(c,color,born,end,motion,seed);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float born=0,float end=.94f,int motion=0,float seed=0)
        {
            Tri(a,b,c,color,born,end,motion,seed);Tri(a,c,d,color,born,end,motion,seed);
        }
        public void Ribbon(Vector3 a,Vector3 b,float wa,float wb,Color color,float born=0,float end=.94f,int motion=0,Vector3 plane=default)
        {
            Vector3 dir=b-a;
            if(dir.LengthSquared()<1e-8f)return;
            Vector3 side=(plane==default?view:plane).Cross(dir).Normalized();
            if(side.LengthSquared()<.01f)side=Frame.R;
            Quad(a-side*wa,a+side*wa,b+side*wb,b-side*wb,color,born,end,motion);
        }
        public void Ring(Vector3 center,float radius,float width,Color color,float born,float end,int motion=0,float start=0,float span=Tau,int n=44)
        {
            Frame f=Frame;
            radius=Mathf.Max(.01f,radius);width=Mathf.Min(width,radius*.45f);
            for(int i=0;i<n;i++)
            {
                float a=start+span*i/n,b=start+span*(i+1)/n;
                Quad(f.Circle(a,radius-width,0,center),f.Circle(a,radius+width,0,center),
                    f.Circle(b,radius+width,0,center),f.Circle(b,radius-width,0,center),color,born,end,motion);
            }
        }
        public void Blade(Vector3 root,Vector3 tip,Vector3 side,float width,Color edge,Color core,float born,float end,int motion=0)
        {
            Vector3 mid=root.Lerp(tip,.75f);
            side=side.LengthSquared()>.001f?side.Normalized():Frame.R;
            Tri(root-side*width,root+side*width,tip,edge,born,end,motion);
            Quad(root-side*width*.60f,root+side*width*.60f,mid+side*width*.36f,mid-side*width*.36f,core,born,end,motion);
            Tri(mid-side*width*.36f,mid+side*width*.36f,tip,core,born,end,motion);
        }
        // Hexagonal or octagonal stylized crystal/metal caps; no physics bodies.
        public void Frustum(Vector3 from,Vector3 to,Vector3 x,Vector3 y,float r0,float r1,Color color,Color light,float born,float end,int motion=0,int sides=6)
        {
            for(int k=0;k<sides;k++)
            {
                float a=Tau*k/sides,b=Tau*(k+1)/sides;
                Vector3 u=x*Mathf.Cos(a)+y*Mathf.Sin(a),v=x*Mathf.Cos(b)+y*Mathf.Sin(b);
                Color c=k%3==1?light:color;
                Quad(from+u*r0,from+v*r0,to+v*r1,to+u*r1,c,born,end,motion);
                if(r1>.001f)Tri(to,to+u*r1,to+v*r1,c,born,end,motion);
            }
        }
        public ArrayMesh Bake()=>st.Commit();
        public void Dispose()=>st.Dispose();
    }

    static Color A(Color color,float opacity)=>new(color,opacity);
    static float Seed(int i)=>((i*59+17)%127)/126f;
    static void Show(Node3D parent,Art art,Vector3 center,float duration,Vector3 flight=default)
    {
        if(art.Faces==0||!GodotObject.IsInstanceValid(parent))return;
        var mat=new ShaderMaterial{Shader=Paint};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("flight",flight);
        var fx=new MeshInstance3D{Name="ZanSecondaryFx",Mesh=art.Bake(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=Mathf.Max(4,flight.Length()+1)};
        parent.AddChild(fx,true);fx.GlobalPosition=center;
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>mat.SetShaderParameter("phase",t)),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }

    // Small local contact sparks follow the real impact cue; sparse silhouettes
    // never fill the camera or fake a new damage area.
    static void Sparks(Art a,Vector3 center,float size,Color color,bool peak,float birth=.28f)
    {
        int n=peak?16:10;
        for(int i=0;i<n;i++)
        {
            float angle=i*Tau/n;
            Vector3 d=a.Frame.P(Mathf.Cos(angle),Mathf.Sin(angle),(Seed(i)-.5f)*.46f).Normalized();
            Vector3 b=center+d*size*(.46f+.48f*Seed(i+5));
            a.Ribbon(center+d*size*.25f,b,.027f*size,.002f,A(color,.87f),birth+.05f*Seed(i),.91f,plane:a.Frame.F);
        }
    }

    internal static void Draw(Node3D parent,string name,Vector3 from,Vector3 to,Vector3 fallback,Vector3 cameraForward,float radius,int id,bool peak)
    {
        if(!Has(name)||id is not(0 or 11 or 12))return;
        bool activation=id==0,finisher=id==12;
        bool radial=radius>0;
        Vector3 delta=to-from;
        Frame aim=Frame.Make(delta,fallback,activation||radial);
        Frame floor=Frame.Make(delta,fallback,true);
        Vector3 root=from+Vector3.Up*1.05f;
        Vector3 target=activation||radial?root:to+Vector3.Up*1.05f;
        float reach=activation?2.8f:Mathf.Clamp(delta.Length(),.65f,20f);
        float spread=radial?Mathf.Clamp(radius,1.0f,8f):(peak?2.25f:1.55f);
        float duration=activation?(peak?1.04f:.83f):finisher?(peak?.79f:.68f):.53f;
        switch(name)
        {
            case "Hornet Moon": Hornet(parent,aim,floor,root,target,cameraForward,reach,spread,duration,activation,peak,finisher);break;
            case "Wild Cleaver": Cleaver(parent,aim,floor,root,target,cameraForward,spread,duration,activation,peak,finisher);break;
            case "Shadow Play": Shadow(parent,aim,floor,root,target,cameraForward,spread,duration,activation,peak,finisher);break;
            case "Backwards Sun": Reverse(parent,floor,target,cameraForward,spread,duration,activation,peak,finisher);break;
            case "Gold Miasma": Miasma(parent,aim,floor,root,target,cameraForward,reach,spread,duration,activation,peak,finisher);break;
            case "Scarlet Bath": Minazuki(parent,aim,floor,root,target,cameraForward,spread,duration,activation,peak,finisher);break;
            case "Iron Regent": Regent(parent,aim,floor,root,target,cameraForward,spread,duration,activation,peak,finisher);break;
            case "Twin Rivers": Rivers(parent,aim,floor,root,target,cameraForward,reach,duration,activation,peak,finisher);break;
            default:
                DrawMore(parent,name,aim,floor,root,target,cameraForward,reach,spread,duration,activation,peak,finisher);
                break;
        }
    }

    static void HornetMark(Art p,float scale,Color gold,float birth)
    {
        Frame f=p.Frame;
        // Four narrow abstract wing blades (gold-rimmed dark center) rather
        // than copying a particular frame's drawn tattoo.
        for(int side=-1;side<=1;side+=2)
            for(int vertical=-1;vertical<=1;vertical+=2)
            {
                Vector3 a=f.P(side*.07f*scale,vertical*.12f*scale,0),
                    b=f.P(side*.52f*scale,vertical*.48f*scale,.025f),
                    c=f.P(side*.47f*scale,vertical*.12f*scale,0);
                p.Tri(a,b,c,gold,birth,.85f);
                p.Tri(a.Lerp(b,.23f),b.Lerp(c,.35f),c.Lerp(a,.23f),A(Ink,.93f),birth,.87f);
            }
        p.Ribbon(f.P(0,-.30f*scale,0),f.P(0,.30f*scale,0),.032f*scale,0,gold,birth,.84f);
    }

    static void Hornet(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("f5c045"),pale=new("fff1ad"),bronze=new("bd7934");
        using(var mark=new Art(f,view))
        {
            HornetMark(mark,finale?1.10f:.82f,gold,activation?.04f:.18f);
            if(!activation)Sparks(mark,Vector3.Zero,peak&&finale?1.40f:.58f,pale,peak&&finale,.22f);
            Show(parent,mark,target,duration);
        }
        using var launch=new Art(f,view);
        if(activation)
        {
            launch.Ring(Vector3.Up*-.92f,peak?2.0f:1.1f,.023f,A(gold,.86f),0,.81f,1);
            for(int i=0;i<(peak?12:6);i++)
            {
                float a=i*Tau/(peak?12:6);
                Vector3 pos=f.Circle(a,peak?1.7f:1f,-.55f);
                launch.Ribbon(pos,pos+Vector3.Up*(.45f+Seed(i)*.65f),.043f,0,pale,.04f+Seed(i)*.12f,.90f,3);
            }
        }
        else if(peak&&finale)
        {
            // The known Bankai reads as a massive gold lance and concentrated
            // discharge. This is an abstract energy shape, not a real weapon.
            launch.Frustum(f.P(0,.15f,.1f),f.P(0,.15f,1.5f),f.R,f.U,.29f,.28f,A(bronze,.92f),gold,.01f,.57f);
            launch.Frustum(f.P(0,.15f,1.5f),f.P(0,.15f,2.18f),f.R,f.U,.28f,0,gold,pale,.04f,.64f);
            launch.Blade(f.P(0,.15f,1.7f),f.P(0,.15f,reach),f.R,.23f,A(gold,.70f),pale,.045f,.74f);
            for(int i=0;i<8;i++)
            {
                float a=i*Tau/8;
                Vector3 offset=f.P(Mathf.Cos(a)*.28f,Mathf.Sin(a)*.28f,0);
                launch.Ribbon(f.P(0,.15f,1.2f)+offset,f.P(0,.15f,reach)+offset*.27f,.032f,0,A(pale,.80f),.07f,.87f);
            }
            using var impact=new Art(floor,view);
            impact.Ring(Vector3.Up*-.93f,2.10f,.041f,A(gold,.84f),.24f,.85f,1);
            Sparks(impact,Vector3.Zero,1.56f,gold,true,.27f);
            Show(parent,impact,target,duration);
        }
        else
        {
            // Shikai: narrow sting, never a rocket. Finale visibly echoes the
            // same stinging point; existing Sting logic owns marked-target behavior.
            int thrusts=finale?2:1;
            for(int i=0;i<thrusts;i++)
            {
                float x=thrusts==1?0:(i-.5f)*.22f;
                launch.Blade(f.P(x,0,.10f),f.P(x*.18f,0,reach),f.R,.044f,gold,pale,.018f+i*.08f,.72f+i*.07f);
            }
        }
        Show(parent,launch,root,duration);
    }

    static void HeavyCut(Art a,float width,Color edge,Color core,bool peak,float birth)
    {
        Frame f=a.Frame;
        Vector3 P(float t,float band,float depth=0)
        {
            float bell=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.Pi)),.65f);
            float jag=(Seed((int)(t*64))-.5f)*.18f*bell;
            return f.P(Mathf.Lerp(-width,width,t),width*(.44f*bell-.48f*t)+width*band*bell*.24f+jag,-width*(.15f*bell+depth));
        }
        const int n=48;
        for(int i=0;i<n;i++)
        {
            float t=i/(float)n,u=(i+1)/(float)n;
            a.Quad(P(t,-1.2f,.02f),P(t,1.2f,.02f),P(u,1.2f,.02f),P(u,-1.2f,.02f),A(edge,.68f),birth,.88f,seed:Seed(i));
            a.Quad(P(t,-.87f,-.012f),P(t,.85f,-.012f),P(u,.85f,-.012f),P(u,-.87f,-.012f),A(core,.97f),birth+.02f,.86f);
            if(i%4!=0)
                a.Quad(P(t,.87f,-.035f),P(t,1.04f,-.035f),P(u,1.02f,-.035f),P(u,.87f,-.035f),A(edge,.98f),birth,.90f);
        }
        for(int i=0;i<(peak?19:13);i++)
        {
            float t=.08f+.84f*Seed(i);
            a.Ribbon(P(t,1.0f,.08f),P(Mathf.Min(.99f,t+.08f),1.58f,.33f),.02f,.002f,A(edge,.77f),birth+.10f,.94f);
        }
    }

    static void Cleaver(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color edge=new(peak?"ce3e39":"edb14f"),core=new(peak?"321720":"33282a"),highlight=new(peak?"ff6e4f":"ffe191");
        using var a=new Art(f,view);
        float width=Mathf.Clamp(spread*(finale?1.12f:.81f),1.15f,3.8f);
        HeavyCut(a,width,edge,core,peak,.035f);
        if(finale)
        {
            for(int i=0;i<12;i++)
            {
                Vector3 p=f.P((Seed(i)-.5f)*width*1.7f,-.48f+Seed(i+1)*.7f,0),
                    q=p+f.P((Seed(i+2)-.5f)*width,.35f+Seed(i+3)*.8f,-.55f);
                a.Ribbon(p,q,.055f,.003f,A(highlight,.82f),.16f+Seed(i)*.10f,.92f);
            }
        }
        Show(parent,a,activation?root:target,duration);
        using var field=new Art(floor,view);
        float reach=activation?1.72f:Mathf.Clamp(width,1.0f,3.45f);
        field.Ring(Vector3.Up*-.93f,reach,.032f,A(edge,.71f),.10f,.83f,1);
        for(int i=0;i<(peak?18:10);i++)
        {
            float angle=i*Tau/(peak?18:10);
            Vector3 p=floor.Circle(angle,reach*.42f,-.93f);
            Vector3 q=floor.Circle(angle+.08f*(Seed(i)-.5f),reach*(.69f+.28f*Seed(i+5)),-.90f);
            field.Ribbon(p,q,.042f,.003f,A(core,.83f),.14f,.87f,plane:Vector3.Up);
            field.Ribbon(q,q+Vector3.Up*(activation?.68f:.26f)*Seed(i+2),.024f,0,A(highlight,.84f),.21f,.91f,3);
        }
        if(!activation)Sparks(field,Vector3.Zero,width*.66f,highlight,peak,.18f);
        Show(parent,field,activation?root:target,duration);
    }

    static void Shadow(Node3D parent,Frame aim,Frame floor,Vector3 root,Vector3 target,Vector3 view,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color violet=new("765496"),black=new("211a2b"),gold=new("d7b57f"),crimson=new("a74053");
        using var a=new Art(floor,view);
        float r=Mathf.Clamp(spread,1.5f,5.1f);
        if(!peak)
        {
            // Shikai game motif: two curved shadows and gold cuts, no new status.
            for(int direction=-1;direction<=1;direction+=2)
            {
                for(int i=0;i<24;i++)
                {
                    float t=i/24f,u=(i+1)/24f;
                    float start=direction*.7f;
                    Vector3 p=floor.Circle(start+t*2.35f,r*(.62f+.16f*t),-.94f),
                        q=floor.Circle(start+u*2.35f,r*(.62f+.16f*u),-.94f);
                    float w=Mathf.Sin(Mathf.Pi*t)*.17f;
                    a.Ribbon(p,q,w,Mathf.Sin(Mathf.Pi*u)*.17f,A(black,.69f),.03f,.89f,plane:Vector3.Up);
                    a.Ribbon(p+Vector3.Up*.02f,q+Vector3.Up*.02f,w*.12f,w*.09f,A(gold,.86f),.05f,.88f,plane:Vector3.Up);
                }
            }
            a.Blade(floor.P(-.88f,-.18f,.20f),floor.P(.81f,.88f,.32f),floor.R,.08f,gold,black,.18f,.74f);
            a.Blade(floor.P(.88f,-.18f,.20f),floor.P(-.81f,.88f,.32f),floor.R,.08f,violet,black,.18f,.74f);
        }
        else
        {
            // Four sparse motifs: scar-thread, dusky stain, deep-water rings, thin
            // golden severing line. No camera overlay, no death mechanic or actual
            // rule changes. The Bankai name belongs to the verified title table.
            for(int i=0;i<6;i++)
            {
                float x=(i-2.5f)*.42f;
                a.Ribbon(floor.P(x,-.81f,.14f),floor.P(-x,.71f,.25f),.016f,.022f,A(crimson,.78f),.035f+i*.012f,.67f);
            }
            for(int i=0;i<12;i++)
            {
                Vector3 p=floor.Circle(i*2.399963f,r*(.28f+.52f*Seed(i)),-.92f);
                Vector3 d=floor.P(.09f+.10f*Seed(i+3),0,.13f);
                a.Tri(p-d,p+d,p+floor.P(.08f,0,.24f),A(black,.60f),.16f+Seed(i)*.09f,.69f,1);
            }
            for(int k=0;k<(activation||finale?3:2);k++)
                a.Ring(Vector3.Up*-.925f,r*(.39f+.28f*k),.026f,A(violet,.70f),.29f+.07f*k,.94f,1);
            a.Ribbon(floor.P(-r*.84f,.55f,.12f),floor.P(r*.84f,.27f,.12f),.018f,.006f,A(gold,.94f),.60f,.91f);
            Sparks(a,floor.P(0,.34f,.13f),r*.38f,gold,true,.65f);
        }
        Show(parent,a,target,duration);
    }

    static void Reverse(Node3D parent,Frame floor,Vector3 target,Vector3 view,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("ddb84b"),green=new("93bb72"),shade=new("385a47");
        using var a=new Art(floor,view);
        float r=Mathf.Clamp(spread,.94f,4.9f);
        if(!peak)
        {
            // Opposed directional arrows and silver-green rings express sensory
            // inversion without hijacking/corrupting camera or controls.
            for(int k=0;k<6;k++)
            {
                float angle=k*Tau/6+.10f;
                Vector3 start=floor.Circle(angle,r*.51f,-.91f),
                    tip=floor.Circle(angle+(k%2==0?.46f:-.46f),r*.76f,-.90f);
                Vector3 d=(tip-start).Normalized(),side=Vector3.Up.Cross(d).Normalized();
                a.Ribbon(start,tip,.021f,.015f,A(gold,.94f),.05f+k*.026f,.89f,5,Vector3.Up);
                a.Tri(tip,tip-d*.20f+side*.13f,tip-d*.20f-side*.13f,A(green,.92f),.07f+k*.026f,.89f,5);
            }
            a.Ring(Vector3.Up*-.94f,r,.024f,A(gold,.78f),.025f,.93f,5,0,Tau*.87f);
            a.Ring(Vector3.Up*-.93f,r*.65f,.018f,A(green,.76f),.10f,.94f,1,.42f,Tau*.84f);
        }
        else
        {
            // Known Bankai's flower silhouette, not a region that inverts actual
            // ally/enemy logic. Folded gold petals stay sparse and semi-transparent.
            int petals=activation||finale?8:6;
            for(int i=0;i<petals;i++)
            {
                float angle=i*Tau/petals;
                Vector3 d=floor.P(Mathf.Cos(angle),0,Mathf.Sin(angle)),
                    side=Vector3.Up.Cross(d);
                Vector3 b=d*r*.18f+Vector3.Up*-.91f,m=d*r*.79f+Vector3.Up*.03f,
                    tip=d*r*.91f+Vector3.Up*(.55f+Seed(i)*.25f);
                Vector3 l=m+side*r*.18f,q=m-side*r*.18f;
                float born=.05f+i*.025f;
                a.Tri(b,l,tip,A(gold,.56f),born,.91f,1);
                a.Tri(b,tip,q,A(shade,.58f),born,.91f,1);
                a.Ribbon(b,tip,.012f,.004f,A(Paper,.83f),born+.03f,.91f,1);
                a.Tri(b,m+side*r*.08f,m-side*r*.08f,A(green,.84f),born+.04f,.80f,1);
            }
            a.Ring(Vector3.Up*-.93f,r,.028f,A(gold,.76f),.18f,.94f,1);
            a.Ring(Vector3.Up*-.92f,r*.53f,.017f,A(Paper,.71f),.30f,.94f,5);
        }
        Show(parent,a,target,duration);
    }

    static void Miasma(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("dcb347"),bone=new("fff1ae"),purple=new("9465af"),dark=new("424056");
        using var a=new Art(f,view);
        if(!peak)
        {
            // Shikai's three gold prongs and sting haze. No new paralysis.
            float span=activation?2.0f:reach;
            for(int i=-1;i<=1;i++)
            {
                float x=i*.24f;
                a.Blade(f.P(x,-.14f,0),f.P(x*(i==0?1:1.6f),.15f,span),f.R,.073f,gold,bone,.02f+Mathf.Abs(i)*.026f,.80f);
            }
            Show(parent,a,root,duration);
        }
        else
        {
            // Golden rounded segmented construct evokes Konjiki Ashisogi Jizō.
            // No imported human/baby face; purple-edged collar and gold spines.
            float length=activation?2.80f:finale?3.75f:2.60f;
            const int n=11;
            Vector3 P(float t)=>f.P(Mathf.Sin(t*Tau)*.14f,.10f+.19f*Mathf.Sin(t*Mathf.Pi),-length*(1-t));
            for(int i=0;i<n;i++)
            {
                float t=i/(float)n,u=(i+1)/(float)n;
                float r0=.18f+.30f*Mathf.Sin(t*Mathf.Pi*.83f),r1=.18f+.30f*Mathf.Sin(u*Mathf.Pi*.83f);
                float b=.03f+t*.12f;
                a.Frustum(P(t),P(u),f.R,f.U,r0,r1,A(gold,.83f),A(bone,.82f),b,.87f,4,8);
                if(i%2==0)
                    for(int side=-1;side<=1;side+=2)
                        a.Tri(P(t)+f.R*side*r0,P(u)+f.R*side*r1,
                            P(t)+f.R*side*(r0+.24f)+f.U*.14f,A(purple,.84f),b,.86f,4);
            }
            Vector3 h=P(1);
            a.Frustum(h-f.F*.20f,h+f.F*.20f,f.R,f.U,.39f,.36f,A(gold,.91f),bone,.06f,.89f,4,8);
            a.Frustum(h+f.F*.20f,h+f.F*.40f,f.R,f.U,.36f,.09f,A(bone,.93f),gold,.07f,.89f,4,8);
            for(int i=-1;i<=1;i+=2)
                a.Blade(h+f.P(i*.30f,.09f,-.06f),h+f.P(i*.52f,.26f,.12f),f.U,.048f,purple,bone,.08f,.89f,4);
            Show(parent,a,target,duration,activation||target==root?Vector3.Zero:(target-root)*.75f);
        }
        using var haze=new Art(floor,view);
        float rr=Mathf.Clamp(spread,1.1f,5.0f);
        for(int i=0;i<(peak?38:19);i++)
        {
            Vector3 p=floor.Circle(i*2.399963f,rr*(.3f+.6f*Seed(i)),-.75f+Seed(i+5)*1.58f);
            float w=.055f+.065f*Seed(i+2);
            haze.Tri(p-floor.R*w,p+floor.R*w,p+floor.U*w*1.8f,A(i%4==0?gold:purple,.56f),.14f+Seed(i)*.19f,.97f,3);
            if(i%4==0)haze.Ribbon(p,p+floor.U*.18f,.017f,0,A(dark,.67f),.10f,.91f,3);
        }
        haze.Ring(Vector3.Up*-.94f,rr,.021f,A(purple,.66f),.24f,.93f,1);
        Show(parent,haze,target,duration);
    }

    static void Minazuki(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color mint=new("87c9ad"),ivory=new("e4f9cb"),sea=new("38685b"),red=new("ad3146"),wine=new("38172c"),edge=new("ff7667");
        using var a=new Art(f,view);
        if(!peak)
        {
            // Original manta-like healer gesture, pale green and cream. Broad
            // swept wings in actual 3D coordinates, slender tail, not a ripped model.
            float w=activation?1.35f:1.12f;
            Vector3 nose=f.P(0,.47f,.72f),ridge=f.P(0,.71f,.06f),tail=f.P(0,.31f,-.80f);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 tip=f.P(side*w,.34f,-.15f),shoulder=f.P(side*w*.52f,.32f,.35f),
                    inset=f.P(side*w*.46f,.30f,-.55f);
                a.Tri(nose,ridge,shoulder,A(ivory,.91f),.04f,.89f,4);
                a.Tri(shoulder,ridge,tip,A(mint,.88f),.05f,.91f,4);
                a.Tri(tip,ridge,inset,A(sea,.87f),.06f,.90f,4);
                a.Tri(inset,ridge,tail,A(mint,.90f),.07f,.91f,4);
                a.Tri(nose,tip,tail,A(sea,.58f),.07f,.88f,4);
            }
            a.Ribbon(tail,tail+f.P(0,-.08f,-.53f),.065f,.010f,A(ivory,.84f),.08f,.92f,4);
            Show(parent,a,target,duration,target==root?Vector3.Zero:(target-root)*.65f);
            using var ripple=new Art(floor,view);
            for(int k=0;k<3;k++)
                ripple.Ring(Vector3.Up*-.94f,(.55f+.36f*k)*(activation?1.25f:1),.024f,A(ivory,.75f),.10f+.08f*k,.94f,1);
            Show(parent,ripple,target,duration);
        }
        else
        {
            // Advanced Minazuki: red fluid-ink cutting arcs and sparse rings.
            // Stylized, not a graphic injury or blood-covered screen.
            HeavyCut(a,Mathf.Clamp(spread*.79f,1.25f,3.7f),red,wine,true,.06f);
            Show(parent,a,target,duration);
            using var ripple=new Art(floor,view);
            float r=Mathf.Clamp(spread,1.3f,5.2f);
            for(int k=0;k<(activation||finale?3:2);k++)
                ripple.Ring(Vector3.Up*-.94f,r*(.42f+.26f*k),.048f,A(k%2==0?red:wine,.71f),.12f+.09f*k,.91f,1);
            for(int i=0;i<16;i++)
            {
                Vector3 p=floor.Circle(i*2.399963f,r*(.47f+.49f*Seed(i)),-.92f),
                    q=p+floor.P(.07f*(Seed(i+2)-.5f),.22f+.34f*Seed(i+4),.06f);
                ripple.Ribbon(p,q,.029f,0,A(edge,.79f),.20f+Seed(i)*.12f,.94f,3);
            }
            Show(parent,ripple,target,duration);
        }
    }

    // Bevelled armor panel: dark rim and raised smaller face. Not a solid full
    // body overlay; its face is behind the actual caster on release.
    static void Plate(Art a,Vector3 center,float width,float height,Color rim,Color face,float birth,float end)
    {
        Frame f=a.Frame;
        Vector3 x=f.R*width*.5f,y=f.U*height*.5f,z=f.F*.045f;
        a.Quad(center-x-y,center+x-y,center+x+y,center-x+y,rim,birth,end);
        a.Quad(center-x*.82f-y*.82f+z,center+x*.82f-y*.82f+z,
            center+x*.82f+y*.82f+z,center-x*.82f+y*.82f+z,face,birth+.02f,end);
    }

    static void Regent(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color steel=new("a4b5be"),black=new("3b3d4c"),red=new("a04846"),silver=new("e6dfcc");
        using var giant=new Art(f,view);
        if(peak&&activation)
        {
            // Bankai's armored guardian silhouette at caster-back, drawn at a
            // readable local scale rather than blocking the entire camera.
            Vector3 basePos=f.P(0,.25f,-.90f);
            Plate(giant,basePos+f.U*.63f,1.48f,1.20f,A(black,.68f),A(steel,.62f),.03f,.85f);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 shoulder=basePos+f.P(side*1.04f,1.02f,0);
                Plate(giant,shoulder,.86f,.48f,A(black,.81f),A(steel,.71f),.05f,.86f);
                Plate(giant,shoulder+f.P(side*.19f,-.44f,.04f),.46f,.69f,A(black,.75f),A(red,.77f),.08f,.86f);
            }
            Vector3 head=basePos+f.P(0,1.57f,.04f);
            Plate(giant,head,.67f,.60f,A(black,.85f),A(steel,.78f),.09f,.88f);
            giant.Tri(head+f.P(-.37f,.13f,0),head+f.P(-.44f,.48f,0),head+f.P(0,.38f,0),A(silver,.87f),.1f,.89f);
            giant.Tri(head+f.P(.37f,.13f,0),head+f.P(.44f,.48f,0),head+f.P(0,.38f,0),A(silver,.87f),.1f,.89f);
            giant.Ribbon(head+f.P(-.24f,0,.07f),head+f.P(.24f,0,.07f),.019f,.019f,red,.12f,.90f);
            Show(parent,giant,root,duration);
        }
        else
        {
            // Shikai presents disembodied armored arm; Bankai cast magnifies its
            // existing strike. Neither creates a second collision body.
            float size=peak?1.28f:1.0f;
            Vector3 wrist=f.P(-.55f*size,.36f*size,.0f),
                fist=f.P(-.18f*size,.53f*size,.51f*size),
                forearm=f.P(-1.0f*size,.76f*size,-.62f*size);
            giant.Frustum(forearm,wrist,f.R,f.U,.32f*size,.28f*size,A(black,.80f),A(steel,.89f),.045f,.82f,0,6);
            Plate(giant,fist,.56f*size,.49f*size,A(black,.86f),A(steel,.85f),.065f,.86f);
            giant.Blade(fist,fist+f.P(1.75f*size,1.12f*size,.25f),f.U,.18f*size,A(silver,.93f),A(red,.82f),.075f,.82f);
            Show(parent,giant,target,duration);
        }
        using var heavy=new Art(floor,view);
        float r=Mathf.Clamp(spread,1.2f,5.1f);
        heavy.Ring(Vector3.Up*-.93f,r,.034f,A(red,.74f),.18f,.90f,1);
        for(int i=0;i<(peak?15:9);i++)
        {
            float angle=i*2.399963f;
            Vector3 p=floor.Circle(angle,r*.46f,-.94f),q=floor.Circle(angle+.04f,r*(.71f+.21f*Seed(i)),-.94f);
            heavy.Ribbon(p,q,.044f,.005f,A(black,.82f),.20f,.91f,plane:Vector3.Up);
        }
        if(!activation)Sparks(heavy,Vector3.Zero,1.4f,steel,peak,.22f);
        Show(parent,heavy,target,duration);
    }

    static void Rivers(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color silver=new("d9f1f4"),blue=new("629dbb"),gold=new("e4c47a"),seal=new("b45148");
        using var a=new Art(f,view);
        // Sogyo no Kotowari: linked paired blades and five talismans connected
        // by the cord. Bankai has not been revealed; advanced intensity below
        // remains exactly the same transfer motif, not a new form.
        Vector3 left=f.P(-.65f,-.22f,.02f),right=f.P(.65f,-.22f,.02f);
        a.Blade(left,f.P(-.91f,.84f,.27f),f.R,.105f,silver,blue,.025f,.91f);
        a.Blade(right,f.P(.91f,.84f,.27f),f.R,.105f,silver,blue,.025f,.91f);
        Vector3 Cord(float t)=>f.P(Mathf.Lerp(-.65f,.65f,t),-.22f-Mathf.Sin(t*Mathf.Pi)*.39f,.02f);
        for(int i=0;i<24;i++)a.Ribbon(Cord(i/24f),Cord((i+1)/24f),.015f,.015f,gold,.06f,.91f);
        for(int i=0;i<5;i++)
        {
            Vector3 c=Cord((i+1)/6f)-f.U*.075f;
            Plate(a,c,.12f,.19f,seal,gold,.09f+i*.025f,.92f);
        }
        if(!activation)
        {
            int fragments=finale?11:6;
            for(int i=0;i<fragments;i++)
            {
                float t=(i+.25f)/fragments;
                Vector3 p=f.P(-.16f-.17f*Seed(i),.21f,reach*t),q=f.P(.14f+.15f*Seed(i+3),.25f,reach*t+.35f);
                a.Ribbon(p,q,.025f,.002f,A(silver,.86f),.09f+t*.17f,.89f);
            }
            if(finale)
                a.Blade(f.P(.25f,.22f,.22f),f.P(0,.22f,reach),f.R,.11f,A(blue,.77f),A(silver,.92f),.12f,.84f);
        }
        Show(parent,a,root,duration);
        using var rings=new Art(floor,view);
        rings.Ring(Vector3.Up*-.93f,peak?1.19f:.88f,.022f,A(blue,.76f),.08f,.87f,2);
        rings.Ring(Vector3.Up*-.92f,peak?1.52f:1.27f,.016f,A(silver,.78f),.21f,.92f,1);
        if(!activation)Sparks(rings,Vector3.Zero,finale?.98f:.56f,silver,peak,.30f);
        Show(parent,rings,target,duration);
    }
}

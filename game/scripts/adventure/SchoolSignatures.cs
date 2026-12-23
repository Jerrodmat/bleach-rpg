using Godot;

namespace Adventure;

/// <summary>Illustrated, stage-specific accents for the nine featured Soul Reaper schools.
/// All geometry is authored here, without imported show or game assets. These effects are
/// presentation only: no damage, collisions, save fields or network inputs originate here.</summary>
internal static class SchoolSignatures
{
    internal static bool Has(string? key) => key is "Night Arc" or "Winter Veil" or "Spine Whip"
        or "Orchid Rain" or "Red Loom" or "Still Mirror" or "Viper Reed" or "Ember Compass" or "Rime Crown";

    static readonly Shader Ink = new() { Code = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
        uniform float phase = 0.0;
        uniform vec3 travel = vec3(0.0);
        varying float envelope;
        void vertex(){
            float t=clamp((phase-UV.x)/max(.02,UV.y-UV.x),0.,1.);
            envelope=smoothstep(0.,.07,t)*(1.-smoothstep(.32,1.,t));
            VERTEX+=travel*(smoothstep(0.,.32,phase)-1.);
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.15;
            ALPHA=COLOR.a*envelope;
        }
        """ };
    static readonly Color Dark = new("17121a");

    // Every strip widens then tapers; bright interiors sit beside a dark ink edge.
    // The timing is local to the strip (release blooms, and casts travel down range).
    sealed class Drawing : IDisposable
    {
        readonly SurfaceTool st = new();
        readonly Vector3 towards, right, view;
        public Drawing(Vector3 direction,Vector3 cameraForward)
        {
            towards = direction.LengthSquared()>.001f ? direction.Normalized() : Vector3.Forward;
            right = towards.Cross(Vector3.Up).Normalized();
            if(right.LengthSquared()<.01f) right=Vector3.Right;
            view=cameraForward.Normalized();
            st.Begin(Mesh.PrimitiveType.Triangles);
        }
        public Vector3 At(float x,float y,float z) => right*x+Vector3.Up*y+towards*z;
        public Vector3 Ring(float t,float r,float y=0,float z=0)=>At(Mathf.Cos(t)*r,y,Mathf.Sin(t)*r+z);
        void Vertex(Vector3 v,Color c,float born,float end)
        {
            st.SetColor(c.SrgbToLinear());
            st.SetUV(new(born,end));
            st.AddVertex(v);
        }
        public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color tone,float born=0,float end=1)
        {
            Vertex(a,tone,born,end);Vertex(b,tone,born,end);Vertex(c,tone,born,end);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float born=0,float end=1)
        {
            Triangle(a,b,c,tint,born,end);Triangle(a,c,d,tint,born,end);
        }
        public void Ribbon(Vector3 a,Vector3 b,float widthA,float widthB,Color tint,float born=0,float end=1,Vector3 normal=default)
        {
            if(a.DistanceSquaredTo(b)<1e-7f)return;
            Vector3 perpendicular=(normal==default?view:normal).Cross(b-a).Normalized();
            if(perpendicular.LengthSquared()<.01f)perpendicular=right;
            Quad(a-perpendicular*widthA,a+perpendicular*widthA,b+perpendicular*widthB,b-perpendicular*widthB,tint,born,end);
        }
        public void Brush(Vector3 a,Vector3 b,float widthA,float widthB,Color tint,float born=0,float end=1,float edge=.18f)
        {
            // Place the slim ink border behind the painted core, avoiding coplanar sorting.
            Ribbon(a,b,widthA*(1+edge),widthB*(1+edge),Dark,born,end);
            Ribbon(a+view*.012f,b+view*.012f,widthA,widthB,tint,born,end);
        }
        public void Petal(Vector3 p,float r,float a,Color tint,float born,float end=1)
        {
            Vector3 x=right*Mathf.Cos(a)+Vector3.Up*Mathf.Sin(a);
            Vector3 y=right*-Mathf.Sin(a)+Vector3.Up*Mathf.Cos(a);
            Vector3 l=p-x*r, rgt=p+x*r, top=p+y*r*.52f, low=p-y*r*.37f;
            Quad(l,top,rgt,low,tint,born,end);
            Triangle(l,top,p+view*.01f,tint.Lightened(.49f),born,end);
        }
        public void Arc(float radius,float height,float centerZ,float from,float length,float width,Color tint,float born=0,float end=1)
        {
            const int count=32;
            for(int i=0;i<count;i++){
                float t=i/(float)count,u=(i+1)/(float)count;
                Vector3 p=Ring(from+t*length,radius,height,centerZ);
                Vector3 q=Ring(from+u*length,radius,height,centerZ);
                Ribbon(p,q,width*Mathf.Sin(t*Mathf.Pi),width*Mathf.Sin(u*Mathf.Pi),tint,born,end,Vector3.Up);
            }
        }
        public void Crescent(float centerZ,float span,float rise,float width,Color tint,bool black,float born=0,float end=1)
        {
            // Continuous shared contours, with separately painted edge/centre bands.
            // No independent quads with rotated endpoints (which leave comb-like seams).
            const int count=44;
            Color edgeColor=new Color(tint,.92f);
            Color centerColor=new Color(black?Dark:tint.Lightened(.73f),black?.94f:.89f);
            Color feather=new Color(tint,.30f);
            Vector3 Point(float s,float lane)
            {
                float bell=MathF.Max(0,Mathf.Sin(s*Mathf.Pi));
                float mass=width*Mathf.Pow(bell,.72f);
                float irregularity=.045f*Mathf.Sin(s*59f)*bell;
                float y=rise*bell+.86f*s;
                return At(Mathf.Lerp(-span,span,s),y+mass*lane+irregularity,centerZ-.6f*bell);
            }
            for(int i=0;i<count;i++){
                float a=i/(float)count,b=(i+1)/(float)count;
                void Band(float low,float high,Color color)
                {
                    Quad(Point(a,low),Point(a,high),Point(b,high),Point(b,low),color,born,end);
                }
                Band(-.84f,-.61f,feather);
                Band(-.61f,-.41f,edgeColor);
                Band(-.41f,.65f,centerColor);
                Band(.65f,.95f,edgeColor);
                Band(.95f,1.06f,feather);
            }
            // Two thin chipped paint streaks follow the contour, providing energy
            // rather than an enormous solid screen-covering glow.
            for(int i=2;i<count-2;i++){
                if(i%9>4)continue;
                float a=i/(float)count,b=(i+.82f)/count;
                Ribbon(Point(a,1.19f),Point(b,1.28f),.011f,0,edgeColor,born+.02f,end);
            }
        }
        public ArrayMesh BakeMesh()=>st.Commit();
        public void Dispose()=>st.Dispose();
    }

    internal static void Draw(Node3D parent,string name,Vector3 from,Vector3 to,Vector3 forward,Vector3 cameraForward,float radius,bool release,bool peak,bool finisher=false)
    {
        if(!Has(name))return;
        Vector3 delta=to-from;
        Vector3 direction=new(delta.X,0,delta.Z);
        if(direction.LengthSquared()<.01f)direction=new(forward.X,0,forward.Z);
        float reach=release?1.85f:Mathf.Clamp(direction.Length(),1.4f,20f);
        float spread=release?1.47f:radius>0?Mathf.Clamp(radius*.63f,.95f,3.4f):1.73f;
        if(finisher)spread*=1.13f;
        using var art=new Drawing(direction,cameraForward);
        float z=release?0:radius>0?0:reach*.82f;
        float phase=peak?1.32f:1f;
        static float Seed(int i)=>(i*37%101)/101f;
        void Spark(Vector3 p,Vector3 q,float mass,Color c,float delay=0)=>art.Ribbon(p,q,mass,0,c,delay,.93f);
        void Snow(float opacity,int count,float size,Color c)
        {
            for(int n=0;n<count;n++){
                float a=n*2.399963f;
                Vector3 p=art.Ring(a,(.35f+Seed(n)*.65f)*size,-.4f+Seed(n+2)*3.15f,z);
                var tint=new Color(c,opacity);
                for(int i=0;i<3;i++){
                    float t=a+i*Mathf.Pi/3;
                    Vector3 s=art.At(Mathf.Cos(t),Mathf.Sin(t),0)*(.12f+.15f*Seed(n+6));
                    art.Ribbon(p-s,p+s,.012f,.012f,tint,.08f+Seed(n+1)*.2f,.94f);
                }
            }
        }
        switch(name)
        {
            case "Night Arc": // Zangetsu / Tensa Zangetsu
            {
                Color slash=new(peak?"db303c":"92ddff");
                art.Crescent(z,spread*phase,peak?.87f:.64f,peak?.43f:.31f,slash,peak,.03f,.92f);
                if(finisher)art.Crescent(z-.42f,spread*.69f,.44f,.11f,slash,peak,.18f,.94f);
                for(int i=0;i<(peak?12:7);i++){
                    float s=Seed(i),x=(s-.5f)*spread*1.9f;
                    Spark(art.At(x,.10f+s*.95f,release?-.8f:Mathf.Max(0,z-3.6f-s)),art.At(x*.75f,.32f+s*1.25f,z+.10f),.028f+s*.055f,slash,.04f+s*.23f);
                }
                break;
            }
            case "Orchid Rain": // Senbonzakura / Kageyoshi
            {
                Color pink=new("f58aad");
                if(release && peak)for(int i=0;i<8;i++){
                    float at=(i-3.5f)*.46f;
                    for(int sign=-1;sign<=1;sign+=2)
                        art.Brush(art.At(sign*1.48f,-1,at),art.At(sign*1.48f,2.95f,at),.10f,0,new("f7e4f3"),.015f*i,.70f);
                }
                for(int i=0;i<(peak?80:34);i++){
                    float a=i*2.399963f,p=Seed(i),r=spread*(.26f+.72f*p);
                    Vector3 stem=art.Ring(a,r,-.5f+Seed(i+9)*3.3f,z);
                    art.Petal(stem,(.065f+.12f*Seed(i+3))*phase,a,pink.Lerp(new("ffebe7"),p*.53f),.04f+Seed(i+1)*.28f);
                    if(i%4==0) Spark(stem-art.At(0,.10f,.42f),stem,.018f,pink.Lightened(.3f),.04f+p*.18f);
                }
                break;
            }
            case "Winter Veil": // Sode no Shirayuki / Hakka no Togame
            {
                Color white=new("f5f4ec");
                for(int ring=0;ring<(peak?3:1);ring++)
                    art.Arc(spread*(.35f+.33f*ring),-1.03f,z,.14f*ring,Mathf.Tau-.06f,.09f,white,.04f*ring,.88f);
                for(int i=0;i<(peak?24:9);i++){
                    float a=Mathf.Tau*i/(peak?24:9),r=spread*(.68f+.31f*Seed(i));
                    var foot=art.Ring(a,r,-1,z);
                    art.Brush(foot,foot+Vector3.Up*((.7f+Seed(i+1))*(peak?2.1f:.65f)),.09f,0,new("dce8f4"),.12f+Seed(i)*.12f,.98f);
                }
                Snow(.93f,peak?26:12,spread,white);
                break;
            }
            case "Spine Whip": // Zabimaru / Soo Zabimaru
            {
                int count=peak?18:11;
                float length=release?3.6f:radius>0?spread:reach;
                Vector3 Segment(float t)=>art.At(Mathf.Sin(t*Mathf.Tau*1.25f)*(.55f+.4f*phase),.33f+Mathf.Sin(t*Mathf.Pi)*1.35f,t*length-(release?1.8f:0));
                for(int i=0;i<count;i++){
                    float t=i/(float)count,u=(i+.80f)/count;
                    Vector3 a=Segment(t),b=Segment(u);
                    art.Brush(a,b,.19f*phase,.12f*phase,new("ddc4a2"),.025f+i*.011f,.85f);
                    art.Ribbon(a+Vector3.Up*.1f,b+Vector3.Up*.10f,.065f,.04f,new("9f3e32"),.025f+i*.011f,.85f);
                }
                if(peak){
                    art.Crescent(z,1.35f,.64f,.23f,new("de704e"),false,.18f,.94f);
                    for(int i=0;i<7;i++)Spark(art.At(i*.27f-.81f,-.2f,z),art.At(i*.39f-1.17f,1.4f,z-.82f),.077f,new("e5bc85"),.09f+i*.019f);
                }
                break;
            }
            case "Red Loom": // Benihime / Kannonbiraki Benihime Aratame
            {
                Color crimson=new("c83045");
                int n=peak?12:5;
                float span=release?spread:Mathf.Max(1.3f,spread);
                for(int i=0;i<n;i++){
                    float x=(i/(float)(n-1)-.5f)*span*1.9f;
                    art.Brush(art.At(x,-.88f,z-.36f),art.At(x*.86f,2.08f,z+.26f),.028f,.045f,crimson,.04f+i*.014f,.92f);
                    if(peak)for(int s=0;s<3;s++)
                        art.Ribbon(art.At(x-.115f,-.48f+s*.82f,z),art.At(x+.115f,-.23f+s*.82f,z),.024f,.024f,new("fee7c8"),.16f,.94f);
                }
                for(int i=0;i<(peak?5:2);i++)
                    art.Ribbon(art.At(-span,-.45f+i*.61f,z),art.At(span,-.15f+i*.61f,z),.03f,.03f,crimson,.08f+i*.05f,.96f);
                break;
            }
            case "Still Mirror": // Kyoka Suigetsu; game's explicitly fan-concept peak
            {
                Color glass=new("97d8e8");
                for(int i=0;i<(peak?9:4);i++){
                    float a=i*2.399963f;Vector3 p=art.Ring(a,spread*.70f,.45f+Seed(i)*.9f,z);
                    float s=peak?.48f:.32f;
                    Vector3 x=art.At(s,0,0),y=Vector3.Up*s*1.6f;
                    art.Quad(p-x-y,p+x-y*.62f,p+x+y,p-x+y*.62f,new Color(glass,.22f),.07f+i*.018f,.95f);
                    art.Brush(p-x-y,p+x+y,.017f,.012f,glass,.07f+i*.018f,.95f);
                    art.Brush(p-x+y*.62f,p+x-y*.62f,.012f,.023f,new("dceff4"),.07f+i*.018f,.95f);
                }
                break;
            }
            case "Viper Reed": // Shinso / Kamishini no Yari
            {
                float d=release?2.1f:reach;
                // Shinso grows along the aim axis in staggered steel sections.
                // The needle appears to extend rather than teleport to the target.
                int segments=peak?23:15;
                float width=peak?.113f:.078f;
                for(int i=0;i<segments;i++)
                {
                    float t=i/(float)segments,u=(i+1)/(float)segments;
                    float startWidth=i==segments-1?width:width*(1f-.16f*t);
                    float endWidth=i==segments-1?0:width*(1f-.16f*u);
                    float lead=.014f+t*(peak?.07f:.18f);
                    float tail=.56f+.18f*t;
                    Vector3 a=art.At(0,.36f,d*t),b=art.At(0,.36f,d*u);
                    art.Brush(a,b,startWidth,endWidth,new("f3f0e6"),lead,tail,.36f);
                    art.Ribbon(a+art.At(0,.018f,0),b+art.At(0,.018f,0),startWidth*.28f,endWidth*.28f,new("b8c9d8"),lead,tail);
                    if(peak&&finisher&&i%3==0)
                        art.Ribbon(a+art.At(.07f,-.04f,0),b+art.At(.07f,-.04f,0),.022f,0,new("e1edf4"),lead+.09f,.81f);
                }
                // A clean, tapered steel point and a narrow pressure wake.
                art.Triangle(art.At(-width,.36f,d*.9f),art.At(width,.36f,d*.9f),art.At(0,.36f,d),new("f7f5eb"),.08f,.69f);
                for(int i=0;i<(peak?22:9);i++){
                    float x=(Seed(i)-.5f)*1.9f;
                    Spark(art.At(x,.2f+Seed(i+7)*.9f,d*.18f),art.At(x*.24f,.36f+Seed(i+7)*.18f,d),.017f,new("e0ecf3"),.015f+Seed(i+1)*.12f);
                }
                break;
            }
            case "Ember Compass": // Ryujin Jakka / Zanka no Tachi
            {
                Color flame=new(peak?"ffbe63":"ff713d");
                if(!peak){
                    art.Arc(spread,-.58f,z,0,Mathf.Tau-.13f,.24f,flame,.03f,.92f);
                    for(int i=0;i<24;i++){
                        float a=i*2.399963f;Vector3 p=art.Ring(a,spread*.76f,-.95f,z);
                        Spark(p,p+art.At(Mathf.Sin(a)*.33f,.8f+Seed(i)*1.9f,Mathf.Cos(a)*.5f),.13f,flame.Lerp(new("ffc77d"),Seed(i)),.07f+Seed(i+1)*.22f);
                    }
                }else{
                    // Peak represents a condensed blade, not a bigger fireball.
                    art.Crescent(z,spread*1.07f,.38f,.15f,new("f4dfaa"),true,.02f,.77f);
                    for(int i=0;i<18;i++){
                        float a=i*2.399963f;Vector3 p=art.Ring(a,spread*(.28f+.6f*Seed(i)),-.8f+Seed(i+1),z);
                        Spark(p,p+art.At(.03f,.3f+Seed(i+2)*.62f,.10f),.024f,flame,.08f+Seed(i)*.35f);
                    }
                }
                break;
            }
            case "Rime Crown": // Hyorinmaru / Daiguren Hyorinmaru
            {
                Color ice=new("7fcde5");
                int n=peak?26:12;
                for(int i=0;i<n;i++){
                    float a=i*2.399963f;Vector3 p=art.Ring(a,spread*(.35f+.64f*Seed(i)),-.75f,z);
                    float h=(.75f+Seed(i+1)*1.4f)*phase;
                    art.Brush(p,p+art.At(Mathf.Cos(a)*.38f,h,Mathf.Sin(a)*.42f),.14f*phase,0,ice,.10f+Seed(i)*.14f,.96f);
                }
                if(release && peak)for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<6;i++)art.Brush(art.At(.22f*side,.68f+i*.12f,-.32f),art.At(side*(1.52f-i*.08f),1.72f-i*.24f,-.68f),.13f,0,new("c0f6fb"),.025f*i,.96f);
                else if(radius<=0 || release){
                    // Hyorinmaru's recognisable outline: a winding ice body,
                    // crystalline dorsal scales, angular horned head and jaw.
                    // These convex facets are authored in world space, not a sprite.
                    float length=release?2.1f:reach;
                    Vector3 P(float s)=>art.At(.58f*phase*Mathf.Sin(s*Mathf.Tau*1.15f),.42f+.55f*Mathf.Sin(s*Mathf.Pi),length*s);
                    const int bodyCount=20;
                    for(int i=0;i<bodyCount;i++){
                        float t=i/(float)bodyCount,u=(i+1)/(float)bodyCount;
                        Vector3 a=P(t),b=P(u);
                        float w=(.035f+.15f*t)*phase,v=(.035f+.15f*u)*phase;
                        float born=.02f+t*.19f;
                        art.Brush(a,b,w,v,ice,born,.94f,.25f);
                        art.Ribbon(a+Vector3.Up*w*.48f,b+Vector3.Up*v*.48f,w*.40f,v*.40f,new("d1f4ff"),born,.94f);
                        if(i%2==1)
                        {
                            Vector3 top=a+Vector3.Up*(w*1.9f);
                            art.Triangle(a,b,top+art.At(0,0,-.1f),new("bfeaf3"),born,.94f);
                        }
                    }
                    Vector3 h=P(1);
                    float scale=peak?.63f:.45f;
                    Vector3 H(float x,float y,float z)=>h+art.At(x*scale,y*scale,z*scale);
                    Color darkIce=new("4992b6"), brightIce=new("d6f9ff");
                    float headBirth=.18f;
                    art.Quad(H(-.65f,.18f,-.22f),H(-.38f,.62f,.28f),H(.38f,.62f,.28f),H(.65f,.18f,-.22f),ice,headBirth,.92f);
                    art.Triangle(H(-.38f,.62f,.28f),H(.38f,.62f,.28f),H(0,.13f,1.05f),brightIce,headBirth,.92f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        float s=side;
                        art.Quad(H(s*.65f,.18f,-.22f),H(s*.38f,.62f,.28f),H(0,.13f,1.05f),H(s*.30f,-.13f,.77f),ice,headBirth,.92f);
                        art.Triangle(H(s*.65f,.18f,-.22f),H(s*.72f,.80f,-.54f),H(s*.35f,.57f,.19f),brightIce,headBirth,.92f);
                        art.Triangle(H(s*.36f,.28f,.38f),H(s*.46f,.32f,.52f),H(s*.23f,.19f,.66f),new("172d4a"),headBirth,.92f);
                        art.Triangle(H(s*.65f,.02f,.0f),H(s*.30f,-.15f,.77f),H(0,-.29f,.96f),darkIce,headBirth,.92f);
                    }
                    art.Triangle(H(-.30f,-.15f,.77f),H(.30f,-.15f,.77f),H(0,-.29f,.96f),brightIce,headBirth,.92f);
                }else{
                    // Frozen pillars are a radial attack; show the actual outer radius.
                    art.Arc(radius,-.99f,0,0,Mathf.Tau,.023f,new Color(ice,.60f),.03f,.86f);
                }
                Snow(.86f,peak?15:8,spread,ice.Lightened(.5f));
                break;
            }
        }
        Vector3 travel=!release && radius<=0 && name is ("Night Arc" or "Orchid Rain" or "Winter Veil" or "Still Mirror" or "Red Loom" or "Ember Compass") ? direction.Normalized()*z : Vector3.Zero;
        Spawn(parent,art,from+Vector3.Up*(release?.69f:1.05f),release?(peak?.83f:.61f):peak?.69f:.49f,travel);
    }

    // Flash step is a receding column of ink strokes. It reads as acceleration
    // rather than a teleport explosion and never changes the step distance.
    internal static void Shunpo(Node3D parent,Vector3 from,Vector3 direction,Vector3 cameraForward)
    {
        using var ar=new Drawing(direction,cameraForward);
        for(int i=0;i<19;i++){
            float u=SeedForStep(i);
            float x=(SeedForStep(i+5)-.5f)*1.12f;
            float y=SeedForStep(i+1)*1.75f-.65f;
            Vector3 a=ar.At(x,y,-1.26f-u*.58f),b=ar.At(x*.72f,y+.045f,.75f+u*.6f);
            ar.Ribbon(a,b,.017f+.018f*u,0,i%3==0?new Color("1b1b23"):new Color("ecebf3"),.015f*u,.94f);
        }
        Spawn(parent,ar,from+Vector3.Up*1.04f,.23f);
    }

    static float SeedForStep(int i)=>(i*53%103)/103f;
    static void Spawn(Node3D parent,Drawing art,Vector3 position,float duration,Vector3 travel=default)
    {
        var mat=new ShaderMaterial{Shader=Ink};
        mat.SetShaderParameter("phase",0f);
        mat.SetShaderParameter("travel",travel);
        var fx=new MeshInstance3D{
            Position=position,Mesh=art.BakeMesh(),MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=3
        };
        parent.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(phase=>mat.SetShaderParameter("phase",phase)),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

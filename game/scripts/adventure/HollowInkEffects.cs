using Godot;
using System;

namespace Adventure;

/// <summary>Presentation-only Hollow silhouettes and staged pressure/evolution cues.</summary>
internal static partial class HollowInkEffects
{
    static readonly Color Black=new("1a131d"), Bone=new("eee3cf"), Crimson=new("d94f55");
    static readonly Shader Ink=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.0;
        varying float envelope;
        void vertex(){
            float age=clamp((phase-UV.x)/max(0.02,UV.y-UV.x),0.,1.);
            envelope=smoothstep(0.,.055,age)*(1.-smoothstep(.54,1.,age));
            if(UV2.x>0.5){
                float boom=smoothstep(0.,.72,age);
                VERTEX*=mix(.32,1.0,boom);
            }
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.17*envelope;
            ALPHA=COLOR.a*envelope;
        }
        """};
    static float Seed(int i)=>(i*43%101)/101f;
    static Color Alpha(Color c,float a)=>new(c.R,c.G,c.B,a);

    sealed class Sketch:IDisposable
    {
        readonly SurfaceTool tool=new();
        readonly Vector3 forward,right,up,view;
        int faces;
        public Sketch(Vector3 direction,Vector3 camera)
        {
            forward=direction.LengthSquared()>.001f?direction.Normalized():Vector3.Forward;
            right=forward.Cross(Vector3.Up).Normalized();
            if(right.LengthSquared()<.001f)right=Vector3.Right;
            up=right.Cross(forward).Normalized();
            view=camera.LengthSquared()>.001f?camera.Normalized():Vector3.Back;
            tool.Begin(Mesh.PrimitiveType.Triangles);
        }
        public Vector3 At(float x,float y,float z)=>right*x+up*y+forward*z;
        void Vertex(Vector3 p,Color c,float born,float end,bool expand)
        {
            tool.SetColor(c.SrgbToLinear());tool.SetUV(new(born,end));tool.SetUV2(new(expand?1:0,0));tool.AddVertex(p);
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color pigment,float born=0,float end=.9f,bool expand=false)
        {
            Vertex(a,pigment,born,end,expand);Vertex(b,pigment,born,end,expand);Vertex(c,pigment,born,end,expand);faces++;
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color pigment,float born=0,float end=.9f,bool expand=false)
        {
            Tri(a,b,c,pigment,born,end,expand);Tri(a,c,d,pigment,born,end,expand);
        }
        public void Strip(Vector3 a,Vector3 b,float widthA,float widthB,Color c,float born=0,float end=.9f,bool expand=false,Vector3 plane=default)
        {
            var side=(plane==default?view:plane).Cross(b-a).Normalized();
            if(side.LengthSquared()<.001f)side=right;
            Quad(a-side*widthA,a+side*widthA,b+side*widthB,b-side*widthB,c,born,end,expand);
        }
        public void Brush(Vector3 a,Vector3 b,float w1,float w2,Color c,float born=0,float end=.9f,bool expand=false)
        {
            Strip(a,b,w1*1.48f,w2*1.48f,Black,born,end,expand);
            Strip(a+view*.028f,b+view*.028f,w1,w2,c,born,end,expand);
        }
        public void Ring(float radius,float width,float y,Color pigment,float born,float end,bool floor=true)
        {
            Vector3 Point(float r,float t)=>floor?At(Mathf.Cos(t)*r,y,Mathf.Sin(t)*r):At(Mathf.Cos(t)*r,Mathf.Sin(t)*r,y);
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.Tau/40,b=(i+1)*Mathf.Tau/40;
                if(i%10==9)continue;
                Quad(Point(radius-width,a),Point(radius,a),Point(radius,b),Point(radius-width,b),pigment,born,end,true);
            }
        }
        public void Claw(Vector3 center,float radius,float rise,Color pigment,float delay=0)
        {
            for(int j=0;j<3;j++)
            {
                var tip=center+At((j-1)*.29f,0,-.1f*j);
                for(int i=0;i<22;i++)
                {
                    float a=i/22f,b=(i+1)/22f;
                    Vector3 Point(float t)=>tip+At(radius*Mathf.Sin((t-.5f)*2.36f),rise*(.5f-t),-radius*.58f*(1-Mathf.Cos((t-.5f)*2.36f)));
                    float W(float t)=>.12f*Mathf.Sin(t*Mathf.Pi)*radius;
                    Brush(Point(a),Point(b),W(a),W(b),pigment,delay+j*.04f,.84f+j*.03f);
                }
            }
        }
        public void Shards(Vector3 center,float spread,Color pigment,int count,float born=.12f)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*2.399963f,x=Mathf.Cos(a)*spread*Seed(i+5),y=Seed(i+4)*spread;
                var p=center+At(x,y,Mathf.Sin(a)*spread*Seed(i+7));
                float len=.095f+.28f*Seed(i+13);
                Tri(p,p+At(len*.4f,len*.6f,0),p+At(-len*.5f,-len*.35f,len*.2f),pigment,born+.15f*Seed(i+3),.95f,true);
                Tri(p,p+At(-len*.5f,-len*.35f,len*.2f),p+At(.1f,-len*.24f,-len*.45f),Bone,born+.15f*Seed(i+3),.95f,true);
            }
        }
        public void PressureColumn(float length,float spread,Color color)
        {
            // Axis-local layered flared beam, not a screen overlay; draw four
            // ribbons to keep the shot tangible when the camera orbits.
            var from=At(0,0,.2f);var to=At(0,0,length);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.Pi/4;
                var r=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                Quad(from-r*spread,from+r*spread,to+r*spread*.77f,to-r*spread*.77f,Alpha(color,.42f),0,.72f);
                Quad(from-r*spread*.37f,from+r*spread*.37f,to+r*spread*.33f,to-r*spread*.33f,Bone,0,.39f);
            }
            for(int i=0;i<16;i++)
            {
                float a=i*2.399963f,z=length*(.2f+.8f*Seed(i+1));
                var p=At(Mathf.Cos(a)*spread*1.7f,Mathf.Sin(a)*spread*1.7f,z);
                Strip(p-At(0,0,length*.16f),p,.028f,0,color,.13f+.24f*Seed(i+3),.9f);
            }
        }
        public void Play(Node3D parent,Vector3 origin,string name,float seconds)
        {
            if(faces==0||!GodotObject.IsInstanceValid(parent)||!parent.IsInsideTree())return;
            var material=new ShaderMaterial{Shader=Ink};
            material.SetShaderParameter("phase",0f);
            var node=new MeshInstance3D{Name=name,Mesh=tool.Commit(),MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=6};
            node.Position=origin;
            parent.AddChild(node);
            var tween=node.CreateTween();
            tween.TweenProperty(material,"shader_parameter/phase",1.05f,seconds).SetTrans(Tween.TransitionType.Linear);
            tween.TweenCallback(Callable.From(node.QueueFree));
        }
        public void Dispose()=>tool.Dispose();
    }

    public static bool Has(string? school)=>(school is "Caustic Coil" or "Deep Angler" or "Choir Maw"
        or "Golden Cage" or "Lone Hunter" or "Rift Stalker" or "Ivory Hunter" or "Broken Horn") || HasSecondary(school) || HasFinalSchools(school);

    // All twenty-six Hollow school identities get tailored techniques. Keep the
    // generic presentation for all other schools (the library remains intact).
    public static void Draw(Node3D parent,string school,int stage,Vector3 from,Vector3 to,Vector3 direction,
        Vector3 cameraForward,float radius,int id,bool empowered,Color aura)
    {
        if(!Has(school) || id is not (0 or 11 or 12))return;
        Vector3 delta=to-from;
        if(delta.LengthSquared()<.01f)delta=direction*1.8f;
        if(radius>0&&id!=0)
        {
            // The cast target remains the actual target, even for a radial
            // footprint; the existing area telegraph still owns its radius.
            delta=new(delta.X,0,delta.Z);
            if(delta.LengthSquared()<.01f)delta=direction*1.4f;
        }
        float reach=Mathf.Clamp(delta.Length(),.8f,25f);
        float size=1.0f+.10f*stage+(empowered?.16f:0);
        bool last=id==12;
        using var art=new Sketch(delta,cameraForward);
        var center=art.At(0,0,reach*.9f);
        if(id==0){Reveal(parent,from,stage,aura);return;}
        switch(school)
        {
            case "Caustic Coil":
                var acid=new Color("9cdb59");
                for(int i=0;i<36;i++)
                {
                    float t=i/36f,u=(i+1)/36f;
                    Vector3 Coil(float s)=>art.At(Mathf.Sin(s*Mathf.Tau*3)*.25f*size,Mathf.Cos(s*Mathf.Tau*3)*.25f*size,s*reach);
                    art.Brush(Coil(t),Coil(u),.07f*size,.05f*size,acid,t*.18f,.83f);
                }
                art.Shards(center,size*.65f,acid,last?15:9);
                break;
            case "Deep Angler":
                for(int i=1;i<=24;i++)
                {
                    float t=(i-1)/24f,u=i/24f;
                    Vector3 Line(float k)=>art.At(Mathf.Sin(k*Mathf.Pi)*.62f,Mathf.Sin(k*Mathf.Pi)*.6f,k*reach);
                    art.Brush(Line(t),Line(u),.035f,.035f,aura,t*.09f,.82f);
                }
                if(last)art.Claw(center,size*1.15f,1.05f,Bone,.07f);
                else art.Shards(center,.42f,aura,7);
                break;
            case "Choir Maw":
                if(last)art.PressureColumn(reach,size*.31f,Crimson);
                else for(int n=0;n<3;n++)art.Ring((1.15f+n*.53f)*size,.067f,-.75f,Alpha(Crimson,.76f),n*.13f,.91f);
                break;
            case "Golden Cage":
                Color gold=new("e7ba63");
                for(int s=-1;s<=1;s+=2)for(int i=0;i<2;i++)
                {
                    var foot=center+art.At(s*(.56f+.24f*i)*size,-.8f,(i-.5f)*.78f*size);
                    art.Brush(foot,foot+art.At(0,2.85f*size,0),.034f,.015f,gold,i*.07f,.99f);
                }
                art.Shards(center,size*.81f,gold,10,.25f);
                break;
            case "Lone Hunter":
                art.Claw(center,size*(last?1.32f:.9f),1.18f,Crimson);
                art.Shards(center,size*.85f,Bone,last?15:8,.14f);
                break;
            case "Rift Stalker":
                var low=center+art.At(-.7f*size,-.7f*size,0);
                for(int i=0;i<6;i++)
                {
                    Vector3 A(float t)=>low+art.At((i%2==0?-.16f:.16f)*Mathf.Sin(t*10f),t*2.2f*size,t*.18f);
                    float t=i/6f,u=(i+1)/6f;
                    art.Brush(A(t),A(u),.14f,.08f,new Color("655880"),i*.025f,.86f);
                }
                art.Claw(center,size*.93f,.95f,Bone,.10f);
                break;
            case "Ivory Hunter":
                art.Claw(center,size*(last?1.7f:1.08f),1.42f,Bone);
                art.Shards(center,1.1f*size,Bone,14,.11f);
                break;
            case "Broken Horn":
                if(last)art.PressureColumn(reach,size*.43f,new Color("b0264d"));
                else{
                    for(int i=0;i<3;i++)art.Ring(size*(1.0f+.55f*i),.085f,-.72f,Crimson,.08f*i,.92f);
                    art.Claw(center,size*1.22f,1.8f,Alpha(Bone,.86f));
                }
                break;
            default:
                if(!DrawSecondary(art,school,reach,radius,size,last,aura) &&
                    !DrawFinalSchools(art,school,reach,radius,size,last,aura))return;
                break;
        }
        art.Play(parent,from+Vector3.Up*1.10f,"HollowSignature",last?.83f:.68f);
    }

    public static void Reveal(Node3D parent,Vector3 at,int stage,Color aura)
    {
        using var art=new Sketch(Vector3.Forward,Vector3.Back);
        float size=1.12f+stage*.19f;
        // Tapered broken rings remain near the feet, allowing the new silhouette
        // to stay visible. The advanced tiers use escalating vertical pressure.
        for(int i=0;i<3;i++)
            art.Ring(size*(.65f+i*.46f),.052f+.018f*stage,.06f+i*.025f,
                Alpha(i%2==0?Bone:aura,.75f),.10f*i,.87f+i*.03f);
        for(int i=0;i<10+stage*4;i++)
        {
            float a=i*2.399963f,r=size*(.36f+Seed(i+7)*.64f);
            var p=art.At(Mathf.Cos(a)*r,.18f,Mathf.Sin(a)*r);
            var tip=p+art.At(Mathf.Cos(a)*.28f, .55f+size*Seed(i+3)*1.22f, Mathf.Sin(a)*.28f);
            art.Brush(p,tip,.025f+Seed(i+1)*.045f,0,Alpha(i%3==0?Bone:aura,.8f),.05f+Seed(i+4)*.21f,.91f,true);
        }
        art.Shards(Vector3.Zero,size,Alpha(Bone,.83f),12+stage*2,.20f);
        art.Play(parent,at,"HollowEvolutionReveal",.86f+stage*.065f);
    }
}

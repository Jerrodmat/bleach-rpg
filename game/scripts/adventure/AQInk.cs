using Godot;

namespace Adventure;

/// <summary>
/// Original Arrancar/Quincy presentation mesh. Each glyph has a local timing interval
/// and motion channel. All effects are emitted by existing cast/contact calls and never
/// own damage, input, collisions, RNG, or the simulation clock.
/// </summary>
internal static class AQInk
{
    internal static readonly Color Ink = new("10151c"), White = new("eefcff");
    internal static readonly Color Scarlet = new("ef344d"), Maroon = new("73152e");
    internal static readonly Color Blue = new("2464bd"), Ice = new("56d7ff");
    internal static readonly Color Jade = new("37ee95"), Pine = new("126146");
    internal static readonly Color Water = new("23a4c8"), DeepWater = new("143a62");

    // UV encodes birth/death; UV2.x encodes motion (fixed, source compression,
    // traveling crest, or impact expansion). Shader phase is a per-instance resource.
    // No Engine.time_scale, no screen flash and no emitter per particle.
    static readonly Shader InkShader = new() { Code = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
        uniform float phase=0.0;
        uniform vec3 travel=vec3(0.0);
        uniform vec3 impact_position=vec3(0.0);
        uniform float luminosity=0.12;
        varying float envelope;
        void vertex() {
            float p=clamp((phase-UV.x)/max(0.02,UV.y-UV.x),0.0,1.0);
            envelope=smoothstep(0.0,0.045,p)*(1.0-smoothstep(0.27,1.0,p));
            if (UV2.x>2.5) {
                float a=smoothstep(0.0,0.70,p);
                VERTEX=impact_position+(VERTEX-impact_position)*mix(0.30,1.0,a);
            }
            else if (UV2.x>1.5) {
                VERTEX-=travel*(1.0-smoothstep(0.0,0.35,p));
            }
            else if (UV2.x>0.5) {
                VERTEX*=mix(1.0,0.34,smoothstep(0.15,1.0,p));
            }
        }
        void fragment() {
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*luminosity;
            ALPHA=clamp(COLOR.a*envelope,0.0,1.0);
        }
        """ };

    internal enum Motion { Fixed, Compression, Travel, Impact }
    internal static float Seed(int i) => (i*47%103)/103f;
    internal static Color Alpha(Color c,float a) => new(c.R,c.G,c.B,a);

    internal sealed class Drawing : IDisposable
    {
        readonly SurfaceTool tool = new();
        readonly Vector3 axis,right,up,view;
        int triangles;

        internal Drawing(Vector3 direction,Vector3 cameraForward)
        {
            axis=direction.LengthSquared()>.0001f?direction.Normalized():Vector3.Forward;
            right=axis.Cross(Vector3.Up).Normalized();
            if(right.LengthSquared()<.001f)right=Vector3.Right;
            up=right.Cross(axis).Normalized();
            view=cameraForward.LengthSquared()>.0001f?cameraForward.Normalized():Vector3.Back;
            tool.Begin(Mesh.PrimitiveType.Triangles);
        }

        internal Vector3 P(float x,float y,float z)=>right*x+up*y+axis*z;
        internal Vector3 Along(float z)=>axis*z;
        internal Vector3 RingPoint(Vector3 c,float r,float a)=>c+right*Mathf.Cos(a)*r+up*Mathf.Sin(a)*r;
        internal Vector3 FloorPoint(Vector3 c,float r,float a)=>c+right*Mathf.Cos(a)*r+axis*Mathf.Sin(a)*r;

        void V(Vector3 p,Color tint,float start,float stop,Motion motion)
        {
            tool.SetColor(tint.SrgbToLinear());
            tool.SetUV(new(start,stop));
            tool.SetUV2(new((float)motion,0));
            tool.AddVertex(p);
        }

        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Color hue,float born=-.04f,float end=.78f,Motion motion=Motion.Fixed)
        {
            V(a,hue,born,end,motion); V(b,hue,born,end,motion); V(c,hue,born,end,motion); triangles++;
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color hue,float born=-.04f,float end=.78f,Motion motion=Motion.Fixed)
        {
            Tri(a,b,c,hue,born,end,motion); Tri(a,c,d,hue,born,end,motion);
        }

        // Camera-facing strip. A normal override creates geometry in a specific
        // local plane (e.g. beam cross ribbons or the water sheet).
        internal void Ribbon(Vector3 a,Vector3 b,float wa,float wb,Color hue,
            float born=-.04f,float end=.78f,Motion motion=Motion.Fixed,Vector3 normal=default)
        {
            if(a.DistanceSquaredTo(b)<.000001f)return;
            var side=(normal==default?view:normal).Cross(b-a).Normalized();
            if(side.LengthSquared()<.001f)side=right;
            Quad(a-side*wa,a+side*wa,b+side*wb,b-side*wb,hue,born,end,motion);
        }

        internal void Brush(Vector3 a,Vector3 b,float wa,float wb,Color border,Color core,
            float born=-.04f,float end=.78f,Motion motion=Motion.Fixed)
        {
            Ribbon(a,b,wa*1.35f,wb*1.35f,border,born,end,motion);
            Ribbon(a+view*.018f,b+view*.018f,wa,wb,core,born,end,motion);
        }

        // Continuous curved strip: width/edge shares the same contour rather
        // than a string of unconnected decals. Double-sided, tapered ends.
        internal void Claw(Vector3 start,Vector3 control,Vector3 tip,float width,
            Color edge,Color core,float born=-.04f,float end=.75f)
        {
            const int samples=16;
            Vector3 Curve(float t) => start*(1-t)*(1-t)+control*2*(1-t)*t+tip*t*t;
            Vector3 Side(float t)
            {
                var tangent=(control-start)*(1-t)+(tip-control)*t;
                var side=view.Cross(tangent).Normalized();
                return side.LengthSquared()<.001f?right:side;
            }
            Vector3 Point(float t,float across)
            {
                float scale=width*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.Pi*t)),.66f);
                float stroke=.045f*width*Mathf.Sin(t*79f);
                return Curve(t)+Side(t)*(scale*across+stroke);
            }
            for(int i=0;i<samples;i++)
            {
                float a=i/(float)samples,b=(i+1)/(float)samples;
                float startTime=born+.055f*a;
                void Band(float low,float high,Color color) =>
                    Quad(Point(a,low),Point(a,high),Point(b,high),Point(b,low),color,startTime,end);
                Band(-1.28f,-.90f,edge); Band(-.90f,-.65f,Alpha(core,.75f));
                Band(-.65f,.40f,core); Band(.40f,.81f,White);
                Band(.81f,1.08f,Alpha(core,.70f)); Band(1.08f,1.23f,edge);
            }
        }

        internal void Ring(Vector3 center,float radius,float thickness,Color color,
            float born=-.04f,float end=.75f,bool floor=false,Motion motion=Motion.Fixed,int count=24)
        {
            Vector3 At(float r,float a)=>floor?FloorPoint(center,r,a):RingPoint(center,r,a);
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.Tau/count,b=(i+1)*Mathf.Tau/count;
                Quad(At(radius-thickness,a),At(radius,a),At(radius,b),At(radius-thickness,b),color,born,end,motion);
            }
        }

        internal void Burst(Vector3 center,float radius,Color color,int count=10,float born=.04f,float end=.77f,bool floor=false)
        {
            for(int i=0;i<count;i++)
            {
                float a=(i+Seed(i+3)*.34f)*Mathf.Tau/count;
                var tip=floor?FloorPoint(center,radius*(.70f+.25f*Seed(i+9)),a):RingPoint(center,radius*(.70f+.25f*Seed(i+9)),a);
                var heel=center+(tip-center)*(.14f+Seed(i+1)*.28f);
                Brush(heel,tip,.02f+.045f*Seed(i+6),0,Ink,color,born+Seed(i+2)*.09f,end,Motion.Impact);
            }
        }

        internal void Shards(Vector3 center,float radius,Color color,int count,float born=.10f,float end=.86f)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                var p=RingPoint(center,radius*(.30f+.72f*Seed(i+6)),a);
                float len=.11f+.25f*Seed(i+12);
                // faceted white/blue slivers, not diffuse point particles
                Tri(p+up*len,p+right*len*.37f,p-up*len,color,born+Seed(i+3)*.10f,end,Motion.Impact);
                Tri(p+up*len,p-up*len,p-right*len*.22f,Alpha(White,.86f),born+Seed(i+3)*.10f,end,Motion.Impact);
            }
        }

        internal void Arrow(float x,float y,float start,float goal,float width,Color edge,Color color,
            float born=-.04f,float end=.72f)
        {
            float sign=goal>=start?1:-1;
            float length=Mathf.Abs(goal-start);
            var tail=P(x,y,start);
            var mid=P(x*.63f,y,Mathf.Lerp(start,goal,.55f));
            var neck=P(x*.22f,y,goal-sign*Mathf.Min(.50f,length*.24f));
            var tip=P(x*.17f,y,goal);
            Brush(tail,mid,width*.24f,width,edge,color,born,end);
            Brush(mid,neck,width,width*.65f,edge,color,born+.025f,end);
            Brush(neck,tip,width*2.35f,0,edge,White,born+.04f,end);
            // Two geometric fletching barbs track the arrow point.
            for(int k=-1;k<=1;k+=2)
                Brush(neck+P(k*width*2.3f,width*1.1f,-sign*width*4.4f),tip,width*.49f,0,edge,color,born+.04f,end);
        }

        internal void Eye(Vector3 center,float size,Color edge,Color rim,Color pupil,
            float born=-.04f,float end=.8f)
        {
            Vector3 Q(float x,float y)=>center+right*(x*size)+up*(y*size);
            // Multi-faceted almond with dark fill, curved upper and lower ink edges.
            const int n=12;
            for(int i=0;i<n;i++)
            {
                float a=-1+2*i/(float)n,b=-1+2*(i+1)/(float)n;
                float A=Mathf.Sin((a+1)*Mathf.Pi*.5f)*.49f;
                float B=Mathf.Sin((b+1)*Mathf.Pi*.5f)*.49f;
                Quad(Q(a,A),Q(b,B),Q(b,-B),Q(a,-A),Alpha(edge,.84f),born,end);
                Brush(Q(a,A),Q(b,B),size*.021f,size*.023f,edge,rim,born,end);
                Brush(Q(a,-A),Q(b,-B),size*.017f,size*.019f,edge,rim,born,end);
            }
            Ring(center,size*.22f,size*.032f,pupil,born+.02f,end);
            Brush(Q(0,-.36f),Q(0,.36f),size*.035f,size*.035f,rim,pupil,born+.04f,end);
        }

        // Broad but bounded ink beam: crossed strips for oblique camera angles,
        // hard outer silhouette, narrow high-contrast core, no opaque bloom box.
        internal void Beam(float length,float radius,Color outline,Color outer,Color inner,bool voidCore=false)
        {
            const int segments=24;
            for(int plane=0;plane<3;plane++)
            {
                var normal=P(Mathf.Cos(plane*Mathf.Pi/3),Mathf.Sin(plane*Mathf.Pi/3),0);
                for(int i=0;i<segments;i++)
                {
                    float f=i/(float)segments,g=(i+1)/(float)segments;
                    float a=radius*(.32f+.66f*Mathf.Sin(f*Mathf.Pi*.82f)+.035f*Mathf.Sin(f*41f));
                    float b=radius*(.32f+.66f*Mathf.Sin(g*Mathf.Pi*.82f)+.035f*Mathf.Sin(g*41f));
                    var first=Along(f*length);var last=Along(g*length);
                    Ribbon(first,last,a*1.15f,b*1.15f,Alpha(outline,.94f),-.04f,.38f,normal:normal);
                    Ribbon(first+view*.016f,last+view*.016f,a,b,outer,-.04f,.52f,normal:normal);
                    Ribbon(first+view*.032f,last+view*.032f,a*.63f,b*.63f,voidCore?outline:inner,-.04f,.39f,normal:normal);
                    if(plane==0)
                        Ribbon(first+view*.043f,last+view*.043f,a*.18f,b*.18f,Alpha(inner,.90f),-.04f,.20f);
                }
            }
            // Moving shard traces remain after the first decisive frame.
            for(int i=0;i<12;i++)
            {
                float z=Seed(i+8)*length;
                float a=i*2.4f;
                var p=RingPoint(Along(z),radius*(.80f+Seed(i+11)*.33f),a);
                var q=p+axis*Mathf.Min(2.5f,length*.15f+Seed(i+16));
                Ribbon(p,q,.028f+.034f*Seed(i+4),0,Alpha(inner,.8f),.03f+.06f*Seed(i),.68f);
            }
        }

        internal void ChargeMotes(float radius,Color color,int n=12)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*2.39996f;
                var p=RingPoint(Along(-.05f),radius*(.52f+.45f*Seed(i+1)),a);
                var tail=p-axis*(.25f+.50f*Seed(i+9));
                var tip=p*.22f;
                Brush(tail,tip,.022f,0,Ink,color,-.04f,.30f,Motion.Compression);
            }
        }

        internal void Play(Node3D parent,string name,Vector3 origin,Vector3 impact,Vector3 travel,float seconds,float light=.12f)
        {
            if(triangles==0 || !GodotObject.IsInstanceValid(parent))return;
            var material=new ShaderMaterial { Shader=InkShader };
            material.SetShaderParameter("phase",0f);
            material.SetShaderParameter("impact_position",impact);
            material.SetShaderParameter("travel",travel);
            material.SetShaderParameter("luminosity",light);
            var node=new MeshInstance3D {
                Name=name, Position=origin, Mesh=tool.Commit(), MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                ExtraCullMargin=5
            };
            parent.AddChild(node);
            var tween=node.CreateTween();
            tween.TweenMethod(Callable.From<float>(p=>material.SetShaderParameter("phase",p)),0f,1f,seconds);
            tween.TweenCallback(Callable.From(node.QueueFree));
        }
        public void Dispose()=>tool.Dispose();
    }

    /// <summary>Ordinary Cero / Gran Rey Cero. Called from the existing full reach beam path.</summary>
    internal static void Cero(Node3D parent,Vector3 from,Vector3 to,Vector3 forward,
        Vector3 cameraForward,bool peak,Vector3? contact)
    {
        float length=(to-from).Length();
        if(length<.1f)return;
        var direction=to-from;
        if(direction.LengthSquared()<.001f)direction=forward;
        using var art=new Drawing(direction,cameraForward);
        var origin=from+Vector3.Up*1.1f;
        var impact=contact is {} point?point-origin:Vector3.Zero;
        // The cast hook is hit-confirm, not a windup. Put the decisive light on
        // this very frame. Source/pressure residue and sparks persist afterwards.
        var edge=peak?new Color("16234b"):new Color("4d1020");
        var color=peak?new Color("478bff"):new Color("ee3654");
        var center=peak?new Color("e3f2ff"):new Color("ffd3d8");
        float width=peak?.68f:.38f;
        art.Beam(length,width,edge,color,center);
        art.ChargeMotes(width*2.05f,color,peak?18:12);
        art.Ring(Vector3.Zero,width*1.52f,.058f,center,-.04f,.34f, count:22);
        if(contact.HasValue)
        {
            art.Ring(impact,width*(peak?2.35f:1.95f),.05f,color,-.04f,.78f,motion:Motion.Impact);
            art.Burst(impact,width*3.9f,color,peak?16:10);
            art.Shards(impact,width*2.35f,color,peak?12:8);
        }
        art.Play(parent,peak?"AQInk_GranReyCero":"AQInk_Cero",origin,
            impact,Vector3.Zero,peak?.83f:.62f);
    }
}

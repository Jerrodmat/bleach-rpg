using Godot;
using System.Runtime.CompilerServices;

namespace Adventure;

internal static partial class ZanInkCinematics
{
    internal static bool BlackWaveArtEnabled = !OS.GetCmdlineUserArgs().Contains("classic-black-getsuga");
    internal static bool BlackWaveCacheEnabled = !OS.GetCmdlineUserArgs().Contains("uncached-black-wave");

    // One continuous longitudinal paint field, unlike each legacy triangle's
    // restarted brush coordinates. Blood-red flowing current and dark mass
    // remain clear in sunlight or darkness. No screen taps or new textures.
    static readonly Shader BlackWavePaint=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float phase=0.;
        uniform vec3 flight=vec3(0.);
        uniform bool moving=false;
        uniform bool canonical_geometry=false;
        uniform vec3 wave_right=vec3(1.,0.,0.);
        uniform float wave_width=2.3;
        uniform vec3 wave_up=vec3(0.,1.,0.);
        uniform vec3 wave_forward=vec3(0.,0.,-1.);
        varying vec2 stroke;
        varying flat float kind;
        varying flat float seed;
        varying float envelope;
        float hash_ink(vec2 p){
            vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));
            q+=dot(q,q.yzx+33.33);
            return fract((q.x+q.y)*q.z);
        }
        float ink_noise(vec2 p){
            vec2 i=floor(p),f=fract(p);
            f=f*f*(3.-2.*f);
            return mix(mix(hash_ink(i),hash_ink(i+vec2(1,0)),f.x),
                mix(hash_ink(i+vec2(0,1)),hash_ink(i+vec2(1,1)),f.x),f.y);
        }
        void vertex(){
            // Canonical mesh uses Godot forward (-Z). Keep the instance
            // transform and original deformation/flight in the old local frame.
            if(canonical_geometry)
                VERTEX=wave_width*(wave_right*VERTEX.x+wave_up*VERTEX.y-wave_forward*VERTEX.z);
            stroke=UV;kind=UV2.x;seed=UV2.y;
            float begin=kind<.5?.032:kind<1.5?.025:kind<2.5?.085+.07*seed:.13+.10*seed;
            float end=kind<.5?.81:kind<1.5?.84:kind<2.5?.92:.94;
            float age=clamp((phase-begin)/(end-begin),0.,1.);
            envelope=smoothstep(0.,.055,age)*(1.-smoothstep(.44,1.,age));
            float taper=pow(max(0.,sin(PI*UV.x)),.78);
            float wag=sin(UV.x*14.-phase*16.+seed*1.8)+.43*sin(UV.x*31.+phase*27.);
            // Fluid drift bends the same longitudinal surface, not a different
            // high-frequency chip at every independently painted triangle.
            VERTEX+=wave_up*wave_width*(.022*wag*taper*envelope);
            VERTEX+=wave_forward*wave_width*(.019*sin(UV.x*18.-phase*20.)*taper*envelope);
            if(moving){
                // Exactly the old visual travel envelope and target.
                float distance_progress=1.-pow(1.-smoothstep(.025,.56,phase),2.);
                VERTEX+=flight*(distance_progress-1.);
            }
        }
        void fragment(){
            float t=stroke.x;
            // Two bounded octaves of directional noise, no sample of the
            // framebuffer, scene depth, texture or expensive ray march.
            float cross_section=kind<.5?sin(TAU*stroke.y):2.*stroke.y-1.;
            float n=ink_noise(vec2(t*12.-phase*7.+seed*2.,cross_section*3.7+phase*2.1));
            float grain=ink_noise(vec2(t*36.-phase*18.+seed*5.,cross_section*10.5+phase*4.));
            float flow=.72*n+.28*grain;
            float taper=smoothstep(0.,.035,t)*(1.-smoothstep(.965,1.,t));
            vec3 ink=vec3(.011,.003,.016);
            vec3 ember=vec3(.89,.012,.055);
            vec3 hot=vec3(1.,.24,.27);
            if(kind<.5){
                float rim=abs(cross_section);
                float rough=rim+(flow-.50)*.115;
                float border=smoothstep(.66,.92,rough);
                float glint=smoothstep(.86,.98,rough)*smoothstep(.49,.86,flow);
                float currents=1.-smoothstep(.045,.17,abs(sin(cross_section*7.1+n*2.5+t*16.-phase*15.)));
                float veins=currents*smoothstep(.55,.84,grain)*(.12+.26*border);
                vec3 dark=mix(ink,vec3(.043,.004,.024),flow);
                vec3 color=mix(dark,ember,border*(.68+.32*n));
                color=mix(color,hot,glint*.74);
                color+=ember*veins*.29;
                ALBEDO=color;
                EMISSION=ember*(.04+.27*border+.18*glint+.10*veins);
                ALPHA=envelope*taper*mix(.98,.64,smoothstep(.79,1.,rim));
            }else if(kind<1.5){
                // A single soft feather strip on each edge. The main black
                // surface is not repainted by stacked translucent sheets.
                float feather=smoothstep(0.,.16,stroke.y)*(1.-smoothstep(.52,1.,stroke.y));
                float breaks=smoothstep(.18,.42,flow);
                vec3 color=mix(ember,hot,smoothstep(.61,.88,flow)*.52);
                ALBEDO=color;EMISSION=color*.32*feather;
                ALPHA=envelope*taper*feather*breaks*.58;
            }else{
                float center=1.-smoothstep(.13,1.,abs(cross_section));
                vec3 color=mix(ember,hot,smoothstep(.47,.84,flow));
                ALBEDO=color;EMISSION=color*.40;
                ALPHA=envelope*taper*center*(.48+.45*flow)*(kind<2.5?.77:.93);
            }
        }
        """};

    internal const int BlackWaveSegments=80,BlackWaveSides=8;
    sealed class BlackWaveGeometry
    {
        readonly List<Vector3> vertices=[];
        readonly List<Vector2> uv=[],tags=[];
        readonly List<Color> colors=[];
        readonly List<int> indices=[];
        public int Vertex(Vector3 p,float t,float s,int kind,float seed)
        {
            int i=vertices.Count;
            vertices.Add(p);uv.Add(new(t,s));tags.Add(new(kind,seed));
            // Actual diagnostic ink groups; shader derives flow from UVs.
            colors.Add(new Color(kind==0?"190e20":kind==1?"e72e4c":kind==2?"b32743":"ff8d83").SrgbToLinear());
            return i;
        }
        public void Triangle(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        public void Quad(int a,int b,int c,int d){Triangle(a,b,c);Triangle(a,c,d);}
        public Vector3[] CopyVertices()=>vertices.ToArray();
        public ArrayMesh Bake()
        {
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
            data[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            data[(int)Mesh.ArrayType.TexUV2]=tags.ToArray();
            data[(int)Mesh.ArrayType.Color]=colors.ToArray();
            data[(int)Mesh.ArrayType.Index]=indices.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            return mesh;
        }
    }

    static BlackWaveGeometry BuildBlackWave(Frame f,float width,bool finisher)
    {
        var g=new BlackWaveGeometry();
        float Bell(float t)=>Mathf.Pow(Mathf.Max(.0006f,Mathf.Sin(t*Mathf.Pi)),.79f);
        Vector3 Center(float t)
        {
            float bell=Bell(t);
            return new(Mathf.Lerp(-width,width,t),
                width*(.33f*bell+.59f*(t-.5f)+.024f*Mathf.Sin(t*Tau)*bell),
                -width*.29f*bell);
        }
        Vector3 Point(float t,float height,float front)
        {
            var c=Center(t);
            float bell=Bell(t);
            return f.At(c.X,c.Y+width*.30f*bell*height,c.Z+width*.104f*bell*front);
        }

        // The main body is one closed flattened lenticular shell, not six
        // overlapping painted silhouettes. Each shared ring curves with the
        // next, preserving the original span and crescent trajectory.
        const int segments=BlackWaveSegments,sides=BlackWaveSides;
        for(int row=0;row<=segments;row++)
        for(int side=0;side<=sides;side++)
        {
            float t=row/(float)segments,s=side/(float)sides;
            float angle=s*Tau;
            g.Vertex(Point(t,Mathf.Sin(angle),Mathf.Cos(angle)),t,s,0,0);
        }
        for(int row=0;row<segments;row++)
        for(int side=0;side<sides;side++)
        {
            int a=row*(sides+1)+side,b=a+sides+1;
            g.Quad(a,b,b+1,a+1);
        }

        int coreCount=(segments+1)*(sides+1);
        int heel=g.Vertex(Point(0,0,0),0,.5f,0,0),tip=g.Vertex(Point(1,0,0),1,.5f,0,0);
        for(int i=0;i<sides;i++)
        {
            g.Triangle(heel,i+1,i);
            int end=segments*(sides+1)+i;
            g.Triangle(tip,end,end+1);
        }

        // Soft edge feathers are only two narrow rails, trailing a little
        // behind the actual lens boundary. They never stack across its core.
        int start=coreCount+2;
        for(int side=-1;side<=1;side+=2)
        {
            for(int row=0;row<=segments;row++)
            {
                float t=row/(float)segments;
                g.Vertex(Point(t,side*.88f,-.18f),t,0,1,(side+1)*.25f);
                g.Vertex(Point(t,side*1.24f,-.42f),t,1,1,(side+1)*.25f);
            }
            for(int row=0;row<segments;row++)
            {
                int a=start+row*2;g.Quad(a,a+2,a+3,a+1);
            }
            start+=(segments+1)*2;
        }

        // Original rear wakes are individual long curving ink strokes, not
        // another fully opaque crescent. Their bases remain within the lens,
        // taper into free space and recede into its existing movement trail.
        int wakes=finisher?14:10;
        const int steps=12;
        for(int n=0;n<wakes;n++)
        {
            int side=n%2==0?-1:1;
            float seed=Hash(n+13),t0=.06f+Hash(n+7)*.73f,span=.17f+.18f*Hash(n+8);
            for(int i=0;i<=steps;i++)
            {
                float u=i/(float)steps,t=Mathf.Min(.985f,t0+span*u);
                float curl=Mathf.Sin(u*Mathf.Pi),rear=(.13f+.43f*u+.09f*curl)*(finisher?1.12f:1);
                Vector3 c=Point(t,side*(.60f+.48f*curl),-rear/.104f);
                Vector3 varied=f.Up*(side*width*.09f*curl)+f.Right*(width*.07f*curl*(2*seed-1));
                float w=width*(.018f+.024f*seed)*Mathf.Max(.002f,curl);
                g.Vertex(c+varied-f.Up*w,u,0,2,seed);
                g.Vertex(c+varied+f.Up*w,u,1,2,seed);
            }
            for(int i=0;i<steps;i++){int a=start+i*2;g.Quad(a,a+2,a+3,a+1);}
            start+=(steps+1)*2;
        }

        for(int n=0;n<24;n++)
        {
            float seed=Hash(n+37),t=.07f+seed*.86f;
            int side=n%2==0?-1:1;
            Vector3 a=Point(t,side*(.93f+.18f*Hash(n+3)),-.26f);
            Vector3 b=Point(Mathf.Min(.99f,t+.028f+.045f*Hash(n+4)),side*(1.13f+.07f*seed),-1.15f);
            var cross=f.Up*(width*(.008f+.010f*seed));
            int v=g.Vertex(a-cross,0,.10f,3,seed);
            g.Vertex(a+cross,.12f,.90f,3,seed);
            g.Vertex(b,1,.50f,3,seed);
            g.Triangle(v,v+1,v+2);
        }

        return g;
    }

    // Exactly two meshes, one room owner. No per-aim/width keys; all geometry
    // is immutable. The renderer uses each instance's own custom bounds.
    sealed class BlackWaveUnit
    {
        internal readonly ArrayMesh Mesh;
        readonly Vector3[] points;
        internal BlackWaveUnit(bool finisher)
        {
            var unit=BuildBlackWave(Frame.Make(Vector3.Forward,Vector3.Forward),1f,finisher);
            points=unit.CopyVertices();
            Mesh=unit.Bake();
        }
        internal Aabb Bounds(Frame f,float width)
        {
            // Same oriented AABB as old baked vertices (within floating-point
            // roundoff), rather than rotating a larger canonical AABB.
            Vector3 Map(Vector3 p)=>width*(f.Right*p.X+f.Up*p.Y-f.Forward*p.Z);
            Vector3 lo=Map(points[0]),hi=lo;
            foreach(var p in points)
            {
                Vector3 q=Map(p);
                lo=lo.Min(q);hi=hi.Max(q);
            }
            // Tiny numerical cushion, not a visibility/culling behavior change.
            return new Aabb(lo,hi-lo).Grow(.00001f*Mathf.Max(1f,width));
        }
    }

    sealed class BlackWaveRoomCache : IDisposable
    {
        BlackWaveUnit? normal,finisher;
        internal BlackWaveUnit Get(bool finish)=>finish
            ?(finisher??=new BlackWaveUnit(true)):(normal??=new BlackWaveUnit(false));
        public void Dispose()
        {
            normal?.Mesh.Dispose();finisher?.Mesh.Dispose();
            normal=null;finisher=null;
        }
    }

    // Parent is worldActors in real play and a single room in native QA.
    // Weak key is not an asset lifetime guarantee; explicitly retire after
    // the parent's descendants have exited, and unsubscribe on that exit.
    static readonly ConditionalWeakTable<Node3D,BlackWaveRoomCache> BlackWaveRooms=new();
    static BlackWaveRoomCache BlackWaveRoom(Node3D parent)
    {
        if(BlackWaveRooms.TryGetValue(parent,out var current))return current;
        var room=new BlackWaveRoomCache();
        BlackWaveRooms.Add(parent,room);
        parent.TreeExited+=Retire;
        return room;
        void Retire()
        {
            parent.TreeExited-=Retire;
            BlackWaveRooms.Remove(parent);
            room.Dispose();
        }
    }

    static void BlackGetsugaWave(Node3D parent,Frame f,float width,Vector3 target,float duration,Vector3 travel,bool finisher)
    {
        if(!GodotObject.IsInstanceValid(parent))return;
        bool canonical=BlackWaveCacheEnabled&&parent.IsInsideTree()&&width>0f&&float.IsFinite(width);
        BlackWaveUnit? unit=canonical?BlackWaveRoom(parent).Get(finisher):null;
        var legacy=canonical?null:BuildBlackWave(f,width,finisher);
        Aabb bounds=canonical?unit!.Bounds(f,width):default;

        // This direct mesh/material path does not go through Spawn().
        // Keep the same inner phase category; GetsugaBuild owns its parent.
        using var qa=QaPhaseTape.Measure(QaPhase.InkMeshSpawn);
        var (fx,material)=MountBlackWavePart(parent,f,width,target,travel,canonical,unit,legacy,bounds,0f);
        var tween=fx.CreateTween();
        tween.TweenMethod(Callable.From<float>(t=>material.SetShaderParameter("phase",t)),0f,1f,duration);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }

    // Identical production material/mesh mount for the explicit QA loading
    // experiment. No combat, audio, input, or tween belongs in this factory.
    static (MeshInstance3D Mesh,ShaderMaterial Material) MountBlackWavePart(Node3D parent,Frame f,
        float width,Vector3 target,Vector3 travel,bool canonical,BlackWaveUnit? unit,
        BlackWaveGeometry? legacy,Aabb bounds,float phase)
    {
        var material=new ShaderMaterial{Shader=BlackWavePaint};
        material.SetShaderParameter("phase",phase);
        material.SetShaderParameter("flight",travel);
        material.SetShaderParameter("moving",travel.LengthSquared()>.0001f);
        material.SetShaderParameter("canonical_geometry",canonical);
        material.SetShaderParameter("wave_right",f.Right);
        material.SetShaderParameter("wave_width",width);
        material.SetShaderParameter("wave_up",f.Up);
        material.SetShaderParameter("wave_forward",f.Forward);
        var fx=new MeshInstance3D{
            Name="ZanBlackGetsugaWave",Mesh=canonical?unit!.Mesh:legacy!.Bake(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin=Mathf.Max(3,travel.Length()+2)
        };
        if(canonical)fx.CustomAabb=bounds;
        parent.AddChild(fx,true);fx.GlobalPosition=target;
        return(fx,material);
    }

    // Called only by the gated QA experiment or its isolated CPU fixture.
    // Use the actual normal room resource; no generated placeholder mesh.
    internal static MeshInstance3D? MountBlackWaveWarmSample(Node3D parent,Vector3 target,Vector3 direction)
    {
        if(!BlackWaveArtEnabled||!BlackWaveCacheEnabled||!GodotObject.IsInstanceValid(parent)||
            !parent.IsInsideTree()||parent.IsQueuedForDeletion())return null;
        var f=Frame.Make(direction,Vector3.Forward);
        const float width=1.35f*1.33f;
        var unit=BlackWaveRoom(parent).Get(false);
        var (fx,_)=MountBlackWavePart(parent,f,width,target,Vector3.Zero,true,unit,null,unit.Bounds(f,width),.25f);
        fx.Name="QaBlackWaveWarmSample";
        fx.ProcessMode=Node.ProcessModeEnum.Disabled;
        return fx;
    }
}

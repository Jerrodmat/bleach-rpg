using Godot;
namespace Adventure;

// Original spirit-wick art over three real existing north gate lamps.
// The old completed marker controls earned visibility. Only the accepted
// final letter can arm the transient; it never changes story or lighting.
internal partial class WatchReturnArt:Node3D
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-watch-return-lamps");
    internal const float Duration=2.55f;
    // Coordinates relative to the actual third visit (6,0,-184).
    // The existing offering cap ends at 1.9765m. Gate StoneLamp tips
    // end at 3.38m, at actual world x +/-14.45, z=-180.
    static readonly Vector3[] Wicks=[new(0,1.29f,0),new(8.45f,2.34f,4),new(-20.45f,2.34f,4)];
    static readonly Vector3[] Tops=[new(0,1.98f,0),new(8.45f,3.4f,4),new(-20.45f,3.4f,4)];
    internal static Vector3 Wick(int id)=>Wicks[id];
    internal static Vector3 Top(int id)=>Tops[id];
    static ArrayMesh? cached;
    ShaderMaterial finish=null!;
    bool used;
    internal bool Pending {get;private set;}
    internal bool Active {get;private set;}
    internal float Age {get;private set;}
    ulong lastTick;

    public override void _Ready()
    {
        finish=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
            uniform vec3 flare_power=vec3(0.);
            varying float wick_alpha;
            void vertex(){
                float id=UV2.x;
                float power=id<.5?flare_power.x:id<1.5?flare_power.y:flare_power.z;
                // Same actual original lamp tops in marker-local coordinates.
                vec3 center=id<.5?vec3(0.,1.98,0.):id<1.5?vec3(8.45,3.4,4.):vec3(-20.45,3.4,4.);
                vec3 d=VERTEX-center;
                if(UV2.y<.5){
                    d.xz*=1.+power*2.0;
                    d.y*=1.+power*4.9;
                    wick_alpha=.34+.66*power;
                }else{
                    d.xz*=1.+power*3.0;
                    d.y+=power*.38;
                    wick_alpha=.13+.65*power;
                }
                VERTEX=center+d;
            }
            void fragment(){
                ALBEDO=COLOR.rgb;
                ALPHA=COLOR.a*wick_alpha;
            }
            """}};
        cached??=Build();
        AddChild(new MeshInstance3D{Name="ThreeWatchWicks",Mesh=cached,MaterialOverride=finish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(new Vector3(-22.2f,1.9f,-1.7f),new Vector3(32.5f,5.1f,7.4f))});
        // This node is within the original hidden Restored marker until
        // the actual deed. Reload displays only these quiet earned glints.
        lastTick=Engine.GetPhysicsFrames();
    }
    internal void Arm()
    {
        if(used)return;
        used=true;Pending=true;Age=0;
    }
    internal void TickField(float dt,bool fieldOpen,bool valid,bool nearby)
    {
        lastTick=Engine.GetPhysicsFrames();
        if(!Pending&&!Active)return;
        if(!valid||!nearby){Cancel();return;}
        if(Pending)
        {
            if(!fieldOpen)return;
            Pending=false;Active=true;Age=0;Paint(0);return;
        }
        if(!fieldOpen){Cancel();return;}
        Age+=Mathf.Max(0,dt);
        if(Age>=Duration){Cancel();return;}
        Paint(Age);
    }
    static float Envelope(float age,float delay)
    {
        float t=age-delay;
        return Mathf.SmoothStep(0,.22f,t)*(1-Mathf.SmoothStep(.48f,1.25f,t));
    }
    void Paint(float age)=>finish.SetShaderParameter("flare_power",
        new Vector3(Envelope(age,0),Envelope(age,.46f),Envelope(age,.92f)));
    void Cancel()
    {
        if(!Pending&&!Active)return;
        Pending=false;Active=false;Age=0;
        if(GodotObject.IsInstanceValid(finish))finish.SetShaderParameter("flare_power",Vector3.Zero);
        // Do not hide this node: original Restored parent still owns its
        // small earned glints, even when an active flourish is interrupted.
    }
    public override void _PhysicsProcess(double delta)
    {
        if(Active&&Engine.GetPhysicsFrames()>lastTick+1)Cancel();
    }
    public override void _ExitTree()=>Cancel();

    static ArrayMesh Build()
    {
        using var tool=new SurfaceTool();tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color col,Vector2 tag)
        {
            var n=(b-a).Cross(c-a).Normalized();
            void V(Vector3 v){tool.SetNormal(n);tool.SetColor(col);tool.SetUV2(tag);tool.AddVertex(v);}
            V(a);V(b);V(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col,Vector2 tag)
        {Tri(a,b,c,col,tag);Tri(a,c,d,col,tag);}
        for(int id=0;id<3;id++)
        {
            var center=Top(id);var flame=new Vector2(id,0);var halo=new Vector2(id,1);
            // Two layered crossed silhouettes per real lamp. Dimming is
            // actual world-state visibility, not an extra emitter.
            foreach(Vector3 axis in new[]{Vector3.Right,Vector3.Back})
            {
                Vector3 P(float x,float y)=>center+axis*x+Vector3.Up*y;
                var a=P(-.065f,.015f);var b=P(.065f,.015f);var c=P(.13f,.17f);
                var d=P(.018f,.52f);var e=P(-.13f,.17f);
                var amber=new Color(.98f,.56f,.20f,.72f);
                Tri(a,b,c,amber,flame);Tri(a,c,e,amber,flame);Tri(e,c,d,amber,flame);
                var l=P(-.052f,.09f);var r=P(.052f,.09f);var top=P(.016f,.32f);var low=P(0,.035f);
                Tri(l,low,r,new(.99f,.81f,.46f,.86f),flame);Tri(l,r,top,new(.99f,.81f,.46f,.86f),flame);
            }
            // Two thin rings, at existing tips, expand only during the
            // true delivered-letter flourish; not collision markers.
            for(int row=0;row<2;row++)
            for(int k=0;k<20;k++)
            {
                float a=k*Mathf.Tau/20,b=(k+1)*Mathf.Tau/20;
                float inner=.19f+row*.07f,outer=inner+.025f,y=.055f+row*.09f;
                Vector3 P(float angle,float rad)=>center+new Vector3(rad*Mathf.Cos(angle),y,rad*Mathf.Sin(angle));
                Color ink=row==0?new(.98f,.68f,.31f,.58f):new(.98f,.81f,.44f,.36f);
                Quad(P(a,inner),P(a,outer),P(b,outer),P(b,inner),ink,halo);
            }
        }
        return tool.Commit();
    }
}

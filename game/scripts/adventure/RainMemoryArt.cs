using Godot;
namespace Adventure;

// Presentation only. The actual accepted final melody arms this one
// heartbeat of rain; no restored save, polling or dialogue can arm it.
internal partial class RainMemoryArt:Node3D
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-pale-rain-memory");
    internal const float Duration=2.6f;
    internal const int Drops=110;
    static ArrayMesh? streakMesh;
    MeshInstance3D rain=null!;
    ShaderMaterial finish=null!;
    WorldArt? court;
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
            uniform float rain_memory_age=0.;
            uniform float rain_memory_strength=0.;
            varying float drop_alpha;
            void vertex(){
                float phase=fract(rain_memory_age*.99+UV2.x);
                VERTEX.y+=.15+(1.-phase)*10.6;
                drop_alpha=smoothstep(0.,.09,phase)*(1.-smoothstep(.9,.998,phase))*UV2.y;
            }
            void fragment(){
                ALBEDO=COLOR.rgb;
                ALPHA=rain_memory_strength*drop_alpha*COLOR.a;
            }
            """}};
        streakMesh??=Build();
        rain=new MeshInstance3D{Name="PaleRainStreaks",Mesh=streakMesh,MaterialOverride=finish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(new Vector3(-7.8f,-.1f,-7.8f),new Vector3(15.6f,12,15.6f))};
        AddChild(rain);Hide();lastTick=Engine.GetPhysicsFrames();
    }

    internal void Arm(WorldArt world)
    {
        if(used)return;
        used=true;court=world;Pending=true;Age=0;
    }

    internal void TickField(float dt,bool fieldOpen,bool valid,bool near)
    {
        lastTick=Engine.GetPhysicsFrames();
        if(!Pending&&!Active)return;
        if(!valid||!near||!GodotObject.IsInstanceValid(court)){Cancel();return;}
        if(Pending)
        {
            // The real result menu has priority. Begin only when the player
            // resumes the field, not behind an opaque menu.
            if(!fieldOpen)return;
            Pending=false;Active=true;Age=0;Show();Paint(0);return;
        }
        if(!fieldOpen){Cancel();return;}
        Age+=Mathf.Max(0,dt);
        if(Age>=Duration){Cancel();return;}
        Paint(Age);
    }

    void Paint(float age)
    {
        float strength=Mathf.SmoothStep(0,.48f,age)*(1-Mathf.SmoothStep(1.72f,Duration,age));
        finish.SetShaderParameter("rain_memory_age",age);
        finish.SetShaderParameter("rain_memory_strength",strength);
        if(GodotObject.IsInstanceValid(court))court!.PaintPaleRain(strength,age);
    }

    internal void Cancel()
    {
        if(!Pending&&!Active)return;
        Pending=false;Active=false;Age=0;Hide();
        if(GodotObject.IsInstanceValid(finish))
        {
            finish.SetShaderParameter("rain_memory_strength",0f);
            finish.SetShaderParameter("rain_memory_age",0f);
        }
        if(GodotObject.IsInstanceValid(court))court!.PaintPaleRain(0,0);
        court=null;
    }

    public override void _PhysicsProcess(double delta)
    {
        // Solo menus and other early exits stop the parent field tick.
        // Leave initial pending result menu alone; an active interrupted
        // memory is retired, never replayed or left shaded behind menus.
        if(Active&&Engine.GetPhysicsFrames()>lastTick+1)Cancel();
    }

    public override void _ExitTree()=>Cancel();

    static ArrayMesh Build()
    {
        // Deterministic concentric area distribution, no Random/global seed
        // consumption. One shared surface; elapsed uniforms do all motion.
        using var t=new SurfaceTool();t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        for(int i=0;i<Drops;i++)
        {
            float theta=i*2.39996323f,rad=7.45f*Mathf.Sqrt((i+.5f)/Drops);
            float drift=.14f*Mathf.Sin(i*1.73f),phase=Mathf.PosMod(i*.61803399f,1);
            Vector3 bottom=new(rad*Mathf.Cos(theta),0,rad*Mathf.Sin(theta));
            Vector3 top=bottom+new Vector3(drift,.35f+.35f*Mathf.PosMod(i*.317f,1),.08f);
            float w=.017f+.009f*Mathf.PosMod(i*.193f,1);
            Color shade=i%4==0?new Color(.71f,.86f,.99f,.76f):new Color(.36f,.67f,.92f,.52f);
            foreach(Vector3 axis in new[]{Vector3.Right,Vector3.Back})
            {
                var a=bottom-axis*w*.34f;var b=bottom+axis*w*.34f;
                var c=top+axis*w;var d=top-axis*w;
                var normal=axis.Cross(top-bottom).Normalized();
                void V(Vector3 p,float alpha)
                {
                    t.SetNormal(normal);t.SetColor(shade);t.SetUV2(new(phase,alpha));t.AddVertex(p);
                }
                V(a,.22f);V(b,.22f);V(c,1);V(a,.22f);V(c,1);V(d,1);
            }
        }
        return t.Commit();
    }
}

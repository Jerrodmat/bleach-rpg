using Godot;

namespace Adventure;

internal sealed partial class InnerWorld : Control
{
    readonly Node3D shore = new() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
    readonly Node3D lanterns = new();
    Actor player = null!, spirit = null!;
    float clock;

    void MakeLake(Look look, int style)
    {
        var view = new SubViewport { OwnWorld3D = true, Size = new(828,936), Msaa3D = Viewport.Msaa.Msaa2X };
        AddChild(view);
        sheet.AddChild(new TextureRect { Size = new(598,676), Texture = view.GetTexture(),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore });
        view.AddChild(shore);
        shore.AddChild(new Camera3D { Position = new(0,1.5f,5.5f), Fov = 41, Current = true });
        shore.AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("13203d"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("bddeff"), AmbientLightEnergy = .78f } });
        shore.AddChild(new DirectionalLight3D { RotationDegrees = new(-42,-16,0), LightColor = new("ffebc8") });
        shore.AddChild(new DirectionalLight3D { RotationDegrees = new(-28,175,0), LightColor = new("8bbdff") });

        static Material Flat(string tint) => new StandardMaterial3D {
            AlbedoColor = new(tint), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        MeshInstance3D Part(Mesh mesh, Vector3 pos, Material mat)
        {
            var piece = new MeshInstance3D { Mesh = mesh, Position = pos, MaterialOverride = mat };
            shore.AddChild(piece);
            return piece;
        }
        var light = Flat("ffebba");
        var wood = Flat("763542");
        var slate = Flat("101b30");
        void Beam(Vector3 pos, Vector3 size, Material mat) => Part(new BoxMesh { Size = size }, pos, mat);
        Part(new SphereMesh { Radius = 1.26f, Height = 2.52f },new(0,4.35f,-10),light);
        var star = new SphereMesh { Radius = .018f, Height = .036f };
        var rng = new RandomNumberGenerator { Seed = 1313 };
        for (int i=0; i<84; i++) Part(star, new(rng.RandfRange(-6,6),rng.RandfRange(1.6f,7),-12),light);
        for (int side=-1; side<=1; side+=2)
        {
            for (int i=0; i<6; i++)
            {
                var ridge = new PrismMesh { Size = new(6,1.6f+i*.65f,4), LeftToRight = rng.RandfRange(.3f,.7f) };
                Part(ridge,new(side*(1.5f+i*.7f),.1f,-8+i*.37f),Flat(i%2==0?"283f63":"203757"));
            }
            Beam(new(2.27f*side,1.76f,-4),new(.22f,3.64f,.25f),wood);
            Beam(new(2.27f*side,.32f,-4),new(.29f,.64f,.3f),slate);
            Beam(new(2.27f*side,2.87f,-4),new(.24f,.056f,.27f),light);
            for(int i=0;i<3;i++)
            {
                var point=new Vector3(side*(2.95f-.07f*i),.58f,-3f+1.07f*i);
                Beam(point,new(.14f,1.16f,.14f),slate);
                Beam(point+Vector3.Up*.61f,new(.23f,.31f,.23f),light);
                Beam(point+Vector3.Up*.79f,new(.39f,.064f,.39f),slate);
            }
        }
        Beam(new(0,3.12f,-4),new(5.54f,.11f,.18f),wood);
        Beam(new(0,3.54f,-4),new(5.9f,.19f,.35f),wood);
        Beam(new(0,3.68f,-4),new(6.3f,.125f,.48f),slate);
        var water = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded;
            varying vec2 pos;
            void vertex() { pos = VERTEX.xz; }
            void fragment() {
                float wave = sin(pos.y*32.0 + sin(pos.x*5.0 + TIME*0.7) + TIME*1.8);
                float glint = smoothstep(0.55,0.96,wave) * (1.0-smoothstep(0.13,0.69,abs(pos.x+wave*0.14)));
                float ripples = abs(sin(13.0*length(vec2(abs(pos.x)-0.96,pos.y))-TIME));
                vec3 lake = mix(vec3(.012,.029,.071),vec3(.056,.154,.241),.43+.3*wave+.16*ripples);
                ALBEDO = lake + vec3(.61,.53,.31)*glint*0.6;
            }
            """ } };
        Part(new PlaneMesh { Size = new(30,30) },new(0,-.014f,0),water);
        shore.AddChild(lanterns);
        for (int i=0; i<3; i++)
        {
            var mark=Part(new BoxMesh { Size = new(.095f,.095f,.095f) },new((i-1)*.31f,2.3f,-.25f),light);
            mark.RotationDegrees=new(0,0,45);
            mark.Reparent(lanterns,false);
        }
        var robes = new Look(13,5,3,0,2,0,6,2,7,6,3,true,Look.Lean);
        spirit = new Actor(shore,1,"",look:robes) { Pos = new(-.96f,0,0), SwordStyle = 1 };
        player = new Actor(shore,1,"",look:look) { Pos = new(.96f,0,0), SwordStyle = style };
        spirit.Root.RotationDegrees = new(0,-109,0);
        player.Root.RotationDegrees = new(0,109,0);
    }
}

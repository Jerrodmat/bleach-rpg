using Godot;

namespace Adventure;

/// <summary>One GPU-animated surface per fighter. Local origin is between the feet.</summary>
public partial class Pressure : Node3D
{
    private static WeakReference<ArrayMesh>? _mesh;
    private MeshInstance3D? _effect;
    private float _burst, _duration;
    private bool _concealed, _quiet;

    internal void Configure(Color tone, int style, int race)
    {
        _concealed=style==4;
        _effect = Field(tone,style,race,false);
        AddChild(_effect);
        _effect.SetInstanceShaderParameter("offset_time", (float)(GetInstanceId() % 197) * .037f);
        InRelease(false);
        SetProcess(false);
    }

    // Concealed turns off the idle aura. Deliberate bursts and transformations
    // still read as a single wave, including for the Academy starter wardrobe.
    internal static MeshInstance3D Field(Color tone, int style, int race, bool release)
    {
        var fx = new MeshInstance3D
        {
            Mesh = SharedMesh(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new(-8,-4,-8),new(16,12,16)),
            VisibilityRangeEnd = release ? 38 : 32
        };
        fx.SetInstanceShaderParameter("tone",tone);
        fx.SetInstanceShaderParameter("race",race);
        fx.SetInstanceShaderParameter("style",style is >=0 and <4 ? style : 0);
        fx.SetInstanceShaderParameter("released",release);
        fx.SetInstanceShaderParameter("concealed",style==4);
        return fx;
    }

    internal void SetGrip(Vector3 grip) => _effect?.SetInstanceShaderParameter("grip",grip);

    public void InRelease(bool active)
    {
        if(_effect==null)return;
        _quiet=active || _concealed;
        _effect.Visible=!_quiet || _burst>0;
        _effect.SetInstanceShaderParameter("quiet",_quiet);
    }

    public void Burst(bool intentional=false, float power=0)
    {
        if (_effect==null || _quiet && !intentional) return;
        _effect.Show();
        power=Mathf.Clamp(power,0,1);
        // Keep the burst clock moving until the delayed front has cleared,
        // even when the ambient field becomes visible again during the cast.
        _burst = _duration = .78f+(power>0 ? .12f+.22f*power : 0f);
        _effect.SetInstanceShaderParameter("burst_power",power);
        _effect.SetInstanceShaderParameter("phase",0f);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_effect == null) return;
        _burst = Mathf.Max(0f, _burst - (float)delta);
        _effect.SetInstanceShaderParameter("phase",_duration-_burst);
        if (_burst == 0)
        {
            _effect.Visible=!_quiet;
            SetProcess(false);
        }
    }

    // UV is the position along a strip. UV2 stores its type and independent seed.
    private static ArrayMesh SharedMesh()
    {
        if (_mesh != null && _mesh.TryGetTarget(out var cached) && IsInstanceValid(cached))
            return cached;

        using var builder = new SurfaceTool();
        builder.Begin(Mesh.PrimitiveType.Triangles);
        int first = 0;
        void Strip(int group, int index, int steps)
        {
            for (int j = 0; j <= steps; j++)
            {
                for (int s = 0; s < 2; s++)
                {
                    Vector2 uv = new(s, (float)j / steps);
                    builder.SetUV(uv);
                    builder.SetUV2(new(group, index));
                    builder.AddVertex(new(uv.X, uv.Y, 0));
                }
                if (j == 0) continue;
                builder.AddIndex(first);
                builder.AddIndex(first + 1);
                builder.AddIndex(first + 2);
                builder.AddIndex(first + 2);
                builder.AddIndex(first + 1);
                builder.AddIndex(first + 3);
                first += 2;
            }
            first += 2;
        }

        Strip(0,0,1); // soft light behind the emission point
        for(int n=0;n<42;n++) Strip(1,n,1); // traveling motes
        for(int n=0;n<12;n++) Strip(2,n,24); // shaped streams
        // A second, delayed front shares the same draw and material.
        for(int n=0;n<26;n++) Strip(3,n,1);
        for(int n=0;n<7;n++) Strip(4,n,24);
        builder.SetMaterial(new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/reiatsu.gdshader")});
        var mesh = builder.Commit();
        _mesh = new(mesh);
        return mesh;
    }
}

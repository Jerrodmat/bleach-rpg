using Godot;
using Env = Godot.Environment;

namespace Adventure;

public partial class WorldArt
{
    // This experiment retains at most two exact, immutable manually repaired
    // texture resources across realm owners. Mipped native imports already
    // use Godot's original path. No material, mesh, shader or pixel revision.
    internal static readonly bool SocietyTextureCacheRequested=
        OS.GetCmdlineUserArgs().Contains("--society-texture-cache");
    static ImageTexture? societyBlossomMip,societyRidgeMip;

    // The launcher can start from the source checkout before any editor import.
    internal static Texture2D SocietyTexture(string name)
    {
        int cache=SocietyTextureCacheRequested?(name=="blossom"?0:name=="ridge"?1:-1):-1;
        var prior=cache==0?societyBlossomMip:cache==1?societyRidgeMip:null;
        if(prior!=null&&GodotObject.IsInstanceValid(prior))return prior;
        string path = $"res://art/society/{name}.png";
        var imported = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        if (imported != null && imported.HasMipmaps()) return imported;

        using var pixels = imported?.GetImage() ?? new Image();
        if (imported == null && pixels.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes(path)) != Error.Ok)
            throw new InvalidOperationException($"Missing or unreadable scenery texture {path}");
        if (pixels.IsCompressed()) pixels.Decompress();
        if (pixels.DetectAlpha() != Image.AlphaMode.None) pixels.FixAlphaEdges();
        var mips=pixels.GenerateMipmaps();
        var result=ImageTexture.CreateFromImage(pixels);
        // Even an unsuccessful repair follows the original return path; it
        // simply cannot own the reusable entry. Unknown assets never cache.
        if(cache>=0&&mips==Error.Ok&&pixels.HasMipmaps())
        {
            if(cache==0)societyBlossomMip=result;
            else societyRidgeMip=result;
        }
        return result;
    }

    static ShaderMaterial SocietySky()
    {
        var sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/society_sky.gdshader") };
        sky.SetShaderParameter("valley", SocietyTexture("ridge"));
        return sky;
    }

    void LightSociety(Env env)
    {
        // Warm raking light through the western tree, cool fill in the shadows.
        sun.RotationDegrees = new(-32,-61,0);
        sun.LightColor = new("ffd5a5");
        sun.LightEnergy = 2.32f;
        sun.DirectionalShadowMaxDistance = 96;
        sun.ShadowBlur = .84f;
        env.AmbientLightColor = new("a7b5ed");
        env.AmbientLightEnergy = .49f;
        env.SsaoLightAffect = .22f;
        env.FogMode = Env.FogModeEnum.Depth;
        env.FogDensity = .78f;
        env.FogDepthBegin = 12;
        env.FogDepthEnd = 307;
        env.FogDepthCurve = 1.34f;
        env.FogHeightDensity = 0;
        env.FogLightColor = new("96b5dc");
        env.SsrEnabled = true;
        env.SsrMaxSteps = 32;
        env.GlowIntensity = .57f;
        env.GlowHdrThreshold = .88f;
        env.TonemapMode = Env.ToneMapper.Filmic;
        env.TonemapExposure = 1.04f;
        env.TonemapWhite = 4.2f;
        env.AdjustmentEnabled = true;
        env.AdjustmentContrast = 1.11f;
        env.AdjustmentSaturation = 1.025f;
        var sky = (ShaderMaterial)env.Sky!.SkyMaterial!;
        sky.SetShaderParameter("sun_dir",sun.Transform.Basis.Z);
        // A little of the warm sun reflected by the western plaster and blossom.
        _solid.AddChild(new OmniLight3D {
            Position = new(-7.4f,4.94f,4.96f), LightColor = new("ffbd7d"),
            LightEnergy = 3f, OmniRange = 10.5f, OmniAttenuation = .71f, LightSpecular = .18f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 32, DistanceFadeLength = 15
        });

        var petal = CherryPetal();
        petals.Mesh = petal;
        petals.Amount = 220;
        petals.EmissionBoxExtents = new(21,5,18);
        petals.Gravity = new(.055f,-.123f,.025f);
        petals.Direction = new(1,-.42f,-.08f);
        petals.AngleMin = -160;
        petals.AngleMax = 160;
        petals.ScaleAmountMin = .53f;
        petals.ScaleAmountMax = 1.16f;
        petals.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        FallenBlossoms(petal);
    }

    // A creased, notched petal with warm tips. The same shape tumbles in the
    // air and gathers along the curb, without transparent particle sorting.
    static ArrayMesh CherryPetal()
    {
        Vector3[] rim = [
            new(0,0,-.033f), new(-.014f,.002f,-.009f), new(-.017f,.004f,.014f),
            new(-.009f,.006f,.028f), new(0,.004f,.022f), new(.009f,.005f,.029f),
            new(.017f,.003f,.014f), new(.014f,.002f,-.009f)
        ];
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetMaterial(new StandardMaterial3D {
            VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = .89f, BacklightEnabled = true, Backlight = new("ffdede"),
            EmissionEnabled = true, Emission = new("97394c"), EmissionEnergyMultiplier = .21f
        });
        void Point(Vector3 v)
        {
            st.SetNormal(Vector3.Up);
            st.SetColor(new Color("ed788c").Lerp(new("fff7ea"), (v.Z+.033f)/.062f).SrgbToLinear());
            st.AddVertex(v);
        }
        for(int i=0; i<rim.Length; i++)
        {
            Point(Vector3.Zero);
            Point(rim[i]);
            Point(rim[(i+1)%rim.Length]);
        }
        st.Index();
        return st.Commit();
    }

    void FallenBlossoms(Mesh petal)
    {
        // Separate from the district random stream so decor never moves a collider.
        var rng = new Random(1837);
        float Roll(float a,float b) => a+(b-a)*rng.NextSingle();
        var transforms = new List<Transform3D>();
        void Drift(Vector3 center,int count,float radius)
        {
            for(int i=0; i<count; ++i)
            {
                float t=Roll(0,Mathf.Tau), r=Roll(.02f,radius);
                var p=center+new Vector3(Mathf.Cos(t)*r,.007f+Roll(0,.005f),Mathf.Sin(t)*r*.47f);
                var basis = new Basis(Vector3.Up, Roll(0,Mathf.Tau)).Scaled(Vector3.One*Roll(.76f,1.57f));
                transforms.Add(new(basis,p));
            }
        }
        for(int i=0;i<126;i++)
        {
            float a=Roll(0,Mathf.Tau);
            Drift(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*Roll(10.8f,12.85f),rng.Next(6,19),.85f);
        }
        for(int i=0;i<77;i++)
        {
            var p=new Vector3(Roll(-10,10),0,Roll(-9,11));
            if(Mathf.Abs(p.X)>1.6f) Drift(p,rng.Next(1,5),.63f);
        }
        var bed = new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=petal, InstanceCount=transforms.Count };
        for(int i=0;i<transforms.Count;i++) bed.SetInstanceTransform(i,transforms[i]);
        _solid.AddChild(new MultiMeshInstance3D { Name="WindblownPetals", Multimesh=bed,
            VisibilityRangeEnd=52, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
    }
}

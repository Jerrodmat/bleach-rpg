using Godot;

namespace Adventure;

public partial class WorldArt
{
    const int BlockSize = WorldLayout.BlockSize;
    public const int Limit = WorldLayout.Limit;
    int region;
    DistrictStreamer<StaticBody3D>? districts;

    public void Stream(Vector3 position, Vector3 velocity)
    {
        districts ??= new DistrictStreamer<StaticBody3D>(LoadBlock, block =>
        {
            ReleaseDistrictStaticBoxes(block);
            RemoveChild(block);
            block.QueueFree();
        });
        districts.Step(position.X, position.Z, velocity.X, velocity.Z);
    }

    StaticBody3D LoadBlock(DistrictCell cell)
    {
        var key = new Vector2I(cell.X, cell.Z);
        var core = _solid;
        var block = new StaticBody3D { Name = $"Block_{cell.X}_{cell.Z}" };
        _solid = block;
        try
        {
            BeginDistrictStaticBoxes(block);
            streamedPrimitiveScope=true;
            PaintBlock(key);
            Flush();
            DistrictStaticBlockBuiltForQa(block);
            AddChild(block);
            return block;
        }
        catch
        {
            ReleaseDistrictStaticBoxes(block);
            block.QueueFree();
            throw;
        }
        finally
        {
            activeDistrictStaticSizes=null;
            streamedPrimitiveScope=false;
            _solid = core;
        }
    }

    partial void DistrictStaticBlockBuiltForQa(StaticBody3D block);

    void PaintBlock(Vector2I key)
    {
        Lot(0,0);
        switch(region){
            case 1: SocietyBlock(key);break;
            case 2: HuecoBlock(key);break;
            default:
                if(key.X==WorldLayout.RiverColumn)RiverBlock(key);
                else{
                    KarakuraBlock(key);
                    if(key.X==WorldLayout.RailColumn)RailBlock(key);
                }
                break;
        }
        Lot(0,0);
    }

    void StartSpiritRealm()
    {
        StartSpiritAudio();
        sun=GetChildren().OfType<DirectionalLight3D>().First();
        skyWorld=GetChildren().OfType<WorldEnvironment>().First();
        petals=GetChildren().OfType<CpuParticles3D>().First();
        var env=skyWorld.Environment!;
        env.SsaoEnabled=true;
        env.SsaoRadius=1.5f;
        env.SsaoIntensity=2.2f;
        if(region==1)
        {
            LightSociety(env);
            env.SetMeta(Actor.SocietySunKey, sun.Transform.Basis.Z);
        }
        else
        {
            LanternFinish().SetShaderParameter("dark",.65f);
            // This final realm setup follows Atmosphere(). Keep the real
            // v60 legacy values, and apply the moon-ash palette here too
            // rather than accidentally restoring the icy ambient/fog.
            bool bone=HuecoBoneArt;
            env.FogDensity=bone?.0027f:.0033f;
            env.FogHeightDensity=bone?.012f:.019f;
            env.FogLightColor=new Color(bone?"65616f":"405987");
            env.AmbientLightColor=new Color(bone?"b0adbd":"99b3ee");
            env.AmbientLightEnergy=bone?.32f:.43f;
            sun.LightEnergy=bone?1.15f:1.44f;
            sun.RotationDegrees=new(-37,-19,0);
            sun.DirectionalShadowMaxDistance=88;
            sun.ShadowBlur=1.5f;
            if(moonlitDepth)
            {
                // Ordinary distance fog, not volumetric lighting or another
                // render pass. Preserve clean near combat and let the back
                // palace recede. No changes to sky, camera, shadows or actors.
                env.FogMode=Godot.Environment.FogModeEnum.Depth;
                env.FogDepthBegin=24f;
                env.FogDepthEnd=185f;
                env.FogDepthCurve=1.28f;
                env.FogDensity=.70f;
                env.FogHeightDensity=0;
                env.FogLightColor=new("4e4d58");
                env.AmbientLightColor=new("b7b2be");
                env.AmbientLightEnergy=.55f;
                // Stylized off-axis side bounce, not a physically exact
                // lunar ray (strict backlight made the palace too flat).
                sun.RotationDegrees=new(-30,-76,0);
                sun.LightColor=new("f0e9e2");
                sun.LightEnergy=.92f;
            }
            petals.Direction=new Vector3(-1,.02f,.17f);
            petals.Gravity=new(-.81f,-.05f,.1f);
            petals.InitialVelocityMin=2;
            petals.InitialVelocityMax=4;
            petals.Lifetime=5;
            petals.Mesh=new BoxMesh{Size=new(.14f,.012f,.018f),Material=new StandardMaterial3D{
                AlbedoColor=new Color(bone?"d9d5d3":"9fbad0"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
        }
    }

    internal void TickSpiritRealm(Vector3 at)
    {
        SlideDoors(at,true);
        TickSpiritAudio(at);
        petals.Position=region==1?FlatCenter(at):at+new Vector3(8,4,0);
    }
}

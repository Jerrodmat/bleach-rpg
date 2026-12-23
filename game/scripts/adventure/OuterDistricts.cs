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
            PaintBlock(key);
            Flush();
            AddChild(block);
            return block;
        }
        catch
        {
            block.QueueFree();
            throw;
        }
        finally
        {
            _solid = core;
        }
    }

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
            env.FogDensity=.0033f;
            env.FogHeightDensity=.019f;
            env.FogLightColor=new Color("405987");
            env.AmbientLightColor=new Color("99b3ee");
            env.AmbientLightEnergy=.43f;
            sun.LightEnergy=1.44f;
            sun.RotationDegrees=new(-37,-19,0);
            sun.DirectionalShadowMaxDistance=88;
            sun.ShadowBlur=1.5f;
            petals.Direction=new Vector3(-1,.02f,.17f);
            petals.Gravity=new(-.81f,-.05f,.1f);
            petals.InitialVelocityMin=2;
            petals.InitialVelocityMax=4;
            petals.Lifetime=5;
            petals.Mesh=new BoxMesh{Size=new(.14f,.012f,.018f),Material=new StandardMaterial3D{
                AlbedoColor=new Color("9fbad0"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
        }
    }

    internal void TickSpiritRealm(Vector3 at)
    {
        SlideDoors(at,true);
        TickSpiritAudio(at);
        petals.Position=region==1?FlatCenter(at):at+new Vector3(8,4,0);
    }
}

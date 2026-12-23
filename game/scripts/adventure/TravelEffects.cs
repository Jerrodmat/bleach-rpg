using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    CpuParticles3D? wake;
    float lastPace;
    void TravelEffects(float dt,Vector3 delta)
    {
        float pace = Traveling ? (Flying?delta:Flat(delta)).Length()/dt : 0;
        if (lastPace >= 16 && pace < 10 && body.IsOnFloor())
            Pulse(body.Position,.78f,SpiritTone,.24f);
        if (lastPace < 35 && pace >= 35)
        {
            audio.Play(AnimeSfxKind.ShunpoZip,.82f,-12);
            Pulse(body.Position,1.12f,SpiritTone,.29f);
        }
        lastPace = pace;
        if (pace < 10)
        {
            if (wake!=null) wake.Emitting=false;
            return;
        }
        if (wake==null)
        {
            var fade=new Gradient { Colors=[Colors.White,new Color(1,1,1,0)] };
            wake = new CpuParticles3D {
                Amount=56,Lifetime=.28f,LocalCoords=false,ColorRamp=fade,
                EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,EmissionBoxExtents=new(.31f,.1f,.14f),
                InitialVelocityMin=1,InitialVelocityMax=3,Gravity=new(0,-3,0),Spread=38,
                Mesh=new BoxMesh { Size=new(.036f,.06f,.19f),Material=new StandardMaterial3D {
                    Transparency=BaseMaterial3D.TransparencyEnum.Alpha,VertexColorUseAsAlbedo=true,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded } },
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            };
            body.AddChild(wake);
            wake.Position=Vector3.Up*.16f;
        }
        wake.Color=body.IsOnFloor() && j.Realm==2 ? new Color("dce6ff") : SpiritTone.Lightened(.34f);
        wake.Position=Vector3.Up*(Flying?.68f:.16f);
        wake.Direction=Flying ? -delta.Normalized() : (Vector3.Up-Flat(delta).Normalized()).Normalized();
        wake.ScaleAmountMax=Mathf.Clamp(pace*.042f,1.2f,3.4f);
        wake.Emitting=true;
    }
}

using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    bool BruteHingeSolo(Foe f)=>!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&f.ContractKind==2;

    bool BruteRearReady(Foe f)
    {
        if(!BruteHingeSolo(f)||f.Hp<=0||f.Windup<=0||f.Warning==null||
            life<=0||!body.IsOnFloor()||!Engaged(f)||!ClearTownPath(body.Position,f.A.Pos))return false;
        var d=(body.Position-f.A.Pos).Rotated(Vector3.Up,-f.ContractHeading);
        return BruteHingeProgress.Eligible(d.X,-d.Z,d.Y);
    }

    // Called only after actual primary damage has been accepted by the
    // normal local hit path and existing TrainingReaction has had priority.
    // No remote authority, attack prediction, copied cooldown or multiplier.
    void BreakBruteHinge(Foe f)
    {
        if(flow.Step!=3||flow.Aerial||!flow.Confirmed||!BruteRearReady(f))return;
        ClearWarning(f);
        f.Delay=f.Pattern.Recovery;
        f.BruteRestUntil=time+f.Delay;
        f.A.CancelStrike();
        f.A.Slam();
        f.A.Tag.Text="HINGE BROKEN · OPEN";
        Pulse(f.A.Pos,1.55f,cyan,.22f);
        audio.Play(AnimeSfxKind.SwordClash,.86f,-8);
        Notify("Rear hinge broken · Slam stopped");
        syncWorldAt=0;
    }

    // One non-colliding, warning-owned outlined sector. Its local Z offset
    // places the exact same rear wedge at the brute, behind the red lane.
    // No marker is emitted for online/party encounters.
    void PaintBruteHinge(Foe f)
    {
        if(!BruteHingeSolo(f)||f.Warning==null)return;
        var paint=Glow(new Color("a8ead7"));
        paint.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        var mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,paint);
        void Strip(Vector3 a,Vector3 b)
        {
            var side=(b-a).Normalized().Cross(Vector3.Up)*.035f;
            mesh.SurfaceAddVertex(a-side);mesh.SurfaceAddVertex(a+side);mesh.SurfaceAddVertex(b+side);
            mesh.SurfaceAddVertex(a-side);mesh.SurfaceAddVertex(b+side);mesh.SurfaceAddVertex(b-side);
        }
        // The inner boundary is forward <= -.55, the outer arc is r<=3;
        // side angles bound the rear sector. The thin line is only a cue.
        Vector3 Edge(float angle)=>new(Mathf.Sin(angle)*BruteHingeProgress.Radius,0,
            Mathf.Cos(angle)*BruteHingeProgress.Radius);
        Vector3 left=Edge(-Mathf.Pi/4),right=Edge(Mathf.Pi/4);
        var innerLeft=new Vector3(-BruteHingeProgress.Rear,0,BruteHingeProgress.Rear);
        var innerRight=new Vector3(BruteHingeProgress.Rear,0,BruteHingeProgress.Rear);
        Strip(innerLeft,left);Strip(innerRight,right);Strip(innerLeft,innerRight);
        for(int i=0;i<16;i++)Strip(Edge(Mathf.Lerp(-Mathf.Pi/4,Mathf.Pi/4,i/16f)),
            Edge(Mathf.Lerp(-Mathf.Pi/4,Mathf.Pi/4,(i+1)/16f)));
        // Small chevron points at the shield hinge, within legal rear space.
        Strip(new(-.32f,0,1.72f),new(0,0,1.24f));Strip(new(0,0,1.24f),new(.32f,0,1.72f));
        mesh.SurfaceEnd();
        var rear=new MeshInstance3D{Name="BruteRearHinge",Mesh=mesh,MaterialOverride=paint,
            Position=new(0,.025f,f.Pattern.Depth-.5f),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        f.Warning.AddChild(rear);
    }
}

using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3[] Course = [
        new(0,2,40), new(0,2,128), new(128,2,128), new(128,12,0),
        new(128,2,-128), new(0,2,-128), new(0,2,-40)
    ];
    const int CourseTime = 36;
    MeshInstance3D? courseGate;
    int checkpoint;
    float startedRun;

    void StartCourse()
    {
        if(ContractActive){Notify("Leave the contract in F2 first.");return;}
        StopCourse();
        if (practice!=null) EndPractice();
        if (focus!=null) ToggleFocus();
        checkpoint = 0;
        courseGate = new MeshInstance3D {
            Mesh=new TorusMesh { InnerRadius=3.94f,OuterRadius=4.09f,Rings=64,RingSegments=8 },
            MaterialOverride=Glow(new Color("ffcb65")),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        world.AddChild(courseGate);
        PositionGate();
        yaw = Facing(Course[0]-body.Position);
        Notify("Cross the gold ring to start   ·   Hold Shift to travel");
    }

    void PositionGate()
    {
        if(courseGate==null)return;
        courseGate.Position = Course[checkpoint];
        Vector3 heading = checkpoint==0 ? Vector3.Back : Course[checkpoint]-Course[checkpoint-1];
        courseGate.Rotation = new(Mathf.Pi*.5f,Facing(heading),0);
        courseGate.ResetPhysicsInterpolation();
    }

    void StopCourse()
    {
        if (IsInstanceValid(courseGate)) courseGate!.QueueFree();
        courseGate = null;
    }

    void TickCourse(Vector3 before)
    {
        if(courseGate==null)return;
        if(Online||WarActive||RaidActive){StopCourse();return;}
        // Sweep a point at chest height so a full-speed dash cannot skip a gate.
        var from=before+Vector3.Up;
        var to=body.Position+Vector3.Up;
        if(from==to)return;
        var closest = Geometry3D.GetClosestPointToSegment(courseGate.Position,from,to);
        if (closest.DistanceSquaredTo(courseGate.Position)>16) return;
        if (checkpoint==0) startedRun=time;
        audio.Play(AnimeSfxKind.KidoChime,1+.08f*checkpoint,-7);
        Pulse(courseGate.Position,2,SpiritTone,.26f);
        if (++checkpoint < Course.Length) { PositionGate(); return; }
        StopCourse();
        float elapsed=time-startedRun;
        bool best=j.RecordCircuit(Mathf.RoundToInt(elapsed*1000));
        int xp=elapsed<=CourseTime?30:15;
        int prior=j.MovementScore;
        MovementReward(xp);
        SaveJourney();
        string reward=j.MovementScore>prior?$"   ·   +{j.MovementScore-prior} movement":"";
        Notify($"{(best?"Personal best":"Circuit complete")}   ·   {elapsed:0.00} s    /    {CourseTime} s"+reward);
    }

    void CourseHud()
    {
        if(courseGate==null)return;
        var goal=courseGate.Position;
        hud.QuestTitle = checkpoint==0 ? "Movement circuit" : $"Gate {checkpoint} / {Course.Length-1}     {time-startedRun:0.0} s";
        string tip=body.Position.Y>goal.Y+3?"Hold Ctrl to dive":
            body.Position.Y>=goal.Y-3?"Hold Shift to travel":
            Flying||AirWalking?"Hold Space to rise":"F to fly, then Space to rise";
        hud.Objective = BearingTo(goal)+$"    ·    Height {goal.Y:0} m\n"+tip+
            $"\nFinish in {CourseTime} s for 30 XP\nBackspace   ·   Cancel";
        if(j.BestCircuitMs>0)hud.Objective+=$"\nBest here   ·   {j.BestCircuitMs/1000f:0.00} s";
    }

    string BearingTo(Vector3 point)
    {
        var offset=Flat(point-body.Position).Rotated(Vector3.Up,-yaw);
        int dir=Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(offset.X,-offset.Z)*4/Mathf.Pi),8);
        return $"◆  {"↑↗→↘↓↙←↖"[dir]}  {Mathf.CeilToInt(offset.Length())} m";
    }
}

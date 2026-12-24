using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3[] Course = [
        new(0,2,40), new(0,2,128), new(128,2,128), new(128,12,0),
        new(128,2,-128), new(0,2,-128), new(0,2,-40)
    ];
    // The optional route starts farther south and uses the actual elevated
    // train at the first timed gate. Remaining rings are the old route.
    // Its authored gate-to-gate distance is longer than the original.
    static readonly Vector3[] RailCourse = [new(0,2,-40),new(48,11.665f,128),
        Course[2],Course[3],Course[4],Course[5],Course[6]];
    bool railCircuit;
    readonly RailRideProgress railRide=new();
    Vector3[] ActiveCourse=>railCircuit?RailCourse:Course;
    bool RailGate=>railCircuit&&checkpoint==1;
    static System.Numerics.Vector3 RidePoint(Vector3 p)=>new(p.X,p.Y,p.Z);
    const int CourseTime = 36;
    MeshInstance3D? courseGate;
    int checkpoint;
    float startedRun;

    void StartCourse(bool rail=false)
    {
        if(rail&&j.Realm!=0)return;
        if(ContractActive){Notify("Leave the contract in F2 first.");return;}
        StopCourse();
        railCircuit=rail;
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
        yaw = Facing(ActiveCourse[0]-body.Position);
        Notify(railCircuit?"Rail circuit · Cross the gold ring, then board the train":"Cross the gold ring to start   ·   Hold Shift to travel");
    }

    void PositionGate()
    {
        if(courseGate==null)return;
        var route=ActiveCourse;
        courseGate.Position = route[checkpoint];
        Vector3 heading = checkpoint==0||RailGate ? Vector3.Back : route[checkpoint]-route[checkpoint-1];
        courseGate.Rotation = new(Mathf.Pi*.5f,Facing(heading),0);
        if (twin != null) PositionTwinFork(twin,courseGate);
        courseGate.ResetPhysicsInterpolation();
    }

    void StopCourse()
    {
        if (IsInstanceValid(courseGate)) courseGate!.QueueFree();
        twin = null;
        courseGate = null;railCircuit=false;railRide.Reset();
    }

    void TickCourse(Vector3 before,float dt=1f/60)
    {
        if(courseGate==null)return;
        if(Online||WarActive||RaidActive){StopCourse();return;}
        if(twin != null && !TickTwin(twin,before,dt))return;
        if(RailGate&&!railRide.Step(RidePoint(before),RidePoint(body.Position),
            !Flying&&!AirWalking&&world.RailFloor(body),FloorMotion.Z,dt))return;
        // Sweep a point at chest height so a full-speed dash cannot skip a gate.
        var from=before+Vector3.Up;
        var to=body.Position+Vector3.Up;
        if(from==to)return;
        var crossed = courseGate.Position;
        bool fork = twin != null && TwinFork;
        bool choice = fork && twin is { Both: true };
        // A long downward step may sweep both disjoint rings. Test the
        // nearer level first so the first contact always wins.
        bool upperFirst = choice && from.Y > crossed.Y + TwinRise*.5f;
        if (upperFirst) crossed += Vector3.Up * TwinRise;
        if (Geometry3D.GetClosestPointToSegment(crossed,from,to).DistanceSquaredTo(crossed)>16)
        {
            if (!choice) return;
            crossed = upperFirst ? courseGate.Position : courseGate.Position + Vector3.Up * TwinRise;
            if (Geometry3D.GetClosestPointToSegment(crossed,from,to).DistanceSquaredTo(crossed)>16) return;
        }
        if (fork && twin != null)
        {
            if (crossed.Y > Course[checkpoint].Y) twin.High++;
            else twin.Low++;
        }
        if (checkpoint==0) startedRun=time;
        audio.Play(AnimeSfxKind.KidoChime,1+.08f*checkpoint,-7);
        Pulse(crossed,2,SpiritTone,.26f);
        if (++checkpoint < ActiveCourse.Length) { PositionGate(); return; }
        bool wasRail=railCircuit, wasTwin=twin!=null;
        if (twin!=null && (!twin.Balanced || time<=startedRun)) { StopCourse(); return; }
        StopCourse();
        float elapsed=time-startedRun;
        // The regular best record compares only the original authored course.
        // Each alternate path uses the same existing XP payout and clock.
        bool best=!wasTwin&&!wasRail&&j.RecordCircuit(Mathf.RoundToInt(elapsed*1000));
        int xp=elapsed<=CourseTime?30:15;
        int prior=j.MovementScore;
        MovementReward(xp);
        SaveJourney();
        string reward=j.MovementScore>prior?$"   ·   +{j.MovementScore-prior} movement":"";
        Notify($"{(wasTwin?"Twin current complete":wasRail?"Rail circuit complete":best?"Personal best":"Circuit complete")}   ·   {elapsed:0.00} s    /    {CourseTime} s"+reward);
    }

    void CourseHud()
    {
        if(courseGate==null)return;
        var goal=courseGate.Position;
        // The live course gate is the resolved objective, not a new pin or
        // a second waypoint selector. Chest height matches TickCourse's
        // existing swept-point check; map/Q/HUD all point at this same node.
        float rise=goal.Y-(body.Position.Y+1);
        string tip=rise< -3?"Hold Ctrl to descend":rise<=3?"Hold Shift + WASD to travel":
            Flying||AirWalking&&traversal.RisingAllowed?"Hold Space to rise":
            flow.AirSpent||MovementCombat&&AirSpent?"Land to renew footing, then F":"F to fly, then hold Space to rise";
        int timedGates=ActiveCourse.Length-1;
        bool waiting=checkpoint==0;
        float elapsed=waiting?0:time-startedRun;
        string name=waiting?"Start ring":$"Gate {checkpoint} / {timedGates}";
        string title=twin!=null?"Twin current":railCircuit?"Rail circuit":"Movement circuit";
        string heading=waiting?title:$"{title} · {elapsed:0.0} s";
        string reward=waiting?$"{CourseTime}s target: up to 30 movement XP · later 15":
            elapsed<=CourseTime?$"{Mathf.Max(0,CourseTime-elapsed):0.0}s left for up to 30 XP · later 15":
            "Time target missed · finish for up to 15 movement XP";
        if(RailGate)tip=$"Board the moving train before the ring. Stay grounded on its roof · {railRide.Distance:0}/{RailRideProgress.Needed:0} m carried";
        string instruction=(waiting?"Cross the start ring to begin the clock.":$"Next {name}")+
            $"\nGate height {goal.Y:0} m · {tip}\n{reward}\nZ Map · Backspace Cancel";
        if(twin!=null)
        {
            string counts=TwinFork?$"High {twin.High}/2 · Low {twin.Low}/2":$"{goal.Y:0} m";
            instruction=$"{name} · {counts}\n{TwinDirections(twin,tip)}\n{reward}\nZ Map · Backspace Cancel";
        }
        if(twin==null&&!railCircuit&&j.BestCircuitMs>0)instruction+=$"\nBest here · {j.BestCircuitMs/1000f:0.00} s";
        trackedMapGoal=goal;trackedMapName=name;
        hud.Stakes=hud.Reward=hud.PendingReleaseQuest="";
        hud.Track(new(heading,instruction,Done:checkpoint>0?checkpoint-1:0,Total:timedGates),BearingTo(goal));
    }

    string BearingTo(Vector3 point)
    {
        var offset=Flat(point-body.Position).Rotated(Vector3.Up,-yaw);
        int dir=Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(offset.X,-offset.Z)*4/Mathf.Pi),8);
        return $"◆  {"↑↗→↘↓↙←↖"[dir]}  {Mathf.CeilToInt(offset.Length())} m";
    }
}

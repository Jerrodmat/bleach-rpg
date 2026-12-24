using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Adventure;

// QA only. Run on a fresh private character directory. Every player motion
// and XP change must pass through the unmodified Expedition physics tick.
public partial class TwinCurrentWalkCheck : Expedition
{
    public override void _Ready()
    {
        try
        {
            PrepareCurrentWalk();
            base._Ready();
        }
        catch(Exception e){FailCurrentWalk(e);}
    }

    public override void _PhysicsProcess(double dt)
    {
        try
        {
            BeginCurrentFrame();
            base._PhysicsProcess(dt);
            ObserveCurrentFrame((float)dt);
        }
        catch(Exception e){FailCurrentWalk(e);}
    }
}

public partial class Expedition
{
    enum WalkStep { Picker, Load, Menu, Start, Walk, Fly, Done }
    WalkStep walkStep;
    int walkTicks,walkAge,walkPriorXp,walkPassive,walkFlight,walkGates;
    int walkBeforeGate;
    float walkPriorCredit,walkLife;
    Vector3 walkBefore;
    string walkPath="";
    readonly HashSet<Key> walkHeld=new();
    bool walkSouth,walkNorth,walkGround,walkBoost;
    MovementBuild walkBuild;
    const int WalkSeedXp=60;

    static void WalkRequire(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException(reason);
    }

    // Check every ancestor before looking at slots. Godot may already have
    // made its log folder. Any existing character, legacy or marker fails.
    internal static void CheckWalkProfile(string project,string user)
    {
        string root=Path.GetFullPath(Path.Combine(project,".godot","twin-current-walk"));
        string full=Path.TrimEndingDirectorySeparator(Path.GetFullPath(user));
        WalkRequire(full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal),"isolated child profile required");
        for(DirectoryInfo? d=new(full);d!=null;d=d.Parent)
            WalkRequire(d.Exists&&d.LinkTarget==null&&(d.Attributes&FileAttributes.ReparsePoint)==0,"unsafe profile ancestor");
        foreach(var p in new DirectoryInfo(full).EnumerateFileSystemInfos())
            WalkRequire((p.Name is "logs" or "shader_cache")&&p is DirectoryInfo&&p.LinkTarget==null,"profile must be fresh");
        using var mark=new FileStream(Path.Combine(full,".walk-claimed"),FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None);
    }

    protected void PrepareCurrentWalk()
    {
        WalkRequire(DisplayServer.GetName()=="headless"&&TwinCurrentEnabled,"headless and --world-twin-current required");
        CheckWalkProfile(ProjectSettings.GlobalizePath("res://"),ProjectSettings.GlobalizePath("user://"));
        WalkRequire(ExistingCharacters().Count==0&&characters.Unreadable==0,"existing slot");
        var seed=Journey.ValidateSave(JsonSerializer.Deserialize<Journey>(
            """{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"Oath":1,"MovementXp":60}"""))
            ?? throw new InvalidOperationException("invalid walk fixture");
        WalkRequire(seed.Allegiance==Banner.Home&&!seed.IsTestRun&&!seed.IsDraftRehearsal&&
            seed.EquipMovement(new(3,0,0,0)),"invalid flight build");
        walkBuild=seed.Movement;
        walkPath=characters.Create(seed,Wardrobe.Starter(1))??throw new IOException("slot create failed");
    }

    void WalkKey(Key key,bool down)
    {
        if(!(down?walkHeld.Add(key):walkHeld.Remove(key)))return;
        Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
    }

    void WalkRelease()
    {
        foreach(var key in walkHeld.ToArray())WalkKey(key,false);
        Input.FlushBufferedEvents();
    }

    void WalkButton(string text)
    {
        var b=panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Single(x=>x.Text==text&&x.IsVisibleInTree()&&!x.Disabled&&!x.IsQueuedForDeletion());
        b.EmitSignal(Godot.Button.SignalName.Pressed);
    }

    void WalkNext(WalkStep next){walkStep=next;walkAge=0;}

    // Feedback uses the live player and current yaw. The targets below are
    // ring centres, never destinations assigned to the character.
    internal static (int X,int Z,int Lift) WalkAxes(Vector3 feet,Vector3 velocity,
        float facing,Vector3 target,float brake,bool flying)
    {
        float horizontal=Mathf.Sqrt(velocity.X*velocity.X+velocity.Z*velocity.Z);
        var offset=(target-feet-velocity*(horizontal/(2*brake))).Rotated(Vector3.Up,-facing);
        float v=velocity.Y;
        float expectedY=feet.Y+v*Mathf.Abs(v)/(2*Mathf.Max(120,12*Mathf.Abs(v)));
        // Low gates are tested in hover above road level, below the track.
        float aimY=Mathf.Max(2.25f,target.Y-1);
        static int Axis(float error,float dead)=>error>dead?1:error< -dead?-1:0;
        return (Axis(offset.X,.85f),Axis(offset.Z,.85f),flying?Axis(aimY-expectedY,.46f):0);
    }

    protected void BeginCurrentFrame()
    {
        WalkRequire(++walkTicks<4800,"physics tick budget exhausted");
        walkAge++;
        switch(walkStep)
        {
            case WalkStep.Picker:
                if(walkAge>=5){WalkButton("Load character");WalkNext(WalkStep.Load);}
                return;
            case WalkStep.Load:
                if(walkAge<12)return;
                WalkRequire(characterPath==walkPath&&j.MovementXp==WalkSeedXp&&j.Movement==walkBuild&&
                    !j.IsTestRun&&!j.IsDraftRehearsal&&j.Allegiance==Banner.Home&&j.BestCircuitMs==0&&
                    body.IsOnFloor()&&panel==null&&TwinAllowed&&distanceCredit==0,"ordinary spawn");
                walkLife=life;
                WalkKey(Key.N,true);Input.FlushBufferedEvents();
                WalkNext(WalkStep.Menu);
                return;
            case WalkStep.Menu:
                WalkKey(Key.N,false);Input.FlushBufferedEvents();
                if(walkAge<4)return;
                WalkRequire(panel is MovementMenu,"N did not open movement");
                WalkButton("Twin current");WalkNext(WalkStep.Start);
                return;
            case WalkStep.Start:
                if(walkAge<3)return;
                WalkRequire(panel==null&&twin!=null&&checkpoint==0&&hud.QuestTitle.Contains("Twin current")&&
                    trackedMapGoal==Course[0],"offer not tracking start");
                WalkNext(WalkStep.Walk);
                break;
        }
        if(walkStep is not (WalkStep.Walk or WalkStep.Fly))return;
        WalkRequire(twin!=null&&checkpoint==walkGates&&courseGate!=null,"unexpected course loss");
        if(walkStep==WalkStep.Walk&&body.Position.Z>=16)
        {
            WalkRequire(walkGround&&checkpoint==0,"missing walking approach");
            WalkKey(Key.F,true);
            WalkNext(WalkStep.Fly);
        }
        else WalkKey(Key.F,false);
        var target=Course[checkpoint];
        if(checkpoint is 1 or 2)target+=Vector3.Up*TwinRise;
        var a=WalkAxes(body.Position,body.Velocity,yaw,target,TraversalState.Brake(j.Mobility,Form),Flying);
        WalkKey(Key.W,a.Z<0);WalkKey(Key.S,a.Z>0);
        WalkKey(Key.A,a.X<0);WalkKey(Key.D,a.X>0);
        WalkKey(Key.Space,a.Lift>0);WalkKey(Key.Ctrl,a.Lift<0);
        WalkKey(Key.Shift,checkpoint>0);
        Input.FlushBufferedEvents();
        walkBefore=body.Position;walkPriorXp=j.MovementXp;walkBeforeGate=checkpoint;walkPriorCredit=distanceCredit;
    }

    protected void ObserveCurrentFrame(float dt)
    {
        if(walkStep is not (WalkStep.Walk or WalkStep.Fly))return;
        WalkRequire(life==walkLife&&dodge<=0&&!WallRunning&&!MovementCombat&&panel==null&&
            !RaidActive&&!WarActive&&!ContractActive&&body.Position.IsFinite(),"unsafe travel");
        var moved=body.Position-walkBefore;
        WalkRequire(moved.Length()<=3+130*dt,"discontinuous motion");
        if(walkStep==WalkStep.Walk)walkGround|=body.IsOnFloor()&&moved.Z>.03f;
        else
        {
            WalkRequire(Flying,"flight dropped");
            walkFlight++;
            walkBoost|=Traveling&&Flat(moved).Length()>dt*25;
        }
        if(Mathf.Abs(body.Position.X-48)<2.5f)
        {
            if(walkBeforeGate==2){WalkRequire(body.Position.Y>16,"south rail clearance");walkSouth=true;}
            if(walkBeforeGate==5){WalkRequire(body.Position.Y<3.5f,"north rail clearance");walkNorth=true;}
        }
        // Mirror only passive distance credit. No step or wall tricks are
        // allowed here. Check the finish frame separately in case it pays both.
        var own=moved-FloorMotion*dt;
        float distance=Flat(own).Length();
        float credit=walkPriorCredit;
        if(Traveling&&own.LengthSquared()<25&&distance>dt*7)credit+=distance;
        int passive=credit>=100?1:0;
        walkPassive+=passive;
        WalkRequire(Mathf.Abs(distanceCredit-(credit-passive*100))<.001f,"distance ledger drift");
        bool done=courseGate==null;
        if(!done)WalkRequire(j.MovementXp==walkPriorXp+passive,"early course grant");
        if(checkpoint!=walkBeforeGate)
        {
            WalkRequire(checkpoint==++walkGates,"gate skipped");
            GD.Print($"TWIN WALK gate={walkGates} at={body.Position} passive={walkPassive} t={time-startedRun:F3}");
            if(!done)
            {
                WalkRequire(twin!=null&&twin.High==Math.Clamp(checkpoint-1,0,2)&&
                    twin.Low==Math.Max(0,checkpoint-4)&&trackedMapGoal==courseGate!.Position,"split/HUD mismatch");
                if(checkpoint is 2 or 5)WalkRequire(hud.Objective.Contains("Rail ·"),"missing rail directions");
            }
        }
        if(!done)return;
        WalkRequire(walkGates==7&&twin==null&&walkSouth&&walkNorth&&walkBoost&&walkFlight>60&&walkPassive>0,"incomplete flight");
        float elapsed=time-startedRun;
        int award=j.MovementXp-walkPriorXp-passive;
        WalkRequire(elapsed>0&&award==(elapsed<=CourseTime?30:15)&&j.BestCircuitMs==0&&
            j.MovementXp==WalkSeedXp+walkPassive+award&&saveAt==0,"finish receipt");
        // No extra save here. Read the file written by TickCourse itself.
        var slot=ExistingCharacters().Single();
        var loaded=slot.Journey;
        WalkRequire(slot.Path==walkPath&&!slot.Legacy&&characters.Unreadable==0&&
            !ReferenceEquals(loaded,j)&&loaded.MovementXp==j.MovementXp&&loaded.Movement==walkBuild&&
            !loaded.IsTestRun&&loaded.BestCircuitMs==0&&loaded.Allegiance==Banner.Home,"reload mismatch");
        WalkNext(WalkStep.Done);WalkRelease();
        GD.Print($"TWIN CURRENT WALK PASS order=HHLL elapsed={elapsed:F3} passive={walkPassive} award={award} reload={loaded.MovementXp}");
        SetPhysicsProcess(false);GetTree().Quit();
    }

    protected void FailCurrentWalk(Exception error)
    {
        SetPhysicsProcess(false);
        WalkRelease();
        GD.PrintErr($"TWIN CURRENT WALK FAIL step={walkStep} tick={walkTicks} gate={checkpoint} {error}");
        GetTree().Quit(1);
    }
}

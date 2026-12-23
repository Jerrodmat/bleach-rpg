using Godot;
using System;
using System.IO;
using System.Linq;

namespace Adventure;

public partial class HunterLungeSweepCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/hunter-lunge-sweep-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated hunter lunge sweep check profile");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckHunterLungeSweep).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckHunterLungeSweep()
    {
        static void Need(bool yes,string why){if(!yes)throw new InvalidOperationException(why);}
        async Task Frames(int n=4)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        const float dt=1f/60f;
        bool old=OS.GetCmdlineUserArgs().Contains("baseline");
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://hunter.json");
            File.WriteAllText(path,"""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":2,"Cleared":2}""");
            j=Journey.Load(path);Need(j.Route==1&&j.Realm==2&&j.Awakened,"actual Hueco hunter test character");
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(5);
            Vector3 origin=new(0,0,-15),target=origin+Vector3.Back*4.2f;
            var f=foes.Single(x=>x.WorldId==1);
            var second=foes.Single(x=>x.WorldId==4);
            foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
            var (damage,rest)=EnemyProgress.Strike(f.WorldId,2);
            void Tick(){time+=dt;TickFoe(f,dt);}
            void Reset(Vector3 a,Vector3 b)
            {
                time+=12;clashReady=0;
                f.A.Pos=a;f.A.Root.Show();f.Hp=f.Max;f.Delay=0;f.NextCast=0;f.Recover();ClearWarning(f);
                body.Position=b;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=null;guard=false;dodge=dash=recovery=ward=0;
                energy=100;life=MaxLife;flow=new();
                Need(HuecoHunter(f),"actual awakened Hueco hunter slot");
            }
            void Start()
            {
                Need(Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"real actor has clear chest sight, is engaged");
                Tick();
                Need(f.HunterLunge&&f.Windup>0&&f.Warning!=null&&
                    f.HunterLanding.DistanceTo(Flat(body.Position)+Vector3.Up*f.A.Pos.Y)<.02f,
                    "actual AI commits the original warning and fixed lunge");
                Need(Mathf.Abs(f.Duration-EnemyDuration(f))<.001f,"existing full windup");
            }
            StaticBody3D NativeBlock()
            {
                // A controlled, separately identified native low obstacle:
                // 0.54 m tall, .14 m deep, native mask 1. At neither
                // endpoint nor the chest-height line does it occlude aim.
                var wall=new StaticBody3D{Name="HunterSweepFixtureLowWall",CollisionLayer=1,CollisionMask=0,
                    Position=origin+Vector3.Back*2.10f+Vector3.Up*.27f};
                wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2.1f,.54f,.14f)}});
                AddChild(wall);return wall;
            }
            void CheckBlock(Vector3 from,Vector3 to,StaticBody3D wall)
            {
                using var q=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*.13f,to+Vector3.Up*.13f,1,[body.GetRid()]);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
                Need(hit.Count>0&&hit["collider"].AsGodotObject()==wall&&ClearTownPath(from,to)&&
                    !ClearPhysicalMovementSegment(from,to),"actual low collider blocks feet but not AI chest aim");
            }
            int Finish()
            {
                int n=0;while(f.Windup>0&&n++<120)Tick();
                Need(n<120&&!f.HunterLunge&&f.Warning==null&&!f.A.Dashing,"actual committed warning retires");
                return n;
            }
            // Unobstructed standing and sidestep loops retain
            // actual original cost, impact, fixed disc, timing and opening.
            Reset(origin,target);await Frames(2);Start();
            int total=Finish();float expected=damage*FieldAtPlayer().Incoming;
            Need(f.A.Pos.DistanceTo(target)<.02f&&Mathf.Abs(MaxLife-life-expected)<.02f&&
                Mathf.Abs(f.Delay-rest)<.03f,"same unobstructed actual impact, landing and recovery");
            GD.Print($"HUNTER SWEEP clear hit id={f.WorldId} ticks={total} loss={MaxLife-life:R} rest={f.Delay:R}");
            Reset(origin,target);Start();var mark=f.HunterLanding;
            body.Position=mark+Vector3.Right*3.45f;body.ResetPhysicsInterpolation();
            Need(!InsideAttack(f),"actual fixed disc sidestep");
            Finish();var landed=f.A.Pos;
            Need(life==MaxLife&&landed.DistanceTo(mark)<.02f&&f.HunterRestUntil>time&&
                Mathf.Abs(f.Delay-rest)<.03f,"unchanged miss gives real punish window");
            for(int i=0;i<30;i++)Tick();
            Need(f.A.Pos.DistanceTo(landed)<.02f,"real missed-lunge planted recovery");
            // Controlled low obstacle present before the start.
            Reset(origin,target);var wall=NativeBlock();await Frames();
            CheckBlock(origin,target,wall);Tick();
            Need(old?f.HunterLunge&&f.Warning!=null:
                !f.HunterLunge&&f.Windup<=0&&f.Warning==null&&life==MaxLife,
                "blocked start changes only physical lunge commitment");
            GD.Print($"HUNTER SWEEP native fixture pre-block id={f.WorldId} lunge={f.HunterLunge}");
            wall.QueueFree();await Frames();
            // Commit an actual legal attack, then introduce a low physical
            // blocker while the tell is stationary. The target never moves.
            Reset(origin,target);Start();var warning=f.Warning!;float duration=f.Duration;
            wall=NativeBlock();await Frames();CheckBlock(origin,target,wall);
            float before=life,sp=energy;int count=Finish();
            float moved=f.A.Pos.DistanceTo(origin);
            if(old)
                Need(f.A.Pos.DistanceTo(target)<.02f&&Mathf.Abs(before-life-expected)<.02f&&count==total,
                    "old actual low lunge tunnels through native collider and damages target");
            else
                Need(moved>0&&f.A.Pos.Z<wall.Position.Z-.065f&&life==before&&count<total&&
                    Mathf.Abs(f.Delay-rest)<.03f&&
                    f.A.LocalMotion==Vector3.Zero,"candidate stops before blocker and retires with existing blocked recovery, no hit");
            Need(energy==sp&&f.Duration==duration&&warning.IsQueuedForDeletion(),"same warning ownership, no new player cost");
            GD.Print($"HUNTER SWEEP native fixture live-block id={f.WorldId} travel={moved:R} ticks={count}/{total} loss={before-life:R} rest={f.Delay:R}");
            wall.QueueFree();await Frames();

            // Additionally seek a real native authored Hueco dune edge in
            // the streamed central block: a chest-clear 4.2 m approach
            // with a live physical foot obstruction, originating at flat
            // floor and ending on <=.40 m terrain. This is independent of
            // the fixture wall and is reported only if actually found.
            float Floor(Vector3 pos)
            {
                using var q=PhysicsRayQueryParameters3D.Create(pos+Vector3.Up*8,pos+Vector3.Down*2,1,[body.GetRid()]);
                using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
                return h.Count>0?h["position"].AsVector3().Y:float.PositiveInfinity;
            }
            (Vector3 start,Vector3 end,string owner)? actual=null;
            foreach(int signX in new[]{1,-1})
            foreach(int signZ in new[]{1,-1})
            {
                if(actual.HasValue)break;
                for(int x=15;x<=62&&!actual.HasValue;x++)
                for(int z=15;z<=62&&!actual.HasValue;z++)
                {
                    var a=new Vector3(signX*x,0,signZ*z);
                    float baseY=Floor(a);if(!float.IsFinite(baseY)||Mathf.Abs(baseY)>.025f)continue;
                    a.Y=baseY;
                    for(int h=0;h<8&&!actual.HasValue;h++)
                    {
                        var b=a+Vector3.Back.Rotated(Vector3.Up,h*Mathf.Pi/4)*4.2f;
                        float y=Floor(b);if(y<.17f||y>.40f)continue;
                        b.Y=y;
                        var landing=Flat(b)+Vector3.Up*a.Y;
                        if(!ClearTownPath(a,b)||!ClearTownPath(a,landing)||ClearPhysicalMovementSegment(a,landing))continue;
                        using var ray=PhysicsRayQueryParameters3D.Create(a+Vector3.Up*.13f,landing+Vector3.Up*.13f,1,[body.GetRid()]);
                        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                        if(hit.Count==0||hit["collider"].AsGodotObject() is not StaticBody3D authored||
                            !authored.Name.ToString().StartsWith("Block_",StringComparison.Ordinal))continue;
                        if(b.DistanceTo(mentorPos)<=4)continue;
                        actual=(a,b,authored.Name.ToString());
                    }
                }
            }
            if(actual is {} lane)
            {
                Reset(lane.start,lane.end);await Frames(2);
                Need(Engaged(f)&&ClearTownPath(lane.start,lane.end),"authored native dune lane engagement");
                Tick();
                Need(old?f.HunterLunge&&f.Warning!=null:!f.HunterLunge&&f.Warning==null,
                    "paired actual authored Hueco terrain start");
                GD.Print($"HUNTER SWEEP authored owner={lane.owner} start={lane.start} stand={lane.end} lunge={f.HunterLunge}");
            }
            else GD.Print("HUNTER SWEEP authored lane not found; controlled native low-wall results only");

            // Second actual eligible hunter uses exactly the original timing
            // and landing in unobstructed ground after both block controls.
            ClearWarning(f);f.Hp=0;f.A.Root.Hide();f=second;
            Reset(origin,target);await Frames(2);Start();int n2=Finish();
            Need(n2==total&&f.A.Pos.DistanceTo(target)<.02f&&
                Mathf.Abs(MaxLife-life-EnemyProgress.Strike(f.WorldId,2).Damage*FieldAtPlayer().Incoming)<.02f,
                "unchanged second actual authored hunter slot");
            GD.Print($"HUNTER SWEEP {(old?"BASELINE":"CANDIDATE")} COMPLETE clearId1/4, sidestep, initial/static mid-tell collider, authoredLane={actual.HasValue}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

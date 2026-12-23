using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class HuecoHunterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/hueco-hunter-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Hueco hunter test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckHuecoHunter).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckHuecoHunter()
    {
        const float dt=1f/60f;
        static void Check(bool pass,string label)
        {
            if(!pass)throw new InvalidOperationException(label);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-hunter-lunge");
            GD.Print(post?"HUECO HUNTER POST MODE":"HUECO HUNTER BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            (int realm,int id,bool hunter)[] cases=[(2,1,true),(2,4,true),(2,2,false),(2,3,false),(1,1,false),(0,1,false)];
            int tested=0;
            foreach(var test in cases)
            {
                string path=ProjectSettings.GlobalizePath($"user://hunter-{test.realm}-{test.id}.json");
                File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=test.realm,Cleared=test.realm
                }));
                j=Journey.Load(path);Check(j.Route==1&&j.Realm==test.realm,"valid realm profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(tested==0)SetupNetwork();
                await Frames(4);
                var f=foes.Single(x=>x.WorldId==test.id);
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=new Vector3(0,0,-15);
                var target=origin+Vector3.Back*4.2f;
                void Reset(Vector3 p)
                {
                    time+=12;clashReady=0;
                    body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    f.A.Pos=origin;focus=null;guard=false;dodge=dash=recovery=ward=0;
                    energy=100;life=MaxLife;flow=new();f.Delay=0;f.NextCast=0;
                    f.Recover();ClearWarning(f);
                }
                Reset(target);await Frames(2);
                Check(Engaged(f)&&ClearTownPath(origin,body.Position),"clear 4.2m lane "+test);
                void Tick(){time+=dt;TickFoe(f,dt);}
                Tick();
                bool lunges=post&&test.hunter;
                if(lunges)
                    Check(f.Warning!=null&&f.Windup>0&&f.A.Pos.DistanceTo(origin)<.02f &&
                        f.A.Tag.Text.Contains("LUNGE"),"authored Hunter commits fixed lunge "+test);
                else
                    Check(f.Windup<=0&&f.A.Pos.DistanceTo(origin)>.01f,"baseline normal approach "+test);
                int frames=0;
                while(f.Windup<=0&&frames++<200)Tick();
                Check(f.Warning!=null&&f.Windup>0&&f.CastUntil==0,"native melee warning "+test);
                var mark=f.Warning!.Position-Vector3.Up*.055f;
                float tell=f.Duration;
                Check(Mathf.Abs(tell-EnemyDuration(f))<.01f,"unchanged full warning");
                var takeoff=f.A.Pos;
                if(lunges)Check(mark.DistanceTo(target)<.02f && mark.DistanceTo(takeoff)>4.1f,
                    "disc paints actual committed landing "+test);
                else Check(mark.DistanceTo(takeoff)<.02f,"ordinary warning on feet "+test);

                // Only Hueco hunter slots take the full miss/recovery/proof
                // loop in both modes; other roles test unchanged first warning.
                if(test.hunter)
                {
                    Check(InsideAttack(f),"standing target threatened by existing native footprint");
                    body.Position=mark+Vector3.Right*3.45f;
                    Check(Engaged(f)&&ClearTownPath(takeoff,body.Position)&&!InsideAttack(f),"real sidestep escapes");
                    float hp=life;
                    frames=0;
                    while(f.Windup>0&&frames++<120)
                    {
                        Check(f.Warning!=null && (f.Warning.Position-Vector3.Up*.055f).DistanceTo(mark)<.01f,
                            "world mark locked while player moves");
                        Tick();
                    }
                    Check(f.Windup<=0&&f.Warning==null&&life==hp,"native dodge by movement, no iframes");
                    float landed=f.A.Pos.DistanceTo(mark);
                    var after=f.A.Pos;
                    string cue=f.A.Tag.Text;
                    float start=time,rest=EnemyProgress.Strike(f.WorldId,j.Realm).Recovery;
                    Check(Mathf.Abs(f.Delay-rest)<.03f,"same existing miss recovery");
                    while(time<start+.9f)Tick();
                    float drift=f.A.Pos.DistanceTo(after);
                    if(lunges)
                        Check(landed<.02f&&after.DistanceTo(takeoff)>4.1f&&
                            drift<.02f&&cue.Contains("OPEN")&&f.A.Tag.Text.Contains("OPEN"),
                            "actual low rush and planted missed-lunge opening");
                    else
                        Check(after.DistanceTo(takeoff)<.02f&&drift>.2f&&!cue.Contains("OPEN"),
                            "baseline stationary hit then immediate chase");
                    GD.Print($"HUNTER {test.realm}/{test.id} travel={after.DistanceTo(takeoff):F2}, miss drift={drift:F2}, landing error={landed:F2}, cue={cue}");

                    // A standing player still takes the authored normal damage
                    // after full recovery. Then actual unified warning clear
                    // cancels a fresh attempt without a phantom hit.
                    Reset(target);Tick();frames=0;
                    while(f.Windup<=0&&frames++<200)Tick();
                    Check(f.Warning!=null && InsideAttack(f),"second actual standing tell");
                    hp=life;frames=0;
                    while(f.Windup>0&&frames++<120)Tick();
                    Check(f.Windup<=0&&f.Warning==null&&life<hp,"standing attack hits as before");
                    GD.Print($"HUNTER {test.realm}/{test.id} standing damage={hp-life:F1}");
                    Reset(target);Tick();frames=0;
                    while(f.Windup<=0&&frames++<200)Tick();
                    Check(f.Warning!=null,"third actual warning");
                    ClearWarning(f);
                    Check(f.Windup<=0&&f.Warning==null&&!f.A.Dashing,"unified interruption clears native tell/motion");
                }
                tested++;
            }
            GD.Print($"HUECO HUNTER {(post?"POST":"BASELINE")} COMPLETE {tested}/6");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class SentryHadoCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/sentry-hado-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated sentry Hado test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckSentryHado).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckSentryHado()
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
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            (int realm,int id,bool lane)[] cases=[(1,3,true),(1,6,true),(1,4,false),(0,3,false),(2,3,false)];
            int tested=0;
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-hado");
            GD.Print(post?"SENTRY HADO POST MODE":"SENTRY HADO BASELINE MODE");
            foreach(var test in cases)
            {
                string path=ProjectSettings.GlobalizePath($"user://sentry-{test.realm}-{test.id}.json");
                File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,
                    Realm=test.realm,Cleared=test.realm
                }));
                j=Journey.Load(path);Check(j.Route==1&&j.Realm==test.realm,"valid realm profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(tested==0)SetupNetwork();
                await Frames(4);
                var foe=foes.Single(x=>x.WorldId==test.id);
                foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
                // North road staging, identical positions for every role and realm.
                var origin=new Vector3(0,0,-15);
                var center=origin+Vector3.Back*7.5f;
                void Reset()
                {
                    time+=12;clashReady=0;
                    body.Position=center;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    foe.A.Pos=origin;focus=foe;guard=false;dodge=dash=recovery=ward=0;
                    energy=100;life=MaxLife;flow=new();foe.Delay=0;foe.NextCast=0;
                    ClearWarning(foe);
                }
                Reset();await Frames(2);
                Check(Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"clear cast lane "+test);
                void Tick(){time+=dt;TickFoe(foe,dt);}
                Tick();
                Check(foe.CastUntil>time && Mathf.Abs(foe.CastUntil-time-1.55f)<.02f,"full existing cast tell "+test);
                float heading=foe.A.Root.Rotation.Y;
                string cue=foe.A.Tag.Text;
                float hp=life;
                // Move off the original aim without guard/dodge/skill use,
                // retaining original 5..18 casting and engagement constraints.
                body.Position=center+Vector3.Right*2f;
                Check(Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"sidestep remains engaged "+test);
                int frames=0;
                while(foe.CastUntil>0&&frames++<160)Tick();
                Check(foe.CastUntil==0,"cast actually resolved "+test);
                float sidestepDamage=hp-life;
                bool expectLane=post&&test.lane;
                if(expectLane)
                {
                    // Post mode: the baseline tracking hit must now miss.
                    Check(life==hp,"committed Sentry Hadō lane should miss sidestep "+test);
                    Check(Mathf.Abs(Mathf.AngleDifference(heading,foe.A.Root.Rotation.Y))<.001f,
                        "committed cast retargeted");
                    Check(cue.Contains("Hadō"),"actual faction cast name");
                    await Frames(2);
                    Check(!worldActors.GetChildren().OfType<Node3D>().Any(x=>x.Name=="HadoLane"),
                        "lane not freed on resolution");
                    // Standing inside must still hit and preserve damage.
                    Reset();Tick();hp=life;frames=0;
                    while(foe.CastUntil>0&&frames++<160)Tick();
                    Check(life<hp,"standing in lane must still take existing hit");
                    await Frames(2); // flush previous lane QueueFree before third cast
                    // Interrupt the third actual cast using same cleanup API
                    // as BeginContest/heavy hit/death.
                    Reset();Tick();
                    Check(worldActors.GetChildren().OfType<Node3D>().Any(x=>x.Name=="HadoLane"),"native lane present");
                    ClearWarning(foe);await Frames(2);
                    Check(foe.CastUntil==0&&!worldActors.GetChildren().OfType<Node3D>().Any(x=>x.Name=="HadoLane"),
                        "lane not freed on existing interruption");
                }
                else
                {
                    Check(life<hp && cue.Contains("Bala"),"tracking Bala baseline/unchanged cast should hit "+test);
                    Check(Mathf.Abs(Mathf.AngleDifference(heading,foe.A.Root.Rotation.Y))>.01f,
                        "tracking cast did not turn towards sidestep "+test);
                    await Frames(2);
                    Check(!worldActors.GetChildren().OfType<Node3D>().Any(x=>x.Name=="HadoLane"),"unexpected lane for baseline/other role");
                }
                GD.Print($"SENTRY HADO PASS {test.realm}/{test.id} lane={expectLane} cue={cue} sidestepDamage={sidestepDamage:F1}");
                tested++;
            }
            GD.Print($"SENTRY HADO {(post?"POST":"BASELINE")} COMPLETE {tested}/5");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class BruteRecoveryCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/brute-recovery-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated brute recovery test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckBruteRecovery).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckBruteRecovery()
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
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-brute-rest");
            GD.Print(post?"BRUTE RECOVERY POST MODE":"BRUTE RECOVERY BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://brute-check.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0
            }));
            j=Journey.Load(path);Check(j.Route==1&&j.Realm==0,"valid test profile");
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();
            await Frames(4);
            LoadContractWave(8,2,true);await Frames(4);
            var f=foes.Single(x=>x.ContractKind==2);
            Check(f.ContractTier==8 && f.ContractElite && f.ContractStats.Name=="Crossing Brute","authored tier 8 final-wave elite");
            foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
            Check(!Online,"solo test only");
            var origin=f.Home;
            f.A.Pos=origin;focus=f;guard=false;ward=dodge=dash=recovery=0;energy=100;life=MaxLife;
            flow=new();time=10;f.Delay=0;
            body.Position=origin+Vector3.Back*3.1f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(2);
            Check(Engaged(f)&&ClearTownPath(origin,body.Position)&&!InsideRaid(body.Position),"clear initial position");
            void Tick(){time+=dt;TickFoe(f,dt);}
            Tick();
            Check(f.Warning!=null&&f.Windup>1.2f&&ContractThreat(f,body.Position),"actual 1.25s committed slam");
            var heading=f.ContractHeading;
            var committed=f.ContractCenter;
            var forward=Vector3.Forward.Rotated(Vector3.Up,heading);
            Check(ContractDamage(f,30,origin+forward*2)==15 &&
                  ContractDamage(f,30,origin-forward*2)==30,"existing front shield / rear opening");
            // Leave the actual lane far enough to expose baseline chase.
            body.Position=origin+forward*3.1f+forward.Cross(Vector3.Up)*4.3f;
            Check(!ContractThreat(f,body.Position)&&Engaged(f)&&ClearTownPath(origin,body.Position),"real sideways escape");
            float hp=life;
            int frames=0;
            while(f.Windup>0&&frames++<180)
            {
                Check(f.ContractCenter==committed && f.ContractHeading==heading,"no midtell retarget");
                Tick();
            }
            Check(f.Windup<=0&&f.Warning==null&&life==hp&&f.LastImpact>0,"native slam misses");
            Check(Mathf.Abs(f.Delay-2f)<.02f,"authored recovery remains 2s");
            var p=f.A.Pos;
            float yaw0=f.A.Root.Rotation.Y;
            float start=time;
            bool openLabel=false;
            while(time<start+1.8f)
            {
                Tick();
                Check(f.Windup<=0&&life==hp,"no attacks during recovery");
                Check(!f.Exposed && ContractDamage(f,30,f.A.Pos+forward*2)==30,
                    "no new damage multiplier or lingering front shield");
                openLabel|=f.A.Tag.Text.Contains("OPEN");
            }
            float moved=f.A.Pos.DistanceTo(p);
            float turn=Mathf.Abs(Mathf.AngleDifference(yaw0,f.A.Root.Rotation.Y));
            GD.Print($"BRUTE RECOVERY motion={moved:F2}m yaw={turn:F2} openCue={openLabel} time={time-start:F2}s");
            if(post)
                Check(moved<.02f&&turn<.02f&&openLabel,"actual visible planted opening");
            else
                Check(moved>.5f&&turn>.15f&&!openLabel,"baseline brute chases and rotates during advertised opening");

            // Next slam must actually commit and damage a player who stays
            // in its fresh painted lane; do not merely inspect the timer.
            body.Position=f.A.Pos+Vector3.Back*3.1f;
            Check(Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"next clear lane");
            frames=0;
            while(f.Windup<=0&&frames++<45)Tick();
            Check(f.Windup>1.15f&&f.Warning!=null&&ContractThreat(f,body.Position),"normal next tell");
            Check(time-start>=1.95f && time-start<=2.15f,"next tell keeps existing recovery cadence");
            frames=0;hp=life;
            while(f.Windup>0&&frames++<180)Tick();
            Check(f.Windup<=0&&f.Warning==null&&life<hp,"standing in next slam still takes real damage");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print($"BRUTE RECOVERY {(post?"POST":"BASELINE")} COMPLETE ; standing damage={hp-life:F1}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

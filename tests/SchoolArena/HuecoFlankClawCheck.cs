using Godot;
using System.IO;
namespace Adventure;

public partial class HuecoFlankClawCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hueco-flank-claw-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Hueco flanker test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckHuecoFlankClaw(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckHuecoFlankClaw()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int count){for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            (int realm,int id,bool claw)[] cases=[(2,2,true),(2,5,true),(1,2,false),(2,3,false)];
            int count=0;
            foreach(var test in cases)
            {
                string file=ProjectSettings.GlobalizePath($"user://flank-{test.realm}-{test.id}.json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=5,Awakened=true,Level=8,Training=3,OriginStep=3,
                    Realm=test.realm,Cleared=test.realm
                }));
                j=Journey.Load(file);Need(j.Awakened&&j.Route==5&&j.Realm==test.realm,"real field profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(count==0)SetupNetwork();
                await Frames(4);
                var f=foes.Single(x=>x.WorldId==test.id);
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=new Vector3(0,0,-15);
                var actor=f.A;
                var active=test.id==2?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot;
                var otherArm=test.id==2?actor.Rig.RightArmPivot:actor.Rig.LeftArmPivot;
                float radius=EnemyRadius(f);
                void Reset()
                {
                    time+=12;clashReady=0;
                    body.Position=origin+Vector3.Back*1.65f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    actor.Pos=origin;actor.Root.Rotation=Vector3.Up*Facing(Vector3.Back);focus=null;
                    guard=false;dodge=dash=recovery=ward=0;
                    energy=100;life=MaxLife;flow=new();f.Delay=0;f.NextCast=0;
                    f.Recover();ClearWarning(f);
                    for(int i=0;i<20;i++)actor.Pose(time+i*dt,dt,false);
                }
                void Tick(){time+=dt;TickFoe(f,dt);}
                Reset();await Frames(2);
                Need(Engaged(f)&&ClearTownPath(origin,body.Position),"real close lane");
                var idle=active.Quaternion;var idleOther=otherArm.Quaternion;
                Tick();
                Need(f.Warning!=null&&f.Windup>0&&f.CastUntil==0&&InsideAttack(f),"actual ordinary close warning");
                var mark=f.Warning!.Position;float tell=f.Duration;
                Need(Mathf.Abs(tell-EnemyDuration(f))<.001f&&f.Warning.Mesh is PlaneMesh plane&&
                    plane.Size.IsEqualApprox(Vector2.One*radius*2),"unchanged authoritative disk and tell");
                int ticks=0;
                while(f.Windup>tell*.45f&&ticks++<120)
                {
                    Need(f.Warning!=null&&f.Warning.Position==mark&&InsideAttack(f),"unchanged committed tell");
                    Tick();
                }
                float coil=idle.AngleTo(active.Quaternion),brace=idleOther.AngleTo(otherArm.Quaternion);
                var loaded=active.Quaternion;
                bool expect=!baseline&&test.claw;
                if(expect)
                    Need(coil>.65f&&coil>brace+.25f,"actual dominant claw visibly loaded before damage");
                else
                    Need(coil<.45f,"baseline/other ordinary foe has no special claw windup");
                // An unaided step out of the existing circular threat.
                float hp=life;
                body.Position=origin+Vector3.Back*(radius+.55f);
                Need(Engaged(f)&&ClearTownPath(origin,body.Position)&&!InsideAttack(f),"real safe exit");
                while(f.Windup>0&&ticks++<120)Tick();
                Need(f.Windup<=0&&f.Warning==null&&life==hp&&
                    Mathf.Abs(ticks*dt-tell)<=dt+.003f,"original timing and actual miss");
                var (damage,rest)=EnemyProgress.Strike(f.WorldId,j.Realm);
                Need(Mathf.Abs(f.Delay-rest)<.03f,"unchanged normal recovery");
                float swipe=loaded.AngleTo(active.Quaternion);
                if(expect)Need(swipe>.8f,"actual opposite claw sweep at the impact frame");
                // Actual normal recovery clock, no newly added lock/root.
                for(int i=0;i<18;i++)Tick();

                // Same attack standing still must retain existing damage and
                // interattack delay; no added hitbox or damage window.
                Reset();Tick();hp=life;ticks=0;
                while(f.Windup>0&&ticks++<120)Tick();
                Need(life<hp&&f.Windup==0&&Mathf.Abs(f.Delay-rest)<.03f,
                    "standing target still hit with same authored recovery");
                GD.Print($"HUECO CLAW {(baseline?"BASELINE":"PASS")} realm={test.realm} slot={test.id} "+
                    $"coil={coil:F3} brace={brace:F3} swipe={swipe:F3} damage={hp-life:F3} authored={damage} rest={rest:F2} tell={tell:F3}");

                // Cancellation uses the same production path as a heavy hit.
                Reset();Tick();ticks=0;
                while(f.Windup>tell*.45f&&ticks++<120)Tick();
                Need(f.Windup>0&&f.Warning!=null,"third real active tell");
                ClearWarning(f);f.Delay=rest;hp=life;
                for(int i=0;i<20;i++)actor.Pose(time+i*dt,dt,false);
                Need(f.Windup==0&&f.Warning==null&&life==hp&&idle.AngleTo(active.Quaternion)<.45f,
                    "no stuck claw pose or phantom damage after interrupt");
                count++;
            }
            GD.Print(baseline?"HUECO CLAW BASELINE COMPLETE 4":"HUECO CLAW COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

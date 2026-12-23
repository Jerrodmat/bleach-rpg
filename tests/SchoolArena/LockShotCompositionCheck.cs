// Test-only real native camera, focus, collision and combat authority.
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class LockShotCompositionCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/lock-shot-composition-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated lock-shot-composition-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckLockShotComposition();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}
public partial class Expedition
{
    readonly record struct LockShotSample(Vector3 Camera,Vector3 Aim,Vector3 Lens,Vector2 Player,Vector2 Target,float Fov);
    protected async Task CheckLockShotComposition()
    {
        static void Need(bool check,string name){if(!check)throw new InvalidOperationException(name);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("lock-composition");
            Need(lockCompositionEnabled==literal,"Actual command-line default/opt-in");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://lock-shot-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3}""");
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames();
            var target=foes[2];
            foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            camera.Current=true;
            Vector2 size=camera.GetViewport().GetVisibleRect().Size;
            Need(size.X>0&&size.Y>0,"Actual viewport");
            Vector3 origin=new(0,20,-15),axis=Vector3.Forward;
            float range=3;
            async Task Stage(bool enabled, bool locked=true)
            {
                lockCompositionEnabled=enabled;cinematic=true;duel=false;ResetFlow();
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                target.A.Pos=origin+axis*range;target.Hp=target.Max=100000;target.Delay=100;
                target.Stun=target.Windup=0;target.Shove=Vector3.Zero;target.A.Root.Show();target.A.Rig.VisualRoot.Show();
                time=20;guard=false;recovery=dodge=ward=dash=0;energy=100;Array.Clear(cooldown);
                yaw=Facing(axis);pitch=.14f;zoom=6.8f;bossView=0;cameraLift=origin.Y;camera.Fov=62;
                player.Root.Rotation=Vector3.Up*yaw;
                await Frames(2);
                Need(ClearTownPath(body.Position,target.A.Pos),"Actual clear combat lane");
                if(locked){Tap(Key.Tab);Need(focus==target,"Actual Tab target");Track(1f/60);}
            }
            LockShotSample Step(float dt)
            {
                time+=dt;
                var aim=Flat(body.Position)+Vector3.Up*(cameraLift+(SmallHollow?1.04f:1.48f)+.48f*bossView);
                float tilt=Mathf.Lerp(pitch,Mathf.Max(pitch,.44f),bossView);
                var lens=FrameCombat(dt,ref aim,ref tilt);
                var end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*(zoom+bossView*3.1f)*lens.X;
                PlaceCombatCamera(aim,end,dt);camera.LookAt(aim);camera.RotateObjectLocal(Vector3.Back,lens.Z);
                return new(camera.Position,aim,lens,camera.UnprojectPosition(body.Position+Vector3.Up*1.2f)/size,
                    camera.UnprojectPosition(target.A.Pos+Vector3.Up*1.2f)/size,camera.Fov);
            }
            LockShotSample Settle(int hz=60)
            {
                var previous=Step(1f/hz);
                for(int i=1;i<hz;i++)
                {
                    var next=Step(1f/hz);
                    Need(Mathf.Abs(next.Lens.Y-previous.Lens.Y)<.27f,"Bounded frame-to-frame camera yaw");
                    previous=next;
                }
                return previous;
            }
            static float Separation(LockShotSample x)=>Mathf.Abs(x.Player.X-x.Target.X);
            static bool Safe(Vector2 p)=>p.X>.18f&&p.X<.82f&&p.Y>.15f&&p.Y<.79f;
            static bool Same(LockShotSample a,LockShotSample b)=>a.Camera.IsEqualApprox(b.Camera)&&a.Aim.IsEqualApprox(b.Aim)&&
                a.Lens.IsEqualApprox(b.Lens)&&a.Fov==b.Fov;
            foreach(float distance in new[]{3f,6f,9f})
            {
                range=distance;
                foreach(int hz in new[]{30,60})
                {
                    await Stage(false);var old=Settle(hz);
                    await Stage(true);float e=energy,y=yaw;int hp=target.Hp;Vector3 pos=body.Position;var post=Settle(hz);
                    Need(Separation(old)<.002f&&Separation(post)>.06f&&Safe(post.Player)&&Safe(post.Target)&&
                        Mathf.Abs(post.Lens.Y)>.26f&&Mathf.Abs(post.Lens.Y)<.561f&&
                        Mathf.Abs(post.Lens.X-old.Lens.X)<.001f&&post.Fov==old.Fov,
                        "Actual camera projection/composition regression at "+distance);
                    Need(energy==e&&target.Hp==hp&&body.Position==pos&&yaw==y&&focus==target&&reticle is {Visible:true},
                        "Read-only camera altered live state");
                    GD.Print($"LOCK SHOT {distance:F0}m {hz}Hz separation screen {Separation(old):F4}->{Separation(post):F4} yaw={post.Lens.Y:F3}, player={post.Player} target={post.Target}");
                }
            }
            // Actual ordinary ground collision and a clear camera lane; choose an
            // available direction from the four cardinal lanes of the real map.
            origin=new(0,0,-10);range=3;bool ground=false;
            foreach(var direction in new[]{Vector3.Forward,Vector3.Right,Vector3.Back,Vector3.Left})
            {
                axis=direction;
                if(!ClearTownPath(origin,origin+axis*range))continue;
                await Stage(true);
                var plan=LockShot(origin+Vector3.Up*1.48f,pitch,0);
                if(plan.Yaw>.5f)
                {var p=Settle();Need(Separation(p)>.06f&&Safe(p.Player)&&Safe(p.Target),"Actual ground framing");ground=true;break;}
            }
            Need(ground,"No legal open ground lane for actual paired test");
            await Stage(false);var groundOld=Settle();await Stage(true);var groundPost=Settle();
            Need(Separation(groundOld)<.002f&&Separation(groundPost)>.06f,"Ground old/new paired projection");

            // A real environment body intercepts only the proposed shoulder
            // arm (not the actual combat path or ordinary orbit).
            var intended=LockShot(origin+Vector3.Up*1.48f,pitch,0);
            var wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0};
            worldActors.AddChild(wall);
            wall.GlobalPosition=groundPost.Camera.Lerp(origin+Vector3.Up*1.48f+intended.Lead,.35f);
            wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(.9f,2,.9f)}});
            await Frames();Need(ClearTownPath(body.Position,target.A.Pos)&&LockShot(origin+Vector3.Up*1.48f,pitch,0).Yaw==0,
                "Real shoulder occluder falls back without blocking combat");
            await Stage(false);var blockedOld=Settle();await Stage(true);var blockedPost=Settle();
            Need(Same(blockedOld,blockedPost),"Actual blocked shoulder did not select exact ordinary camera");
            wall.QueueFree();await Frames(6);

            // Clear axis, unlocked, high/long/near, reduced, guard, actual
            // counter camera and actual local release remain original.
            origin=new(0,20,-15);axis=Vector3.Forward;range=3;
            await Stage(false,false);var noLock=Settle();await Stage(true,false);Need(Same(noLock,Settle()),"No lock changed");
            await Stage(true);cinematic=false;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Reduced option changed");
            cinematic=true;guard=true;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Guard priority");
            guard=false;zoom=3.8f;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Close zoom preserved");
            zoom=6.8f;target.A.Pos+=Vector3.Up*4;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Height camera preserved");
            target.A.Pos=origin+axis*12;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Distant lock preserved");
            target.A.Pos=origin+axis;Need(LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,"Pointblank orbit preserved");
            await Stage(false);CutIn(target.A.Pos);var c0=Step(1f/60);
            await Stage(true);CutIn(target.A.Pos);var c1=Step(1f/60);Need(Same(c0,c1),"Actual existing counter cut-in lost priority");
            await Stage(true);release=new();release.Land(true,false,false,false);ActivateRelease();
            Need(Released&&releaseRevealPower>=0&&LockShot(origin+Vector3.Up*1.48f,pitch,0)==default,
                "Actual accepted release keeps reveal framing");
            release=new();player.ClearRelease();spirit.InRelease(false);

            async Task<(int Damage,float SP,float Cooldown,Vector3 Position,float Yaw)> Hit(bool enabled)
            {
                j=Journey.Load(file);j.StartTestRun();
                await Stage(enabled);Settle();
                Need(int.TryParse(j.KeyForArt(1),out int key),"Actual first action bound");
                int hp=target.Hp;Tap((Key)((int)Key.Key0+key));
                Need(target.Hp<hp&&focus==target,"Actual offensive action hits current lock");
                return (hp-target.Hp,energy,cooldown[0],body.Position,yaw);
            }
            var hit0=await Hit(false);var hit1=await Hit(true);
            Need(hit0==hit1,"Actual paired damage, SP, cooldown, position or movement yaw differs");
            GD.Print($"LOCK SHOT COMPOSITION PASS actual projection at 3/6/9m, ground, wall, no lock, reduced/guard/height/near/far, counter/release priority; actual damage/SP/CD {hit1.Damage}/{hit1.SP}/{hit1.Cooldown}. Native projections, not pixels.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr(ex.ToString());GetTree().Quit(1);}
    }
}

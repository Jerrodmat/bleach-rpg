using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class OptionalBufferCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/optional-buffer-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated optional-buffer-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckOptionalBuffer).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckOptionalBuffer()
    {
        const float dt=1f/60f;
        const int maxHp=100000;
        static void Check(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Tick()
        {
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            time+=dt;
            recovery-=dt;dodge-=dt;dash-=dt;
            if(recovery<AttackBeat.KeyTolerance)recovery=0;
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
            for(int i=5;i<extraCooldowns.Length;i++)extraCooldowns[i]=Mathf.Max(0,extraCooldowns[i]-dt);
            body.Velocity=new(0,Mathf.Max(-2,body.Velocity.Y-21*dt),0);
            body.MoveAndSlide();
            Contact();
            if(panel==null)FollowUp();
        }
        void TapKey(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        void TapArt(int id)
        {
            Check(int.TryParse(j.KeyForArt(id),out int key),"Technique not on actual hotbar");
            TapKey((Key)((int)Key.Key0+key));
        }
        void TapMouse(MouseButton button)=>_UnhandledInput(new InputEventMouseButton{
            ButtonIndex=button,Pressed=true});

        try
        {
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://optional-buffer-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":1}""");
            j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
            Foe target=foes[2];
            async Task Reset()
            {
                j=Journey.Load(seed);
                Check(j.Route==1&&j.Awakened&&!j.OpeningActive&&j.ReleaseUnlocked,"Invalid test Journey");
                j.StartTestRun();
                Check(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Night Arc")),"Actual school study");
                Close();ResetFlow();release=new();EndRegalia();ResetReiatsu();Refit();
                time=10;recovery=dodge=dash=ward=0;guard=false;life=MaxLife;energy=100;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=0;swordStyle=0;player.SwordStyle=0;
                foreach(var f in foes)
                {
                    f.Recover();f.ClearArt();ClearWarning(f);f.Hp=0;f.A.Root.Hide();
                }
                target.Hp=target.Max=maxHp;target.A.Pos=body.Position+Vector3.Forward*2.6f;
                target.A.Root.Show();focus=target;
                for(int i=0;i<4;i++)await Tick();
                Check(body.IsOnFloor()&&!InFlight&&ClearTownPath(body.Position,target.A.Pos)&&!Friendly(target)&&
                    !Shielded(target)&&!Online&&!Released,"Actual grounded attack lane invalid");
            }
            async Task WaitWindow()
            {
                TapMouse(MouseButton.Left);
                Check(pending!=null&&flow.Attacking&&recovery>.16f,"Actual basic attack did not start");
                int n=0;
                while(recovery>.16f&&n++<50)await Tick();
                Check(recovery>0&&recovery<=.16f&&flow.Confirmed&&flow.CanLink(time),
                    "Need real confirmed basic with core link open and recovery still active");
            }
            async Task<(int damage,float spirit,float cooldown,float at,float lockout)> Round(bool buffered)
            {
                await Reset();await WaitWindow();
                int hp=target.Hp;float sp=energy;
                if(buffered)
                {
                    TapArt(11);
                    Check(flow.BufferedSlot==11&&target.Hp==hp&&energy==sp&&extraCooldowns[11]==0,
                        "Optional numeric key was not queued without spending/damaging");
                    FollowUp(); // the existing early core-link window is open
                    Check(flow.BufferedSlot==11&&target.Hp==hp&&extraCooldowns[11]==0,
                        "Optional technique stole core-art early link");
                }
                int frames=0;
                while(recovery>0&&extraCooldowns[11]==0&&frames++<20)
                {
                    float prior=recovery;
                    await Tick();
                    if(extraCooldowns[11]>0)Check(prior<=dt+AttackBeat.KeyTolerance,
                        "Optional cast before full recovery");
                    else Check(target.Hp==hp&&energy==sp,"Early damage or SP spend");
                }
                if(!buffered)
                {
                    Check(recovery<=0&&extraCooldowns[11]==0,"Reference full recovery");
                    TapArt(11);
                }
                Check(extraCooldowns[11]>0&&target.Hp<hp&&flow.BufferedSlot==-1,
                    "Actual learned technique did not land exactly once");
                var result=(hp-target.Hp,sp-energy,extraCooldowns[11],time,recovery);
                int after=target.Hp;
                for(int i=0;i<20;i++)await Tick();
                Check(target.Hp==after&&flow.BufferedSlot==-1,"Buffered action replayed");
                return result;
            }

            var manual=await Round(false);
            var buffered=await Round(true);
            Check(manual.Equals(buffered),"Buffered cast differed from first legal manual cast: "+manual+" vs "+buffered);

            await Reset();
            recovery=.17f;TapArt(11);
            Check(flow.BufferedSlot==-1&&extraCooldowns[11]==0,"Accepted outside existing 160 ms window");
            recovery=.16f;TapArt(11);
            Check(flow.BufferedSlot==11,"Outer-edge optional key lost");
            int contact=target.Hp;
            for(int i=0;i<9;i++)await Tick();
            Check(extraCooldowns[11]==0&&target.Hp==contact,"Outer-edge cast too early");
            await Tick();
            Check(extraCooldowns[11]>0&&target.Hp<contact,"Outer-edge accepted input did not dispatch");

            await Reset();
            recovery=.14f;TapArt(11);TapMouse(MouseButton.Right);
            Check(flow.BufferedSlot==-1,"Explicit guard failed to discard technique");
            recovery=.14f;TapArt(11);TapKey(Key.Z);
            Check(panel?.Name=="KarakuraMap"&&flow.BufferedSlot==-1,"Map modal retained technique");
            TapKey(Key.Z);
            recovery=.14f;TapArt(11);TapArt(1);
            Check(flow.BufferedSlot==1,"Latest core input did not replace optional request");

            await Reset();
            recovery=.14f;TapArt(11);recovery=.34f; // model extended lockout after admission
            for(int i=0;i<22;i++)await Tick();
            Check(extraCooldowns[11]==0&&target.Hp==maxHp&&flow.BufferedSlot==-1,"Expired technique replayed");

            await Reset();
            recovery=.14f;extraCooldowns[11]=1;TapArt(11);
            for(int i=0;i<11;i++)await Tick();
            Check(extraCooldowns[11]>0&&extraCooldowns[11]<1&&target.Hp==maxHp&&energy==100&&
                flow.BufferedSlot==-1,"Queue bypassed current cooldown");
            await Reset();
            recovery=.14f;TapArt(12); // release-only; no V activated
            for(int i=0;i<11;i++)await Tick();
            Check(!Released&&extraCooldowns[12]==0&&target.Hp==maxHp&&energy==100&&
                flow.BufferedSlot==-1,"Queue bypassed release gate");

            await Reset();
            Dodge();Check(dodge>0,"Actual dodge action failed");
            while(dodge>.16f)await Tick();
            TapArt(11);
            Check(flow.BufferedSlot==11&&extraCooldowns[11]==0,"Late dodge technique lost");
            int count=0;
            while(dodge>0&&count++<15)
            {
                float prior=dodge;await Tick();
                if(prior>dt)Check(extraCooldowns[11]==0,"Technique fired during dodge");
            }
            Check(extraCooldowns[11]>0&&target.Hp<maxHp&&flow.BufferedSlot==-1,"Technique did not dispatch after dodge");
            GD.Print($"OPTIONAL BUFFER CHECK COMPLETE manual={manual} buffered={buffered} edge/cooldown/release/guard/modal/latest/dodge passed");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RecoveryInputCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string box=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/recovery-input-test"));
        string user=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" || !user.StartsWith(box+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated headless recovery-input-test sandbox.");
            GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckRecoveryInput();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void RecoveryTick()=>base._PhysicsProcess(1.0/60);
    internal void RecoveryEdge(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckRecoveryInput()
    {
        var scene=(RecoveryInputCheck)this;
        string[] rounds=["manual","only","both","thin","earlier","reverse","early","unpaid","core","jab","party","online","connecting","falling","vertical"];
        bool enabled=OS.GetCmdlineUserArgs().Contains("--ground-step-priority");
        int code=1,count=0,reference=0;
        float manualCost=0;
        Vector3 manualOrigin=default;
        string test="init";
        bool ready=false;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.001f;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(int n=1){for(int i=0;i<n;i++){await Frames();scene.RecoveryTick();}}
        async Task Until(Func<bool> done,int limit,string why)
        {
            for(int i=0;i<limit&&!done();i++)await Tick();
            Need(done(),why);
        }
        void Send(InputEvent e,bool poll=false)
        {
            Need(ready && j!=null && j.IsTestRun,"validated test profile before input");
            if(poll)Input.ParseInputEvent(e);
            scene.RecoveryEdge(e);
        }
        void KeyEdge(Key k,bool down)
        {
            using var e=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
            Send(e,k is Key.W or Key.Space or Key.Ctrl);
        }
        void Tap(Key k){KeyEdge(k,true);KeyEdge(k,false);}
        void Jab()
        {
            foreach(bool down in new[]{true,false})
            {
                using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=down};
                Send(e);
            }
        }
        void ReleaseInputs()
        {
            foreach(var k in new[]{Key.W,Key.Space,Key.Ctrl,Key.Shift})KeyEdge(k,false);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://recovery-input.json");
            byte[] original=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new{
                Route=4,Awakened=true,Level=6,Training=3,OriginStep=3,Realm=2,Cleared=2,
                Hotbar=new[]{1,2,3,4,0,0,0,0,11,12}
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))output.Write(original);
            foreach(string mode in rounds)
            {
                test=mode;ready=false;
                j=Journey.Load(seed);
                Need(j.Route==4&&j.Awakened&&j.Level==6&&j.Realm==2&&j.OriginComplete&&
                    !j.OpeningActive&&j.Movement.Footwork==0&&j.Mobility.Steps==2&&j.ActiveSchool==null&&
                    j.Unlocked(4)&&j.LearnedSkill(11)&&j.KeyForArt(11)=="9"&&
                    j.TechniqueFor(11) is {Name:"Backbeat",Cost:18,Cooldown:8,Range:6,Ward:2},
                    "actual Bringer Light and unstyled Backbeat");
                j.StartTestRun();wardrobe=Wardrobe.Starter(4);Build();
                if(count==0)SetupNetwork();
                ready=true;ReleaseInputs();await Frames(4);
                var target=foes.Single(f=>f.WorldId==3);
                foreach(var f in foes.ToArray()){f.A.Root.Hide();foes.Remove(f);}
                body.Position=target.Home+Vector3.Back*8.4f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                world.Stream(body.Position,Vector3.Zero);await Frames(2);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Near(energy,100)&&target.Hp==230&&!Friendly(target),"live setup");
                // Produce low SP via original bound core inputs before adding
                // the sentry. Never set the meter, cooldown, attack or timer.
                if(mode is "thin" or "unpaid")
                {
                    foreach(int slot in mode=="thin"?new[]{4,2}:new[]{4,2,3})
                    {
                        float prior=energy;
                        Tap(slot==4?Key.Key4:slot==2?Key.Key2:Key.Key3);
                        Need(Near(prior-energy,slot*10)&&cooldown[slot-1]>0,"core setup cost");
                        await Until(()=>recovery<=0,25,"full core recovery");
                    }
                    Need(Near(energy,mode=="thin"?44.033333f:18.25f),"native regeneration before lock");
                }
                if(mode=="falling")
                {
                    Tap(Key.Space);await Tick(12);
                    Need(InFlight&&body.Position.Y<1&&body.Velocity.Y>0,"jump without height pursuit");
                }
                target.A.Root.Show();foes.Add(target);
                Tap(Key.Tab);
                Need(focus==target&&Engaged(target)&&StepCost==15&&
                    ClearPhysicalMovementSegment(Flat(body.Position),target.A.Pos),"real sentry lock");
                KeyEdge(Key.W,true);await Frames(2);
                Need(Input.IsKeyPressed(Key.W),"physical W");
                float initial=energy;
                Tap(Key.Shift);
                Need(Near(initial-energy,15)&&Near(dodge,.19f)&&Near(dash,.24f)&&
                    !HeightStep&&verticalStep==0,"first paid step");
                KeyEdge(Key.W,false);await Frames(2);
                Need(!Input.IsKeyPressed(Key.W),"direction released");
                float afterFirst=energy;
                int hp=target.Hp;
                await Tick(8);
                Need(dodge>0&&dash>.1f&&StepCost==17&&target.CastUntil>time,"first step tick 8");
                if(mode is "earlier" or "early")Tap(Key.Key9);
                if(mode=="early")Tap(Key.Shift);
                if(mode=="vertical"){KeyEdge(Key.Space,true);await Frames(2);}
                await Tick();
                Need(Near(dash,.09f)&&Near(dodge,.04f)&&target.CastUntil>time&&
                    Near(energy,afterFirst+9*11f/60),"first step tick 9");
                if(mode=="falling")Need(InFlight&&body.Velocity.Y<0,"falling request");
                else Need(!InFlight,"grounded request");
                if(mode=="vertical")Need(Input.IsKeyPressed(Key.Space),"held rise request");
                float sp9=energy,lock9=dash;
                if(mode=="reverse")Tap(Key.Shift);
                if(mode=="core")Tap(Key.Key2);
                else if(mode=="jab")Jab();
                else if(mode is not ("manual" or "earlier" or "early"))Tap(Key.Key9);
                int queued=mode switch{"manual"=>-1,"jab"=>0,"core"=>2,_=>11};
                Need(flow.BufferedSlot==queued&&bufferedCombatStepUntil==0,"single queued command or reverse cancel");
                if(mode is "party" or "online" or "connecting")
                {
                    // Borrow local guard state only for the Shift event. Do not
                    // open peers or run a network, party or connection tick.
                    Need(!Online&&!OnlineBusy&&companions.Count==0,"isolated transport guards");
                    try
                    {
                        if(mode=="party"){companions.Add(31,new());companions.Add(32,new());}
                        if(mode=="online"){OnlineHost=true;Online=true;}
                        if(mode=="connecting")onlineLookup=Task.FromResult(Array.Empty<System.Net.IPAddress>());
                        Need(!CombatStepBufferContext,"shared mode excludes the queue");
                        Tap(Key.Shift);
                    }
                    finally
                    {
                        companions.Remove(31);companions.Remove(32);
                        Online=OnlineHost=false;onlineLookup=null;
                    }
                }
                else if(mode is not ("manual" or "reverse" or "only" or "early"))Tap(Key.Shift);
                bool pair=mode is "both" or "earlier" or "thin";
                bool accepted=pair||mode is "jab" or "core" or "falling" or "vertical";
                bool drop=pair&&enabled;
                Need((bufferedCombatStepUntil>time)==accepted&&flow.BufferedSlot==(drop?-1:queued)&&
                    Near(energy,sp9)&&Near(dash,lock9)&&target.Hp==hp,"tick 9 admission, no payment");
                int slot9=flow.BufferedSlot;
                await Tick(2);
                Need(dodge>0&&extraCooldowns[11]==0&&target.Hp==hp&&Near(energy,sp9+22f/60),"tick 11 still locked");
                await Tick();
                bool backbeat=queued==11&&!drop&&mode!="unpaid";
                bool core=mode=="core";
                float sp12=energy;
                int damage=hp-target.Hp;
                Need(dodge<=0&&dash>0&&flow.BufferedSlot==-1&&Near(sp12,sp9+33f/60-(backbeat?18:core?20:0)),
                    "tick 12 exact optional or core charge");
                Need((damage>0)==(backbeat||core)&&target.Hp>0&&Near(extraCooldowns[11],backbeat?8:0),
                    "tick 12 damage and cooldown");
                if(backbeat)
                {
                    if(mode=="only")reference=damage;
                    Need(reference==damage&&Near(ward,2)&&Near(recovery,.28f)&&target.CastUntil==0,"single normal Backbeat");
                }
                if(core)Need(Near(cooldown[1],5)&&Near(recovery,.18f),"preserved paid core");
                if(mode=="jab")Need(pending?.Target==target&&flow.Attacking,"preserved basic windup");
                if(drop)Need(ward<=0&&target.CastUntil>time&&recovery==0,"no stale ward, damage or interruption");
                await Tick(2);
                Need(dash>0&&dodge<=0&&Near(energy,sp12+22f/60)&&StepCost==17,"tick 14 original lockout");
                if(mode=="thin")Need((energy>=StepCost)==enabled,"stale Backbeat can starve Shift");
                await Tick();
                bool paid=mode=="manual"||accepted&&(mode!="thin"||enabled);
                if(mode=="manual"){Need(dash<=0&&dodge<=0,"first legal manual tick");Tap(Key.Shift);}
                float sp15=energy;
                Need((dodge>0)==paid&&bufferedCombatStepUntil==0&&Near(sp15,sp12+33f/60-(paid?17:0)),
                    "tick 15 single payment or refusal");
                if(paid)
                {
                    Need(Near(dodge,Footwork.Duration)&&Near(dash,.68f)&&steps.Count(time)==2&&
                        recovery==0&&pending==null,"original step, cancellation and clocks");
                    if(mode=="manual"){manualCost=initial-sp15;manualOrigin=stepOrigin;}
                    if(drop&&mode!="thin")Need(Near(initial-sp15,manualCost)&&stepOrigin.DistanceTo(manualOrigin)<.02f,
                        "manual-equivalent origin and payment");
                    if(mode=="vertical")Need(verticalStep==1,"retained vertical step");
                }
                if(mode=="vertical"){KeyEdge(Key.Space,false);await Frames(2);}
                await Tick(19);
                Need(dodge<=0&&flow.BufferedSlot==-1&&bufferedCombatStepUntil==0&&
                    hp-target.Hp==damage&&Near(extraCooldowns[11],backbeat?8-22f/60:0)&&
                    Near(energy,sp15+19*11f/60)&&original.SequenceEqual(File.ReadAllBytes(seed)),
                    "no repeated spend, contact or persistence through tick 34");
                GD.Print($"COMBAT-24 {mode} slot9={slot9} backbeat12={backbeat} paid15={paid} SP={sp9:F3}/{sp12:F3}/{sp15:F3} damage={damage}");
                count++;
            }
            code=0;
        }
        catch(Exception ex){GD.PrintErr($"COMBAT-24 {test} {ex}");code=1;}
        finally
        {
            try{if(ready)ReleaseInputs();}
            catch(Exception ex){GD.PrintErr($"COMBAT-24 cleanup {ex}");code=1;}
            finally
            {
                if(code==0)GD.Print($"COMBAT-24 COMPLETE enabled={enabled} cases={count} reference={reference}");
                GetTree().Quit(code);
            }
        }
    }
}

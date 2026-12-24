using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RiposteRecoveryCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string box=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/riposte-recovery-test"));
        string user=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless" || !user.StartsWith(box+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated headless riposte-recovery-test sandbox.");
            GetTree().Quit(1);return;
        }
        Callable.From(()=>{_=CheckRiposteRecovery();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void RiposteTick()=>base._PhysicsProcess(1.0/60);
    internal void RiposteEdge(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckRiposteRecovery()
    {
        var scene=(RiposteRecoveryCheck)this;
        string[] rounds=["complete","cancel-before","cancel-after","link"];
        int code=1,count=0;
        string test="init";
        bool ready=false;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.001f;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(int n=1){for(int i=0;i<n;i++){await Frames();scene.RiposteTick();}}
        async Task Until(Func<bool> done,int limit,string why)
        {
            for(int i=0;i<limit&&!done();i++)await Tick();
            Need(done(),why);
        }
        void Send(InputEvent e,bool poll=false)
        {
            Need(ready && j!=null && j.IsTestRun,"validated test profile before input");
            if(poll)Input.ParseInputEvent(e);
            scene.RiposteEdge(e);
        }
        void KeyEdge(Key key,bool down)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            Send(e);
        }
        void Tap(Key key){KeyEdge(key,true);KeyEdge(key,false);}
        void Mouse(MouseButton button,bool down)
        {
            using var e=new InputEventMouseButton{ButtonIndex=button,Pressed=down,
                ButtonMask=down?(button==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right):0};
            Send(e,true);
        }
        void Click(){Mouse(MouseButton.Left,true);Mouse(MouseButton.Left,false);}
        void ReleaseInputs(){Mouse(MouseButton.Right,false);Mouse(MouseButton.Left,false);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://riposte-recovery.json");
            byte[] original=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new{
                Route=5,Awakened=true,Level=3,Training=3,OriginStep=3,Realm=2,Cleared=2,
                ArrancarSchema=1,MaskCarving=2,PriceStrokes=2,Uses=new[]{1,1,1,1}
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))output.Write(original);
            foreach(bool air in new[]{false,true})
            foreach(string mode in rounds)
            {
                ready=false;test=(air?"air-":"ground-")+mode;
                bool early=mode=="cancel-before",late=mode=="cancel-after",link=mode=="link";
                j=Journey.Load(seed);
                Need(j.Awakened&&j.Route==5&&j.Level==3&&j.Realm==2&&j.Cleared==2&&
                    !j.OpeningActive&&j.OriginComplete&&j.ResurreccionUnlocked&&
                    j.Skill(1)=="Bala"&&j.KeyForArt(1)=="1"&&j.Rank(Discipline.Hakuda)==1&&
                    j.Rank(Discipline.Arts)==1&&j.Power==20&&j.MaxHp==148&&
                    j.Movement.Footwork==0&&j.EquipTalent(Talent.None)&&
                    j.PatrolIdentity.Side==Banner.None,"legal uninvested graduate and Bala binding");
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();RefreshSkills();
                if(count==0)SetupNetwork();
                ready=true;ReleaseInputs();await Frames(3);
                int xp=j.Xp,coins=j.Coins;
                var target=foes.Single(f=>f.WorldId==3);
                foreach(var f in foes.Where(f=>f!=target).ToArray()){f.A.Root.Hide();foes.Remove(f);}
                body.Position=target.Home+Vector3.Back*2.1f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                world.Stream(body.Position,Vector3.Zero);await Frames(3);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(Form==5&&!Online&&!duel&&!inDojo&&!Released&&hud.SkillIds[0]==1&&
                    body.IsOnFloor()&&target.Hp==230&&FieldCastActor(target)&&!Friendly(target)&&
                    Engaged(target)&&ClearTownPath(body.Position,target.A.Pos)&&release.Charge==0,
                    "unreleased Arrancar vs ordinary realm two sentry");
                Tap(Key.Tab);Need(focus==target,"lock");
                await Until(()=>target.Windup>0,120,"sentry warning");
                Need(target.Warning!=null&&Near(target.Duration,1.09f)&&InsideAttack(target),"live threat");
                await Until(()=>target.Windup<=.095f,75,"last six ticks");
                Need(target.Windup>.08f&&InsideAttack(target)&&life==MaxLife,"before hostile impact");
                if(air)Tap(Key.Space);
                Mouse(MouseButton.Right,true);
                float parryLock=flow.NextParry;
                Need(Near(parryLock-time,.6f)&&Near(flow.GuardUntil-time,.16f),"single guard edge");
                await Tick(5);
                Need(guard&&target.Windup>0&&InsideAttack(target)&&InFlight==air&&
                    flow.CounterUntil<=time&&counterTarget==null,"guard alone grants no counter");
                await Tick();
                Need(target.Windup<=0&&life==MaxLife&&flow.GuardUntil==0&&
                    Near(flow.CounterUntil-time,1.15f)&&counterTarget==target&&InFlight==air,
                    "real parry on the sixth guard tick");
                Mouse(MouseButton.Right,false);
                await Tick();
                Need(!guard&&time<parryLock&&InFlight==air&&focus==target,"manual counter opportunity");
                int hp=target.Hp;
                Click();
                var strike=pending;
                Need(strike is {Counter:true,Step:3}&&strike.Target==target&&Near(strike.At-time,.183f)&&
                    Near(strike.Reach,8)&&flow.Beat==AttackBeat.Counter(5)&&flow.Beat.Name=="Red riposte"&&
                    flow.Countering&&flow.Attacking&&flow.CounterUntil==0&&flow.Aerial==air&&
                    player.AirStrike==air&&player.StrikeStep==3&&flow.AirSpent==air&&Near(recovery,.433f),
                    "Red riposte consumes one counter");
                void CancelWhileLocked()
                {
                    int prior=target.Hp;
                    Need(time<parryLock&&flow.BufferedSlot==1&&flow.Attacking,"cancel in parry lock");
                    Mouse(MouseButton.Right,true);Mouse(MouseButton.Right,false);
                    Need(flow.NextParry==parryLock&&flow.GuardUntil==0&&flow.CounterUntil==0&&
                        pending==null&&!flow.Attacking&&!flow.Confirmed&&!flow.Countering&&recovery==0&&
                        flow.BufferedSlot==-1&&player.StrikeStep==0&&!player.AirStrike&&player.Swing==0&&
                        target.Hp==prior&&focus==target&&energy==100,"weapon canceled without new guard window");
                }
                await Tick(3);
                Tap(Key.Key1);
                Need(!flow.CanBufferLink(time)&&flow.BufferedSlot==-1&&cooldown[0]==0&&energy==100&&
                    ReferenceEquals(pending,strike),"tick three Bala edge too early");
                await Tick();
                if(mode!="complete")
                {
                    Tap(Key.Key1);
                    Need(flow.BufferedSlot==1&&flow.CanBufferLink(time)&&!flow.CanLink(time)&&
                        cooldown[0]==0&&energy==100,"tick four queues without payment");
                }
                if(early)
                {
                    CancelWhileLocked();
                    if(air)
                    {
                        Need(InFlight&&flow.AirSpent,"air finisher remains spent through cancel");
                        Click();
                        Need(!flow.Attacking&&pending==null&&flow.AirSpent,"no extra airborne strike");
                    }
                }
                await Tick(6);
                Need(target.Hp==hp&&release.Charge==0&&cooldown[0]==0&&
                    (early?pending==null:ReferenceEquals(strike,pending)),"no tick ten contact");
                await Tick();
                int counterLoss=hp-target.Hp;
                Need(pending==null&&counterLoss==(early?0:65)&&release.Charge==(early?0:36)&&
                    flow.Confirmed==!early&&(!flow.Confirmed||lastHit==target)&&!flow.CanLink(time)&&
                    cooldown[0]==0&&energy==100,"tick eleven counter or clean cancellation");
                if(late)CancelWhileLocked();
                await Tick();
                Need(cooldown[0]==0&&energy==100&&hp-target.Hp==counterLoss&&
                    flow.BufferedSlot==(link?1:-1)&&!flow.CanLink(time),"no early tick twelve link");
                await Tick();
                int balaLoss=hp-counterLoss-target.Hp;
                Need(flow.BufferedSlot==-1&&focus==target&&flow.CounterUntil==0&&life==MaxLife,"dispatch state");
                if(link)
                {
                    Need(balaLoss==41&&release.Charge==56&&Near(energy,90)&&Near(cooldown[0],2)&&
                        Near(recovery,.18f)&&!flow.Attacking&&player.Skill==1&&player.StrikeStep==0&&
                        !player.AirStrike,"tick thirteen paid Bala takes over the weapon");
                    Tap(Key.Key1);
                    Need(Near(energy,90)&&Near(cooldown[0],2)&&flow.BufferedSlot==-1,"no repeat charge");
                    await Tick(11);
                    Need(recovery==0&&Near(cooldown[0],2-11f/60),"original Bala recovery and cooldown");
                }
                else
                {
                    Need(balaLoss==0&&cooldown[0]==0&&energy==100,"no ghost art");
                    if(!early&&!late)
                    {
                        Need(flow.CanLink(time)&&recovery>0,"manual link remains available on tick thirteen");
                        await Tick(12);
                        Need(recovery>0,"tick twenty-five still recovering");
                        await Tick();
                        Need(recovery==0,"tick twenty-six natural recovery");
                    }
                    else Need(recovery==0&&!flow.Attacking,"canceled weapon free of lockout");
                }
                await Until(()=>body.IsOnFloor(),42,"natural touchdown");
                Need(!InFlight&&!flow.AirSpent&&focus==target&&hp-target.Hp==counterLoss+balaLoss&&
                    release.Charge==(early?0:link?56:36)&&flow.CounterUntil==0&&
                    j.Xp==xp&&j.Coins==coins&&!Released,"single result and renewed footing");
                int before=target.Hp;
                Click();
                Need(pending?.Target==target&&!flow.Countering&&!flow.Aerial&&flow.Step==1&&
                    flow.Beat==AttackBeat.For(5,1)&&player.StrikeStep==1,"fresh Scythe cut");
                await Tick(10);
                Need(pending==null&&flow.Confirmed&&target.Hp>0&&target.Hp<before&&
                    release.Charge==(early?14:link?70:50),"ordinary restart after recovery");
                Need(original.SequenceEqual(File.ReadAllBytes(seed)),"isolated test save");
                GD.Print($"COMBAT-43 {test} pass counterHP={counterLoss} balaHP={balaLoss}");
                count++;
            }
            code=0;
        }
        catch(Exception ex){GD.PrintErr($"COMBAT-43 {test} {ex}");code=1;}
        finally
        {
            try{if(ready)ReleaseInputs();}
            catch(Exception ex){GD.PrintErr($"COMBAT-43 cleanup {ex}");code=1;}
            finally
            {
                if(code==0)GD.Print($"COMBAT-43 COMPLETE cases={count}");
                GetTree().Quit(code);
            }
        }
    }
}

using Godot;
using System.IO;

namespace Adventure;

// Stage in a disposable test project only. Replay real input through the
// actual controller while advancing one whole physics tick at a time.
public partial class AerialCounterPursuitCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        var root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/aerial-counter-test"));
        var data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated aerial counter test profile.");
            GetTree().Quit(1);
            return;
        }
        Callable.From(()=>{_=CheckAerialCounterPursuit();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void SendInput(InputEvent e)=>base._UnhandledInput(e);
    internal void TickController(double dt)=>base._PhysicsProcess(dt);
}

public partial class Expedition
{
    protected async Task CheckAerialCounterPursuit()
    {
        const float dt=1f/60f;
        bool candidate=OS.GetCmdlineUserArgs().Contains("--protect-aerial-counter");
        var scene=(AerialCounterPursuitCheck)this;
        int code=0,cases=0,referenceCost=0,referenceDamage=0;
        string stage="setup";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(){await Frames();scene.TickController(dt);}
        async Task Until(Func<bool> done,int cap,string why)
        {
            for(int i=0;i<cap&&!done();i++)await Tick();
            Need(done(),why+" time="+time+" pos="+body.Position+" dodge="+dodge+" dash="+dash);
        }
        void KeyEdge(Key key,bool down)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
            Input.ParseInputEvent(e);scene.SendInput(e);
        }
        void Tap(Key key){KeyEdge(key,true);KeyEdge(key,false);}
        void Button(MouseButton key,bool down)
        {
            using var e=new InputEventMouseButton{ButtonIndex=key,Pressed=down};
            Input.ParseInputEvent(e);scene.SendInput(e);
        }
        void Click(){Button(MouseButton.Left,true);Button(MouseButton.Left,false);}
        void ReleaseInputs()
        {
            KeyEdge(Key.W,false);KeyEdge(Key.Shift,false);
            Button(MouseButton.Left,false);Button(MouseButton.Right,false);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(string mode in new[]{"reference","early","buffer","hold","parry","in-range","low-sp",
                "untrained","beyond","expired","unlock","blocked"})
            {
                stage=mode;
                bool parry=mode=="parry",eligible=mode is "early" or "buffer" or "hold" or "parry";
                string seed=ProjectSettings.GlobalizePath($"user://air-counter-{mode}.json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0}
                }));
                var pristine=File.ReadAllBytes(seed);
                j=Journey.Load(seed);
                Need(j.BossReady&&j.Awakened&&j.Realm==0,"Tollkeeper checkpoint");
                ReleaseInputs();await Frames(2);
                if(mode!="untrained")Need(j.EquipMovement(new MovementBuild(0,0,1,0)),"legal Footwork point");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(cases==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("missing guardian");
                Need(boss.Max==Balance.FoeHp(0,true,true)&&boss.Hp==boss.Max&&boss.WorldId==7,"story guardian");
                foreach(var f in foes.Where(f=>f!=boss)){f.Hp=0;f.Respawn=9999;f.A.Root.Hide();}
                // Stage initial spacing only. Native AI owns all flight flags,
                // warnings, impact, exposure, damage and reaction clocks.
                float distance=mode switch{"in-range"=>6.5f,"beyond"=>10.4f,_=>8.65f};
                boss.A.Pos=boss.Home+Vector3.Up*6;
                body.Position=boss.A.Pos+Vector3.Back*distance;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();boss.A.Root.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);time=10+cases*10;guard=false;saveAt=0;
                evadeUntil=clashReady=0;
                await Frames(2);body.MoveAndSlide();
                Need(!body.IsOnFloor()&&Engaged(boss)&&ClearFlightPath(body.Position,boss.A.Pos),"clear air lane");
                Tap(Key.Tab);Need(focus==boss,"physical lock");
                Tap(Key.F);Need(Flying&&Near(energy,100-TraversalState.CatchCost),"paid flight");
                await Until(()=>boss.Windup>0,80,"first tell");
                var arrow=GuardianAttack.For(GuardianMove.Arrow);
                Need(boss.A.Flying&&boss.AttackPlan.Move==arrow.Move&&Near(boss.Duration,arrow.Tell)&&
                    boss.Warning!=null&&GuardianThreat(boss,body.Position),"actual full flying Arrow");
                await Until(()=>boss.Windup<=.11f,90,"late defense");
                Need(boss.Windup>0&&InsideAttack(boss),"still exposed to original lane");
                float hp=life;
                if(parry)
                {
                    Button(MouseButton.Right,true);await Frames(2);
                    Need(Input.IsMouseButtonPressed(MouseButton.Right),"native guard held");
                    await Until(()=>boss.Windup<=0,20,"parried impact");
                    Button(MouseButton.Right,false);await Frames(2);await Tick();
                }
                else
                {
                    Tap(Key.Shift);
                    Need(Near(dodge,Footwork.Duration)&&footwork.Orbiting,"paid locked side step");
                }
                Need(precision==(parry?"Perfect parry":"Perfect dodge")&&counterTarget==boss&&
                    perfectUntil==flow.CounterUntil&&perfectUntil>time&&Flying&&!groundPrecisionPursuit,"native precision");
                float earned=flow.CounterUntil,lease=pursuitUntil;
                if(mode=="buffer")
                {
                    await Until(()=>dodge<=.08f,15,"buffer edge");
                    Need(dodge>0,"still dodging");Click();
                    Need(flow.BufferedSlot==0,"real queued LMB");
                }
                if(mode=="hold")
                {
                    Button(MouseButton.Left,true);await Frames(2);
                    Need(Input.IsMouseButtonPressed(MouseButton.Left)&&flow.BufferedSlot<0,"unbuffered held LMB");
                }
                await Until(()=>dodge<=0&&boss.Windup<=0,30,"defense and recovery");
                if(mode=="hold"){Button(MouseButton.Left,false);await Frames(2);}
                float gap=body.Position.DistanceTo(boss.A.Pos),open=boss.OpenUntil;
                int full=boss.Hp;
                Need(life==hp&&open>time&&full==boss.Max&&focus==boss&&Near(distance,gap),
                    "native avoided hit and preserved radius "+gap);
                if(mode=="expired")
                {
                    await Until(()=>time>=lease,70,"pursuit timeout");
                    Need(time<earned&&!CanPursue&&body.Position.DistanceTo(boss.A.Pos)>AttackBeat.Counter(Form).Range,
                        "original counter still live after pursuit expires");
                }
                if(mode=="low-sp")energy=StepCost-1;
                if(mode=="blocked")
                {
                    var wall=new StaticBody3D{CollisionLayer=1,Position=body.Position.Lerp(boss.A.Pos,.5f)+Vector3.Up};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2,4,2)}});
                    worldActors.AddChild(wall);await Frames(2);
                    Need(!ClearTownPath(body.Position,boss.A.Pos),"real occluder");
                }
                Foe? alternate=null;
                if(mode=="unlock")
                {
                    Tap(Key.Tab);Need(focus==null,"unlock");
                    alternate=foes.Single(f=>f.WorldId==3);
                    alternate.Hp=alternate.Max;alternate.Respawn=0;alternate.A.Pos=body.Position+Forward*2;
                    alternate.A.Root.Show();
                    Need(Closest(AttackBeat.Counter(Form).Range)==alternate,"real alternate candidate");
                }
                float beforeClick=energy;
                if(mode is not ("reference" or "buffer" or "hold"))Click();
                Need(life==hp&&boss.Hp==full&&energy==beforeClick&&boss.OpenUntil==open,"no immediate damage, cost or timer mutation");
                if(mode=="reference"||eligible&&candidate)
                {
                    Need(Flying&&!flow.AirSpent&&!flow.Attacking&&pending==null&&flow.BufferedSlot<0&&
                        flow.CounterUntil==earned&&perfectUntil==earned&&pursuitUntil==lease&&CanPursue&&
                        Near(lease,earned-Footwork.Duration)&&dash<=0&&energy>=StepCost&&
                        gap>AttackBeat.Counter(Form).Range&&gap<=AerialProgress.PursuitRange(j.Movement.Footwork),
                        "exact short lease, payable step and free air finisher");
                    KeyEdge(Key.W,true);await Frames(2);
                    Need(MovementInput()==System.Numerics.Vector2.UnitY,"real W");
                    int price=StepCost;float beforeStep=energy;
                    Tap(Key.Shift);KeyEdge(Key.W,false);
                    Need(Pursuing&&pursuitTarget==null&&Near(dodge,Footwork.Duration)&&Near(energy,beforeStep-price),
                        "one paid pursuit at normal duration");
                    await Until(()=>dodge<=0,20,"physical reentry");
                    float joined=body.Position.DistanceTo(boss.A.Pos);
                    Need(joined>=1&&joined<AttackBeat.Counter(Form).Range&&flow.CounterUntil==earned&&
                        perfectUntil==earned&&time<open&&time<earned,"real reentry within both windows");
                    var beat=AttackBeat.Counter(Form);
                    Click();
                    Need(pending?.Target==boss&&flow.Countering&&flow.AirSpent&&flow.CounterUntil==0&&!Flying&&
                        flow.Step==3&&flow.Beat==beat&&Near(pending.At,time+beat.Contact)&&Near(recovery,beat.Recovery)&&
                        Near(pending.Reach,beat.Range)&&pending.Power==Balance.Basic(j.Power,Form,flow,320),"native counter commitment");
                    await Until(()=>boss.Hp<full,30,"accepted contact");
                    int damage=full-boss.Hp;
                    Need(flow.Confirmed&&pending==null&&life==hp&&boss.OpenUntil==open&&boss.Hp>0&&j.Cleared==0,
                        "single accepted damage, unchanged exposure and progression");
                    if(mode=="reference"){referenceCost=price;referenceDamage=damage;}
                    if(!parry)Need(price==referenceCost&&damage==referenceDamage,"same result as clean paid pursuit");
                    GD.Print($"AIR COUNTER {mode} gap={gap:F3} rejoined={joined:F3} price={price} damage={damage}");
                }
                else
                {
                    var expected=mode=="in-range"?boss:alternate;
                    Need(flow.Countering&&flow.AirSpent&&!Flying&&flow.CounterUntil==0&&
                        pending?.Target==expected,"legacy input outcome and target");
                    GD.Print($"AIR COUNTER {mode} unchanged gap={gap:F3} target={pending?.Target.WorldId}");
                }
                Need(File.ReadAllBytes(seed).SequenceEqual(pristine),"profile unchanged");
                cases++;
            }
            Need(cases==12,"case count");
            GD.Print($"AIR COUNTER COMPLETE candidate={candidate} cases={cases} referenceCost={referenceCost} referenceDamage={referenceDamage}");
        }
        catch(Exception error){code=1;GD.PushError(stage+" "+error);}
        finally
        {
            try
            {
                if(j!=null)ReleaseInputs();
                foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
                await Frames(5);audio.QueueFree();await Frames(5);
            }
            catch(Exception error){code=1;GD.PushError("air counter cleanup "+error);}
            finally {GetTree().Quit(code);}
        }
    }
}

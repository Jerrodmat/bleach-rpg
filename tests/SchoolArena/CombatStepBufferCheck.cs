using Godot;
using System;
using System.IO;
using System.Linq;

namespace Adventure;

public partial class CombatStepBufferCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/combat-step-buffer-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated combat step buffer profile");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCombatStepBuffer();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void Deliver(InputEvent e)=>base._UnhandledInput(e);
    internal void ControllerTick(double dt)=>base._PhysicsProcess(dt);
}
public partial class Expedition
{
    protected async Task CheckCombatStepBuffer()
    {
        const float dt=1f/60f;
        bool old=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        var scene=(CombatStepBufferCheck)this;
        void Deliver(Key key,bool pressed=true)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed};
            if(key is Key.Shift or Key.A)Input.ParseInputEvent(e);
            scene.Deliver(e);
        }
        void Tap(Key key){Deliver(key);Deliver(key,false);}
        async Task Tick(){await Frames();scene.ControllerTick(dt);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<6;sample++)
            {
                bool manual=sample==1,early=sample==2,retarget=sample==3,menu=sample==4,idle=sample==5;
                stage=manual?"manual exact-ready":early?"too-early edge":retarget?"new Tab cancels":
                    menu?"map pause cancels":idle?"original travel":"buffered late tap";
                string file=ProjectSettings.GlobalizePath("user://step-"+sample+".json");
                File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":2,"Cleared":2}""");
                j=Journey.Load(file);Need(j.Realm==2&&j.Route==1&&j.Awakened,"real local awakened profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var foe=foes.Single(f=>f.WorldId==3);
                // Actual full Expedition tick still visits the rest of the
                // world; keep unrelated foes in normal dead/respawn state.
                foreach(var other in foes.Where(f=>f!=foe||idle))
                {
                    other.Hp=0;other.Respawn=9999;other.A.Root.Hide();
                }
                var origin=foe.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearTownPath(origin,origin+v*7.5f)&&
                    ClearTownPath(origin,origin+v*7.5f+v.Cross(Vector3.Up)*5.5f)&&
                    ClearTownPath(origin,origin+v*7.5f-v.Cross(Vector3.Up)*5.5f));
                Need(axis!=Vector3.Zero,"actual unobstructed tracking-caster approach");
                body.Position=origin+axis*7.5f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+sample*45;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();yaw=Facing(-axis);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(foe.A.Pos,body.Position),"actual floor and caster approach");
                if(idle)
                {
                    Need(TravelStep&&!MovementCombat,"actual idle travel before step");
                    int cost=StepCost;float idleSp=energy,ex=Exertion;
                    Tap(Key.Shift);
                    Need(dodge>0&&energy==idleSp&&Mathf.Abs(Exertion-(ex-cost))<.02f,
                        "original idle tap uses only actual exertion");
                    while(dash>.085f)await Tick();
                    Need(dodge<=0&&dash>0&&!MovementCombat,"real cooling idle step");
                    float before=energy;Tap(Key.Shift);Need(dodge<=0,"cooling travel tap cannot start");
                    for(int n=0;n<20;n++)
                    {
                        await Tick();Need(dodge<=0&&energy>=before,"no idle buffered replay or SP spend");
                    }
                    GD.Print("COMBAT STEP BUFFER idle travel original exertion and no buffered replay");continue;
                }
                Tap(Key.Tab);Need(focus==foe&&Engaged(foe),"actual Tab locks field caster");
                for(int n=0;n<45&&foe.CastUntil==0;n++)await Tick();
                Need(foe.CastUntil>time&&foe.HadoWarning==null&&IncomingName(foe)=="Bala"&&
                    Mathf.Abs(foe.CastUntil-time-1.55f)<.002f,"actual authored tracking Bala");
                float deadline=foe.CastUntil,next=foe.NextCast,lifeAtStart=life;
                while(deadline-time>.785f)await Tick();
                Need(deadline-time>.75f&&foe.CastUntil==deadline,"real cast approaching first dodge");
                int firstCost=StepCost;float beforeFirst=energy;var positionBeforeFirst=body.Position;
                Tap(Key.Shift);
                Need(dodge>0&&Mathf.Abs(dodge-Footwork.Duration)<.001f&&
                    Mathf.Abs(beforeFirst-energy-firstCost)<.01f&&dash>.65f,
                    "actual first legal paid step");
                float threshold=early?.145f:.085f;
                while(dash>threshold)await Tick();
                Need(dash>0&&dodge<=0&&foe.CastUntil==deadline&&focus==foe&&
                    Flat(body.Position-positionBeforeFirst).Length()>2&&Engaged(foe),
                    "actual prior step movement and same committed warning during cooldown");
                float lockout=dash,sp=energy,exert=Exertion;
                bool accepted=manual||!old&&!early&&!retarget&&!menu;
                bool dispatched=false;int paid=0;Vector3 secondOrigin=Vector3.Zero;
                if(manual)
                {
                    while(dash>0)await Tick();
                    Deliver(Key.A);
                    // Godot can accumulate the native key event until the
                    // next frame. Do not advance the manually driven combat
                    // clock while observing the real held direction.
                    await Frames(2);
                    Need(Input.IsKeyPressed(Key.A)&&MovementInput().X<-.99f,
                        "actual native A held before legal manual dispatch");
                    paid=StepCost;float hp=energy;Tap(Key.Shift);
                    Need(dodge>0&&Mathf.Abs(hp-energy-paid)<.02f&&footwork.Heading.X<-.99f,
                        $"actual manual legal paid directional control: dodge={dodge:R} dash={dash:R} paid={paid} SP={hp:R}->{energy:R} heading={footwork.Heading}");
                    dispatched=true;secondOrigin=stepOrigin;
                }
                else
                {
                    Tap(Key.Shift); // release BEFORE cooldown reaches zero
                    Need(dodge<=0&&dash==lockout&&energy==sp&&Exertion==exert,
                        "early input cannot spend, move or start existing iframes");
                    if(retarget)
                    {
                        Tap(Key.Tab);
                        Need(focus==null&&MovementCombat&&foe.CastUntil==deadline,
                            "actual newer command cancels even while the threat still owns combat");
                    }
                    if(menu)
                    {
                        Tap(Key.Z);Need(panel!=null,"actual map opens");float frozen=time;
                        await Tick();Need(time==frozen,"actual paused solo clock");
                        Tap(Key.Z);Need(panel==null,"actual map closes");
                    }
                }
                // Hold A only for the live dispatch boundary. It was not
                // pressed at the buffered tap; actual current direction,
                // not a stale copied stick, must own the legal step.
                bool held=manual;
                float hitLoss=0;
                for(int n=0;n<90&&foe.CastUntil!=0;n++)
                {
                    Need(foe.CastUntil==deadline&&foe.NextCast==next,"original cast timing unchanged; no interception");
                    if(!held&&dash<=dt+.001f&&dash>0)
                    {
                        Deliver(Key.A);held=true;
                        await Frames(2);
                        Need(Input.IsKeyPressed(Key.A)&&MovementInput().X<-.99f,
                            "actual native A held before buffered dispatch boundary");
                    }
                    float previousDash=dash,previousDodge=dodge,previousSp=energy,previousLife=life;
                    int expected=j.Stats.DodgeCost+steps.Surcharge(time+dt,j.Movement.Footwork);
                    float regen=FieldAtPlayer().Regen;
                    await Tick();
                    if(!dispatched&&dodge>0)
                    {
                        Need(previousDash>0&&previousDash<=dt+.001f&&previousDodge<=0&&
                            Mathf.Abs(dodge-Footwork.Duration)<.001f&&footwork.Heading.X<-.99f,
                            "one native queued dispatch occurs only after actual legal lockout and current A direction");
                        Need(Mathf.Abs(energy-Mathf.Min(100,previousSp-expected+dt*11*regen))<.035f,
                            "buffer spent only original exact current step fee, expected="+expected+" prior="+previousSp+" now="+energy);
                        dispatched=true;paid=expected;secondOrigin=stepOrigin;
                    }
                    if(held&&dispatched){Deliver(Key.A,false);held=false;}
                    if(foe.CastUntil==0)hitLoss=previousLife-life;
                    else if(!dispatched)Need(dodge<=0,"no early movement or invulnerability");
                }
                if(held)Deliver(Key.A,false);
                Need(foe.CastUntil==0&&foe.NextCast==next&&dispatched==accepted,
                    "actual tracking impact and exact one accepted/rejected second step");
                float original=IncomingDamage(foe);
                if(accepted)
                    Need(Mathf.Abs(hitLoss)<.03f&&life>=lifeAtStart-.03f&&
                        Flat(body.Position-secondOrigin).Length()>.5f&&paid>0&&dodge>0,
                        "actual same Bala avoided through real paid step movement/iframes");
                else Need(Mathf.Abs(hitLoss-original*FieldAtPlayer().Incoming)<.05f&&life<lifeAtStart,
                    "actual absent/rejected early input takes original Bala damage, loss="+hitLoss);
                GD.Print($"COMBAT STEP BUFFER {(old?"baseline":"candidate")} {stage} lockout={lockout:R} paid={paid} dispatched={dispatched} loss={hitLoss:R} original={original}");
                // Expiry and continued release cannot auto-repeat a step.
                for(int n=0;n<45;n++)
                {
                    await Tick();
                    if(n>13)Need(dodge<=0,"no repeated buffered action");
                }
            }
            Deliver(Key.Shift,false);Deliver(Key.A,false);
            GD.Print($"COMBAT STEP BUFFER {(old?"BASELINE":"CANDIDATE")} COMPLETE 6");
            GetTree().Quit();
        }
        catch(Exception e){Deliver(Key.Shift,false);Deliver(Key.A,false);GD.PushError(stage+" "+e);GetTree().Quit(1);}
    }
}

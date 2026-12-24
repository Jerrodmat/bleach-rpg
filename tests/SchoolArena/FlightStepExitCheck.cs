using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Adventure;

// Private QA stage only. Use the shipped input handler and full simulation loop.
public partial class FlightStepExitCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckFlightStepExit();}).CallDeferred();
    }
    public override void _PhysicsProcess(double delta) {}
    public override void _UnhandledInput(InputEvent e) {}
    internal void AdvanceController(double dt)=>base._PhysicsProcess(dt);
    internal void Edge(Key key,bool down)
    {
        using var e=new InputEventKey { Keycode=key,PhysicalKeycode=key,Pressed=down };
        Input.ParseInputEvent(e);
        base._UnhandledInput(e);
    }
}

public partial class Expedition
{
    protected async Task CheckFlightStepExit()
    {
        int code=1;
        bool ready=false;
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static bool Near(float a,float b)=>Math.Abs(a-b)<.002f;
        void Press(Key key)
        {
            ((FlightStepExitCheck)this).Edge(key,true);
            ((FlightStepExitCheck)this).Edge(key,false);
        }
        void Hold(Key key,bool down)=>((FlightStepExitCheck)this).Edge(key,down);
        try
        {
            string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/flight-step-exit-test"));
            string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            if(DisplayServer.GetName()!="headless" ||
                !data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
                throw new InvalidOperationException("Fresh isolated flight-step-exit-test profile required");
            string seed=Path.Combine(data,"flight-step-exit.json");
            byte[] original=JsonSerializer.SerializeToUtf8Bytes(new {
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=1,Cleared=1,RoostFlags=1
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))
                output.Write(original);
            j=Journey.Load(seed);
            Need(j.Awakened && j.Route==1 && j.Level==8 && j.Training==3 && j.Realm==1 &&
                j.Cleared==1 && j.OriginComplete && j.ReleaseUnlocked && !j.OpeningActive,"Rejected Soul Reaper seed");
            j.StartTestRun();
            Need(j.IsTestRun && j.LearnedSkill(5) && j.TechniqueFor(5,false).Name=="Skip Step" &&
                j.Movement.Control==0 && j.MovementRank==1 && j.PatrolIdentity.Side==Banner.None,"Court kit");
            if(j.KeyForArt(5)!="9")Need(j.BindSkill(8,5),"Bind Skip Step");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D { Shape=new CapsuleShape3D { Radius=.34f,Height=1.86f },
                Position=Vector3.Up*.93f });
            hud.Cooldowns=cooldown;
            wardrobe=Wardrobe.Starter(1);
            SetupNetwork();Build();
            const float dt=1f/60;
            var scene=(FlightStepExitCheck)this;
            bool enabled=OS.GetCmdlineUserArgs().Contains("--flight-step-exit");
            int round=0,frame=0;
            var foe=foes.Single(f=>f.WorldId==1);
            var center=new Vector3(0,0,-15);
            var start=center+Vector3.Back*2.1f+Vector3.Up*1.35f;
            world.Stream(start,Vector3.Zero);
            async Task Frames(int n=1)
            {
                for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            }
            await Frames(4);
            Need(Engine.PhysicsTicksPerSecond==60 && !Online && !duel && !inDojo && Form==1 &&
                foe.Max==155 && !foe.FieldGuard && EnemyProgress.Role(1)==EnemyRole.Hunter,"Native court patrol");
            ready=true;
            async Task Tick()
            {
                await Frames();
                float previous=time;
                scene.AdvanceController(dt);
                frame++;
                Need(Near(time-previous,dt) && focus==foe && !Friendly(foe) && Engaged(foe),
                    $"Controller stalled or lost lock {round}/{frame}");
                if(frame<=49)
                    Need(foe.Warning!=null && Near(foe.Windup,.81f-(frame-1)*dt) &&
                        foe.A.Pos.DistanceTo(center)<.01f && !foe.HunterLunge,
                        $"Original committed tell {round}/{frame}");
            }

            async Task Setup(float budget)
            {
                Close();ResetFlow();ResetReiatsu();Array.Clear(cooldown);Array.Clear(extraCooldowns);
                frame=0;time=16*(++round);
                guard=false;saveAt=0;recovery=evadeUntil=clashReady=ward=0;life=MaxLife;
                foreach(var f in foes)
                {
                    ClearWarning(f);f.ClearArt();f.Recover();f.Delay=0;f.NextCast=0;
                    if(f==foe){f.Hp=f.Max;f.A.Pos=center;f.A.Root.Show();}
                    else{f.Hp=0;f.Respawn=9999;f.A.Root.Hide();}
                }

                yaw=0;pitch=.14f;player.Dashing=false;
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                await Frames(2);body.MoveAndSlide();
                Need(InFlight && !Flying && ClearTownPath(start,center) && !InDanger(start) &&
                    !InDanger(center) && body.Position.DistanceTo(mentorPos)>8,"Air lane");
                // Set only the starting reservoir. Undo the upcoming 36 native
                // drain ticks in reverse order to reach the exact spend edge.
                float drain=dt*FlightProgress.SpiritDrain(j.Movement.Control);
                float opening=budget;
                for(int n=0;n<36;n++)opening+=drain;
                energy=opening+TraversalState.CatchCost;
                Press(Key.Tab);Need(focus==foe && MovementCombat && StepCost==15,"Tab at novice cost");
                Press(Key.F);
                Need(Flying && AirSpent && Near(energy,opening) && Exertion==100,"SP flight entry");
                await Tick();
                Need(InsideAttack(foe) && Near(foe.Duration,.81f) && Near(Radius(foe),2.7f),
                    "Full ordinary warning");
                Hold(Key.S,true);await Frames(2);
                Need(MovementInput().Y==-1,"Back input");
                for(int n=0;n<10;n++)await Tick();
                Hold(Key.S,false);await Frames(2);
                while(frame<36)await Tick();
                Need(Flying && Near(energy,budget) && hud.FlightFuel.CombatDrain &&
                    Near(hud.FlightFuel.Amount,energy) && Flat(body.Velocity).Length()<.005f &&
                    Flat(body.Position-center).Length() is >2.9f and <3.05f && Near(body.Position.Y,start.Y) &&
                    !InsideAttack(foe) && foe.Windup>Footwork.Duration && life==MaxLife &&
                    dodge<=0 && dash<=0 && !trackStep,"Settled outside attack before timing reward");
            }

            // The same paid, already aimed 90 degree arc must be swept
            // through the controller. A blocked route receives no catch-up.
            async Task<float> Orbit(int side,float budget,bool wall=false)
            {
                await Setup(budget);
                var begin=body.Position;
                float radius=Flat(begin-center).Length();
                var hand=side>0?Key.D:Key.A;
                StaticBody3D? barrier=null;
                if(wall)
                {
                    barrier=new StaticBody3D { Position=center+Vector3.Right*.94f+Vector3.Up*2,
                        CollisionLayer=1,CollisionMask=0 };
                    barrier.AddChild(new CollisionShape3D{Shape=new BoxShape3D { Size=new(.16f,4,9) }});
                    AddChild(barrier);await Frames(2);
                    Need(!ClearPhysicalMovementSegment(begin,begin+Vector3.Right*2),"Physical wall");
                }
                Hold(hand,true);await Frames(2);
                Need(MovementInput().X==side && MovementInput().Y==0,"Manual side");
                float sp=energy,stamp=time;
                if(budget==15)Need(sp==StepCost,"Exact 15 SP boundary");
                Press(Key.Shift);Hold(hand,false);
                Need(trackStep && footwork.Orbiting && !HeightStep && !Pursuing && verticalStep==0 &&
                    Near(energy,sp-15) && Exertion==100 && Near(dodge,.19f) && Near(dash,.68f) &&
                    perfectUntil<time && flow.CounterUntil<time && stepOrigin.DistanceTo(begin)<.01f,
                    "Real paid orbit, no perfect or pursuit");
                bool dry=budget<15.166f;
                float exitAt=0;
                var first=Vector3.Zero;
                for(int i=1;i<=14;i++)
                {
                    await Tick();
                    var delta=Flat(body.Position-begin);
                    if(i==1)
                    {
                        first=delta;
                        Need(Flying==!dry && Near(body.Position.Y,begin.Y),"Original flight handoff");
                        if(dry)
                        {
                            exitAt=flightLockout;
                            Need(energy==0 && Near(exitAt,time+.25f) && AirSpent,"Drop and unchanged lockout");
                        }
                        Need((dry&&!enabled)?first.Length()<.01f:first.X*side>(wall ? .40f : .84f),
                            "First swept displacement");
                    }
                    if(wall)Need(delta.X<=.54f,"No wall crossing");
                    if(!wall && (!dry||enabled))
                        Need(Mathf.Abs(Flat(body.Position-center).Length()-radius)<.025f,"Authored orbit radius");
                    Need(Near(dodge,.19f-i*dt) && Near(dash,.68f-i*dt) &&
                        Near(time-stamp,i*dt) && perfectUntil<time && flow.CounterUntil<time,
                        "Original step, invulnerability, recovery and timing");
                    if(i==11)Need(dodge>0 && !trackStep,"Final fractional motion consumed");
                    if(i==12)Need(dodge<=0 && foe.Windup>0,"No active evade at contact");
                }
                float loss=MaxLife-life;
                bool clipped=wall || dry&&!enabled;
                var flat=Flat(body.Position-center);
                Need(frame==50 && foe.Warning==null && Near(foe.Delay,1.5f) && foe.Hp==foe.Max &&
                    foe.A.Pos.DistanceTo(center)<.01f && Engaged(foe) && InsideAttack(foe)==clipped &&
                    Near(loss,clipped?16:0) && focus==foe && !body.IsOnFloor(),
                    $"Actual 16 damage or geometric miss {round} {flat} hp -{loss}");
                if(!wall)
                {
                    if(clipped)Need(flat.Length() is >1.9f and <2.3f,"Missing tangent draws orbit inward");
                    else Need((flat-Vector3.Right*(side*radius)).Length()<.03f,"Original endpoint");
                }
                if(dry)
                {
                    Need(!Flying && AirSpent && flightLockout==exitAt && time<exitAt &&
                        body.Position.Y<begin.Y-.35f && body.Velocity.Y<0 && !hud.FlightFuel.Flying,
                        "No free hover on depletion");
                    Press(Key.F);Need(!Flying,"Still locked out");
                    for(int t=0;t<20&&!body.IsOnFloor();t++)await Tick();
                    Need(body.IsOnFloor() && !Flying && !AirSpent,"Ordinary court landing");
                }
                else Need(Flying && Near(energy,sp-15-14*dt*10) && Near(body.Position.Y,begin.Y),
                    "Funded comparator keeps normal drain");
                if(barrier!=null){barrier.QueueFree();await Frames(2);}
                return first.Length();
            }

            float reference=await Orbit(1,20);
            Need(reference>.85f && reference<1.05f,"Funded first arc");
            GD.Print("COMBAT-31 funded orbit clear");
            foreach(int side in new[]{1,-1})
            {
                float initial=await Orbit(side,15);
                Need(Near(initial,enabled?reference:0),"Exact fuel comparator");
            }
            GD.Print(enabled?"COMBAT-31 both exact clear":"COMBAT-31 both exact hit");
            float small=await Orbit(1,15.05f);
            Need(Near(small,enabled?reference:0),"Fractional drain comparator");
            GD.Print(enabled?"COMBAT-31 fractional clear":"COMBAT-31 fractional hit");
            await Orbit(1,15,true);
            GD.Print("COMBAT-31 wall blocks orbit hit");

            await Setup(14);
            var before=body.Position;
            Press(Key.Shift);
            Need(dodge<=0 && dash<=0 && !trackStep && Near(energy,14),"Rejected Shift no step");
            await Tick();
            Need(Flying && Near(energy,14-dt*10) && body.Position.DistanceTo(before)<.01f,
                "Rejected step neither moved nor refunded");
            GD.Print("COMBAT-31 insufficient no dodge");

            await Setup(8);
            before=body.Position;
            Need(hud.SkillIds[8]==5 && energy==8,"Bound Skip Step and budget");
            Press(Key.Key9);
            Need(!trackStep && footwork.Orbiting && Near(dodge,.19f) && Near(recovery,.28f) &&
                Near(extraCooldowns[5],5) && energy==0,"Technique-owned motion");
            await Tick();
            Need(!Flying && Near(flightLockout,time+.25f) && body.Position.DistanceTo(before)<.01f,
                "Skip Step keeps its existing exit");
            GD.Print("COMBAT-31 Skip Step excluded");

            await Setup(15);
            before=body.Position;
            Hold(Key.Space,true);await Frames(2);Press(Key.Shift);Hold(Key.Space,false);
            Need(verticalStep==1 && trackStep && energy==0,"Manual rise accepted");
            await Tick();
            var interval=footwork.ProgressInterval(dodge,dt);
            Need(!Flying && Flat(body.Position-before).Length()<.01f &&
                Near(body.Position.Y-before.Y,5*(interval.To-interval.From)),"Vertical step still owns Y");
            GD.Print("COMBAT-31 vertical retained");

            await Setup(15);
            before=body.Position;
            Hold(Key.W,true);await Frames(2);Press(Key.Shift);Hold(Key.W,false);
            Need(HeightStep && !Pursuing && verticalStep==0 && energy==0,"Height approach accepted");
            var offset=pursuitOffset;
            await Tick();
            interval=footwork.ProgressInterval(dodge,dt);
            Need(!Flying && (body.Position-before-offset*(interval.To-interval.From)).Length()<.01f,
                "Existing elevated approach owns this tick");
            GD.Print("COMBAT-31 height approach retained");
            Need(round==9 && File.ReadAllBytes(seed).SequenceEqual(original),"Scenario count or original seed");
            code=0;
        }
        catch(Exception error){code=1;GD.PushError(error.ToString());}
        finally
        {
            try
            {
                if(ready)
                {
                    foreach(var key in new[]{Key.Shift,Key.A,Key.D,Key.W,Key.S,Key.Space})Hold(key,false);
                    ClearSetup();EndRegalia();
                }
                if(code==0)GD.Print("COMBAT-31 COMPLETE");
            }
            catch(Exception error){code=1;GD.PushError(error.ToString());}
            finally { GetTree().Quit(code); }
        }
    }
}

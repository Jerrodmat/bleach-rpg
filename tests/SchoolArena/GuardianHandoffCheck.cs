using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Adventure;

// Private QA stage only. Use the shipped input handler and full simulation loop.
public partial class GuardianHandoffCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckGuardianHandoff();}).CallDeferred();
    }
    public override void _PhysicsProcess(double delta) {}
    public override void _UnhandledInput(InputEvent e) {}
    internal void AdvanceController(double dt)=>base._PhysicsProcess(dt);
    internal void Pointer(InputEvent e){Input.ParseInputEvent(e);base._UnhandledInput(e);}
    internal void Edge(Key key,bool down)
    {
        using var e=new InputEventKey { Keycode=key,PhysicalKeycode=key,Pressed=down };
        Input.ParseInputEvent(e);
        base._UnhandledInput(e);
    }
}

public partial class Expedition
{
    protected async Task CheckGuardianHandoff()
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
            ((GuardianHandoffCheck)this).Edge(key,true);
            ((GuardianHandoffCheck)this).Edge(key,false);
        }
        void Hold(Key key,bool down)=>((GuardianHandoffCheck)this).Edge(key,down);
        try
        {
            string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-handoff-test"));
            string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            if(DisplayServer.GetName()!="headless" ||
                !data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
                throw new InvalidOperationException("Fresh isolated guardian-handoff-test profile required");
            string seed=Path.Combine(data,"guardian-handoff.json");
            byte[] original=JsonSerializer.SerializeToUtf8Bytes(new {
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,
                Realm=0,Cleared=0,Examined=new[]{true,false,false},Progress=new[]{4,0,0}
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))
                output.Write(original);
            j=Journey.Load(seed);
            Need(j.Awakened && j.Route==1 && j.Level==8 && j.Training==3 && j.Realm==0 &&
                j.BossReady && j.Power==30 && j.OriginComplete && !j.OpeningActive,"Rejected hunt seed");
            j.StartTestRun();
            Need(j.IsTestRun && j.Unlocked(1) && j.PatrolIdentity.Side==Banner.None,"Neutral solo test");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D { Shape=new CapsuleShape3D { Radius=.34f,Height=1.86f },
                Position=Vector3.Up*.93f });
            hud.Cooldowns=cooldown;
            wardrobe=Wardrobe.Starter(1);
            Build();SetupNetwork();EquipStyle(1);
            const float dt=1f/60;
            var scene=(GuardianHandoffCheck)this;
            async Task Tick(int count=1)
            {
                for(int n=0;n<count;n++)
                {
                    float stamp=time;
                    await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                    scene.AdvanceController(dt);
                    Need(Near(time-stamp,dt),"Clock paused");
                }
            }
            async Task Flush()
            {
                for(int n=0;n<2;n++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            }
            ready=true;
            await Flush();await Flush();
            bool enabled=OS.GetCmdlineUserArgs().Contains("--guardian-handoff");
            var boss=Guardian??throw new InvalidOperationException("Missing Tollkeeper");
            var sentry=foes.Single(f=>f.WorldId==3);
            Need(boss.WorldId==7 && boss.Home==new Vector3(0,0,-24) && sentry.Home==new Vector3(0,0,-15) &&
                foes.IndexOf(sentry)<foes.IndexOf(boss) && Engine.PhysicsTicksPerSecond==60 &&
                hud.SkillIds[0]==1 && Form==1 && !Released && body.Position==new Vector3(0,0,8) &&
                Near(DetectionRadius(sentry),9) && Near(DetectionRadius(boss),16),"Stock north hunt geometry");
            void Live()
            {
                Need(focus==sentry && FieldCastActor(sentry) && Near(sentry.CastUntil-time,1.55f) &&
                    Near(sentry.NextCast-time,9) && OrdinaryCommittedCastThreat(sentry) &&
                    boss.Mind.Turns==0 && !Engaged(boss) && sentry.A.Tag.Text.Contains("Bala") &&
                    FieldCastCoreReady(sentry,1) && hud.CombatHint.Contains("intercept"),"Genuine pre-arrow cast");
            }
            void Committed(float next)
            {
                Need(Engaged(boss) && focus==sentry && boss.Mind.Turns==1 && boss.Warning!=null &&
                    boss.AttackPlan.Move==GuardianMove.Arrow && Near(boss.Windup,.94f) &&
                    GuardianThreat(boss,body.Position) && hud.GuardianEncounter && hud.GuardianHint.Contains("Sidestep") &&
                    sentry.A.Pos.DistanceSquaredTo(boss.A.Pos)<16*16 && !OrdinaryCommittedCastThreat(sentry),
                    "First arrow must own the lane");
                Need(boss.Warning?.Mesh is PlaneMesh lane && Near(lane.Size.X,2.3f) && Near(lane.Size.Y,20) &&
                    Flat(boss.Warning.Position-boss.Mark).Length()<.002f,"Real committed lane");
                Need(enabled?sentry.CastUntil==0 && sentry.A.Tag.Text==FoeName(sentry):sentry.CastUntil>time,
                    "Wrong cast handoff");
                // CombatHint is backing state. Guardian direction masks its draw.
                Need(Near(sentry.NextCast,next) && sentry.Delay<=0 && sentry.A.Tag.Text.Contains("Bala")==!enabled &&
                    FieldCastCoreReady(sentry,1)==!enabled && hud.CombatHint.Contains("intercept")==!enabled &&
                    FindClash().Target==sentry && FindClash().Beam,"Cast text, ordinary shot, challenge and budget");
            }
            async Task Walk(Key key,int ticks)
            {
                Hold(key,true);await Flush();await Tick(ticks);Hold(key,false);await Flush();
            }
            // Full field, initial roster, no actor placement or timers supplied.
            await Walk(Key.W,138);await Tick(9);
            Need(body.Position.Z is >-7.1f and <-6.1f && ClearTownPath(body.Position,sentry.A.Pos) &&
                ClearTownPath(body.Position,boss.A.Pos),"Walk north to first contact");
            Press(Key.Tab);await Tick();Live();
            float reserved=sentry.NextCast;
            Hold(Key.W,true);await Flush();
            for(int i=0;i<28 && boss.Windup<=0;i++)await Tick();
            Hold(Key.W,false);await Flush();
            Committed(reserved);
            Need(body.Position.Z<-7.9f && body.Position.Z>-8.5f,"Natural detection threshold");
            Shot(false,!enabled,reserved);
            GD.Print("COMBAT-47 north walk genuine intercept then arrow and paid slot 1");
            int rounds=0;
            async Task Station(float z)
            {
                // Recreate the same build between trials. Fees and landed
                // contacts must not accumulate rank bonuses across controls.
                j=Journey.Load(seed);
                Need(j.BossReady && j.Realm==0 && j.Awakened && j.Route==1 && j.Power==30 &&
                    j.Unlocked(1) && j.OriginComplete && !j.OpeningActive,"Invalid replay");
                j.StartTestRun();
                Close();ResetFlow();ResetReiatsu();
                time=16*(++rounds+1);guard=false;life=MaxLife;energy=100;
                ward=dodge=dash=recovery=evadeUntil=clashReady=0;
                Array.Clear(cooldown);
                foreach(var f in new[]{sentry,boss})
                {
                    ClearWarning(f);f.ClearArt();f.Recover();f.A.CancelStrike();
                    f.Hp=f.Max;f.Delay=f.NextCast=0;
                    f.A.Pos=f.Home;f.A.Root.Show();f.A.Tag.Show();f.A.Root.ResetPhysicsInterpolation();
                }
                yaw=0;body.Position=new Vector3(0,0,z);body.Velocity=Vector3.Zero;
                body.ResetPhysicsInterpolation();world.Stream(body.Position,Vector3.Zero);
                await Flush();body.Velocity=Vector3.Down*2;body.MoveAndSlide();body.Velocity=Vector3.Zero;
                Need(body.IsOnFloor() && Near(body.Position.Z,z) && sentry.Hp==72 && boss.Hp==380 &&
                    j.IsTestRun && !Released && !Friendly(sentry) && Near(FieldAtPlayer().Incoming,1),
                    "Ground, health and neutral identity");
                Press(Key.Tab);Need(focus==sentry,"Tab must select north patrol");
                await Tick();
                if(z>=-8)Live();
                else Committed(time+9);
            }
            void Shot(bool elective,bool contest,float prior=0)
            {
                var compare=ContestAgainst(sentry,1);
                Need(compare.FirstWins && compare.FirstPower==330 && compare.SecondPower==210 &&
                    Near(energy,100) && cooldown[0]==0 && sentry.Hp==72 && clash==null,"Paid baseline");
                float tell=boss.Windup;
                Press(elective?Key.X:Key.Key1);
                Need(Near(energy,elective?85:90) && Near(cooldown[0],2) &&
                    Near(recovery,contest?.32f:.18f) && (clashReady>time)==contest && clash==null &&
                    Near(sentry.NextCast,contest?time+8:prior>0?prior:time+9) && sentry.CastUntil==0 &&
                    sentry.Hp==(contest?50:12) && boss.Hp==380 && Near(boss.Windup,tell) &&
                    focus==sentry && Near(life,MaxLife),"Fee, contest, contact, reservation and lock");
            }
            await Station(-9);
            Shot(false,!enabled);
            GD.Print(enabled?"COMBAT-47 on arrow paid shot 10 SP 60 damage lock retained":"COMBAT-47 off stale intercept 10 SP 22 damage lock retained");
            await Station(-9);
            Shot(true,true);
            GD.Print("COMBAT-47 X remains elective 15 SP 22 damage");
            await Station(-8);
            Shot(false,true);
            GD.Print("COMBAT-47 detection edge legitimate intercept 10 SP 22 damage");
            await Station(-7.5f);
            Press(Key.Tab);
            Need(focus==null && OrdinaryCommittedCastThreat(sentry),"Unlock keeps real danger");
            for(int i=0;i<96 && sentry.CastUntil>0;i++)await Tick();
            Need(sentry.CastUntil==0 && Near(life,MaxLife-13) && Near(sentry.Delay,1.3f) &&
                boss.Mind.Turns==0 && Near(energy,100),"Unopposed Bala resolves");
            GD.Print("COMBAT-47 unlocked genuine Bala lands 13 outside guardian");
            await Station(-9);
            reserved=sentry.NextCast;
            await Tick();
            Need(sentry.CastUntil==0 && Near(sentry.NextCast,reserved) && Near(sentry.Delay,.8f-dt) &&
                Near(boss.Windup,.94f-dt) && !hud.CombatHint.Contains("intercept"),"Next-tick retreat parity");
            await Tick(55);
            Need(boss.Windup>0 && Near(life,MaxLife) && sentry.CastUntil==0,"No early impact");
            await Tick();
            Need(boss.Warning==null && boss.OpenUntil==0 && Near(life,MaxLife-22),"Stand in arrow");
            await Tick(39);
            Need(Near(life,MaxLife-22) && sentry.CastUntil==0 && boss.Mind.Turns==1,"No residual Bala");
            GD.Print("COMBAT-47 stationary frame 57 arrow alone 22 damage");
            foreach(int side in new[]{-1,1})
            {
                await Station(-9);
                Press(Key.Tab);Need(focus==null,"Unlock");
                var aim=boss.Mark;
                await Walk(side<0?Key.A:Key.D,22);
                Need(side*body.Position.X>1.15f && boss.Mark==aim && boss.Warning!=null &&
                    !GuardianThreat(boss,body.Position) && GuardianHint().Contains("Safe"),"Walk off fixed lane");
                await Tick(34);
                Need(boss.Windup>0 && boss.Mark==aim && boss.OpenUntil==0,"No early opening");
                await Tick();
                Need(boss.Warning==null && Near(boss.OpenUntil-time,1.05f) && Near(boss.Delay,1.65f) &&
                    Near(life,MaxLife) && Near(energy,100) && dodge<=0 && !guard &&
                    sentry.CastUntil==0 && sentry.A.Pos.Z>sentry.Home.Z+2.4f &&
                    sentry.A.Pos.DistanceTo(body.Position)>3.5f,"Safe exit and real patrol retreat");
                using(var turn=new InputEventMouseMotion { Relative=new Vector2((yaw+side*.65f)/.003f,0) })
                    scene.Pointer(turn);
                Press(Key.Tab);Need(focus==boss,"Reacquire boss past retreating patrol");
                Press(Key.Key1);
                Need(Near(energy,90) && Near(cooldown[0],2) && Near(recovery,.18f) &&
                    boss.Hp==308 && sentry.Hp==72 && clashReady<=time && focus==boss,
                    "Paid exposed guardian only");
            }
            GD.Print("COMBAT-47 A D walk clear retarget 10 SP exposed 72 each");
            Need(rounds==7 && File.ReadAllBytes(seed).SequenceEqual(original),"All trials and seed");
            code=0;
        }
        catch(Exception error){code=1;GD.PushError(error.ToString());}
        finally
        {
            try
            {
                if(ready)
                {
                    Hold(Key.W,false);Hold(Key.X,false);Hold(Key.A,false);Hold(Key.D,false);Hold(Key.Tab,false);Hold(Key.Key1,false);
                    ClearSetup();EndRegalia();
                }
                if(code==0)GD.Print("COMBAT-47 COMPLETE");
            }
            catch(Exception error){code=1;GD.PushError(error.ToString());}
            finally { GetTree().Quit(code); }
        }
    }
}

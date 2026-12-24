using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Adventure;

// Private QA stage only. Use the shipped input handler and full simulation loop.
public partial class FreightRelayCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckFreightRelay();}).CallDeferred();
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
    protected async Task CheckFreightRelay()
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
            ((FreightRelayCheck)this).Edge(key,true);
            ((FreightRelayCheck)this).Edge(key,false);
        }
        void Hold(Key key,bool down)=>((FreightRelayCheck)this).Edge(key,down);
        try
        {
            string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/freight-relay-test"));
            string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            if(DisplayServer.GetName()!="headless" ||
                !data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
                throw new InvalidOperationException("Fresh isolated freight-relay-test profile required");
            string seed=Path.Combine(data,"freight-relay.json");
            byte[] original=JsonSerializer.SerializeToUtf8Bytes(new {
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,
                Realm=0,Cleared=0,Examined=new[]{true,false,false},Progress=new[]{1,0,0}
            });
            using(var output=new FileStream(seed,FileMode.CreateNew,System.IO.FileAccess.Write))
                output.Write(original);
            j=Journey.Load(seed);
            Need(j.Awakened && j.Route==1 && j.Level==8 && j.Training==3 && j.Realm==0 &&
                !j.BossReady && j.Kills==1 && j.Power==30 && j.OriginComplete && !j.OpeningActive,"Rejected freight seed");
            j.StartTestRun();
            Need(j.IsTestRun && j.Unlocked(1) && j.PatrolIdentity.Side==Banner.None,"Neutral solo test");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D { Shape=new CapsuleShape3D { Radius=.34f,Height=1.86f },
                Position=Vector3.Up*.93f });
            hud.Cooldowns=cooldown;
            wardrobe=Wardrobe.Starter(1);
            Build();SetupNetwork();EquipStyle(1);
            const float dt=1f/60;
            var scene=(FreightRelayCheck)this;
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
            bool enabled=OS.GetCmdlineUserArgs().Contains("--freight-relay");
            var center=Center(District.Danger);
            Need(Engine.PhysicsTicksPerSecond==60 && hud.SkillIds[0]==1 && Form==1 && !Released &&
                center==new Vector3(348,0,-36) && Near(District.Danger.Radius,12) &&
                hunter.Home==center+new Vector3(-4,0,-1) && flanker.Home==center+new Vector3(4,0,1) &&
                hunter.WorldId==14 && flanker.WorldId==15 && foes.IndexOf(hunter)<foes.IndexOf(flanker),
                "Actual East freight yard and guard roster");
            int rounds=0;
            void Turn(float angle)
            {
                Need(focus==null,"Turn with free camera");
                using var motion=new InputEventMouseMotion { Relative=new Vector2((yaw-angle)/.003f,0) };
                scene.Pointer(motion);
                Need(Near(yaw,angle),"Camera input");
            }
            void Select(Foe who)
            {
                if(focus!=null)Press(Key.Tab);
                // Point just beyond the selected guard. Aiming straight at
                // the farther one still admits its nearer partner to the cone.
                var d=Flat(who.A.Pos-body.Position);
                var other=who==hunter?flanker:hunter;
                float angle=Facing(d);
                float across=Facing(Flat(other.A.Pos-body.Position));
                Turn(angle+(angle>across?.80f:-.80f));
                Need(d.Normalized().Dot(Forward)>.55f &&
                    Flat(other.A.Pos-body.Position).Normalized().Dot(Forward)<.55f &&
                    d.Length() is >=5 and <=18 && ClearTownPath(body.Position,who.A.Pos),"Distinct legal aim");
                Press(Key.Tab);Need(focus==who,"Real Tab lock");
            }
            async Task Walk(Key key,int ticks)
            {
                Hold(key,true);await Flush();await Tick(ticks);Hold(key,false);await Flush();await Tick(7);
            }
            async Task Enter()
            {
                j=Journey.Load(seed);
                Need(j.Awakened && j.Route==1 && j.Realm==0 && j.OriginComplete && !j.OpeningActive &&
                    j.Unlocked(1) && j.Power==30 && !j.HasDeed(0) && j.Kills==1,"Valid replay");
                j.StartTestRun();
                Close();ResetFlow();ResetTraversal();ResetReiatsu();
                time=32*(++rounds);guard=false;life=MaxLife;energy=100;
                ward=dodge=dash=recovery=evadeUntil=clashReady=0;
                Array.Clear(cooldown);
                foreach(var f in new[]{hunter,flanker})
                {
                    ClearWarning(f);f.ClearArt();f.Recover();f.A.CancelStrike();
                    f.Hp=f.Max;f.Delay=f.NextCast=0;
                    f.A.Pos=f.Home;f.A.Root.Show();f.A.Tag.Show();f.A.Root.ResetPhysicsInterpolation();
                    Need(f.FieldGuard && f.Hp==72 && !FieldCastActor(f) && !MawPairReserved(f),"Stock guard identity");
                }
                var start=center+Vector3.Back*13;
                yaw=0;world.Stream(start,Vector3.Zero);
                body.Position=start+Vector3.Up*.22f;body.Velocity=Vector3.Zero;
                body.ResetPhysicsInterpolation();await Flush();await Tick(12);
                Need(j.IsTestRun && !InDanger(body.Position) && body.IsOnFloor() &&
                    !Engaged(hunter) && !Engaged(flanker),"Grounded outside field");
                Press(Key.Tab);Need(focus==null,"No lock from safe ground");
                await Walk(Key.W,16);
                Need(body.IsOnFloor() && InDanger(body.Position) && Engaged(hunter) && Engaged(flanker) &&
                    Near(FieldAtPlayer().Regen,.4f) && !Calm && !HasFieldActivity &&
                    body.Position.Z-center.Z is >11 and <11.8f && !Released && !InFlight,"Real entry into static");
            }
            void Fresh(Foe f)
            {
                Need(focus==f && Near(f.CastUntil-time,1.55f) && Near(f.NextCast-time,9) &&
                    f.Windup==0 && f.HadoWarning==null && f.A.Tag.Text.Contains("Bala") &&
                    hud.CombatHint.Contains("intercept") && IncomingDamage(f)==13,"Fresh tracking Bala");
            }
            async Task Swap(Foe first,Foe second)
            {
                await Enter();
                Select(first);await Tick();Fresh(first);
                float until=first.CastUntil,next=first.NextCast;
                await Tick(5);
                var before=second.A.Pos;
                Select(second);await Tick();
                Need(first.CastUntil==until && first.NextCast==next && first.A.Tag.Text.Contains("Bala") &&
                    focus==second && first.A.Pos.DistanceTo(body.Position)<18 &&
                    ClearTownPath(first.A.Pos,body.Position),"Switch cannot cancel or shorten owner");
                if(enabled)
                {
                    Need(second.CastUntil==0 && second.NextCast==0 && second.Delay<=0 &&
                        second.Windup==0 && !second.A.Tag.Text.Contains("Bala") &&
                        !hud.CombatHint.Contains("intercept") && second.A.Pos.DistanceTo(before)>.035f &&
                        second.A.Pos.DistanceTo(before)<.065f,"Only the start deferred, normal pursuit continues");
                }
                else Fresh(second);
            }
            async Task Resolve(Foe first,Foe second)
            {
                await Swap(first,second);
                float until=first.CastUntil,firstNext=first.NextCast,swapped=time;
                for(int n=0;n<96 && first.CastUntil>0;n++)
                {
                    Need(Near(life,MaxLife) && first.CastUntil==until && focus==second &&
                        (enabled?second.CastUntil==0 && second.NextCast==0:second.CastUntil>time),
                        "No early payment or overlap change");
                    await Tick();
                }
                Need(first.CastUntil==0 && firstNext==first.NextCast && Near(first.Delay,1.3f) &&
                    Near(life,MaxLife-13) && time>=until && time-until<.018f &&
                    second.CastUntil>time,"First hit and immediate lawful second commitment");
                if(enabled)Fresh(second);
                else Need(Near(second.NextCast,swapped+9) && second.CastUntil-time is >.07f and <.11f,
                    "Original tracking shots only six ticks apart");
                float handoff=time,secondNext=second.NextCast;
                for(int n=0;n<96 && second.CastUntil>0;n++)
                {
                    Need(Near(life,MaxLife-13) && first.CastUntil==0 && first.Windup==0,"No hidden third hit");
                    await Tick();
                }
                Need(second.CastUntil==0 && Near(second.Delay,1.3f) && Near(life,MaxLife-26) &&
                    first.NextCast==firstNext && second.NextCast==secondNext && Near(energy,100) &&
                    (enabled?time-handoff is >=1.549f and <1.57f:time-handoff is >.07f and <.13f),
                    "Both shots resolve once at original cost and damage");
            }
            await Resolve(hunter,flanker);
            GD.Print(enabled?"COMBAT-48 on Wire Eater then full Rail Hound tell 13 plus 13":"COMBAT-48 off Wire Eater overlaps Rail Hound 13 plus 13");
            await Resolve(flanker,hunter);
            GD.Print(enabled?"COMBAT-48 on reverse update order releases on expiry":"COMBAT-48 off reverse update order overlaps");
            await Swap(hunter,flanker);
            float ownerClock=hunter.NextCast,otherClock=flanker.NextCast;
            Select(hunter);
            Need(ContestAgainst(hunter,1).FirstWins && Near(energy,100),"Real slot 1 opportunity");
            Press(Key.Key1);
            Need(hunter.Hp==50 && flanker.Hp==72 && hunter.CastUntil==0 && Near(hunter.NextCast-time,8) &&
                hunter.NextCast<ownerClock && flanker.NextCast==otherClock && (flanker.CastUntil>time)==!enabled &&
                Near(energy,90) && Near(cooldown[0],2) && Near(recovery,.32f) && clashReady>time &&
                Near(life,MaxLife),"Paid contest breaks only its actual target");
            Press(Key.Tab);await Tick();
            Need(focus==null && Near(energy,90+11*.4f*dt) && Near(cooldown[0],2-dt),"Actual Static regeneration");
            await Tick(94);
            Need(Near(life,MaxLife-(enabled?0:13)) && hunter.CastUntil==0 && flanker.CastUntil==0 &&
                flanker.NextCast==otherClock && hunter.Hp==50 && flanker.Hp==72,"No banked shot after loss of lock");
            GD.Print(enabled?"COMBAT-48 on paid interrupt 10 SP no orphan or banked shot":"COMBAT-48 off paid interrupt 10 SP other committed Bala lands");
            await Swap(flanker,hunter);
            float leadNext=flanker.NextCast,followNext=hunter.NextCast;
            Press(Key.Tab);Turn(0);await Walk(Key.S,16);
            Need(!InDanger(body.Position) && !Engaged(hunter) && !Engaged(flanker) &&
                hunter.CastUntil==0 && flanker.CastUntil==0 && hunter.NextCast==followNext &&
                flanker.NextCast==leadNext && Near(life,MaxLife) && Near(FieldAtPlayer().Regen,1),
                "Existing field exit cancels active warnings and preserves reservations");
            Press(Key.Tab);Need(focus==null,"Outside lock rejection");
            await Walk(Key.W,16);
            Need(InDanger(body.Position) && Near(life,MaxLife),"Walk back inside safely");
            Select(hunter);await Tick();
            if(enabled)Fresh(hunter);
            else Need(hunter.CastUntil==0 && hunter.NextCast==followNext && followNext>time,"Actual spent cooldown");
            Need(flanker.NextCast==leadNext && flanker.CastUntil==0,"Original leader still cooling");
            GD.Print(enabled?"COMBAT-48 on exit reentry unspent guard immediately eligible":"COMBAT-48 off exit reentry both real cooldowns retained");
            // No lock swap while the first shot lives. A later lock must
            // always be honored even while its partner is recovering.
            await Enter();
            Select(flanker);await Tick();Fresh(flanker);
            Press(Key.Tab);
            for(int n=0;n<96 && flanker.CastUntil>0;n++)await Tick();
            Need(focus==null && flanker.CastUntil==0 && Near(flanker.Delay,1.3f) &&
                Near(life,MaxLife-13) && hunter.CastUntil==0 && hunter.NextCast==0,
                "Unfocused cast resolves alone");
            Select(hunter);await Tick();Fresh(hunter);
            Need(flanker.Delay>0 && flanker.NextCast>time && Near(life,MaxLife-13),"No reservation in recovery");
            GD.Print("COMBAT-48 both modes unlocked owner lands and later lock starts normally");
            Need(rounds==5 && j.Kills==1 && File.ReadAllBytes(seed).SequenceEqual(original),"All trials and seed");
            code=0;
        }
        catch(Exception error){code=1;GD.PushError(error.ToString());}
        finally
        {
            try
            {
                if(ready)
                {
                    Hold(Key.W,false);Hold(Key.S,false);Hold(Key.Tab,false);Hold(Key.Key1,false);
                    ClearSetup();EndRegalia();
                }
                if(code==0)GD.Print("COMBAT-48 COMPLETE");
            }
            catch(Exception error){code=1;GD.PushError(error.ToString());}
            finally { GetTree().Quit(code); }
        }
    }
}

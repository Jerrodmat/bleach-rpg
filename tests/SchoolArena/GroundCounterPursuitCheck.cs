using Godot;
using System.IO;

namespace Adventure;

public partial class GroundCounterPursuitCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ground-counter-pursuit-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated ground counter pursuit test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckGroundCounterPursuit();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckGroundCounterPursuit()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<5;sample++)
            {
                bool qualified=sample==0,untrained=sample==1,beyond=sample==2,early=sample==3,safe=sample==4;
                stage=qualified?"trained true precision":untrained?"untrained":beyond?"outside trained range":early?"early dodge":"already safe";
                string seed=ProjectSettings.GlobalizePath("user://ground-counter-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0}
                }));
                j=Journey.Load(seed);
                Need(j.BossReady&&j.Awakened,"actual Tollkeeper-ready checkpoint");
                if(!untrained)Need(j.EquipMovement(new MovementBuild(0,0,1,0))&&j.Movement.Footwork==1,
                    "actual first legal Footwork investment");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("Tollkeeper missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(0,true,true),"actual full native bow guardian");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                // One initial placement on a clear road beyond actual melee
                // riposte range. The real step and body physics do the rest.
                body.Position=boss.Home+Vector3.Back*(beyond?10.4f:8.65f);
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();yaw=Facing(boss.A.Pos-body.Position);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,boss.A.Pos),"actual clear grounded bow lane");
                async Task Tick(Vector3 ordinaryMotion=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var motion=dodge>0?StepVelocity(dt,MovementInput()):ordinaryMotion;
                    motion=Approach(motion,dt);motion.Y=FlightSpeed(dt);
                    if(dodge>0)motion=PursuitVelocity(dt,motion);
                    var before=body.Position;
                    MoveExchange(dt,ref motion);body.Velocity=motion;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);
                    Contact();if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int k=0;k<max&&!done();k++)await Tick();
                    Need(done(),why+" pos="+body.Position+" boss="+boss.A.Pos+" dodge="+dodge+" dash="+dash);
                }
                await Until(()=>boss.Windup>0,80,"actual first guardian commitment");
                Need(boss.AttackPlan.Move==GuardianMove.Arrow&&boss.Warning!=null&&boss.Windup>.9f&&
                    GuardianThreat(boss,body.Position),"actual full locked Arrow lane");
                if(safe)
                {
                    var point=body.Position+boss.StrikeAxis.Cross(Vector3.Up)*2.25f;
                    for(int k=0;k<60&&Flat(point-body.Position).Length()>.08f;k++)
                        await Tick(Flat(point-body.Position).Normalized()*6.4f);
                    Need(!GuardianThreat(boss,body.Position)&&boss.Windup>0,"actual physical exit before late dodge");
                }
                if(!early)
                    await Until(()=>boss.Windup<=.13f,110,"native final dodge window");
                else Need(boss.Windup>Footwork.Duration+.1f,"actual too-early dodge");
                float hp=life;
                Dodge();
                Need(dodge>0,"actual paid initial native step");
                if(early||safe)
                {
                    Need(counterTarget==null&&flow.CounterUntil<=time&&!CanPursue,"no real precision or pursuit from early/safe step");
                    await Until(()=>dodge<=0,40,"actual nonqualifying step completes");
                    GD.Print($"GROUND COUNTER {stage} no pursuit");
                    continue;
                }
                Need(counterTarget==boss&&precision=="Perfect dodge"&&flow.CounterUntil>time&&
                    perfectUntil==flow.CounterUntil,"actual same-source precision dodge");
                float earned=perfectUntil;
                bool grant=qualified&&!baseline;
                Need(CanPursue==grant&&(pursuitTarget==boss)==grant,
                    "only genuine trained reachable solo lane grants re-entry");
                if(grant)Need(Mathf.Abs(pursuitUntil-(earned-Footwork.Duration))<.002f&&
                    dash<=Footwork.Duration+.002f,"exact existing trained pursuit window and dash refresh");
                await Until(()=>dodge<=0&&boss.Windup<=0,60,"actual native initial side step and Arrow resolve");
                Need(life==hp,"real original Arrow avoided");
                float afterGap=body.Position.DistanceTo(boss.A.Pos);
                Need(afterGap>AttackBeat.Counter(Form).Range&&
                    (!qualified||afterGap<=AerialProgress.PursuitRange(j.Movement.Footwork)),
                    "actual after-step counter gap "+afterGap);
                if(!qualified)
                {
                    Need(!CanPursue&&pursuitTarget==null&&dash>0,"actual untrained/outside reach did not refresh");
                    GD.Print($"GROUND COUNTER {stage} distance={afterGap:F2} no grant");
                    continue;
                }
                float open=boss.OpenUntil;int beforeHp=boss.Hp;
                float counterClock=flow.CounterUntil;
                OfferClash();
                if(!baseline)Need(hud.CombatHint.Contains("W + Shift")&&hud.CombatHint.Contains("LMB"),
                    "actual earned re-entry hint not hidden behind idle beam offer");
                // Same direct LMB input in both modes: old action spends
                // the counter on no target, new only valid re-entry keeps it.
                InputStrike(0);
                Need(pending==null&&boss.Hp==beforeHp,"actual melee reach unchanged, no remote hit");
                if(baseline)Need(flow.CounterUntil==0&&flow.Countering,"legacy direct input consumes real counter into empty space");
                else Need(flow.CounterUntil==counterClock&&!flow.Attacking&&perfectUntil==earned,
                    "new direct out-of-range attempt preserves real short timer (no new lease)");

                using var down=new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.W,Pressed=true};
                Input.ParseInputEvent(down);await Frames(1);
                Need(MovementInput()==System.Numerics.Vector2.UnitY,"actual held W input");
                float spirit=energy;int price=StepCost;
                Dodge();
                using var up=new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.W,Pressed=false};
                Input.ParseInputEvent(up);
                if(baseline)
                {
                    Need(dodge<=0&&dash>0&&energy==spirit&&!Pursuing&&boss.Hp==beforeHp,
                        "legacy immediate actual W+Shift rejected by ordinary dash");
                    GD.Print($"GROUND COUNTER BASELINE gap={afterGap:F2} dash={dash:F2} consumed={flow.CounterUntil==0}");
                    continue;
                }
                Need(Pursuing&&dodge>0&&pursuitTarget==null&&Mathf.Abs(energy-(spirit-price))<.02f&&
                    flow.CounterUntil==counterClock&&perfectUntil==earned,
                    "actual paid W+Shift uses existing trained range and no extra timer/reward");
                await Until(()=>dodge<=0,40,"actual trained native re-entry step");
                if(!body.IsOnFloor())await Tick();
                float rejoined=body.Position.DistanceTo(boss.A.Pos);
                Need(rejoined<AttackBeat.Counter(Form).Range&&rejoined>=1&&time<earned&&
                    boss.OpenUntil==open&&flow.CounterUntil==counterClock,"actual physical re-entry before old counter deadline");
                InputStrike(0);
                Need(pending?.Target==boss&&flow.Step==3&&flow.Countering,"real same-source LMB counter accepts at native range");
                await Until(()=>boss.Hp<beforeHp,60,"actual accepted counter contact");
                Need(life==hp&&boss.Hp>0&&boss.OpenUntil==open&&j.Cleared==0,
                    "actual only normal damage/old opportunity, no health gate bypass");
                GD.Print($"GROUND COUNTER PASS gap={afterGap:F2} rejoined={rejoined:F2} paid={price} actualDamage={beforeHp-boss.Hp}");
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("GROUND COUNTER PURSUIT COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

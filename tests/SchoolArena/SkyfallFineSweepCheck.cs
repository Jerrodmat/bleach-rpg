using Godot;
using System.IO;

namespace Adventure;

public partial class SkyfallFineSweepCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/skyfall-fine-sweep-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated legal Skyfall fine-sweep profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckSkyfallFineSweep();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSkyfallFineSweep()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        bool StrictSegment(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool At(float height)
            {
                using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                ray.HitFromInside=true;
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                return hit.Count==0;
            }
            return At(1f)&&At(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<2;sample++)
            {
                bool blocked=sample==1;
                stage=blocked?"actual legal Skyfall with thin apex obstacle":"actual legal unobstructed Skyfall";
                string seed=ProjectSettings.GlobalizePath("user://skyfall-fine-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==0,"actual Tollkeeper-ready checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual Tollkeeper missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(0,true,true),"actual full HP story guardian");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(boss.Home,boss.Home+a*2.4f)&&
                    ClearTownPath(boss.Home+a*2.4f,boss.Home+a*2.4f+a.Cross(Vector3.Up)*3.6f));
                Need(axis!=Vector3.Zero,"actual open guardian field");
                body.Position=boss.Home+axis*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                // One initial positioning. Everything after is the actual
                // ordinary two attacks, player movement and real AI decision.
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(boss.A.Pos,body.Position),"actual grounded approach");
                async Task Tick(Vector3 input=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    guard=holding&&energy>0&&dodge<=0;
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    var v=Approach(input.LimitLength(guard?3f:6.4f),dt);v.Y=FlightSpeed(dt);
                    var before=body.Position;body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" player="+body.Position+" boss="+boss.A.Pos+" turn="+boss.Mind.Turns+" wnd="+boss.Windup);
                }
                async Task NextClose(int priorTurns)
                {
                    for(int i=0;i<250&&boss.Windup<=0;i++)
                    {
                        var delta=Flat(boss.A.Pos-body.Position);
                        await Tick(delta.Length()>2.25f?delta.Normalized()*6.4f:Vector3.Zero);
                    }
                    Need(boss.Windup>0&&boss.Mind.Turns==priorTurns+1&&
                        body.Position.DistanceTo(boss.A.Pos)<3.5f&&InsideAttack(boss),
                        "actual next close guardian commitment");
                }
                await Until(()=>boss.Windup>0,80,"actual first ordinary Repulse");
                Need(boss.AttackPlan.Move==GuardianMove.Repulse&&InsideAttack(boss),"actual initial Repulse");
                await Until(()=>boss.Windup<=.065f,100,"genuine late guard window");
                float hp=life;
                GuardCancel();holding=guard=true;
                await Until(()=>boss.Windup<=0,120,"actual same-source parry");
                Need(life==hp&&counterTarget==boss&&precision=="Perfect parry","real ordinary timing defense");
                // Existing held guard priority consumes close-response
                // observation. Its real second attack is Rain.
                await NextClose(1);
                Need(boss.AttackPlan.Move==GuardianMove.Rain,"actual normal held-guard Rain priority");
                holding=guard=false;
                var rainMark=boss.Mark;var rainSide=boss.StrikeAxis.Cross(Vector3.Up);
                var destination=body.Position+rainSide*3.45f;
                Need(ClearTownPath(body.Position,destination),"real lateral Rain exit route");
                for(int i=0;i<90&&Flat(body.Position-destination).Length()>.06f&&boss.Windup>0;i++)
                    await Tick(Flat(destination-body.Position).Normalized()*6.4f);
                Need(!GuardianThreat(boss,body.Position)&&boss.Mark==rainMark&&boss.Windup>0,"actual grounded Rain exit");
                await Until(()=>boss.Windup<=0,130,"actual original Rain resolves");
                Need(life==hp,"no Rain damage on real exit");
                await NextClose(2);
                Need(boss.AttackPlan==GuardianAttack.For(GuardianMove.Skyfall)&&boss.Mind.Turns==3&&
                    boss.Warning!=null&&boss.Windup>1.03f&&GuardianThreat(boss,body.Position),
                    "actual legal third-turn Skyfall, no injected plan or altitude");
                float committed=time;hp=life;float incoming=FieldAtPlayer().Incoming;
                int beforeHp=boss.Hp;var mark=boss.Mark;var heading=boss.StrikeAxis;
                var warning=boss.Warning;
                var landing=boss.Aim-boss.StrikeAxis*Mathf.Min(1.5f,Flat(boss.Aim-boss.Takeoff).Length());
                StaticBody3D? wall=null;
                var from=boss.A.Pos;Vector3 predicted=from;
                float length=0;
                if(blocked)
                {
                    bool found=false;
                    for(int i=0;i<90&&boss.Windup>0;i++)
                    {
                        float current=1-boss.Windup/boss.Duration;
                        float t=1-Mathf.Max(0,boss.Windup-dt)/boss.Duration;
                        from=boss.A.Pos;
                        predicted=boss.Takeoff.Lerp(landing,Mathf.SmoothStep(.18f,1,t));
                        predicted.Y=AerialProgress.DiveHeight(boss.Takeoff.Y,boss.Aim.Y,t);
                        length=from.DistanceTo(predicted);
                        if(current>.33f&&t<.61f&&length is >.008f and <.09f&&Mathf.Abs(predicted.Y-from.Y)<.005f)
                        {found=true;break;}
                        await Tick();
                    }
                    Need(found&&boss.A.Pos.Y>4.5f&&StrictSegment(from,predicted)&&
                        boss.Warning==warning&&boss.Mark==mark&&boss.StrikeAxis==heading,
                        "actual legal positive sub-.1m apex segment, original path remains locked");
                    var travel=(predicted-from).Normalized();
                    float thickness=Mathf.Clamp(length*.3f,.004f,.02f);
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=from.Lerp(predicted,.5f)+Vector3.Up*.58f,Rotation=Vector3.Up*Facing(travel)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2.5f,1.6f,thickness)}});
                    worldActors.AddChild(wall);await Frames(3);
                    using(var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up,predicted+Vector3.Up,1,[body.GetRid()]))
                    {
                        ray.HitFromInside=true;
                        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                        Need(hit.Count>0&&hit["collider"].AsGodotObject()==wall&&!StrictSegment(from,predicted)&&
                            ClearFlightPath(from,predicted),"actual apex wall physically blocks precise old ignored segment");
                        GD.Print($"SKYFALL FINE real length={length:F4} wall={wall.Position} contact={hit["position"]}");
                    }
                    await Tick();
                    if(baseline)
                        Need(boss.A.Pos.DistanceTo(predicted)<.002f&&!StrictSegment(from,boss.A.Pos)&&boss.Windup>0,
                            "actual baseline traverses real apex wall due to short visibility bypass");
                    else
                    {
                        Need(boss.A.Pos.DistanceTo(from)<.001f&&boss.Warning==null&&boss.Windup<=0&&
                            Mathf.Abs(boss.Delay-.65f)<.01f&&life==hp&&boss.Hp==beforeHp&&
                            boss.OpenUntil<=time&&boss.ParriedUntil<=time,
                            "actual strict sweep cancels with existing .65s blocked dive, no hit or bonus");
                        GD.Print($"SKYFALL FINE candidate stopped={boss.A.Pos} duration={time-committed:F3} blocked=.65");
                        wall.QueueFree();await Frames(3);continue;
                    }
                }
                // Old/candidate unobstructed, or old tunneled wall: exact
                // original committed attack resolves at its original time.
                for(int i=0;i<100&&boss.Windup>0;i++)
                {
                    Need(boss.Mark==mark&&boss.StrikeAxis==heading&&boss.Warning==warning,
                        "actual fixed Skyfall landing mark, no retarget");
                    await Tick();
                }
                Need(boss.Warning==null&&boss.Windup<=0&&boss.A.Pos.DistanceTo(landing)<.04f&&
                    Mathf.Abs(time-committed-1.06f)<dt*2+.004f&&
                    Mathf.Abs(boss.Delay-1.15f)<.02f&&boss.Hp==beforeHp&&
                    Mathf.Abs(hp-life-boss.AttackPlan.Damage*incoming)<.08f,
                    "actual original clear Skyfall raw26, landing, 1.06s tell and 1.15s recovery");
                GD.Print($"SKYFALL FINE {stage} {(baseline?"baseline":"candidate")} loss={hp-life:F2} landing={boss.A.Pos}");
                if(wall!=null){wall.QueueFree();await Frames(3);}
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("SKYFALL FINE SWEEP COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

using Godot;
using System.IO;
using System.Reflection;

namespace Adventure;

public partial class TollCountercurrentCheck : Expedition
{
    public override void _Ready()
    {
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/toll-countercurrent-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Toll countercurrent test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckTollCountercurrent();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckTollCountercurrent()
    {
        const float dt=1f/60f;
        bool candidate=OS.GetCmdlineUserArgs().Contains("--toll-countercurrent");
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Reflection is observation only, permits same fixture on pristine baseline
        // (no optional fields) and candidate. Never assign an AI flag or mark.
        static string Beat(Foe f) => typeof(Foe).GetField("Countercurrent",BindingFlags.Public|BindingFlags.Instance)
            ?.GetValue(f)?.ToString() ?? "None";
        static void Hold(bool pressed)
        {
            using var button = new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=pressed};
            Input.ParseInputEvent(button);
        }
        string[] cases = ["cut left","cut right","sidestep only","side fall","stand","block","retreat",
            "guard priority","blocked leap","early","accepted hit","cover","jump","melee punish"];
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for (int sample=0; sample<cases.Length; sample++)
            {
                stage = cases[sample];
                bool early = stage == "early", hitCancel = stage == "accepted hit";
                bool lowLevel = hitCancel || stage == "melee punish";
                using(var releaseGuard=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false})Input.ParseInputEvent(releaseGuard);
                string seed=ProjectSettings.GlobalizePath("user://toll-countercurrent-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=lowLevel?8:100,Training=3,OriginStep=3,Pages=2,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0},Uses=new[]{5,5,5,5}
                }));
                byte[] saved=File.ReadAllBytes(seed);
                j=Journey.Load(seed);Need(j.Realm==0&&j.BossReady&&j.Level==(lowLevel?8:100),"actual authored Tollkeeper-ready rematch");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);var f=Guardian??throw new InvalidOperationException("actual Tollkeeper missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
                Need(f.Hp==f.Max&&f.Max==Balance.FoeHp(0,true,true),"actual authored full HP");
                var center=f.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+a*15)&&
                    ClearTownPath(center+a*2.7f,center+a*6.5f)&&
                    ClearTownPath(center+a*8,center+a*8+a.Cross(Vector3.Up)*5.0f));
                Need(axis!=Vector3.Zero,"actual clear radial and lateral route");
                // One navigation-only placement before the encounter. Every
                // subsequent safe route and chase uses real MoveAndSlide.
                body.Position=center+axis*(early?8f:5.3f);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+sample*90;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);Array.Clear(extraCooldowns);ResetFlow();focus=f;
                yaw=Facing(Flat(center-body.Position));
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"real floor/LOS");

                async Task Tick(Vector3 move=default)
                {
                    await Frames();time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=Input.IsMouseButtonPressed(MouseButton.Right)&&energy>0&&dodge<=0&&(!Participating||!exchange!.PlayerAttacks);
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);footwork.Tick(dt);
                    var v=Approach(move.LimitLength(guard ? 3f : 6.4f),dt);v.Y=FlightSpeed(dt);
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();if(f.Hp>0)TickFoe(f,dt);
                }
                async Task MoveTowardPoint(Vector3 destination,int max=100)
                {
                    Need(ClearTownPath(body.Position,destination),"clear actual route");
                    for(int i=0;i<max&&Flat(destination-body.Position).Length()>.085f;i++)
                    {
                        var delta=Flat(destination-body.Position);
                        await Tick(delta.Normalized()*Mathf.Min(6.4f,delta.Length()/dt));
                    }
                    Need(Flat(destination-body.Position).Length()<.15f&&body.IsOnFloor(),"real physical destination "+body.Position);
                }
                if(!early)
                {
                    // Same accepted full-HP gate-crossing Key4 art as the original
                    // TollBellAudioCheck; never set phase or scripted boss flags.
                    // Low-level cancellation control uses the same controlled gate+1 HP staging as
                    // the old Warden fixture, to ensure a later genuine player hit cannot one-shot.
                    if(lowLevel)f.Hp=SignatureProgress.Gate(f.Max)+1;
                    using(var input=new InputEventKey{Keycode=Key.Key4,Pressed=true})_UnhandledInput(input);
                    Need(f.Hp==SignatureProgress.Gate(f.Max)&&f.SignatureLocked&&f.SignatureBeat==0&&f.Sigil!=null,
                        "actual paid Key4 crosses exact health gate");
                    var pattern=Toll;float deadline=f.SignatureUntil;float signatureLife=life;
                    for(int beat=0;beat<3;beat++)
                    {
                        Need(f.SignatureLocked&&f.SignatureBeat==beat&&Mathf.Abs(f.SignatureUntil-deadline)<.004f,
                            "actual authored Bell phrase");
                        if(beat>0)
                        {
                            float wanted=beat==1?2.7f:pattern==TollPattern.Classic?3.3f:5.8f;
                            await MoveTowardPoint(center+axis*wanted,64);
                        }
                        Need(!SignatureThreat(body.Position,center,beat),"actual safe authored Bell band "+beat);
                        for(int n=0;n<220&&f.SignatureLocked&&f.SignatureBeat==beat;n++)await Tick();
                        Need(life==signatureLife&&(beat<2?f.SignatureLocked&&f.SignatureBeat==beat+1:!f.SignatureLocked&&f.SignatureUntil<0),
                            "actual Bell safe strike and original stagger");
                    }
                    // Cross to midrange while the existing stagger is live.
                    await MoveTowardPoint(center+axis*8f,100);
                    for(int n=0;n<300&&f.SignatureUntil!=0;n++)await Tick();
                    Need(f.SignatureUntil==0&&f.Sigil==null&&life==signatureLife,"actual complete shield/stagger");
                }
                async Task NextMidrange(int previous)
                {
                    for(int n=0;n<360&&f.Windup<=0;n++)
                    {
                        var delta=Flat(body.Position-f.A.Pos);
                        var v=delta.Length()>.01f?delta.Normalized()*Mathf.Clamp((8f-delta.Length())*7,-6.4f,6.4f):axis*6.4f;
                        await Tick(v);
                    }
                    Need(f.Windup>0&&f.Mind.Turns==previous+1&&f.Warning!=null&&body.IsOnFloor(),
                        "actual next midrange commitment "+f.AttackPlan.Move+" turns="+f.Mind.Turns);
                }
                int coins = j.Coins, xp = j.Xp;
                float fullLife = life;
                int beforeHp = f.Hp;
                void VerifyLock(GuardianMove move, string beat = "None")
                {
                    var plan = GuardianAttack.For(move);
                    Need(f.AttackPlan == plan && f.Mind.Last == move && f.Duration == plan.Tell &&
                         f.Windup == plan.Tell && f.Warning != null && GuardianThreat(f,body.Position),
                         $"authored {move}, locked threat, full tell");
                    var warning = f.Warning!;
                    float half = plan.Shape == GuardianShape.Parallel ? plan.Width + GuardianAttack.Spacing : plan.Width;
                    Need(warning.Mesh is PlaneMesh plane && plane.Size.IsEqualApprox(
                        new Vector2(half,Mathf.Max(plan.Depth,plan.Width))*2) &&
                        warning.Position.IsEqualApprox(f.Mark + Vector3.Up*.08f) &&
                        warning.MaterialOverride is ShaderMaterial paint && paint.Shader == guardianWarning &&
                        GuardianHint().Contains(plan.Cue), "native shape, material, movement and warning");
                    if (move == GuardianMove.Rain)
                        Need(GuardianHint().Contains("Guard hit −35 SP") && plan.Tell == 1.2f &&
                            plan.Recovery == 1.35f && plan.Damage == 22, "real Rain pressure warning");
                    var cue = warning.GetNodeOrNull<MeshInstance3D>("TollCountercurrent");
                    Need(Beat(f)==beat && (cue!=null)==(beat!="None"),
                         $"expected {beat}, got {Beat(f)} with guide={cue!=null}");
                    if (cue == null) return;
                    using var data = cue.Mesh.SurfaceGetArrays(0);
                    var vertices = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    Need((vertices.Length is 12 or 24) && vertices.All(v=>!GuardianThreat(f,cue.ToGlobal(v))),
                         "each actual chevron vertex outside native hit region");
                    Need(f.A.Tag.Text.Contains("/3") && f.A.Tag.Text.Contains(move==GuardianMove.Rain ? "GUARD DRAIN" : plan.Name),
                         "original attack retained in staged actor tag");
                }
                async Task WalkOut(Vector3 offset, string expected = "None")
                {
                    var attack=f.AttackPlan;
                    float start=time, before=life;
                    var mark=f.Mark; var aim=f.Aim; var strike=f.StrikeAxis;
                    var warning=f.Warning; var target=body.Position+offset;
                    bool raised=false;
                    Need(ClearTownPath(body.Position,target),"actual exit route clear");
                    for (int n=0;n<140 && f.Windup>0;n++)
                    {
                        var d=Flat(target-body.Position);
                        Need(f.Warning==warning && f.Mark==mark && f.Aim==aim &&
                            f.StrikeAxis==strike && f.AttackPlan==attack,"no retarget or timing edits");
                        if (f.A.InAir && f.A.Pos.Y>4.5f)
                        {
                            raised=true;
                            Need(Beat(f)==(candidate&&!early?"Fall":"None"),"real raised dive retains stage");
                        }
                        await Tick(d.Length()>.05f?d.Normalized()*Mathf.Min(6.4f,d.Length()/dt):Vector3.Zero);
                    }
                    Need(f.Windup==0 && f.Warning==null && life==before && body.IsOnFloor() &&
                         Flat(target-body.Position).Length()<.12f &&
                         (attack.Move!=GuardianMove.Skyfall || raised),"grounded escape at real impact");
                    Need(Mathf.Abs(time-start-attack.Tell)<dt+.008f &&
                         Mathf.Abs(f.OpenUntil-time-attack.Recovery)<.01f &&
                         Mathf.Abs(f.Delay-attack.Recovery-.6f)<.01f &&
                         GuardianHint().Contains("+20%"),"full native recovery, bonus and tail");
                    Need(Beat(f)==expected,$"on exit expected {expected}, got {Beat(f)}");
                }
                void Unchanged()
                {
                    Need(j.Coins==coins && j.Xp==xp && f.Hp==beforeHp && File.ReadAllBytes(seed).SequenceEqual(saved),
                         "no bonus reward, boss damage or seed mutation");
                    GD.Print($"COMBAT-03 {stage} candidate={candidate} turn={f.Mind.Turns} move={f.Mind.Last} " +
                        $"status={Beat(f)} life={life:R} energy={energy:R} hp={f.Hp} coins={coins} xp={xp}");
                }
                // Two real native midrange decisions. Walk out on opposite
                // sides to keep the route near its authored center line.
                await NextMidrange(0); VerifyLock(GuardianMove.Arrow);
                await WalkOut(f.StrikeAxis.Cross(Vector3.Up)*1.8f);
                await NextMidrange(1); VerifyLock(GuardianMove.Volley);
                await WalkOut(-f.StrikeAxis.Cross(Vector3.Up)*1.8f);
                await NextMidrange(2);
                bool live=candidate&&!early;
                VerifyLock(GuardianMove.Skyfall,live?"Fall":"None");
                if (stage=="blocked leap")
                {
                    // A raised collider intersects the real dive arc, while
                    // leaving the ground LOS and the player's route clear.
                    var landing=f.Aim-f.StrikeAxis*1.5f;
                    var at=f.Takeoff.Lerp(landing,Mathf.SmoothStep(.18f,1,.5f));
                    at.Y=AerialProgress.DiveHeight(f.Takeoff.Y,f.Aim.Y,.5f)+.55f;
                    var block=new StaticBody3D{CollisionLayer=1,CollisionMask=0,Position=at};
                    block.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(.8f,1.55f,.8f)}});
                    worldActors.AddChild(block);await Frames(3);
                    Need(ClearTownPath(f.Takeoff,body.Position),"ground LOS unaffected");
                    for (int i=0;i<90&&f.Windup>0;i++) await Tick();
                    Need(f.Warning==null && f.Windup==0 && f.A.Pos.Y>4.5f && life==fullLife &&
                         Mathf.Abs(f.Delay-.65f)<.01f && Beat(f)=="None","native sweep abort drops staged route");
                    block.QueueFree();await Frames(2);Unchanged();continue;
                }
                bool outward=stage!="side fall";
                await WalkOut((outward?f.StrikeAxis:f.StrikeAxis.Cross(Vector3.Up))*3.92f,
                    live&&outward?"AfterFall":"None");
                live &= outward;
                await NextMidrange(3);VerifyLock(GuardianMove.Arrow,live?"Arrow":"None");
                bool diagonal=stage!="sidestep only";
                float sign=stage=="cut right"?-1:1;
                await WalkOut(f.StrikeAxis.Cross(Vector3.Up)*sign*1.95f -
                    f.StrikeAxis*(diagonal?2f:0), live&&diagonal?"AfterArrow":"None");
                live &= diagonal;
                if (hitCancel)
                {
                    var until=f.OpenUntil;
                    yaw=Facing(Flat(f.A.Pos-body.Position));
                    using(var hit = new InputEventKey{Keycode=Key.Key1,Pressed=true}) _UnhandledInput(hit);
                    for (int n=0;n<25 && f.Hp==beforeHp;n++) await Tick();
                    await Tick();
                    Need(f.Hp>0 && f.Hp<beforeHp && Beat(f)=="None" && f.OpenUntil==until && time<until,
                        "real accepted ranged hit interrupts read, old exposure intact");
                    GD.Print($"COMBAT-03 paid interruption hp={beforeHp}->{f.Hp} exposure={until-time:F3}");
                    continue;
                }
                if (stage=="cover")
                {
                    var wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=f.A.Pos.Lerp(body.Position,.5f)+Vector3.Up};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(.85f,2f,.85f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    Need(!ClearTownPath(f.A.Pos,body.Position),"real cover blocks visibility");
                    await Tick();wall.QueueFree();await Frames(3);
                    Need(Beat(f)=="None" && ClearTownPath(f.A.Pos,body.Position),"cover consumes observed cut");
                    live=false;
                }
                if (stage=="jump")
                {
                    using(var jump = new InputEventKey{Keycode=Key.Space,Pressed=true}) _UnhandledInput(jump);
                    for (int n=0;n<15 && body.IsOnFloor();n++) await Tick();
                    Need(!body.IsOnFloor() && Beat(f)=="None","real jump interrupts ground route");
                    Unchanged();continue;
                }
                bool pressure=stage=="guard priority";
                if (pressure) { GuardCancel(); Hold(true);live=false; }
                await NextMidrange(4);
                VerifyLock(live||pressure?GuardianMove.Rain:GuardianMove.Volley,live?"Rain":"None");
                if (pressure)
                {
                    Need(guard && f.Mind.Blocking>=.45f,"actual sustained guard owns next decision");
                    Hold(false);Unchanged();continue;
                }
                bool blockHit=stage=="block";
                if (stage=="stand" || blockHit)
                {
                    var plan=f.AttackPlan;
                    var start=time;float incoming=FieldAtPlayer().Incoming;
                    if (blockHit) { GuardCancel();Hold(true); }
                    float beforeEnergy=0;
                    for (int n=0;n<140 && f.Windup>0;n++)
                    {
                        beforeEnergy=Mathf.Min(100,energy+dt*(blockHit?2:11)*FieldAtPlayer().Regen);
                        await Tick();
                    }
                    Need(f.Warning==null && f.Windup==0 && Beat(f)=="None" && f.OpenUntil<=time &&
                         Mathf.Abs(time-start-plan.Tell)<dt+.008f &&
                         Mathf.Abs(f.Delay-plan.Recovery)<.01f &&
                         Mathf.Abs(fullLife-life-plan.Damage*incoming*(blockHit?.3f:1f))<.08f,
                         "unchanged real hit, recovery and damage scaling");
                    Need(Mathf.Abs(beforeEnergy-energy-(blockHit&&live?35:0))<.05f,"actual Rain guard strain only");
                    Hold(false);Unchanged();continue;
                }
                bool earned=live && stage!="retreat";
                var finalMove=f.AttackPlan;
                await WalkOut(live?f.StrikeAxis*(earned?-3.53f:3.53f):f.StrikeAxis.Cross(Vector3.Up)*1.8f,
                    earned?"Breach":"None");
                if (stage=="melee punish")
                {
                    var until=f.OpenUntil;
                    await MoveTowardPoint(f.A.Pos+Flat(body.Position-f.A.Pos).Normalized()*2.1f);
                    Need(time<until && GuardianDamage(f,10)==12,"original 6/5 opening modifier");
                    using(var attack=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true})
                        _UnhandledInput(attack);
                    Need(pending?.Target==f && f.Hp==beforeHp,"actual melee startup before contact");
                    for(int n=0;n<40 && f.Hp==beforeHp;n++)await Tick();
                    Need(f.Hp>0 && f.Hp<beforeHp && f.OpenUntil==until && time<until &&
                         lastHit==f && flow.Confirmed && Beat(f)=="None" && f.Echo==null &&
                         j.Xp==xp && j.Coins==coins,"actual grounded melee contact without an extra echo");
                    GD.Print($"COMBAT-03 melee hp={beforeHp}->{f.Hp} remaining={until-time:F3}");
                    continue;
                }
                var settled=f.A.Pos;float resolved=time;bool sawTail=false;
                for (int n=0;n<200 && f.Windup<=0;n++)
                {
                    await Tick();
                    if (earned && f.Windup<=0)
                    {
                        Need(settled.IsEqualApprox(f.A.Pos) && f.A.Tag.Text.Contains("BOW BREACHED"),
                            "clean cut buys still bow through original recovery only");
                        if (time>f.OpenUntil) sawTail=true;
                    }
                }
                Need(f.Windup>0 && f.Mind.Turns==6 && (!earned||sawTail) && life==fullLife &&
                     Mathf.Abs(time-resolved-finalMove.Recovery-.6f)<dt+.012f,
                     "no extra attacks, next scheduled turn on time");
                VerifyLock(GuardianMove.Skyfall); // no second enrollment
                Unchanged();
            }
            GD.Print($"COMBAT-03 COMPLETE candidate={candidate} cases={cases.Length}");
            GetTree().Quit();
        }
        catch (Exception ex) {GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally {Hold(false);}
    }
}

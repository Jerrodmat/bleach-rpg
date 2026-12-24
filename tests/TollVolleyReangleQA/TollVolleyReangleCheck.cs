using Godot;
using System.IO;
using System.Reflection;

namespace Adventure;

public partial class TollVolleyReangleCheck : Expedition
{
    public override void _Ready()
    {
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/toll-volley-reangle-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Toll volley re-angle test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckTollVolleyReangle();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckTollVolleyReangle()
    {
        const float dt=1f/60f;
        bool candidate=OS.GetCmdlineUserArgs().Contains("--toll-volley-reangle");
        bool extended=OS.GetCmdlineUserArgs().Contains("--extended-toll-reangle-controls");
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Reflection is observation only, permits same fixture on pristine baseline
        // (no optional fields) and candidate. Never assign an AI flag or mark.
        int Sign(Foe f)=>(int?)(typeof(Foe).GetField("TollReangleSign",BindingFlags.Public|BindingFlags.Instance)?.GetValue(f))??0;
        Vector3? Goal(Foe f)=>typeof(Foe).GetField("TollReangleGoal",BindingFlags.Public|BindingFlags.Instance)?.GetValue(f) is Vector3 v?v:null;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            // Candidate expected in post-phase between-lanes only; actual physical
            // outside, chase and wall controls consume/reject that observed reply.
            for(int sample=extended?5:0;sample<(extended?9:5);sample++)
            {
                bool between=sample==0,outside=sample==1,early=sample==2,close=sample==3,wallCase=sample==4;
                bool hitCancel=sample==5,airCancel=sample==6,guardCancel=sample==7,coverCancel=sample==8;
                stage=hitCancel?"actual accepted hit":airCancel?"actual jump":guardCancel?"actual held guard":coverCancel?"actual live cover":
                    between?"late between":outside?"late outside":early?"early between":close?"late chase":"late side-wall";
                using(var releaseGuard=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false})Input.ParseInputEvent(releaseGuard);
                string seed=ProjectSettings.GlobalizePath("user://toll-volley-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=hitCancel?8:100,Training=3,OriginStep=3,Pages=2,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0},Uses=new[]{5,5,5,5}
                }));
                byte[] saved=File.ReadAllBytes(seed);
                j=Journey.Load(seed);Need(j.Realm==0&&j.BossReady&&j.Level==(hitCancel?8:100),"actual authored Tollkeeper-ready rematch");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);var f=Guardian??throw new InvalidOperationException("actual Tollkeeper missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
                Need(f.Hp==f.Max&&f.Max==Balance.FoeHp(0,true,true),"actual authored full HP");
                var center=f.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+a*10)&&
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
                    var v=move.LimitLength(6.4f);v.Y=FlightSpeed(dt);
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
                    // the old Warden fixture, to ensure a later genuine Key1 hit cannot one-shot.
                    if(hitCancel)f.Hp=SignatureProgress.Gate(f.Max)+1;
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
                async Task Escape(float across)
                {
                    var mark=f.Mark;var strike=f.StrikeAxis;var before=life;
                    var foot=body.Position;
                    var target=foot+strike.Cross(Vector3.Up)*across;
                    Need(ClearTownPath(foot,target),"actual lateral route open");
                    for(int n=0;n<100&&Flat(target-body.Position).Length()>.08f&&f.Windup>0;n++)
                    {
                        var delta=Flat(target-body.Position);
                        await Tick(delta.Normalized()*Mathf.Min(6.4f,delta.Length()/dt));
                    }
                    Need(Flat(target-body.Position).Length()<.15f&&f.Windup>0&&body.IsOnFloor()&&
                        !GuardianThreat(f,body.Position)&&ClearTownPath(f.Takeoff,body.Position)&&!guard&&dodge<=0&&time>=evadeUntil,
                        "real walking geometry escape before authored deadline");
                    for(int n=0;n<180&&f.Windup>0;n++)
                    {
                        Need(f.Mark==mark&&f.StrikeAxis==strike,"old committed footprint stays fixed");await Tick();
                    }
                    Need(f.Windup<=0&&f.Warning==null&&life==before,"actual safe resolved strike");
                }
                await NextMidrange(0);
                Need(f.AttackPlan==GuardianAttack.For(GuardianMove.Arrow),"actual ordinary first Arrow");
                await Escape(1.8f);
                await NextMidrange(1);
                var volley=GuardianAttack.For(GuardianMove.Volley);
                Need(f.AttackPlan==volley&&f.Warning!=null,"actual second Threefold Volley");
                await Escape(outside?5.0f:1.8f);
                float impact=time;float hp=life;
                float sp=energy;
                int coins=j.Coins,xp=j.Xp;
                var start=f.A.Pos;var sideDirection=f.StrikeAxis.Cross(Vector3.Up);
                Need(Mathf.Abs(f.OpenUntil-time-volley.Recovery)<.025f&&Mathf.Abs(f.Delay-volley.Recovery-.6f)<.025f,
                    "old full +20% miss punish and .6s extra delay");
                Need(Sign(f)==(candidate&&!early&&!outside?1:0),"only actual late ordinary between-lane miss arms one reply");

                if(extended)
                {
                    Need(candidate&&Sign(f)==1&&Goal(f)==null,"actual eligible late gap armed before independent cancellation control");
                    float openUntil=f.OpenUntil,initialHP=f.Hp;
                    float beforePlayerHP=life;int beforeCoins=j.Coins,beforeXp=j.Xp;
                    StaticBody3D? occluder=null;
                    if(hitCancel)
                    {
                        // Stay in eligible 5.5-13m range, no chase cancellation.
                        Need(Flat(body.Position-f.A.Pos).Length() is >=5.5f and <=13f &&
                            ClearTownPath(f.A.Pos,body.Position)&&body.IsOnFloor(),"eligible range before actual paid Key1");
                        using(var hitInput=new InputEventKey{Keycode=Key.Key1,Pressed=true})_UnhandledInput(hitInput);
                        for(int n=0;n<20&&f.Hp==initialHP;n++)await Tick();
                        Need(f.Hp>0&&f.Hp<initialHP&&Sign(f)==0&&Goal(f)==null&&
                            Mathf.Abs(f.OpenUntil-openUntil)<.025f,"actual accepted ranged hit cancelled reply, full original opening retained");
                    }
                    else if(airCancel)
                    {
                        using(var jumpInput=new InputEventKey{Keycode=Key.Space,Pressed=true})_UnhandledInput(jumpInput);
                        for(int n=0;n<15&&body.IsOnFloor();n++)await Tick();
                        Need(!body.IsOnFloor()&&Sign(f)==0&&Goal(f)==null,"actual physical airborne state cancels one-shot reply");
                    }
                    else if(guardCancel)
                    {
                        GuardCancel();
                        using(var guardInput=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=true})Input.ParseInputEvent(guardInput);
                        for(int n=0;n<40;n++)await Tick();
                        Need(guard&&f.Mind.Blocking>=.45f&&Sign(f)==0&&Goal(f)==null,"actual sustained RMB pressure cancels one-shot reply");
                        using(var release=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false})Input.ParseInputEvent(release);
                        guard=false;
                    }
                    else
                    {
                        // Actual occluding collider placed in current clear LOS after
                        // the clean escape. No artificial visibility or tactic flag.
                        var line=Flat(body.Position-f.A.Pos).Normalized();
                        occluder=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                            Position=f.A.Pos+line*2.5f+Vector3.Up};
                        occluder.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(1.1f,2f,1.1f)}});
                        AddChild(occluder);await Frames(2);
                        Need(!ClearTownPath(f.A.Pos,body.Position),"actual current ray is blocked by fixture cover");
                        await Tick();
                        Need(Sign(f)==0&&Goal(f)==null,"actual live occlusion cancels one-shot reply");
                    }
                    // No motor rearm or extra warning during remaining old exposure.
                    for(int n=0;n<12;n++)
                    {
                        await Tick();
                        Need(Goal(f)==null&&Sign(f)==0&&f.Windup<=0,"cancelled reply never resumes during old exposure");
                    }
                    Need(life==beforePlayerHP&&j.Coins==beforeCoins&&j.Xp==beforeXp,
                        "no optional response damage/reward");
                    GD.Print($"TOLL REANGLE EXTRA {stage} bossHPBefore={initialHP:R} bossHPAfter={f.Hp:R} remainingOpening={Mathf.Max(0,f.OpenUntil-time):R} sign={Sign(f)} goal={Goal(f)} life={life:R} coins={coins} xp={xp}");
                    occluder?.QueueFree();await Frames(2);
                    continue;
                }

                StaticBody3D? wall=null;
                if(wallCase)
                {
                    // Real controlled physical collider in optional lateral
                    // route, not an invented LOS flag or authored world claim.
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,Position=start-sideDirection*.86f+Vector3.Up*.85f};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(.50f,1.7f,.50f)}});
                    AddChild(wall);await Frames(2);
                    Need(!ClearPhysicalMovementSegment(start,start-sideDirection*1.7f)&&
                        ClearTownPath(start,body.Position),"actual blocked side path with current live sight");
                }

                bool sawGoal=false,sawCueBeforeMovement=false;Vector3? lockedGoal=null;
                float maxSide=0;int firstMotorFrame=-1,frames=0;
                while(f.Windup<=0&&frames<240)
                {
                    bool wasExposed=time<f.OpenUntil-dt;
                    var pos=f.A.Pos;
                    Vector3 motion=Vector3.Zero;
                    if(close&&Flat(body.Position-f.A.Pos).Length()>4.95f)
                        motion=Flat(f.A.Pos-body.Position).Normalized()*6.4f;
                    await Tick(motion);frames++;
                    if(wasExposed)
                        Need(f.A.Pos.IsEqualApprox(start),"full prior exposed recovery not shortened/liquidated");
                    if(Goal(f) is Vector3 goal)
                    {
                        if(!sawGoal)
                        {
                            firstMotorFrame=frames;sawGoal=true;lockedGoal=goal;
                            sawCueBeforeMovement=f.A.Pos.IsEqualApprox(pos)&&f.A.Tag.Text.Contains("RE-ANGLE");
                        }
                        Need(lockedGoal==goal&&time>=impact+volley.Recovery-dt-.02f&&
                            time<impact+volley.Recovery+.6f+dt,"fixed side goal only in old extra delay");
                        Need(f.Windup<=0&&f.Warning==null&&life==hp,"motion owns no new warning/contact");
                    }
                    float s=-(f.A.Pos-start).Dot(sideDirection);maxSide=Mathf.Max(maxSide,s);
                }
                Need(frames<240&&f.Windup>0&&f.Mind.Turns==3&&f.Warning!=null,"actual next original attack committed");
                bool expected=candidate&&between;
                Need(sawGoal==expected&&(!expected||sawCueBeforeMovement&&maxSide>=1.55f),
                    "one visible fixed re-angle only after genuine late-between escape: "+maxSide);
                Need(Sign(f)==0&&Goal(f)==null,"no stored reply on new commitment");
                float during=time-impact;
                Need(during>=volley.Recovery+.6f-dt-.025f&&during<=volley.Recovery+.6f+dt+.04f,
                    "original next commitment deadline unchanged: "+during);
                Need(life==hp&&energy>=sp&&j.Coins==coins&&j.Xp==xp&&File.ReadAllBytes(seed).SequenceEqual(saved),
                    "no reply damage, SP debit, reward or profile mutation");
                var next=f.AttackPlan;
                Need(next==GuardianAttack.For(next.Move),"exact original authored next move tell/damage");
                if(!close)Need(next.Move==GuardianMove.Skyfall,"original third aerial decision priority");
                GD.Print($"TOLL REANGLE {stage} mode={(candidate?"candidate":"baseline")} prior={during:R} next={next.Move} tell={next.Tell:R} damage={next.Damage} sign={Sign(f)} motorFrame={firstMotorFrame} displacement={maxSide:R} life={life:R} coins={coins} xp={xp}");
                wall?.QueueFree();await Frames(2);
            }
            GD.Print($"TOLL REANGLE {(candidate?"CANDIDATE":"BASELINE")} COMPLETE {(extended?4:5)} genuine cases {(extended?"EXTENDED":"PRIMARY")}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

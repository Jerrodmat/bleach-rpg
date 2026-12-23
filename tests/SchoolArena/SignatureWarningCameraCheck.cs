using Godot;
using System.IO;

namespace Adventure;

public partial class SignatureWarningCameraCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/signature-warning-camera-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated signature warning camera test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckSignatureWarningCamera();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSignatureWarningCamera()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<9;sample++)
            {
                bool shift=sample==0,safe=sample==1,cover=sample==2,hidden=sample==3,
                    toll=sample==4,choir=sample==5,air=sample==6,reduced=sample==7,party=sample==8;
                int realm=toll?0:choir||air?2:1;
                stage=shift?"Warden final real Shift":safe?"Warden physical safe route":
                    cover?"Warden physical cover":hidden?"Warden hidden sigil":
                    toll?"Toll actual first disc":choir?"Choir actual first chorus":
                    air?"Choir actual flight":reduced?"Warden camera off":"Warden staged roster";
                string seed=ProjectSettings.GlobalizePath("user://signature-camera-"+sample+".json");
                // Actual guardian-ready rematch. No signature fields or HP
                // injection; the initial real paid core art crosses the gate.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=realm,Cleared=realm,
                    Examined=new[]{true,realm>=1,realm>=2},
                    Progress=new[]{realm==0?4:0,realm==1?4:0,realm==2?4:0}
                }));
                j=Journey.Load(seed);Need(j.Realm==realm&&j.BossReady&&j.Level==100,"actual rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                cinematic=!reduced;camera.Fov=62;zoom=6.8f;pitch=.28f;bossView=0;
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual guardian missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(realm,true,true),"actual full guardian HP");
                foreach(var f in foes.Where(f=>f!=boss)){f.Hp=0;f.A.Root.Hide();}
                var center=boss.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+(a+a.Cross(Vector3.Up))*2.1f)&&
                    ClearTownPath(center,center+a*3)&&
                    ClearTownPath(center+a*3,center+(a+a.Cross(Vector3.Up))*2.1f)&&
                    ClearFlightPath(center+a*1.4f,center+a*1.4f+Vector3.Up*6));
                Need(axis!=Vector3.Zero,"real open ground/air sample");
                var offset=realm==1?(axis+axis.Cross(Vector3.Up))*2.1f:axis*1.4f;
                // Only the initial placement is staged. Later safe route,
                // height escape, paid Shift and follow-up use native inputs
                // and CharacterBody movement.
                body.Position=center+offset;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+30*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=boss;yaw=Facing(-offset);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,center),"actual grounded guardian");
                using(var art=new InputEventKey{Keycode=realm==1?Key.Key1:Key.Key4,Pressed=true})
                    _UnhandledInput(art);
                Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&
                    boss.SignatureBeat==0&&boss.Sigil!=null,"actual paid art enters shield phrase "+boss.Hp);
                float deadline=boss.SignatureUntil;
                float health=life;
                Vector3 lens=Vector3.Zero;
                void FrameNative()
                {
                    bool nearbyBoss=boss.Hp>0&&boss.A.Pos.DistanceSquaredTo(body.Position)<196;
                    bossView=Mathf.MoveToward(bossView,nearbyBoss?1:0,dt*2.5f);
                    cameraLift=Mathf.Lerp(cameraLift,body.Position.Y,1-Mathf.Exp(-dt*(Flying||Participating?32:14)));
                    var aim=Flat(body.Position)+Vector3.Up*(cameraLift+(SmallHollow?1.04f:1.48f)+.48f*bossView);
                    float tilt=Mathf.Lerp(pitch,Mathf.Max(pitch,.44f),bossView);
                    lens=FrameCombat(dt,ref aim,ref tilt);
                    var end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*
                        (zoom+bossView*3.1f)*lens.X;
                    FrameReleaseSilhouette(ref aim,ref end,dt);
                    PlaceCombatCamera(aim,end,dt);
                    if(camera.Position.DistanceTo(aim)>.01f){camera.LookAt(aim);camera.RotateObjectLocal(Vector3.Back,lens.Z);}
                    Need(camera.Position.IsFinite()&&camera.Rotation.IsFinite()&&float.IsFinite(camera.Fov),"finite real orbit/ray");
                }
                async Task Tick(Vector3 dir=default,bool rise=false)
                {
                    KeyState(Key.Space,rise);await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    bool combat=MovementCombat;
                    energy=Flying&&combat?Mathf.Max(0,energy-dt*FlightProgress.SpiritDrain(j.Movement.Control)):
                        Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=dodge>0?StepVelocity(dt,MovementInput()):dir.LimitLength(6.4f);
                    v=Approach(v,dt);v.Y=FlightSpeed(dt);v=Traverse(v,dir.Normalized(),dt,false,combat);
                    if(dodge>0)v=PursuitVelocity(dt,v);
                    var before=body.Position;bool wasAirborne=!body.IsOnFloor();
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor()){if(Flying&&(!traversal.TakingOff||wasAirborne))TouchDown();flow.Land();}
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                    FrameNative();
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" t="+time+" deadline="+boss.SignatureUntil+" point="+body.Position);
                }
                float RemainingBeat()=>boss.SignatureUntil-time-SignatureProgress.Remaining(realm,boss.SignatureBeat+1);
                int beat=realm==1?1:0;
                Need(ImminentWarningCamera()==0&&RemainingBeat()>.60f,"actual early signature does not suppress camera");
                if(realm==1)
                {
                    Need(!SignatureThreat(body.Position,center,0),"actual diagonal first refuge");
                    await Until(()=>boss.SignatureBeat==1,160,"real first lattice beat");
                    Need(life==health&&boss.SignatureUntil==deadline&&SignatureThreat(body.Position,center,1),
                        "real first safe and second geometry now dangerous");
                }
                if(safe)
                {
                    var destination=center+axis*3;
                    for(int i=0;i<70&&Flat(body.Position-destination).Length()>.08f;i++)
                        await Tick(Flat(destination-body.Position).Normalized()*6.4f);
                    Need(Flat(body.Position-destination).Length()<.17f&&!SignatureThreat(body.Position,center,beat),
                        "real physical diagonal-to-cardinal safe route");
                }
                StaticBody3D? wall=null;
                if(cover)
                {
                    wall=new StaticBody3D{Position=(body.Position+center)*.5f+Vector3.Up,
                        Rotation=Vector3.Up*Facing(Flat(center-body.Position)),CollisionLayer=1,CollisionMask=0};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(1.6f,2,.12f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    Need(!ClearTownPath(body.Position,center)&&!SignatureThreat(body.Position,center,beat),
                        "real wall masks native X threat");
                }
                if(hidden)boss.Sigil!.Hide();
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged offline roster boundary only");
                }
                if(air)
                {
                    for(int i=0;i<30&&recovery>0;i++)await Tick();
                    using(var fly=new InputEventKey{Keycode=Key.F,Pressed=true})_UnhandledInput(fly);
                    Need(Flying,"actual native flight starts");
                    for(int i=0;i<110&&body.Position.Y<4.2f;i++)await Tick(default,true);
                    await Tick();
                    var a=body.Position-center;
                    Need(Flying&&a.Y>2.25f&&SignatureProgress.Hits(2,beat,a.X,0,a.Z)&&
                        !SignatureThreat(body.Position,center,beat),"actual elevated danger footprint is safe at current height");
                }
                Need(boss.SignatureBeat==beat&&boss.SignatureLocked&&RemainingBeat()>.60f,
                    "all controls established before imminent window");
                await Until(()=>RemainingBeat()<=.095f,180,"actual imminent committed beat");
                Need(boss.SignatureLocked&&boss.SignatureBeat==beat&&boss.SignatureUntil==deadline&&RemainingBeat()>0,
                    "exact original deadline remains");
                bool threatened=!safe&&!cover&&!air;
                bool rawCamera=!baseline&&threatened&&!hidden&&!party;
                bool framed=rawCamera&&!reduced;
                Need(SignatureThreat(body.Position,center,beat)==threatened,"native actual danger oracle");
                Need(rawCamera?ImminentWarningCamera()>.99f:ImminentWarningCamera()==0,
                    "exact actual visible/imminent/safe/cover/party camera oracle");
                Need(framed?warningCameraWeight>.88f:warningCameraWeight<.002f,
                    "actual frame threat envelope "+warningCameraWeight);
                if(!air)
                    Need(framed?lens.X>1.045f:lens.X is >.995f and <1.005f,
                        "actual native orbit radius selective: "+lens.X);
                GD.Print($"SIGNATURE CAMERA {stage} {(baseline?"old":"new")} threat={warningCameraWeight:F3} "+
                    $"radius={lens.X:F3} yaw={lens.Y:F3} fov={camera.Fov:F2} nativeCamera={camera.Position}");
                if(shift)
                {
                    // Existing actual BOSS30 behavior in BOTH versions:
                    // paid late Shift triggers precision before the X impact.
                    float prior=perfectUntil;
                    using(var down=new InputEventKey{Keycode=Key.Shift,Pressed=true})_UnhandledInput(down);
                    using(var up=new InputEventKey{Keycode=Key.Shift,Pressed=false})_UnhandledInput(up);
                    Need(dodge>0&&counterTarget==boss&&perfectUntil>prior&&precision=="Perfect dodge",
                        "actual same-source paid Warden precision cue in both versions");
                    FrameNative();
                    float fovDelta=Mathf.Abs(camera.Fov-62);
                    Need(baseline?lens.X<.985f&&Mathf.Abs(lens.Y)>.035f&&fovDelta>1.15f:
                        lens.X>1.025f&&Mathf.Abs(lens.Y)<.03f&&fovDelta<1f,
                        "actual late precision framing old/new: radius="+lens.X+" yaw="+lens.Y+" fov="+fovDelta);
                    GD.Print($"SIGNATURE CAMERA REAL SHIFT radius={lens.X:F3} yaw={lens.Y:F3} fovDelta={fovDelta:F3}");
                }
                float hp=life;float raw=(realm==0?21:realm==1?26:30)*FieldAtPlayer().Incoming;
                float untilImpact=RemainingBeat(),resolveStart=time;
                int dueFrames=(int)Mathf.Ceil(untilImpact/dt);
                for(int i=0;i<=dueFrames&&boss.SignatureLocked&&boss.SignatureBeat==beat;i++)await Tick();
                Need((!boss.SignatureLocked||boss.SignatureBeat!=beat)&&
                    time-resolveStart>=untilImpact-.002f&&time-resolveStart<=untilImpact+dt+.002f,
                    $"actual old committed impact/transition expected={untilImpact:F6} elapsed={time-resolveStart:F6} "+
                    $"dueFrames={dueFrames} beat={boss.SignatureBeat} locked={boss.SignatureLocked} deadline={boss.SignatureUntil:F6}");
                Need(threatened&&!shift?Mathf.Abs(hp-life-raw)<.08f:life==hp,
                    "actual unchanged raw/safe/paid-dodge outcome "+(hp-life));
                Need(ImminentWarningCamera()==0,"resolved beat does not damp next phase or stagger");
                if(shift)
                {
                    Need(boss.SignatureUntil<0&&boss.Sigil==null,"real next stagger clears old owner");
                    await Until(()=>dodge<=0,25,"existing paid step ends before actual counter");
                    using(var lmb=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true})_UnhandledInput(lmb);
                    Need(flow.Countering&&pending?.Target==boss,"actual original precision counter accepted");
                    for(int i=0;i<6;i++)await Tick();
                    Need(warningCameraWeight<.08f&&Mathf.Abs(lens.Y)>.17f,
                        "actual resolved threat gives back native counter framing; yaw="+lens.Y+" residual="+warningCameraWeight);
                    int prior=boss.Hp;
                    if(prior==SignatureProgress.Gate(boss.Max))await Until(()=>boss.Hp<prior,45,"actual accepted counter contact");
                    GD.Print($"SIGNATURE CAMERA REAL COUNTER yaw={lens.Y:F3} residual={warningCameraWeight:F3}");
                }
                if(wall!=null)wall.QueueFree();if(party)companions.Clear();if(air)EndFlight();
                KeyState(Key.Space,false);await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int count=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
            while(count<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio retired");
            GD.Print("SIGNATURE WARNING CAMERA COMPLETE 9");GetTree().Quit();
        }
        catch(Exception ex){KeyState(Key.Space,false);GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

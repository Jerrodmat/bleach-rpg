using Godot;
using System.IO;

namespace Adventure;

public partial class ChoirReturnRouteCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/choir-return-route-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Bone Choir return-route profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckChoirReturnRoute();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckChoirReturnRoute()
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
            for(int sample=0;sample<4;sample++)
            {
                bool route=sample==0,oneWay=sample==1,tank=sample==2,air=sample==3;
                stage=route?"clean return route":oneWay?"three ordinary one-way exits":tank?"first-note tank":"real flight altitude escape";
                string seed=ProjectSettings.GlobalizePath("user://choir-return-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=2,Cleared=2,
                    Examined=new[]{true,true,true},Progress=new[]{0,0,4}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==2,"actual Choir-ready checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual Bone Choir missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(2,true,true),"actual full authored Choir");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                var approach=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(boss.Home,boss.Home+a*2.4f)&&
                    ClearTownPath(boss.Home+a*2.4f,boss.Home+a*2.4f+a.Cross(Vector3.Up)*10.2f));
                Need(approach!=Vector3.Zero,"actual open first approach and long optional route");
                // One initial placement, then only genuine controller movement.
                body.Position=boss.Home+approach*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-approach);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(boss.A.Pos,body.Position),"actual grounded approach");
                async Task Tick(Vector3 motion=default,bool rise=false,bool descend=false)
                {
                    KeyState(Key.Space,rise);KeyState(Key.Ctrl,descend);
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=holding&&energy>0&&dodge<=0;
                    bool combat=MovementCombat;
                    energy=Flying&&combat?Mathf.Max(0,energy-dt*FlightProgress.SpiritDrain(j.Movement.Control)):
                        Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);
                    if(Flying)
                        v=Traverse(v,motion.IsZeroApprox()?Vector3.Zero:motion.Normalized(),dt,false,combat);
                    var before=body.Position;
                    bool wasAirborne=!body.IsOnFloor();
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())
                    {
                        if(Flying&&(!traversal.TakingOff||wasAirborne))TouchDown();
                        flow.Land();
                    }
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" player="+body.Position+" boss="+boss.A.Pos+" echo="+boss.EchoName+" notes="+boss.Notes);
                }
                async Task WalkTo(Vector3 point)
                {
                    Need(ClearTownPath(body.Position,point),"actual physical route has clear path");
                    for(int i=0;i<85&&Flat(point-body.Position).Length()>.075f&&boss.Echo!=null;i++)
                        await Tick(Flat(point-body.Position).Normalized()*6.4f);
                    Need(Flat(point-body.Position).Length()<.14f&&body.IsOnFloor()&&boss.Echo!=null,
                        "actual controlled ground route completes during original note tell");
                }
                async Task Note(int note,float prior=0)
                {
                    await Until(()=>boss.Echo!=null&&boss.EchoName==$"Bone Choir · {note}/3",220,"actual next independently aimed note "+note);
                    Need(Mathf.Abs(boss.EchoDuration-.84f)<.001f&&Mathf.Abs(boss.EchoRadius-(1.7f+.35f*note))<.001f&&
                        boss.EchoDamage==10+4*note&&boss.Echo!=null&&
                        Flat(boss.Echo.Position-Vector3.Up*.085f-body.Position).Length()<.15f,
                        "actual original note damage/geometry/current aim");
                    if(prior>0)Need(Mathf.Abs(time-prior-1.08f)<.033f,"original inter-note clock");
                }
                async Task ResolveNote(int note,Vector3 center,bool expectSafe)
                {
                    var warning=boss.Echo;
                    float hp=life,incoming=FieldAtPlayer().Incoming;
                    while(boss.Echo==warning&&boss.Echo!=null)
                    {
                        Need(boss.Echo.Position==center+Vector3.Up*.085f,"original note mark never retargets");
                        await Tick();
                    }
                    Need(boss.Echo==null,"one actual note impact");
                    Need(expectSafe?life==hp:Mathf.Abs(hp-life-(10+4*note)*incoming)<.08f,
                        "actual original note standing loss or physical safe exit");
                }
                await Until(()=>boss.Windup>0,80,"actual first ordinary guardian attack");
                Need(boss.AttackPlan.Move==GuardianMove.Bite&&InsideAttack(boss),"actual initial Rending jaws");
                GuardCancel();holding=true;guard=true;
                float initial=life;
                await Until(()=>boss.Windup<=0,120,"actual initial early guard response");
                holding=guard=false;
                Need(life<initial&&boss.Mind.Turns==1&&boss.OpenUntil<=time,"ordinary blocked opener, no artificial exposure");
                await Note(1);
                float firstTime=time;
                var first=boss.Echo!.Position-Vector3.Up*.085f;
                var line=new[]{approach.Cross(Vector3.Up),-approach.Cross(Vector3.Up),approach,-approach}.FirstOrDefault(d=>
                    ClearTownPath(first,first+d*10.2f)&&ClearFlightPath(first,first+Vector3.Up*4f));
                Need(line!=Vector3.Zero,"actual clear movement puzzle route");
                if(air)
                {
                    ToggleFlight();Need(Flying,"actual native F flight during first note");
                    float hp=life;
                    for(int i=0;i<100&&boss.Echo!=null;i++)await Tick(Vector3.Zero,true);
                    Need(boss.Echo==null&&life==hp&&body.Position.Y>2.25f&&Flying,
                        "actual vertical avoidance is safe without fake ground proof");
                    Need(worldActors.GetNodeOrNull<Node3D>("ChoirSpentFirstMemory")==null,
                        "air escape cannot earn ground route marker");
                    GD.Print("CHOIR RETURN native flight escaped ordinary note, no ground proof");continue;
                }
                if(!tank)await WalkTo(first+line*3.12f);
                await ResolveNote(1,first,!tank);
                await Frames(2);
                var memory=worldActors.GetNodeOrNull<Node3D>("ChoirSpentFirstMemory");
                Need((memory!=null)==(!baseline&&!tank),"actual first clean ground escape creates one marker only");
                await Note(2,firstTime);
                float secondTime=time;
                var second=boss.Echo!.Position-Vector3.Up*.085f;
                if(route)
                {
                    Need(Flat(second-first).Length() is >=2.6f and <=4.8f,"actual separate second note position");
                    Need((GuardianHint().Contains("Return to mint echo"))==!baseline,"actual live return instruction");
                    await WalkTo(first);
                }
                else await WalkTo(second+line*3.12f);
                await ResolveNote(2,second,true);
                await Note(3,secondTime);
                float thirdTime=time;
                var third=boss.Echo!.Position-Vector3.Up*.085f;
                if(route)
                {
                    Need(Flat(third-first).Length()<.8f,"actual current third note returned to first center");
                    Need((GuardianHint().Contains("Leave the third ring"))==!baseline,"actual final route instruction");
                }
                else if(oneWay)Need(Flat(third-first).Length()>4.8f,"actual safe route declined return");
                await Frames(2);
                if(route)Need(worldActors.GetNodeOrNull<Node3D>("ChoirSpentFirstMemory")==null,
                    "old spent marker retired before a new live danger occupies it");
                await WalkTo(third+line*3.12f);
                await ResolveNote(3,third,true);
                float resolved=time;
                var bossPosition=boss.A.Pos;
                Need(boss.NextArt>=thirdTime+5.2f-.02f&&boss.NextArt<=thirdTime+5.2f+.02f&&
                    boss.OpenUntil<=time&&boss.ParriedUntil<=time,
                    "original final cooldown and no added damage/launch bonus");
                bool earned=route&&!baseline;
                Need((GuardianTacticsHint(boss)?.Contains("Chorus broken")==true)==earned,
                    "actual earned-only stationary breath cue");
                if(earned)
                {
                    Need(boss.Windup<=0&&boss.Delay>=1.38f,"one existing Pounce-length breath");
                    int bhp=boss.Hp;
                    int expected=j.Stats.Damage(ArtPower(1),j.AttackStat(Discipline.Arts,Released,release.Segunda));
                    focus=boss;Attack(1);
                    Need(bhp-boss.Hp==expected&&boss.Hp>SignatureProgress.Gate(boss.Max),
                        "actual accepted punish deals ordinary damage, not a new multiplier");
                    for(int i=0;i<150&&time<resolved+1.4f-dt-.004f;i++)
                    {
                        await Tick();
                        Need(boss.Windup<=0&&boss.A.Pos.DistanceTo(bossPosition)<.015f&&boss.OpenUntil<=time,
                            "actual entire ordinary-length stationary opening, no extra vulnerability");
                    }
                    await Until(()=>boss.Windup>0||boss.A.Pos.DistanceTo(bossPosition)>.025f,30,
                        "actual ordinary guardian resumes at original breath expiry");
                    Need(time-resolved>=1.4f-dt-.005f&&GuardianTacticsHint(boss)?.Contains("Chorus broken")!=true,
                        "exact breath expiration, no extra hold");
                }
                else
                {
                    await Until(()=>boss.Windup>0||boss.A.Pos.DistanceTo(bossPosition)>.025f,75,
                        "old or unqualified ordinary guardian resumes");
                    Need(time-resolved<1.4f&&GuardianTacticsHint(boss)?.Contains("Chorus broken")!=true,
                        "nonqualifying paths keep original behavior, no free opening");
                }
                Need(j.Cleared==2&&boss.Hp>0,"no story reward or gate bypass");
                await Frames(2);
                Need(worldActors.GetNodeOrNull<Node3D>("ChoirSpentFirstMemory")==null,
                    "no spent marker remains past completed phrase");
                GD.Print($"CHOIR RETURN {stage} {(baseline?"baseline":"candidate")} earned={earned} wake={time-resolved:F3}s");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree().CreateTimer(.02),SceneTreeTimer.SignalName.Timeout);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("CHOIR RETURN ROUTE COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{KeyState(Key.Space,false);KeyState(Key.Ctrl,false);}
    }
}

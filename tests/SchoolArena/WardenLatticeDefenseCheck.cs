using Godot;
using System.IO;

namespace Adventure;

public partial class WardenLatticeDefenseCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/warden-lattice-defense-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Warden lattice defense profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckWardenLatticeDefense();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWardenLatticeDefense()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<8;sample++)
            {
                bool standing=sample==0,early=sample==1,late=sample==2,parry=sample==3,safe=sample==4,
                    blocked=sample==5,unlocked=sample==6,party=sample==7;
                stage=standing?"standing":early?"early Shift":late?"late Shift":parry?"late RMB":
                    safe?"safe Shift":blocked?"blocked Shift":unlocked?"unlocked late Shift":"staged offline roster";
                string seed=ProjectSettings.GlobalizePath("user://lattice-defense-"+sample+".json");
                // A staged guardian-ready high-level rematch, not a fabricated
                // gate or attack result. Every guardian begins at actual full HP.
                File.WriteAllText(seed,
                    """
                    {"Route":1,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,
                    "Realm":1,"Cleared":1,"Examined":[true,true,false],"Progress":[0,4,0]}
                    """);
                j=Journey.Load(seed);
                Need(j.Realm==1&&j.Route==1&&j.BossReady&&j.Level==100,"real guardian-ready rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("Warden Shino missing");
                Need(boss.Hp==boss.Max&&boss.Max==860,"actual full guardian");
                foreach(var f in foes.Where(f=>f!=boss)){f.Hp=0;f.A.Root.Hide();}
                var origin=boss.A.Pos;
                var cardinal=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+(a+a.Cross(Vector3.Up))*2.1f)&&
                    ClearTownPath(origin,origin+a*3)&&
                    ClearTownPath(origin+(a+a.Cross(Vector3.Up))*2.1f,origin+a*3));
                Need(cardinal!=Vector3.Zero,"real unobstructed close lattice locations");
                var diagonal=(cardinal+cardinal.Cross(Vector3.Up))*2.1f;
                // One initial placement. All post-gate moves use the real
                // CharacterBody, ground movement and paid Shift.
                body.Position=origin+diagonal;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-diagonal);time=10+30*sample;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=boss;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(origin,body.Position),"actual grounded close lane");
                bool holding=false;
                async Task Tick(Vector3 dir=default)
                {
                    await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=holding&&energy>0&&dodge<=0;
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=dodge>0?StepVelocity(dt,MovementInput()):dir.LimitLength(guard?3:6.4f);
                    v=Approach(v,dt);v.Y=FlightSpeed(dt);
                    if(dodge>0)v=PursuitVelocity(dt,v);
                    var before=body.Position;
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" remaining="+(boss.SignatureUntil-time)+" player="+body.Position+" boss="+boss.A.Pos);
                }
                using var art=new InputEventKey{Keycode=Key.Key1,Pressed=true};
                _UnhandledInput(art);
                Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&
                    boss.SignatureBeat==0&&boss.Sigil!=null,"accepted real art triggers full-HP health gate; hp="+boss.Hp);
                float deadline=boss.SignatureUntil,health=life;
                Need(!SignatureThreat(body.Position,boss.A.Pos,0),"actual first cross safe at diagonal");
                await Until(()=>boss.SignatureBeat==1,160,"real first beat resolves");
                Need(life==health&&boss.SignatureLocked&&boss.SignatureUntil==deadline&&
                    SignatureThreat(body.Position,boss.A.Pos,1),"same point becomes actual final X threat");
                if(safe)
                {
                    var target=origin+cardinal*3;
                    for(int i=0;i<70&&Flat(body.Position-target).Length()>.08f;i++)
                        await Tick(Flat(target-body.Position).Normalized()*6.4f);
                    Need(Flat(body.Position-target).Length()<.17f&&!SignatureThreat(body.Position,boss.A.Pos,1),
                        "actual walk from old refuge into final safe side");
                }
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged multi-member guard, not network simulation");
                }
                await Until(()=>boss.SignatureUntil-time<=(early?.72f:.095f),120,"actual final timing");
                Need(boss.SignatureLocked&&boss.SignatureBeat==1&&boss.SignatureUntil>time&&
                    boss.SignatureUntil==deadline,"exact unmodified native final clock");
                StaticBody3D? wall=null;
                if(blocked)
                {
                    var center=(body.Position+boss.A.Pos)*.5f+Vector3.Up;
                    wall=new StaticBody3D{Position=center,CollisionLayer=1,CollisionMask=0,
                        Rotation=Vector3.Up*Facing(Flat(boss.A.Pos-body.Position))};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(1.6f,2,.12f)}});
                    worldActors.AddChild(wall);
                    await Frames(3);
                    Need(!ClearTownPath(body.Position,boss.A.Pos)&&!SignatureThreat(body.Position,boss.A.Pos,1),
                        "actual physical cover removes threat despite geometric X");
                }
                if(unlocked)
                {
                    // Actual Tab toggle and no recent combat/focus. A live
                    // final signature threat must take immediate combat Shift.
                    using var tab=new InputEventKey{Keycode=Key.Tab,Pressed=true};
                    _UnhandledInput(tab);
                    Need(focus==null&&time>=combatUntil&&recovery<=0&&MovementCombat==!baseline,
                        "actual unlocked final threat only candidate enters combat step");
                }
                bool qualifies=!baseline&&(late||unlocked);
                float sp=energy,oldPerfect=perfectUntil;int cost=StepCost;
                var pressPos=body.Position;
                if(parry)
                {
                    using var button=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=true};
                    _UnhandledInput(button);holding=guard=true;
                }
                else if(!standing)
                {
                    using var shift=new InputEventKey{Keycode=Key.Shift,Pressed=true};
                    _UnhandledInput(shift);
                    Need(!unlocked||shiftPending==baseline,"actual immediate step versus old pending release");
                    using var up=new InputEventKey{Keycode=Key.Shift,Pressed=false};
                    _UnhandledInput(up);
                    Need(dodge>0&&Mathf.Abs(dodge-Footwork.Duration)<.001f,"actual paid Shift starts");
                    if(!unlocked||!baseline)
                        Need(Mathf.Abs(energy-(qualifies?Mathf.Min(100,sp-cost+22):sp-cost))<.02f,
                            "only common precision reward, actual paid SP "+sp+" -> "+energy);
                    Need((perfectUntil>oldPerfect&&counterTarget==boss)==qualifies&&
                        (!qualifies||precision=="Perfect dodge"),"actual same-source reward iff genuine closing threat");
                    Need(boss.SignatureUntil==deadline&&boss.SignatureLocked&&boss.SignatureBeat==1&&
                        boss.Hp==SignatureProgress.Gate(boss.Max),"precision never cancels or alters shield phrase");
                }
                float raw=26*FieldAtPlayer().Incoming;
                await Until(()=>boss.SignatureUntil<0,150,"actual final X resolves into normal stagger");
                holding=guard=false;
                Need(boss.SignatureBeat==0&&boss.Sigil==null&&boss.Hp==SignatureProgress.Gate(boss.Max)&&
                    Mathf.Abs(-boss.SignatureUntil-time-SignatureProgress.Recovery)<.02f,
                    "original 2.2 second stagger and undamaged gated HP");
                if(standing||early)
                    Need(Mathf.Abs(health-life-raw)<.08f,"actual standing/early Shift original raw damage; lost="+(health-life));
                else Need(life==health,"actual late defense or safe path has zero lost HP");
                bool earned=parry||qualifies;
                Need((counterTarget==boss&&perfectUntil>time)==earned&&
                    (!parry||precision=="Perfect parry"),"actual final precision parity only eligible timing");
                if(!standing&&!parry)
                    Need(Flat(body.Position-pressPos).Length()>.1f,"real CharacterBody step, no post-tell placement");
                if(late||parry)
                {
                    await Until(()=>dodge<=0,20,"ordinary step recovery before counter");
                    Need(body.Position.DistanceTo(boss.A.Pos)<=AttackBeat.Counter(Form).Range&&
                        ClearTownPath(body.Position,boss.A.Pos),"actual grounded counter reachable");
                    using var button=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
                    _UnhandledInput(button);
                    Need(pending?.Target==boss&&flow.Countering==earned,
                        "actual next LMB is precision counter only when earned");
                    int prior=boss.Hp;
                    await Until(()=>boss.Hp<prior,45,"actual accepted opening contact");
                    Need(boss.Hp>0?j.Cleared==1:j.Cleared>=2,"ordinary guardian clear only if actual damage defeats");
                    GD.Print($"WARDEN LATTICE DEFENSE {stage} actual followup={prior-boss.Hp} counter={earned}");
                }
                GD.Print($"WARDEN LATTICE DEFENSE {stage} {(baseline?"baseline":"candidate")} lost={health-life:F3} "+
                    $"earned={earned} displacement={Flat(body.Position-pressPos).Length():F2} sp={sp:F2}->{energy:F2}");
                if(wall!=null)wall.QueueFree();
                if(party)companions.Clear();
                await Frames(2);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("WARDEN LATTICE DEFENSE COMPLETE 8");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

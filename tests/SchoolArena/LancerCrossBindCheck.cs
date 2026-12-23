using Godot;
using System.IO;

namespace Adventure;

public partial class LancerCrossBindCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/lancer-cross-bind-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Gate Lancer crossing profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckLancerCrossBind();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckLancerCrossBind()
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
            for(int sample=0;sample<6;sample++)
            {
                bool crossed=sample==0,stand=sample==1,early=sample==2,single=sample==3,blocked=sample==4,party=sample==5;
                stage=crossed?"actual opposed lanes and physical exit":stand?"standing both original thrusts":
                    early?"early exit before opposed pair":single?"actual single Gate Lancer":
                    blocked?"actual solid obstruction between opposed sources":"staged roster change after real pair lock";
                int tier=single?10:64;
                string seed=ProjectSettings.GlobalizePath("user://lancer-"+sample+".json");
                int[] receipts=new int[Contracts.Count];
                for(int t=8;t<tier;t+=2)receipts[(t-8)/2]=3;
                receipts[(tier-8)/2]=1;
                // Explicit prior ladder/first-wave checkpoint only; actual
                // current authored foes and attacks must be earned normally.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=90,Training=3,OriginStep=3,Realm=1,Cleared=3,
                    ContractReceipts=receipts
                }));
                companions.Clear();j=Journey.Load(seed);
                Need(j.CanPlayContract(tier)&&j.ContractStep(tier)==1,"actual staged middle-wave eligibility");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();await Frames(4);
                LoadContractWave(tier,1,true);await Frames(4);EquipStyle(1);
                var pack=foes.Where(f=>f.ContractKind>=0).ToArray();
                Need(pack.Length==(single?1:2)&&pack.All(f=>f.ContractKind==5&&f.Hp==f.Max&&
                    f.ContractStats==Contracts.Enemy(tier,5)&&!f.Heavyweight&&!f.ContractElite),
                    "actual full HP authored Gate Lancer pack");
                var first=pack[0];var second=single?null:pack[1];
                foreach(var other in foes.Where(f=>!pack.Contains(f))){other.Hp=0;other.A.Root.Hide();}
                var axis=single?Vector3.Back:Flat(second!.A.Pos-first.A.Pos).Normalized();
                var middle=single?first.A.Pos+axis*2.5f:first.A.Pos.Lerp(second!.A.Pos,.5f);
                var side=axis.Cross(Vector3.Up);
                Need(ClearTownPath(first.A.Pos,middle)&&ClearTownPath(middle,middle+side*6.3f),
                    "actual opened clear midpoint and lateral route");
                // One genuine allowed initial placement between the authored
                // actors; after lock, every movement is native controller motion.
                body.Position=middle;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=null;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(first)&&(single||Engaged(second!)),"actual grounded engaged pair");
                async Task Tick(Vector3 planar=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=dodge>0?StepVelocity(dt,MovementInput()):planar;
                    v=Approach(v,dt);v.Y=FlightSpeed(dt);
                    if(dodge>0)v=PursuitVelocity(dt,v);
                    var before=body.Position;
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    foreach(var f in pack)if(f.Hp>0&&foes.Contains(f))TickFoe(f,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" body="+body.Position+" first="+first.Windup+" second="+second?.Windup);
                }
                await Until(()=>first.Windup>0,80,"actual initial Lancer thrust commits");
                Need(first.Warning!=null&&Mathf.Abs(first.Duration-.95f)<.001f&&first.Pattern.Width==1.4f&&
                    first.Pattern.Recovery==1.45f&&InsideAttack(first),"original exact first locked lane");
                var firstMark=first.ContractCenter;float firstHeading=first.ContractHeading;float committed=time;
                int fHp=first.Hp;int sHp=second?.Hp??0;
                if(early)
                {
                    for(int i=0;i<75&&Flat(body.Position-middle).Length()<3&&first.Windup>0;i++)
                        await Tick(side*6.4f);
                    Need(!ContractThreat(first,body.Position),"actual early lateral escape from first");
                }
                if(!single)
                {
                    await Until(()=>second!.Windup>0,90,"actual staggered second lane commits");
                    Need(second!.Warning!=null&&first.Windup>0&&second.Duration==.95f&&
                        first.Windup<=.29f&&second.Windup>.9f,"actual existing attack overlap scheduler");
                    if(!early)
                    {
                        var a=Vector3.Forward.Rotated(Vector3.Up,first.ContractHeading);
                        var b=Vector3.Forward.Rotated(Vector3.Up,second.ContractHeading);
                        Need(a.Dot(b)<-.9f&&ContractThreat(first,second.A.Pos)&&ContractThreat(second,first.A.Pos)&&
                            ClearTownPath(first.A.Pos,second.A.Pos)&&InsideAttack(first)&&InsideAttack(second),
                            "actual two opposed locked lanes through real actor origins");
                        Need((ContractThreatHint()?.Contains("Crossed lances")==true)==!baseline,
                            "actual pair cue before physical movement");
                    }
                    else Need(!ContractThreat(second,first.A.Pos)&&ContractThreatHint()?.Contains("Crossed lances")!=true,
                        "actual earlier escape causes second aimed lane not opposed through first");
                }
                else Need(ContractThreatHint()?.Contains("Crossed lances")!=true,"single genuine Lancer has no pairing");
                StaticBody3D? wall=null;
                if(blocked)
                {
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=first.A.Pos+axis*1.2f+Vector3.Up*1.25f,
                        Rotation=Vector3.Up*Facing(axis)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2,2.5f,.18f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    Need(!ClearTownPath(first.A.Pos,second!.A.Pos)&&ContractThreatHint()?.Contains("Crossed lances")!=true,
                        "actual solid source separation removes bind cue");
                }
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2&&ContractThreatHint()?.Contains("Crossed lances")!=true,
                        "staged roster after real locks, no actual network simulation");
                }
                float hp=life;float incoming=FieldAtPlayer().Incoming;
                var secondWarning=second?.Warning;
                float secondPriorImpact=second?.LastImpact??0;
                if(!stand&&!early)
                {
                    await Until(()=>first.Windup<=.235f,100,"actual late physical exit window");
                    Need(first.Windup>Footwork.Duration&&body.IsOnFloor(),"step starts before perfect-dodge window");
                    // A real paid side step with no targeting orbit. Even a
                    // normal non-perfect Shift qualifies only by ground motion.
                    focus=null;yaw=Facing(axis);
                    KeyState(Key.D,true);Dodge();
                    Need(dodge>0&&counterTarget==null,"actual non-perfect paid movement");
                    for(int i=0;i<40&&dodge>0;i++)await Tick();
                    KeyState(Key.D,false);
                    Need(body.IsOnFloor()&&Flat(body.Position-middle).Length()>1.45f&&
                        !ContractThreat(first,body.Position)&&(single||!ContractThreat(second!,body.Position)),
                        "actual physically outside every locked lane on ground");
                }
                await Until(()=>first.Windup<=0,120,"actual first original thrust resolves");
                Need(first.Warning==null&&first.LastImpact>=committed&&first.ContractCenter==firstMark&&
                    first.ContractHeading==firstHeading&&first.Hp==fHp,
                    "one unchanged first committed impact, no friendly damage or retarget");
                Need(stand?Mathf.Abs(hp-life-first.ContractStats.Damage*incoming)<.08f:life==hp,
                    "actual original standing raw or genuine physical safe exit");
                if(!single)
                {
                    bool earned=crossed&&!baseline;
                    Need(second!.Hp==sHp&&second.LastImpact==secondPriorImpact,
                        "no friendly damage or phantom second impact");
                    if(earned)
                    {
                        Need(second.Warning==null&&second.Windup<=0&&second.Delay is >=.665f and <=.701f,
                            "actual second warning interrupted only, original .7 cancellation recovery");
                        Need(!second.Exposed&&second.ExposedUntil<=time,"no added vulnerability");
                        float wait=second.Delay;
                        float began=time;
                        await Until(()=>second.Windup>0,180,"actual ordinary second Lancer resumes after bind");
                        Need(time-began>=wait-dt-.004f&&second.Duration==.95f,
                            "same ordinary next warning, no cooldown reset");
                    }
                    else
                    {
                        Need(second.Warning==secondWarning&&second.Windup>0,
                            "old or nonqualifying second warning stays committed");
                        if(stand)
                        {
                            hp=life;
                            await Until(()=>second.Windup<=0,100,"actual original second thrust resolves");
                            Need(Mathf.Abs(hp-life-second.ContractStats.Damage*FieldAtPlayer().Incoming)<.08f&&
                                second.LastImpact>secondPriorImpact,"actual old second full damage retained");
                        }
                    }
                    GD.Print($"LANCER CROSS {stage} {(baseline?"baseline":"candidate")} earned={earned} secondDelay={second.Delay:F3} life={life:F2}");
                }
                else GD.Print("LANCER CROSS real single thrust escaped with no pairing");
                if(wall!=null){wall.QueueFree();await Frames(3);}
                companions.Clear();
                if(crossed)
                {
                    int priorXp=j.Xp,priorLevel=j.Level;
                    // Real remaining middle wave via existing attacks and
                    // native pursuit. No injected damage or free checkpoint.
                    for(int i=0;i<1700&&pack.Any(f=>f.Hp>0);i++)
                    {
                        var foe=pack.First(f=>f.Hp>0);
                        focus=foe;yaw=Facing(Flat(foe.A.Pos-body.Position));
                        var delta=Flat(foe.A.Pos-body.Position);
                        if(recovery<=0&&dodge<=0&&cooldown[0]<=0&&foe.A.Pos.DistanceTo(body.Position)<=20)Attack(1);
                        else if(recovery<=0&&dodge<=0&&foe.A.Pos.DistanceTo(body.Position)<=3.25f)Attack(0);
                        if(dodge<=0&&dash<=0&&pack.Any(f=>f.Hp>0&&f.Windup is >0 and <.14f&&InsideAttack(f)))
                        {
                            KeyState(Key.D,true);Dodge();
                        }
                        if(dodge<=0)KeyState(Key.D,false);
                        await Tick(delta.Length()>2?delta.Normalized()*4.5f:Vector3.Zero);
                    }
                    KeyState(Key.D,false);
                    Need(pack.All(f=>f.Hp<=0),"real remaining Lancer group defeated");
                    TickContracts();
                    Need(j.ContractStep(tier)==2&&contractStep==2&&
                        (j.Level>priorLevel||j.Xp>priorXp),"actual original one middle checkpoint reward");
                }
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("LANCER CROSS BIND COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{KeyState(Key.D,false);}
    }
}

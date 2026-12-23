using Godot;
using System.IO;

namespace Adventure;

public partial class SilentChorusImpactCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/silent-chorus-impact-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Silent chorus test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckSilentChorusImpact();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSilentChorusImpact()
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
                bool safe=sample==0,standing=sample==1,air=sample==2,party=sample==3;
                stage=safe?"physical refuge route":standing?"ground danger":air?"real height escape":"offline roster control";
                string seed=ProjectSettings.GlobalizePath("user://silent-chorus-"+sample+".json");
                // Legal guardian-ready high-level rematch checkpoint. The
                // health gate is crossed by the real paid native art, not
                // by changing the boss's HP or assigning a signature state.
                File.WriteAllText(seed,
                    """
                    {"Route":1,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,
                    "Realm":2,"Cleared":2,"Examined":[true,true,true],"Progress":[0,0,4]}
                    """);
                j=Journey.Load(seed);Need(j.Realm==2&&j.BossReady&&j.Level==100,"actual Bone Choir rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("Bone Choir missing");
                Need(boss.Hp==boss.Max&&boss.Max==1440,"actual full authored Bone Choir HP");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                var center=boss.A.Pos;
                Vector3 Ref(int beat,int index)
                {
                    var p=SignatureProgress.Refuge(beat,index);
                    return center+new Vector3(p.X,0,p.Y);
                }
                int refuge=Enumerable.Range(0,3).FirstOrDefault(i=>
                    ClearTownPath(center,Ref(0,i))&&ClearTownPath(center,Ref(1,i))&&
                    ClearTownPath(Ref(0,i),Ref(1,i)),-1);
                Need(refuge>=0,"real clear six-metre refuge transition");
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+a*1.4f)&&ClearFlightPath(center+a*1.4f,center+a*1.4f+Vector3.Up*6));
                Need(dir!=Vector3.Zero,"real open center/altitude sample");
                // One initial placement. Both post-gate beats and actual
                // route/height responses use the CharacterBody only.
                body.Position=safe?Ref(0,refuge):center+dir*1.4f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+30*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                yaw=Facing(Flat(center-body.Position));
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,center),"actual close grounded arena");
                using var art=new InputEventKey{Keycode=Key.Key4,Pressed=true};
                _UnhandledInput(art);
                Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&
                    boss.SignatureBeat==0&&boss.Sigil!=null,"actual art from full HP enters Silent chorus; hp="+boss.Hp);
                float deadline=boss.SignatureUntil;
                if(party)
                {
                    // Explicitly staged roster boundary; no remote packet or
                    // network delivery claimed. Party presentation stays old.
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                }
                async Task Tick(Vector3 motion=default,bool rise=false)
                {
                    KeyState(Key.Space,rise);
                    await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    bool combat=MovementCombat;
                    energy=Flying&&combat?Mathf.Max(0,energy-dt*FlightProgress.SpiritDrain(j.Movement.Control)):
                        Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=Approach(motion.LimitLength(6.4f),dt);v.Y=FlightSpeed(dt);
                    v=Traverse(v,motion.Normalized(),dt,false,combat);
                    bool wasAirborne=!body.IsOnFloor();var before=body.Position;
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor()){if(Flying&&(!traversal.TakingOff||wasAirborne))TouchDown();flow.Land();}
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                if(air)
                {
                    for(int i=0;i<30&&recovery>0;i++)await Tick();
                    using var fly=new InputEventKey{Keycode=Key.F,Pressed=true};
                    _UnhandledInput(fly);
                    Need(Flying,"actual F launches before signature impact");
                    for(int i=0;i<110&&body.Position.Y<4.2f;i++)await Tick(default,true);
                    await Tick();
                    Need(Flying&&body.Position.Y>3.9f&&!body.IsOnFloor()&&
                        Flat(body.Position-center).Length()<2&&boss.SignatureBeat==0,
                        "actual Space ascends above native vertical danger band before first beat");
                }
                int observed=0;float totalLoss=0;
                for(int beat=0;beat<2;beat++)
                {
                    Need(boss.SignatureBeat==beat&&boss.SignatureLocked&&boss.SignatureUntil==deadline,
                        "actual unchanged signature clock and committed beat");
                    if(safe&&beat==1)
                    {
                        var target=Ref(beat,refuge);
                        for(int i=0;i<110&&Flat(body.Position-target).Length()>.08f;i++)
                            await Tick(Flat(target-body.Position).Normalized()*6.4f);
                        Need(Flat(body.Position-target).Length()<.18f&&!SignatureThreat(body.Position,center,beat),
                            "actual five-metre walk reaches changed refuge before its deadline");
                    }
                    float limit=SignatureProgress.Remaining(2,beat+1);
                    for(int i=0;i<180&&boss.SignatureUntil-time-limit>dt*1.6f&&boss.SignatureBeat==beat;i++)await Tick();
                    Need(boss.SignatureLocked&&boss.SignatureBeat==beat&&boss.SignatureUntil==deadline,
                        "capture immediately before real impact");
                    var here=body.Position-center;
                    bool danger=standing||party;
                    Need(SignatureThreat(body.Position,center,beat)==danger,
                        "actual native safe/danger at contact; pos="+body.Position+" beat="+beat);
                    if(air)Need(Mathf.Abs(here.Y)>2.25f&&SignatureProgress.Hits(2,beat,here.X,0,here.Z)&&
                        !SignatureProgress.Hits(2,beat,here.X,here.Y,here.Z),
                        "real elevation avoids actual danger XY, not an in-plane refuge");
                    var priorRoot=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    var priorWorld=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    float hp=life,incoming=FieldAtPlayer().Incoming;
                    for(int i=0;i<4&&boss.SignatureLocked&&boss.SignatureBeat==beat;i++)await Tick();
                    Need(beat==0?boss.SignatureBeat==1&&boss.SignatureLocked&&boss.SignatureUntil==deadline:
                        boss.SignatureUntil<0&&boss.SignatureBeat==0&&boss.Sigil==null&&
                            Mathf.Abs(-boss.SignatureUntil-time-SignatureProgress.Recovery)<.02f,
                        "actual next beat or original 2.2 second stagger");
                    Need(danger?Mathf.Abs(hp-life-30*incoming)<.08f:life==hp,
                        "unchanged actual 30 damage, safe refuge or altitude; lost="+(hp-life));
                    Need(boss.Hp==SignatureProgress.Gate(boss.Max),"no visual attack or alternate damage authority");
                    totalLoss+=hp-life;
                    var rings=GetChildren().OfType<MeshInstance3D>().Where(m=>!priorRoot.Contains(m.GetInstanceId())&&
                        m.Mesh is TorusMesh t&&Mathf.Abs(t.OuterRadius-2)<.001f).ToArray();
                    var impacts=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!priorWorld.Contains(m.GetInstanceId())&&
                        m.Name.ToString().StartsWith("Guardian_SilentChorusImpact",StringComparison.Ordinal)).ToArray();
                    var retired=new List<MeshInstance3D>();
                    if(baseline||party)
                    {
                        Need(rings.Length==3&&impacts.Length==0,"old three rings located in the safe refuges");
                        for(int i=0;i<3;i++)
                            Need(rings.Count(r=>r.Position.IsEqualApprox(Ref(beat,i)+Vector3.Up*.2f))==1,
                                "legacy pulse really centers on actual safe hole");
                        retired.AddRange(rings);
                    }
                    else
                    {
                        Need(rings.Length==0&&impacts.Length==1,"one actual committed danger-mask impact instead of safe rings");
                        var m=impacts[0];var mat=(ShaderMaterial)m.MaterialOverride;
                        Need(m.Mesh is PlaneMesh plane&&plane.Size.IsEqualApprox(Vector2.One*22)&&
                            m.GlobalPosition.IsEqualApprox(center+Vector3.Up*.135f)&&
                            mat.GetShaderParameter("shape").AsInt32()==3&&
                            mat.GetShaderParameter("realm").AsInt32()==2&&
                            mat.GetShaderParameter("beat").AsInt32()==beat&&
                            mat.GetShaderParameter("radius").AsSingle()==11&&
                            mat.GetShaderParameter("refuge_size").AsSingle()==SignatureProgress.Shelter,
                            "actual floor dimensions and committed beat, not next beat");
                        var c=new Vector2[3];
                        for(int i=0;i<3;i++)
                        {
                            c[i]=mat.GetShaderParameter("c"+(i+1)).AsVector2();
                            var r=SignatureProgress.Refuge(beat,i);
                            Need(c[i].IsEqualApprox(new(r.X,r.Y)),"actual rotating refuge mask center");
                        }
                        Need(mat.Shader.Code.Contains("d=max(d,refuge_size-nearest)")&&
                            mat.Shader.Code.Contains("if(d>0.)discard"),"live shader excludes actual holes, not fill");
                        // Compare the native owner's actual uniform shape to
                        // the authority over non-edge samples. This is a
                        // structural mask proof, not a headless pixel claim.
                        for(int x=-22;x<=22;x++)for(int z=-22;z<=22;z++)
                        {
                            var p=new Vector2(x*.5f,z*.5f);
                            float d=Mathf.Max(p.Length()-mat.GetShaderParameter("radius").AsSingle(),
                                mat.GetShaderParameter("refuge_size").AsSingle()-c.Min(r=>r.DistanceTo(p)));
                            Need(Mathf.Abs(d-SignatureProgress.SignedDistance(2,beat,p.X,p.Y))<.0001f,
                                "danger-mask uniform parity");
                        }
                        retired.Add(m);
                    }
                    GD.Print($"SILENT CHORUS {stage} {(baseline?"baseline":"candidate")} beat={beat} "+
                        $"raw={hp-life:F2} y={here.Y:F2} rings={rings.Length} dangerMasks={impacts.Length}");
                    await Frames(25);
                    Need(retired.All(m=>!GodotObject.IsInstanceValid(m)),"actual one-shot impact retires");
                    observed++;
                }
                Need(observed==2&&j.Cleared==2&&boss.Hp==SignatureProgress.Gate(boss.Max),
                    "both real signature beats without guardian reward bypass");
                if(air)EndFlight();if(party)companions.Clear();
                KeyState(Key.Space,false);
                GD.Print($"SILENT CHORUS {stage} complete totalLoss={totalLoss:F2}");
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("SILENT CHORUS IMPACT COMPLETE 8");GetTree().Quit();
        }
        catch(Exception ex){KeyState(Key.Space,false);GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

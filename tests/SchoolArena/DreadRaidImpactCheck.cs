using Godot;
using System.IO;
namespace Adventure;

public partial class DreadRaidImpactCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/dread-raid-impact-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Dread raid fixture.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckDreadRaidImpact(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckDreadRaidImpact()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            int checkedWaves=0;
            for(int realm=0;realm<3;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://dread-"+realm+".json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=realm,Cleared=3,RaidFlags=7
                }));
                j=Journey.Load(file);Need(j.RaidCleared&&j.Realm==realm&&j.Cleared==3,"actual Dread unlocked profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(realm==0)SetupNetwork();
                await Frames(4);
                SpawnRaid(true);time=20+realm*40;raidAbandon=time+75;
                PublishRaid();
                var boss=raidBoss??throw new InvalidOperationException("Dread boss not spawned");
                foreach(var other in foes.Where(x=>x!=boss)){other.Hp=0;other.A.Root.Hide();}
                life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                void Tick(){time+=dt;TickRaid(dt);}
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                void LinkSolo()
                {
                    Place(SealSite(0));Tick();
                    Need(raidView.Phase==RaidPhase.Seals&&raidView.Relay&&raidView.Lights==1,
                        "actual first solo seal");
                    Place(SealSite(1));Tick();
                    Need(raidView.Phase is RaidPhase.Retreat or RaidPhase.Gather&&raidView.Lights==3,
                        "actual second solo seal starts wave");
                }
                async Task CheckImpact(RaidPhase phase,int beat,bool dangerous)
                {
                    var previous=raidView;
                    Need(previous.Phase==phase,"actual prior committed phase");
                    Vector3 sample=Vector3.Zero;
                    bool found=false;
                    // Pick real non-boundary dangerous or safe offsets within
                    // the circle, then place at height 3 m. Dread applies at
                    // every height, ordinary raid blasts do not use this test.
                    for(int x=-8;x<=8&&!found;x++)
                        for(int z=-8;z<=8&&!found;z++)
                        {
                            if(x*x+z*z>90)continue;
                            if(RaidProgress.Threat(realm,phase,beat,x,z)==dangerous&&
                                RaidProgress.Threat(realm,phase,beat,x+.08f,z-.08f)==dangerous)
                            {sample=new Vector3(x,3,z);found=true;}
                        }
                    Need(found,"actual safe/danger offset");
                    Place(RaidSite+sample);life=MaxLife;guard=false;ward=dodge=0;
                    time=previous.Until-2*dt;Tick();
                    Need(raidView==previous,"same existing warning deadline");
                    float before=life;
                    var rootBefore=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    var arenaBefore=raidArena.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    Tick();if(raidView==previous)Tick(); // float boundary at native dt
                    Need(raidView!=previous&&(dangerous?life<before:life==before),"actual full-height Dread damage gate");
                    MeshInstance3D impact;
                    if(baseline)
                    {
                        impact=GetChildren().OfType<MeshInstance3D>().Single(m=>!rootBefore.Contains(m.GetInstanceId())&&
                            m.Mesh is TorusMesh torus&&Mathf.Abs(torus.OuterRadius-2f)<.001f);
                        Need(impact.Mesh is TorusMesh,"old generic full circle on every prior pattern");
                    }
                    else
                    {
                        impact=raidArena.GetChildren().OfType<MeshInstance3D>().Single(m=>!arenaBefore.Contains(m.GetInstanceId())&&
                            m.Name.ToString().StartsWith("DreadRaid_Impact",StringComparison.Ordinal));
                        var mat=(ShaderMaterial)impact.MaterialOverride;
                        int shape=phase==RaidPhase.Retreat?0:phase==RaidPhase.Gather?1:3;
                        Need(mat.GetShaderParameter("shape").AsInt32()==shape&&mat.GetShaderParameter("realm").AsInt32()==realm&&
                            mat.GetShaderParameter("beat").AsInt32()==beat,"actual prior wave/echo, not newly received beat");
                        Need(impact.GlobalPosition.IsEqualApprox(RaidSite+Vector3.Up*(sample.Y+.135f))&&
                            impact.Mesh is PlaneMesh plane&&plane.Size.IsEqualApprox(Vector2.One*22),
                            "full-height viewer plane and original 11m footprint");
                        Need(mat.GetShaderParameter("radius").AsSingle()==11&&
                            mat.GetShaderParameter("retreat_radius").AsSingle()==5&&
                            Mathf.Abs(mat.GetShaderParameter("gather_inner").AsSingle()-2.35f)<.001f&&
                            Mathf.Abs(mat.GetShaderParameter("bar").AsSingle()-SignatureProgress.Bar)<.001f&&
                            Mathf.Abs(mat.GetShaderParameter("refuge_size").AsSingle()-SignatureProgress.Shelter)<.001f,
                            "exact original authoritative shape parameters");
                        var band=SignatureProgress.Band(beat,TollPattern.Returning);
                        Need(mat.GetShaderParameter("band").AsVector2().IsEqualApprox(new(band.Inner,band.Outer))&&
                            mat.GetShaderParameter("return_disc").AsSingle()==band.Disc,"exact returning toll shape");
                        for(int i=0;i<3;i++)
                        {
                            var p=SignatureProgress.Refuge(beat,i);
                            Need(mat.GetShaderParameter("c"+(i+1)).AsVector2().IsEqualApprox(new(p.X,p.Y)),
                                "actual rotating refuge centers");
                        }
                    }
                    GD.Print($"DREAD IMPACT {(baseline?"BASELINE":"PASS")} realm={realm} phase={phase} beat={beat} danger={dangerous} damage={before-life:F2}");
                    await Frames(24);Need(!GodotObject.IsInstanceValid(impact),"original impact lifetime cleanup");
                    checkedWaves++;
                }
                LinkSolo();
                await CheckImpact(RaidPhase.Retreat,0,false);
                Need(raidView.Phase==RaidPhase.Echo&&RaidBeat==0,"first half real echo");
                await CheckImpact(RaidPhase.Echo,0,true);
                Need(raidView.Phase==RaidPhase.Exposed,"real first opening");
                // Place the fixture one HP above the real gate, then use
                // actual accepted art to start the authored second-half seals.
                boss.Hp=boss.Max/2+1;life=MaxLife;energy=100;focus=boss;
                Place(RaidSite+Vector3.Back*3f);Array.Clear(cooldown);recovery=0;
                Need(RaidVulnerable(body.Position)&&ClearTownPath(body.Position,boss.A.Pos),"real Dread opening");
                Attack(1);
                Need(boss.Hp==boss.Max/2&&raidView.Phase==RaidPhase.Seals&&raidView.Second,
                    "real damage crosses second-half gate");
                LinkSolo();
                await CheckImpact(RaidPhase.Gather,0,false);
                Need(raidView.Phase==RaidPhase.Echo&&RaidBeat==0,"second half echo one");
                await CheckImpact(RaidPhase.Echo,0,false);
                Need(raidView.Phase==RaidPhase.Echo&&RaidBeat==1,"second half fresh echo two");
                await CheckImpact(RaidPhase.Echo,1,true);
                Need(raidView.Phase==RaidPhase.Exposed,"real second opening");
                ResetRaid();await FlushRaid();

                // No sockets or remote authority. Derive a real 2-person
                // state with the authoritative core, then feed only the
                // current view into the existing receiver-side renderer.
                SpawnRaid(true);
                raid.BeginSeals(time,true);
                raid.Tick(time,2,3);raid.Tick(raid.Until,2,0);
                Need(CurrentRaidView.Phase==RaidPhase.Echo&&raidView.Phase==RaidPhase.Waiting,
                    "real late party snapshot with no preceding view");
                var priorRoot=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                SetRaidView(CurrentRaidView);
                bool fake=GetChildren().OfType<MeshInstance3D>().Any(m=>!priorRoot.Contains(m.GetInstanceId())&&m.Mesh is TorusMesh);
                bool shaped=raidArena.GetChildren().Any(m=>m.Name.ToString().StartsWith("DreadRaid_Impact"));
                Need(raidEcho is {Visible:true}&&(baseline?fake:!fake&&!shaped)&&
                    (baseline?raidBoss!.A.Swing>0:raidBoss!.A.Swing==0),
                    "catch-up paints current warning, not a fictitious just-resolved attack");
                GD.Print($"DREAD LATE PARTY {(baseline?"BASELINE":"PASS")} realm={realm} fakeImpact={fake}");
                ResetRaid();await FlushRaid();

                // Ordinary Bell Eater intentionally retains its old
                // rendering and timing; the new branch is Dread-only.
                SpawnRaid(false);
                raid.BeginSeals(time,false);raid.Tick(time,1,3);raid.Tick(raid.Until,1,0);
                Need(CurrentRaidView.Phase==RaidPhase.Exposed,"ordinary raid actual opening");
                priorRoot=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                SetRaidView(CurrentRaidView);
                Need(GetChildren().OfType<MeshInstance3D>().Any(m=>!priorRoot.Contains(m.GetInstanceId())&&m.Mesh is TorusMesh)&&
                    !raidArena.GetChildren().Any(m=>m.Name.ToString().StartsWith("DreadRaid_Impact")),
                    "normal raid keeps original presentation");
                ResetRaid();await FlushRaid();
            }
            GD.Print($"DREAD IMPACT {(baseline?"BASELINE":"POST")} COMPLETE {checkedWaves}/15 + late party 3");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        async Task FlushRaid(){await Frames(24);}
    }
}

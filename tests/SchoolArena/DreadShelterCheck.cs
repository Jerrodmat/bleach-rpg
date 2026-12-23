using Godot;
using System.IO;

namespace Adventure;

public partial class DreadShelterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/dread-shelter-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Dread Shelter authority test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckDreadShelter();}).CallDeferred();
    }
}

public partial class Expedition
{
    // Only the disposable QA source overlay implements this marker and
    // replaces the final RPC dispatch boundary with a local recorder. The
    // production patch contains none of this seam. Never pretend staged
    // peer snapshots are an actual connected party or packet delivery.
    partial void DreadShelterQaMarker(ref bool overlay);
    bool QaDreadCaptureEnabled;
    readonly List<(long Id,float Damage,int Actor)> QaDreadRecipients=new();

    protected async Task CheckDreadShelter()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            bool overlay=false;DreadShelterQaMarker(ref overlay);
            Need(overlay,"disposable recipient-capture overlay required; no network traffic");
            QaDreadCaptureEnabled=true;
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<4;sample++)
            {
                bool early=sample==1,wrongBuild=sample==2,solo=sample==3;
                stage=early?"early guard":wrongBuild?"no Shelter build":solo?"actual solo parry":"actual host perfect Shelter";
                string seed=ProjectSettings.GlobalizePath("user://dread-shelter-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=0,
                    Cleared=3,Examined=new[]{true,true,true},RaidFlags=7
                }));
                j=Journey.Load(seed);Need(j.RaidCleared&&j.Cleared==3,"actual Dread unlocked checkpoint");
                if(!wrongBuild)
                    Need(j.EquipPlans(default,default,false,new TrainingPlan(new Build(0,0,8,0),TrainingSignature.Shelter),default)&&
                        j.ActiveSignature==TrainingSignature.Shelter,"actual valid Hakuda Shelter build equipped");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(sample==0)SetupNetwork();await Frames(4);
                StartRaid(true);
                Need(RaidActive&&raid.Dread,"actual normal unlocked Dread encounter");
                var boss=raidBoss??throw new InvalidOperationException("Dread boss missing");
                Need(boss.Hp==boss.Max&&boss.Max==RaidProgress.Health(0,true),"actual full authored Last Toll");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                // One actual initial player placement at the first seal.
                // Partner coordinates are staged received-host snapshots;
                // no remote connections, sockets or faked parry outcome.
                body.Position=SealSite(0);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+40*sample;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&LocalId==1,"actual floor and isolated default local peer");
                if(!solo)
                {
                    Online=OnlineHost=true;
                    companions[1]=LocalPartyMember();
                    PartyMember Snapshot(Vector3 location)=>new(){
                        Position=location,Hp=1000,MaxHp=1000,Level=100,Form=2,Route=2,Cleared=3
                    };
                    // One actual other-seal snapshot gives ordinary legal
                    // multi-member seal occupancy; remaining positions all
                    // lie inside the existing raid arena.
                    companions[2]=Snapshot(SealSite(1));
                    companions[3]=Snapshot(RaidSite+Vector3.Left*2.8f);
                    companions[4]=Snapshot(RaidSite+Vector3.Right);
                }
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward-=dt;dodge-=dt;dash-=dt;
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    guard=holding&&energy>0&&dodge<=0;
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();TickRaid(dt);
                }
                async Task Walk(Vector3 p,int max=170)
                {
                    for(int i=0;i<max&&Flat(p-body.Position).Length()>.08f;i++)
                        await Tick(Flat(p-body.Position).Normalized()*6.4f);
                    Need(Flat(p-body.Position).Length()<.25f&&body.IsOnFloor(),"actual raid floor walk");
                }
                await Tick();
                if(solo)
                {
                    Need(raidView.Phase==RaidPhase.Seals&&raidView.Lights==1,"real solo first seal");
                    await Walk(SealSite(1));
                }
                Need(raidView.Phase==RaidPhase.Retreat&&raidView.Lights==3,"real native two-seal commitment");
                var retreat=raidView;
                if(!solo)
                {
                    // Authoritative geometry sample: id2 is closer but safe,
                    // id3 is a living threatened ally within 4m, id4 is
                    // threatened but outside 4m. All are actual raid bounds.
                    companions[2].Position=RaidSite+Vector3.Left*5.3f;
                    await Walk(RaidSite+Vector3.Left*4.6f);
                    Need(companions[2].Position.DistanceTo(body.Position)<companions[3].Position.DistanceTo(body.Position)&&
                        companions[3].Position.DistanceTo(body.Position)<4&&companions[4].Position.DistanceTo(body.Position)>4,
                        "actual closer safe / near danger / distant danger snapshot geometry");
                }
                else await Walk(RaidSite+Vector3.Right*4.6f);
                bool Threat(Vector3 p)=>RaidProgress.Threat(0,RaidPhase.Retreat,0,p.X-RaidSite.X,p.Z-RaidSite.Z);
                Need(Threat(body.Position)&&raidView.Phase==RaidPhase.Retreat,"actual player in full-height threat");
                if(!solo)Need(!Threat(companions[2].Position)&&Threat(companions[3].Position)&&Threat(companions[4].Position),
                    "same actual Retreat predicate sees right recipients");
                bool cue=RaidHint()?.Contains("Time RMB · Shelter")==true;
                Need(cue==(!baseline&&!wrongBuild&&!solo),"actual appropriate live Shelter prompt");
                if(early)
                {
                    Need(retreat.Until-time>.28f,"early guard before actual precision window");
                    GuardCancel();holding=true;
                }
                else
                {
                    for(int k=0;k<200&&retreat.Until-time>.066f;k++)await Tick();
                    Need(raidView.Phase==RaidPhase.Retreat&&retreat.Until-time>0,"actual last-moment native guard before wave");
                    GuardCancel();holding=true;
                }
                float hp=life,priorPerfect=perfectUntil;
                float chip=RaidProgress.DreadWaveDamage(0)*FieldAtPlayer().Incoming*.3f;
                QaDreadRecipients.Clear();
                for(int k=0;k<200&&raidView.Phase==RaidPhase.Retreat;k++)await Tick();
                holding=false;guard=false;
                Need(raidView.Phase==RaidPhase.Echo&&raidView.Round==1&&RaidBeat==0,"actual existing wave resolves to same echo");
                if(early)
                {
                    // precision is a presentation label and ResetFlow does
                    // not clear it between isolated builds. Prove a fresh
                    // parry by its actual timestamp/source/counter, not by
                    // whether an old label remains from the prior sample.
                    Need(Mathf.Abs((hp-life)-chip)<.08f&&perfectUntil==priorPerfect&&counterTarget==null&&
                        flow.CounterUntil<=time&&shelterSource==null,
                        $"actual early guard chip, no new precision token: loss={hp-life:F2}/{chip:F2} " +
                        $"perfect={perfectUntil:F3}/{priorPerfect:F3} counter={flow.CounterUntil:F3} staleLabel={precision}");
                }
                else Need(life==hp&&precision=="Perfect parry"&&counterTarget==boss&&perfectUntil>time,
                    "actual same-source perfect parry from native Hurt, not a simulated outcome");
                if(solo)
                {
                    Need(ward>.95f&&QaDreadRecipients.Count==0,"ordinary solo one-second ward preserved, no party dispatch");
                    GD.Print("DREAD SHELTER solo ward actual precision pass");
                }
                else
                {
                    var expected=baseline||early||wrongBuild?new long[]{3,4}:new long[]{4};
                    Need(QaDreadRecipients.Select(x=>x.Id).Order().SequenceEqual(expected)&&
                        QaDreadRecipients.All(x=>x.Damage==RaidProgress.DreadWaveDamage(0)&&x.Actor==10),
                        "actual host dispatch boundary recipients and original full raw damage");
                    if(!early&&!wrongBuild)Need((shelterSource==boss)==baseline,
                        "old unused token vs actual candidate same-tick one-shot consumption");
                    GD.Print($"DREAD SHELTER {stage} recipients={string.Join(",",QaDreadRecipients.Select(x=>x.Id))} " +
                        $"damage={RaidProgress.DreadWaveDamage(0)} hostLoss={hp-life:F1}");
                    // Following actual echo: host is outside the central disc,
                    // same dangerous allies must both be dispatched. No old
                    // token may leak to a later phase.
                    Need(!RaidProgress.Threat(0,RaidPhase.Echo,RaidBeat,body.Position.X-RaidSite.X,body.Position.Z-RaidSite.Z),
                        "actual existing next echo safe for host");
                    QaDreadRecipients.Clear();
                    hp=life;
                    for(int k=0;k<180&&raidView.Phase==RaidPhase.Echo;k++)await Tick();
                    Need(raidView.Phase==RaidPhase.Exposed&&life==hp&&
                        QaDreadRecipients.Select(x=>x.Id).Order().SequenceEqual(new long[]{3,4})&&
                        QaDreadRecipients.All(x=>x.Damage==RaidProgress.DreadWaveDamage(0)),
                        "actual next echo sends both original threatened recipients; no stale Shelter");
                }
                Online=false;OnlineHost=false;companions.Clear();ResetRaid();await Frames(4);
            }
            // Existing Dummy playback retirement in disposable QA only.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"actual isolated audio owner retired");
            GD.Print("DREAD SHELTER AUTHORITY COMPLETE (staged host snapshots; no remote packet delivery)");GetTree().Quit();
        }
        catch(Exception ex)
        {
            Online=false;OnlineHost=false;companions.Clear();
            GD.PushError(stage+" "+ex);GetTree().Quit(1);
        }
    }
}

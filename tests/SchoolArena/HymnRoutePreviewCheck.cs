using Godot;
using System.IO;

namespace Adventure;

public partial class HymnRoutePreviewCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hymn-route-preview-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Hollow Hymn preview test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckHymnRoutePreview();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckHymnRoutePreview()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<2;sample++)
            {
                bool premature=sample==1;
                stage=premature?"premature destination":"correct two-echo route";
                string seed=ProjectSettings.GlobalizePath("user://hymn-route-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=100,Training=3,OriginStep=3,Realm=2,
                    Cleared=3,Examined=new[]{true,true,true},RaidFlags=7
                }));
                j=Journey.Load(seed);Need(j.RaidCleared&&j.Cleared==3&&j.Realm==2,"actual Hollow Hymn unlocked checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(sample==0)SetupNetwork();await Frames(4);
                StartRaid(true);
                Need(RaidActive&&raid.Dread&&RaidName=="The Hollow Hymn","actual authored Dread");
                var boss=raidBoss??throw new InvalidOperationException("Hymn boss missing");
                Need(boss.Hp==boss.Max&&boss.Max==RaidProgress.Health(2,true),"actual full spawned Dread HP");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                // Initial actual seal placement. All later positions are
                // native grounded body movement, including premature route.
                body.Position=SealSite(0);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor(),"actual raid ground");
                async Task Tick(Vector3 planar=default)
                {
                    await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);ward-=dt;dodge-=dt;dash-=dt;
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(planar,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();TickRaid(dt);
                }
                async Task Walk(Vector3 p,int max=180)
                {
                    for(int k=0;k<max&&Flat(p-body.Position).Length()>.08f;k++)
                        await Tick(Flat(p-body.Position).Normalized()*6.4f);
                    Need(Flat(p-body.Position).Length()<.22f&&body.IsOnFloor(),"native walk to "+p+" actual "+body.Position);
                }
                async Task Until(Func<bool> condition,int max,string why)
                {
                    for(int k=0;k<max&&!condition();k++)await Tick();
                    Need(condition(),why+" phase="+raidView.Phase+" pos="+body.Position+" hp="+life);
                }
                Vector3 Refuge(int beat,int index)
                {
                    var p=SignatureProgress.Refuge(beat,index);
                    return RaidSite+new Vector3(p.X,0,p.Y);
                }
                bool Threat(int beat,Vector3 p)=>RaidProgress.Threat(2,RaidPhase.Echo,beat,p.X-RaidSite.X,p.Z-RaidSite.Z);
                var marker=raidArena.GetNodeOrNull<Node3D>("HymnNextRefuge");
                Need(baseline?marker==null:marker is {Visible:false},"one warning-owned hidden preview, legacy none");
                await Tick();
                Need(raidView.Phase==RaidPhase.Seals&&raidView.Lights==1,"actual first solo seal");
                await Walk(SealSite(1));
                Need(raidView.Phase==RaidPhase.Retreat&&raidView.Lights==3,"actual solo seals start Retreat");
                await Walk(RaidSite+Vector3.Right*6);
                float hp=life;
                await Until(()=>raidView.Phase==RaidPhase.Echo,180,"actual first Retreat resolved");
                Need(life==hp&&raidView.Echo==0&&!raidView.Second,"original first half shape and safe route");
                var first=Enumerable.Range(0,3).Select(i=>Refuge(RaidBeat,i))
                    .OrderBy(p=>Flat(p-body.Position).LengthSquared()).First();
                await Walk(first);
                Need(!Threat(RaidBeat,body.Position)&&(!IsInstanceValid(marker)||!marker!.Visible),"actual safe first-half refuge, no future preview");
                await Until(()=>raidView.Phase==RaidPhase.Exposed,180,"actual first Echo resolved");
                Need(life==hp,"ordinary first half actual safe");
                // Explicit focused fixture staging one HP above the existing
                // gate (same as prior Dread shape regression), not a claim of
                // a full raid win. A real legal paid art crosses that gate.
                boss.Hp=boss.Max/2+1;focus=boss;
                Need(RaidVulnerable(body.Position)&&cooldown[0]<=0&&ClearTownPath(body.Position,boss.A.Pos),
                    "actual native exposed half-gate contact");
                Attack(1);
                Need(boss.Hp==boss.Max/2&&raidView.Phase==RaidPhase.Seals&&raidView.Second,"real accepted damage enters second seals");
                await Walk(SealSite(0));await Walk(SealSite(1));
                Need(raidView.Phase==RaidPhase.Gather&&raidView.Second&&raidView.Lights==3,"actual second-half seals and Gather");
                await Walk(RaidSite);
                hp=life;
                await Until(()=>raidView.Phase==RaidPhase.Echo,180,"actual Gather resolved");
                Need(life==hp&&raidView.Second&&raidView.Echo==0&&Threat(RaidBeat,body.Position),"actual first late echo at unsafe center");
                if(!baseline)Need(!marker!.Visible&&!RaidHint()!.Contains("After echo"),"no misleading future token while currently unsafe");

                int beat=RaidBeat,nextBeat=RaidProgress.EchoBeat(j.Realm,raidView.Round,1);
                Need(beat!=nextBeat,"actual deterministic rotated next shape");
                var current=Refuge(beat,0);
                Vector3? chosen=null;
                // Real first safe entry, capture exact nearest future
                // destination then finish walking into the present refuge.
                for(int k=0;k<160&&Flat(current-body.Position).Length()>.08f;k++)
                {
                    await Tick(Flat(current-body.Position).Normalized()*6.4f);
                    if(chosen==null&&!Threat(beat,body.Position))
                    {
                        var expected=Enumerable.Range(0,3).Select(i=>Refuge(nextBeat,i))
                            .Where(p=>!Threat(nextBeat,p)&&ClearTownPath(body.Position,p))
                            .OrderBy(p=>Flat(p-body.Position).LengthSquared()).First();
                        chosen=baseline?expected:Flat(marker!.Position);
                        if(!baseline)Need(marker!.Visible&&
                            Flat(marker.Position).DistanceTo(Flat(expected))<.02f&&
                            marker.GetChildren().OfType<Label3D>().Any(l=>l.Text.Contains("AFTER ECHO")),
                            "actual next nearest legal original center, explicit later label");
                    }
                }
                Need(chosen!=null&&body.IsOnFloor()&&!Threat(beat,body.Position)&&
                    raidView.Echo==0&&raidView.Phase==RaidPhase.Echo,"actual present refuge entered within same echo");
                var next=chosen!.Value;
                Need(Threat(beat,next)&&!Threat(nextBeat,next),"actual preview destination is NOT safe until next beat");
                if(!baseline)
                {
                    Need(marker!.Visible&&Flat(marker.Position).DistanceTo(Flat(next))<.02f&&
                        RaidHint()!.Contains("Hold now")&&RaidHint()!.Contains("After echo"),
                        "actual stable preview and explicit hold-now timing");
                    Need(marker.GetChildren().OfType<MeshInstance3D>().Count()==2&&
                        marker.GetChildren().All(child=>child is not CollisionObject3D),
                        "two small noncollision marker meshes, not another safe area");
                }
                float firstDeadline=raidView.Until;
                hp=life;
                if(premature)
                {
                    // Walk into the next center BEFORE the first beat.
                    // It must lose current-safe status, hide the token and
                    // actually take original full damage at current impact.
                    await Walk(next);
                    Need(raidView.Echo==0&&time<firstDeadline&&Threat(beat,body.Position),
                        "actual premature destination reached inside first red shape");
                    if(!baseline)Need(!marker!.Visible&&!RaidHint()!.Contains("After echo"),
                        "preview never advertises while current player unsafe");
                    await Until(()=>raidView.Echo==1,180,"actual premature first echo impact");
                    Need(Mathf.Abs(hp-life-RaidProgress.DreadWaveDamage(2)*FieldAtPlayer().Incoming)<.08f,
                        "original full wrong-position damage, no preview immunity");
                }
                else
                {
                    await Until(()=>raidView.Echo==1,180,"actual first late echo safe then transition");
                    Need(life==hp,"correct current-refuge hold safe");
                    await Walk(next);
                    Need(raidView.Echo==1&&raidView.Phase==RaidPhase.Echo&&!Threat(nextBeat,body.Position),
                        "actual walk to next refuge only after first impact");
                }
                hp=life;
                if(!baseline)Need(!marker!.Visible&&!RaidHint()!.Contains("After echo"),
                    "next token retired on real next phase, current paint only");
                await Until(()=>raidView.Phase==RaidPhase.Exposed,180,"actual second late echo resolves");
                Need(life==hp&&Mathf.Abs(raidView.Until-time-RaidProgress.Opening)<.04f,
                    "actual next refuge safe, original normal opening time unchanged");
                GD.Print($"HYMN ROUTE {stage} {(baseline?"legacy":"candidate")} first={beat} next={nextBeat} " +
                    $"current={current} chosen={next} life={life:F1}");
                ResetRaid();await Frames(24);
                if(!baseline)Need(!IsInstanceValid(marker),"arena owns and frees the preview");
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("HYMN ROUTE PREVIEW COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

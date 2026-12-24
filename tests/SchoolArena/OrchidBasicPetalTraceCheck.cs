using Godot;
using System.IO;
using System.Reflection;

namespace Adventure;

public partial class OrchidBasicPetalTraceCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/orchid-basic-trace-test"));
        if(DisplayServer.GetName()!="headless"||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Orchid basic trace native profile");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckOrchidBasicPetalTrace();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

internal sealed partial class Actor
{
    static void OrchidBasicNeed(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }
    // Reflection makes this SAME observation fixture compile against the
    // previous exact source (where there are no petal sample fields).
    static readonly FieldInfo? PendingOrchidLines=typeof(Actor).GetField("orchidPetalEdges",BindingFlags.NonPublic|BindingFlags.Instance);
    List<Edge>[]? NativeOrchidLines()=>PendingOrchidLines?.GetValue(this) as List<Edge>[];
    internal static ReleaseVisual OrchidBasicSchool(string name,bool bankai)
    {
        int ix=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name==name);
        var school=SchoolCatalog.Routes[1][ix];
        return new(1,school.Motif,school.Pattern,0,ix,Bankai:bankai);
    }
    record struct OrchidSource(MeshInstance3D Mesh,Vector3 Tail,Vector3 Tip);
    static OrchidSource[] NativeOrchidParts(Actor actor,bool bankai)
    {
        var parts=actor.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(m=>!m.IsQueuedForDeletion()&&m.Mesh is ArrayMesh mesh&&mesh.GetSurfaceCount()==1&&
               (bankai?m.Name.ToString().StartsWith("Canon_Kageyoshi_",StringComparison.Ordinal):
               m.GetParent().Name.ToString().StartsWith("Manifestation",StringComparison.Ordinal)&&mesh.SurfaceGetArrayLen(0)==288)).ToArray();
        OrchidBasicNeed(parts.Length==2,"Two actual petal mesh owners, no fake sword");
        var samples=new List<OrchidSource>();
        foreach(var part in parts)
        {
            using var data=part.Mesh!.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            OrchidBasicNeed(v.Length==(bankai?240:288),"Exact authored petal geometry");
            for(int n=0;n<3;n++)
            {
                int start=bankai?((1+n*2)*5+2)*6:n*6*16;
                samples.Add(new(part,v[start+(bankai?2:0)],v[start+(bankai?0:12)]));
            }
        }
        return samples.ToArray();
    }

    internal static async Task CheckOrchidBasicArt(Node3D scene,bool candidate)
    {
        int cases=0;
        foreach(bool bankai in new[]{false,true})
        foreach(bool aerial in new[]{false,true})
        foreach(int fps in new[]{30,60})
        {
            var actor=new Actor(scene,1,"Orchid trace QA",look:Look.Default(1) with{Female=fps==30});
            float now=0,dt=1f/fps;
            try
            {
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                var visual=OrchidBasicSchool("Orchid Rain",bankai);
                actor.Root.Position=new(0,aerial?3:0,0);
                actor.InAir=aerial;actor.Flying=aerial;
                actor.WearRelease(visual,1.1f);
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                void Pose(Vector3 delta=default)
                {
                    actor.Root.Position+=delta;actor.LocalMotion=delta/dt;
                    actor.AdvanceRelease(dt);actor.Pose(now+=dt,dt,delta.LengthSquared()>.00001f);
                }
                for(int i=0;i<fps/2;i++)Pose();
                var sources=NativeOrchidParts(actor,bankai);
                OrchidBasicNeed(sources.All(p=>p.Mesh.IsVisibleInTree()),"Actual mature released petal owners visible");
                var handle=actor.Rig.WeaponSocket.GetNode<Node3D>("SpiritEdge");
                var onlyGrip=handle.GetChildren().OfType<MeshInstance3D>().Single();
                using(var raw=onlyGrip.Mesh!.SurfaceGetArrays(0))
                    OrchidBasicNeed(raw[(int)Mesh.ArrayType.Vertex].AsVector3Array().Max(v=>v.Y)<.24f&&handle.IsVisibleInTree(),
                        "Released hilt is short; actual blade is absent");
                var flow=new CombatFlow();if(aerial)flow.StartLaunch();
                MeshInstance3D? cache=null;
                int contacts=0,sampled=0,painted=0;float oldGap=0,span=0;
                for(int step=1;step<=3;step++)
                {
                    if(step>1)OrchidBasicNeed(flow.CanLink(now),"Actual confirmed chain timing");
                    var result=flow.Strike(now,1,aerial,0);var beat=flow.Beat;
                    OrchidBasicNeed(flow.Step==step&&beat==(aerial?AttackBeat.Air(1,step):AttackBeat.Sword(0,step))&&
                        result.Recovery==beat.Recovery,"Actual unchanged attack beat");
                    actor.BeginStrike(step,aerial);
                    float previous=0;
                    int count=Mathf.CeilToInt((step<3?beat.Contact+.067f:beat.Recovery+.16f)/dt);
                    for(int i=1;i<=count;i++)
                    {
                        float age=i*dt;
                        Vector3 advance=Vector3.Forward*(beat.Travel(age)-beat.Travel(previous));
                        Pose(advance);previous=age;
                        if(!flow.Confirmed&&age+AttackBeat.KeyTolerance>=beat.Contact){flow.Confirm();contacts++;}
                        bool window=actor.attackAge>beat.Contact-.085f&&actor.attackAge<beat.Contact+.08f;
                        if(window)
                        {
                            var legacy=actor.Rig.WeaponSocket.ToGlobal(new Vector3(0,1.43f*actor.bladeLength,.106f));
                            oldGap=Mathf.Max(oldGap,sources.Min(p=>p.Mesh.ToGlobal(p.Tip).DistanceTo(legacy)));
                            if(candidate)
                            {
                                var lanes=actor.NativeOrchidLines();
                                OrchidBasicNeed(actor.edges.Count==0&&actor.twinEdges.Count==0&&lanes?.Length==6,
                                    "No phantom katana/paired surface during mature released basic");
                                for(int lane=0;lane<6;lane++)
                                {
                                    var line=lanes![lane];var source=sources[lane];
                                    OrchidBasicNeed(line.Count>0&&Mathf.Abs(line[^1].Stamp-actor.trailTime)<.0001f&&
                                        line[^1].Hilt.DistanceTo(source.Mesh.ToGlobal(source.Tail))<.002f&&
                                        line[^1].Tip.DistanceTo(source.Mesh.ToGlobal(source.Tip))<.002f,
                                        "Actual live world-space facet endpoints / current native render owner");
                                    if(line.Count>=2)span=Mathf.Max(span,line[^1].Tip.DistanceTo(line[0].Tip));
                                }
                            }
                            else
                            {
                                OrchidBasicNeed(actor.NativeOrchidLines()==null&&actor.edges.Count>0&&
                                    actor.edges[^1].Tip.DistanceTo(legacy)<.002f,"Native previous ghost blade sample");
                            }
                            sampled++;
                        }
                        int surface=actor.ribbonMesh?.GetSurfaceCount()??0;
                        if(surface>0)
                        {
                            OrchidBasicNeed(surface==(candidate?1:6),"One actual batched petal mesh, old six blade strips otherwise");
                            var live=actor.strikeRibbon!;cache??=live;
                            OrchidBasicNeed(cache==live&&live.TopLevel&&live.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
                                "Original strike mesh identity and render-only owner");
                            if(candidate)
                            {
                                // ImmediateMesh native CPU AABB of the actual
                                // submitted triangles, not fake screenshot.
                                var bounds=actor.ribbonMesh!.GetAabb();var expected=new List<Vector3>();
                                foreach(var line in actor.NativeOrchidLines()!)
                                for(int p=1;p<line.Count;p++)
                                {
                                    var a=line[p-1];var b=line[p];
                                    if(a.Tip.DistanceSquaredTo(b.Tip)<=.000004f)continue;
                                    expected.AddRange([a.Hilt,a.Tip,b.Hilt,b.Tip]);
                                }
                                OrchidBasicNeed(expected.Count>0,"Material real submitted petal motion");
                                Vector3 lo=expected[0],hi=expected[0];
                                foreach(var pt in expected){lo=lo.Min(pt);hi=hi.Max(pt);}
                                OrchidBasicNeed(bounds.Position.DistanceTo(lo)<.004f&&bounds.End.DistanceTo(hi)<.004f,
                                    "Actual rendered trace geometry bounds equal world-space authored petal sample segments");
                            }
                            painted++;
                        }
                    }
                }
                OrchidBasicNeed(contacts==3&&sampled>=8&&painted>=6&&oldGap>.15f&&(!candidate||span>.055f),
                    $"Material visual correction contacts={contacts} samples={sampled} draws={painted} gap={oldGap} motion={span}");
                OrchidBasicNeed(actor.ribbonMesh!.GetSurfaceCount()==0,"Original .098 second trace expiry");
                actor.BeginStrike(3,aerial);
                var fin=aerial?AttackBeat.Air(1,3):AttackBeat.Sword(0,3);
                for(int k=0;k<Mathf.CeilToInt((fin.Contact+.03f)/dt);k++)Pose();
                OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()>0,"Native finisher before guard");
                actor.Parry();
                OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==0&&actor.edges.Count==0&&
                    (actor.NativeOrchidLines()?.All(x=>x.Count==0)??true),"Actual guard cancel retires all trails");
                actor.BeginStrike(3,aerial);
                for(int k=0;k<Mathf.CeilToInt((fin.Contact+.03f)/dt);k++)Pose();
                actor.ClearRelease();
                if(candidate)OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==0,"Release replacement immediately clears petal trail");
                actor.CancelStrike();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                actor.BeginStrike(3,aerial);
                for(int k=0;k<Mathf.CeilToInt((fin.Contact+.03f)/dt);k++)Pose();
                OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==6&&actor.edges.Count>=2&&actor.strikeRibbon==cache,
                    "Actual sealed sword restored, same mesh identity");
                actor.CancelStrike();
                GD.Print($"ORCHID BASIC ART {(candidate?"CANDIDATE":"BASELINE")} bankai={bankai} aerial={aerial} fps={fps} contacts={contacts} samples={sampled} painted={painted} oldGap={oldGap:F3}m petalMotion={span:F3}m");
                cases++;
            }
            finally
            {
                actor.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
        }

        foreach(bool bankai in new[]{false,true})
        {
            var actor=new Actor(scene,1,"Orchid reveal QA");
            try
            {
                float t=0,dt=1f/60;
                void Pose(){actor.AdvanceRelease(dt);actor.Pose(t+=dt,dt,false);}
                actor.WearRelease(OrchidBasicSchool("Orchid Rain",bankai),0);
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                actor.BeginStrike(1);
                for(int i=0;i<9;i++)Pose(); // Shikai sealed .15; Bankai persistent ranks still hidden
                if(bankai&&candidate)OrchidBasicNeed((actor.ribbonMesh?.GetSurfaceCount()??0)==0&&actor.edges.Count==0,
                    "No phantom released edge during actual Kageyoshi rank reveal");
                else OrchidBasicNeed(actor.ribbonMesh?.GetSurfaceCount()==6,"Old sealed sword drawing retained");
                for(int i=0;i<70;i++)Pose();
                actor.CancelStrike();actor.BeginStrike(3);
                for(int i=0;i<20;i++)Pose();
                OrchidBasicNeed(actor.ribbonMesh!.GetSurfaceCount()==(candidate?1:6),"Mature trace before real Fold");
                actor.RegaliaFx!.Fold();Pose();
                if(candidate)OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==0&&actor.NativeOrchidLines()!.All(l=>l.Count==0),
                    "No stale released petal while folding");
                for(int i=0;i<65;i++)Pose();
                OrchidBasicNeed(actor.RegaliaFx==null,"Exact existing fold duration");
                actor.CancelStrike();actor.BeginStrike(3);
                for(int i=0;i<20;i++)Pose();
                OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==6,"Original sealed trace after fold");
                actor.ClearRelease();actor.CancelStrike();
                actor.WearRelease(OrchidBasicSchool("Hanging Bloom",false),1.1f);
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                actor.BeginStrike(3);
                for(int i=0;i<20;i++)Pose();
                OrchidBasicNeed(actor.ribbonMesh.GetSurfaceCount()==6&&actor.edges.Count>=2,"Other Petals school unchanged");
                cases++;
            }
            finally{actor.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
        }
        OrchidBasicNeed(cases==10,"Coverage all stages/air/frames and reveal/fold/other school");
        GD.Print($"ORCHID BASIC ART COMPLETE {cases} native visual pose/mesh/owner lifecycle cases");
    }
}

public partial class Expedition
{
    protected async Task CheckOrchidBasicPetalTrace()
    {
        int exit=0;
        bool candidate=OS.GetCmdlineUserArgs().Contains("orchid-basic-petal-trace");
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            await Actor.CheckOrchidBasicArt(this,candidate);
            // Actual pre-existing accepted graduation/Bankai path reused
            // from OrchidForkGameplayCheck, not a forced release boolean.
            BellflowerTrial Win(int rank)
            {
                var q=new BellflowerTrial(rank);
                for(int i=0;i<q.Goal;i++){q.Tick(q.Impact);Need(q.Answer(),"Bell answer");}
                return q;
            }
            ReleaseState Shikai()
            {var r=new ReleaseState();r.Land(true,false,false,false);Need(r.Start(),"Shikai accepted");return r;}
            j=Journey.Begin(1);Need(j.AcceptOpening(),"opening");
            Need(j.FinishOpeningFight().Length>0&&j.ReadStory(0).Length>0&&j.FinishOpeningFight().Length>0,"opening quest");
            j.OriginHit(0,1,false,false,1);j.OriginHit(1,1,false,false,2);j.OriginHit(0,3,false,false,1);
            Need(j.AcceptBellflower(Win(1))&&j.DemonstrateShikai(Shikai())&&j.CrossOpening().Length>0&&j.ReadStory(1).Length>0,"graduation");
            Need(j.BeginBankaiQuest()&&j.AcceptBellflower(Win(2)),"Bankai quest");
            var r=Shikai();Need(j.RecordShikaiHit(1,false,false,r)&&j.RecordShikaiHit(2,false,false,r)&&j.RecordShikaiHit(0,true,false,r),"three real Shikai proofs");
            for(int realm=0;realm<2;realm++){j.Travel(realm);j.Investigate();for(int i=0;i<j.Goal;i++)j.Defeat();Need(j.BossReady,"guardian gate");j.Defeat(true);}
            Need(j.CompleteBankai(Win(3))&&j.BankaiUnlocked,"earned Bankai");j.Travel(0);j.StartTestRun();
            int school=Array.FindIndex(j.Schools,s=>s.Name=="Orchid Rain");Need(j.Study(school),"Actual School equip");
            wardrobe=Wardrobe.Starter(1);
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);hud.Cooldowns=cooldown;
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            Build();SetupNetwork();await Frames(4);
            var foe=foes[2];var origin=new Vector3(0,0,-10);
            foreach(var f in foes.Where(f=>f!=foe)){f.Hp=0;f.A.Root.Hide();}
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .First(a=>ClearTownPath(origin,origin+a*2.2f));
            foreach(bool bankai in new[]{false,true})
            {
                release=new();EndRegalia();ResetFlow();time+=20;
                release.Land(true,false,false,false);ActivateRelease();if(bankai)ActivateRelease();TickRelease(1.1f);
                Need(Released&&release.Bankai==bankai,"Actual V release stage");
                foreach(bool aerial in new[]{false,true})
                {
                    ResetFlow();time+=5;guard=false;ward=dodge=dash=recovery=0;life=MaxLife;energy=100;
                    foe.Recover();ClearWarning(foe);foe.ClearArt();foe.Hp=foe.Max=100000;foe.A.Root.Show();
                    body.Position=origin;body.Velocity=Vector3.Down*3;
                    for(int i=0;i<12&&!body.IsOnFloor();i++){await Frames();body.MoveAndSlide();body.Velocity=Vector3.Down*3;}
                    Need(body.IsOnFloor(),"Native grounded lane");
                    if(aerial){body.Velocity=Vector3.Up*7;body.MoveAndSlide();Need(InFlight,"Actual physics airborne");}
                    foe.A.Pos=body.Position+axis*2.2f;
                    focus=foe;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                    int hpBefore=foe.Hp;float before=time;
                    Attack(0);var hit=pending;var beat=flow.Beat;
                    Need(hit!=null&&flow.Step==1&&flow.Aerial==aerial&&Mathf.Abs(hit.At-before-beat.Contact)<.0001f&&Mathf.Abs(recovery-beat.Recovery)<.0001f,"Real LMB pending/timing");
                    time=hit!.At-.02f;Contact();Need(foe.Hp==hpBefore&&pending==hit,"No precontact damage");
                    time=hit.At;Contact();Need(pending==null&&foe.Hp<hpBefore,"Real accepted ordinary contact");
                    int damage=hpBefore-foe.Hp;float sp=energy,after=recovery;Contact();Need(foe.Hp==hpBefore-damage&&energy==sp&&recovery==after,"No duplicate hit");
                    GD.Print($"ORCHID BASIC GAMEPLAY bankai={bankai} aerial={aerial} damage={damage} SP={sp:F3} contact={beat.Contact:F3} recovery={beat.Recovery:F3} range={hit.Reach:F3}");
                    body.Velocity=Vector3.Zero;ResetFlow();
                }
            }
            GD.Print("ORCHID BASIC PETAL TRACE COMPLETE 10 visual native cases + 4 actual runtime LMB accepted-contact parity cases");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exit=1;}
        finally{GetTree().Quit(exit);}
    }
}

using Godot;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Adventure;

public partial class RainGraphicsQualityCheck:Expedition
{
    public override void _Ready()
    {
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rain-graphics-quality-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated headless rain-graphics-quality-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRainGraphicsQuality();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
    internal void NativeTick(double dt)=>base._PhysicsProcess(dt);
}

public partial class Expedition
{
    readonly record struct RainProperties(ulong Instance,ulong Mesh,ulong Material,float Lifetime,float Preprocess,
        float Speed,Vector3 Volume,Vector3 Direction,Vector3 Gravity,float Spread,float VelocityMin,float VelocityMax,
        Vector3 Grain,Color Tint,bool OneShot,bool Local,int FixedFps,GeometryInstance3D.ShadowCastingSetting Shadow);
    readonly record struct RainSnapshot(int Amount,bool Emitting,bool Visible,bool InternalProcessing,Vector3 Position);
    sealed record RenderInventory(int NativeNodes,int VisibleGeometry,int MeshNodes,int MultiMeshNodes,int ConfiguredMultiMeshInstances,
        int MaterialResources,int OtherCpuEmitters,int OtherCpuSlots,int OtherCpuEmittingSlots,int OtherGpuEmitters,int OtherGpuSlots);
    sealed record RainFrame(string Tier,string Stage,int Frame,float Clock,int RainSlots,bool Emitting,bool Visible,bool InternalProcessing,
        float X,float Y,float Z,RenderInventory World,RenderInventory Actors,RenderInventory Body,double PhysicsUs,long PhysicsBytes);
    sealed record WarningRecord(int Frame,float Duration,float Windup,bool Ring,Aabb MeshBounds,Vector3 Position,Vector3 Scale,
        GeometryInstance3D.ShadowCastingSetting Shadow);
    sealed record CombatRecord(float Movement,Vector3 Position,WarningRecord Warning,int HitFrame,float IncomingDamage,
        int OwnDamage,float Energy,float Recovery,float Cooldown,RenderInventory WarningWorld,RenderInventory WarningActors,
        RenderInventory WarningBody);
    sealed record TierResult(string Tier,float Scale,int Msaa,int RainBefore,int RainAfter,bool BeforeEmitting,bool AfterEmitting,
        bool BeforeProcessing,bool AfterProcessing,bool BeforeVisible,bool AfterVisible,CombatRecord Combat);

    protected async Task CheckRainGraphicsQuality()
    {
        const float dt=1f/60f;
        var runner=(RainGraphicsQualityCheck)this;
        var result=new List<RainFrame>(192);var tiers=new List<TierResult>(4);
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Rain budget: "+why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Physics(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        Godot.Button[] Buttons()=>panel?.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&!b.IsQueuedForDeletion()).ToArray()??[];
        async Task Click(string prefix)
        {
            var b=Buttons().Single(x=>x.Text.StartsWith(prefix,StringComparison.Ordinal));
            Need(b.CustomMinimumSize.Y>=42,"real native menu control");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        CpuParticles3D Rain()=>world.GetChildren().OfType<CpuParticles3D>().Single(p=>p.Name.ToString()=="Sun shower");
        static RainSnapshot Read(CpuParticles3D rain)=>new(rain.Amount,rain.Emitting,rain.Visible,rain.IsProcessingInternal(),rain.Position);
        static RainProperties Properties(CpuParticles3D rain)
        {
            var grain=rain.Mesh as BoxMesh;
            Need(grain!=null&&grain.Material is StandardMaterial3D&&rain.MaterialOverride==null,
                "original rain mesh and authored material");
            var material=(StandardMaterial3D)grain!.Material!;
            Need(material.Transparency==BaseMaterial3D.TransparencyEnum.Alpha&&
                material.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded,"original translucent unshaded rain");
            return new(rain.GetInstanceId(),grain.GetInstanceId(),material.GetInstanceId(),(float)rain.Lifetime,(float)rain.Preprocess,
                (float)rain.SpeedScale,rain.EmissionBoxExtents,rain.Direction,rain.Gravity,rain.Spread,
                rain.InitialVelocityMin,rain.InitialVelocityMax,grain.Size,material.AlbedoColor,
                rain.OneShot,rain.LocalCoords,rain.FixedFps,rain.CastShadow);
        }
        static IEnumerable<Node> Walk(Node root)
        {
            foreach(Node child in root.GetChildren())
            {if(child.IsQueuedForDeletion())continue;yield return child;foreach(var sub in Walk(child))yield return sub;}
        }
        static RenderInventory Inventory(Node root,CpuParticles3D? rain)
        {
            int nodes=0,geometries=0,meshes=0,batches=0,batchInstances=0,cpu=0,cpuAmount=0,cpuEmitting=0,gpu=0,gpuAmount=0;
            var materials=new HashSet<ulong>();
            void Remember(Material? m){if(m!=null)materials.Add(m.GetInstanceId());}
            foreach(var n in Walk(root))
            {
                nodes++;
                if(n is GeometryInstance3D g)
                {
                    if(g.IsVisibleInTree())geometries++;
                    Remember(g.MaterialOverride);
                }
                Mesh? m=n switch{MeshInstance3D v=>v.Mesh,MultiMeshInstance3D b=>b.Multimesh?.Mesh,
                    CpuParticles3D cpMesh=>cpMesh.Mesh,_=>null};
                if(n is MeshInstance3D)meshes++;
                if(n is MultiMeshInstance3D mm){batches++;batchInstances+=mm.Multimesh?.InstanceCount??0;}
                if(m!=null)for(int surface=0;surface<m.GetSurfaceCount();surface++)Remember(m.SurfaceGetMaterial(surface));
                if(n is CpuParticles3D cp&&cp!=rain)
                {
                    cpu++;cpuAmount+=cp.Amount;if(cp.Emitting&&cp.IsVisibleInTree())cpuEmitting+=cp.Amount;
                }
                if(n is GpuParticles3D q)
                {gpu++;gpuAmount+=q.Amount;}
            }
            // Counts are actual native node/resource configuration and
            // visibility flags, not renderer draw calls or particles alive.
            return new(nodes,geometries,meshes,batches,batchInstances,materials.Count,cpu,cpuAmount,cpuEmitting,gpu,gpuAmount);
        }
        static (Viewport.Msaa,Viewport.ScreenSpaceAAEnum,bool,bool,Rect2) Ui(Viewport root)=>
            (root.Msaa2D,root.ScreenSpaceAA,root.UseTaa,root.UseHdr2D,root.GetVisibleRect());
        try
        {
            var args=OS.GetCmdlineUserArgs();
            bool menu=GameGraphicsQuality.Requested(args);
            bool requested=menu&&args.Count(a=>a.StartsWith("--graphics-rain-budget",StringComparison.Ordinal))==1&&
                args.Contains("--graphics-rain-budget");
            // Reflection permits this exact same test on the actual old
            // source. Candidate additionally checks its own literal gate.
            var gate=typeof(GameGraphicsQuality).GetMethod("RainRequested",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            if(gate!=null)
            {
                bool Ask(params string[] values)=>(bool)gate.Invoke(null,new object[]{values})!;
                Need(Ask("--graphics-quality-menu","--graphics-rain-budget")&&!Ask("--graphics-rain-budget")&&
                    !Ask("--graphics-quality-menu","--graphics-rain-budget","--graphics-rain-budget")&&
                    !Ask("--graphics-quality-menu","--graphics-rain-budget=bad")&&
                    !Ask("--graphics-quality-menu","--graphics-rain-budget","--qa-release-warmup=bad"),
                    "exact optional scope and no competing QA arm");
            }
            Need(!requested||gate!=null,"the actual old baseline must not request the new experiment");
            var root=GetTree().Root;
            var original=GameGraphicsQuality.State.Read(root);var originalUi=Ui(root);
            Need(Engine.PhysicsTicksPerSecond==60&&Mathf.Abs(original.Scale-1)<.001f&&original.Msaa==Viewport.Msaa.Msaa4X,
                "original 60Hz and 100% / 4x root profile");
            var seed=ProjectSettings.GlobalizePath("user://rain-budget-seed.json");
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":18,"Training":3,"OriginStep":3,"Realm":0,"Cleared":3}""");
            var disk=File.ReadAllBytes(seed);
            GameGraphicsQuality.Tier previous=GameGraphicsQuality.Tier.Quality;
            int Wanted(GameGraphicsQuality.Tier tier)=>!requested?1900:tier switch
            {GameGraphicsQuality.Tier.Balanced=>1250,GameGraphicsQuality.Tier.Low=>760,_=>1900};
            CombatRecord? control=null;
            var choices=menu?new[]{GameGraphicsQuality.Tier.Quality,GameGraphicsQuality.Tier.Balanced,GameGraphicsQuality.Tier.Low,GameGraphicsQuality.Tier.Quality}:
                new[]{GameGraphicsQuality.Tier.Quality};
            int iteration=0;
            foreach(var tier in choices)
            {
                stage=tier+" fresh real journey";
                var priorWorld=world;
                var character=Journey.Load(seed);character.StartTestRun();
                Need(character.Realm==0&&character.Awakened&&!character.OpeningActive,"actual isolated awakened character");
                EnterJourney("",character,Wardrobe.Starter(1));await Frames(6);
                if(panel!=null)Close();
                Need(practice==null&&j.Realm==0&&!duel&&!Online,"ordinary solo Karakura field");
                if(priorWorld!=null)Need(!GodotObject.IsInstanceValid(priorWorld),"prior realm owner retired after rebuild");
                var rain=Rain();
                Need(rain.Amount==Wanted(previous),"selected prior tier recreated exact rain capacity on new world");
                var props=Properties(rain);
                Need(Mathf.Abs(props.Lifetime-1.07f)<.001f&&Mathf.Abs(props.Preprocess-.2f)<.001f&&
                    props.Grain.IsEqualApprox(new(.012f,.46f,.012f))&&props.Shadow==GeometryInstance3D.ShadowCastingSetting.Off,
                    "actual original rain visual and timing resource");

                // Native ordinary enemy at the authored north road. Place
                // only the player before acquisition; all actor positions
                // and actual movement, scheduler, warning and hit are live.
                var foe=foes.Single(f=>f.WorldId==3);
                var enemyStart=foe.A.Pos;
                Need(enemyStart.IsEqualApprox(foe.Home)&&!Friendly(foe)&&foe.Hp==foe.Max,"authored live hostile sentry");
                Vector3 start=enemyStart+Vector3.Back*4.7f;
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(Flat(enemyStart-start));player.Root.Rotation=Vector3.Up*yaw;
                await Physics();body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,enemyStart)&&Engaged(foe),"actual grounded clear north road");
                using(var ray=PhysicsRayQueryParameters3D.Create(body.Position+Vector3.Up*2,body.Position+Vector3.Up*16))
                {using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);Need(hit.Count==0,"native real outdoors rain roof ray");}
                time=168;worldOffset=0;world.LocalTimeOffset=0;life=MaxLife;energy=100;dash=dodge=ward=recovery=0;evadeUntil=0;
                Array.Clear(cooldown);ResetFlow();
                Need(TownPlan.Sky(TownClock).Rain>.99f,"actual peak existing afternoon shower");
                int frame=0;
                async Task Tick(string label,bool snapshot=false)
                {
                    await Physics(1);
                    float rainBefore=TownPlan.Sky(TownClock).Rain;
                    long alloc=GC.GetAllocatedBytesForCurrentThread(),began=Stopwatch.GetTimestamp();
                    runner.NativeTick(dt);
                    double us=Stopwatch.GetElapsedTime(began).TotalMilliseconds*1000;
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;frame++;
                    if(label=="movement"||label=="warning"||label=="hit"||label=="attack")
                    {
                        Need(rainBefore>.98f&&TownPlan.Sky(TownClock).Rain>.98f&&rain.Emitting&&rain.Visible&&
                            rain.Amount==Wanted(tier)&&rain.Position.IsEqualApprox(body.Position+new Vector3(-1.4f,14,0)),
                            "weather, roof gate, actual moving emitter position and configured rain capacity unchanged");
                    }
                    if(snapshot||frame%12==0)
                        result.Add(new(tier.ToString(),label,frame,TownClock,rain.Amount,rain.Emitting,rain.Visible,rain.IsProcessingInternal(),
                            body.Position.X,body.Position.Y,body.Position.Z,Inventory(world,rain),Inventory(worldActors,rain),
                            Inventory(body,rain),us,bytes));
                }
                // Real weather path is invoked by actual field physics.
                // The preparatory tick cannot change the enemy into a cast.
                await Tick("prepare",true);
                Need(rain.Emitting&&rain.Visible&&rain.Amount==Wanted(previous),"actual sun shower before selecting tier");
                var before=Read(rain);var beforeWorld=Inventory(world,rain);var beforeActors=Inventory(worldActors,rain);var beforeBody=Inventory(body,rain);
                if(menu)
                {
                    stage=tier+" actual menu while rain emits";
                    Tap(Key.Escape);await Frames();await Click("Graphics quality");
                    await Click(tier.ToString());
                    Need(Buttons().Single(x=>x.Text.StartsWith(tier.ToString(),StringComparison.Ordinal)).Text.Contains("Selected"),
                        "actual requested graphics tier menu selected");
                    Need(GameGraphicsQuality.State.Read(root)==GameGraphicsQuality.Profile(original,tier),"original viewport tier settings");
                    await Click("Back");await Click("Resume");Need(panel==null,"actual resume returns field");
                }
                else Need(!GraphicsQualityMenuAvailable()&&graphicsQuality==null,"feature flags absent leave original quality");
                var after=Read(rain);
                Need(after.Amount==Wanted(tier)&&after.Emitting==before.Emitting&&after.Visible==before.Visible&&after.InternalProcessing==before.InternalProcessing&&
                    Properties(rain)==props&&after.Position==before.Position&&Ui(root)==originalUi&&Engine.PhysicsTicksPerSecond==60,
                    "native resize only on selected background rain, original emitter/resource/clock/UI preserved");
                var afterActors=Inventory(worldActors,rain);var afterBody=Inventory(body,rain);
                static bool SameEmitters(RenderInventory a,RenderInventory b)=>a.OtherCpuEmitters==b.OtherCpuEmitters&&
                    a.OtherCpuSlots==b.OtherCpuSlots&&a.OtherCpuEmittingSlots==b.OtherCpuEmittingSlots&&
                    a.OtherGpuEmitters==b.OtherGpuEmitters&&a.OtherGpuSlots==b.OtherGpuSlots;
                Need(Inventory(world,rain)==beforeWorld&&SameEmitters(beforeActors,afterActors)&&SameEmitters(beforeBody,afterBody),
                    "actual static world resources and unrelated emitter configuration unchanged through tier selection");

                stage=tier+" real movement and sentry warning";
                var movementStart=body.Position;
                KeyState(Key.W,true);
                for(int i=0;i<32&&foe.Windup<=0;i++)await Tick("movement");
                KeyState(Key.W,false);
                float movement=Flat(body.Position-movementStart).Length();
                Need(movement>.55f,"actual paid/native controller movement, not stationary synthetic rain");
                for(int i=0;i<150&&foe.Windup<=0;i++)await Tick("warning");
                Need(foe.Warning!=null&&foe.Windup>0&&foe.Warning.IsInsideTree()&&foe.Warning.IsVisibleInTree()&&
                    InsideAttack(foe),"actual real ordinary readable committed warning");
                var cue=foe.Warning!;
                var warn=new WarningRecord(frame,foe.Duration,foe.Windup,foe.Ring,cue.Mesh!.GetAabb(),cue.Position,cue.Scale,cue.CastShadow);
                var warningWorld=Inventory(world,rain);var warningActors=Inventory(worldActors,rain);var warningBody=Inventory(body,rain);
                float hp=life;int initial=foe.Hp;
                await Tick("hit",true);
                for(int i=0;i<150&&foe.Windup>0;i++)await Tick("hit");
                Need(foe.Warning==null&&life<hp&&foe.Windup<=0&&initial==foe.Hp&&body.IsOnFloor(),"actual original standing damage resolution in rain");
                float damage=hp-life;int hitFrame=frame;
                var standing=body.Position;
                stage=tier+" actual attack";
                // The real lock plus bound art input, not injected damage.
                yaw=Facing(Flat(foe.A.Pos-body.Position));Tap(Key.Tab);
                Need(focus==foe&&int.TryParse(j.KeyForArt(1),out _),"actual intended field target and bound core art");
                int key=int.Parse(j.KeyForArt(1));float priorEnergy=energy;
                Tap((Key)((int)Key.Key0+key));
                await Tick("attack",true);
                for(int i=0;i<40&&foe.Hp==initial;i++)await Tick("attack");
                Need(foe.Hp<initial&&energy<priorEnergy&&cooldown[0]>0&&recovery>0,"actual accepted paid art and native attack response");
                var combat=new CombatRecord(movement,standing,warn,hitFrame,damage,initial-foe.Hp,energy,recovery,cooldown[0],
                    warningWorld,warningActors,warningBody);
                if(control==null)control=combat;
                else Need(Mathf.Abs(control.Movement-combat.Movement)<.02f&&control.Position.DistanceTo(combat.Position)<.02f&&
                    control.Warning.Frame==combat.Warning.Frame&&control.Warning.Duration==combat.Warning.Duration&&
                    control.Warning.Windup==combat.Warning.Windup&&control.Warning.Ring==combat.Warning.Ring&&
                    control.Warning.MeshBounds==combat.Warning.MeshBounds&&control.Warning.Position.DistanceTo(combat.Warning.Position)<.02f&&
                    control.Warning.Scale.IsEqualApprox(combat.Warning.Scale)&&control.Warning.Shadow==combat.Warning.Shadow&&control.HitFrame==combat.HitFrame&&Mathf.Abs(control.IncomingDamage-combat.IncomingDamage)<.001f&&
                    control.OwnDamage==combat.OwnDamage&&Mathf.Abs(control.Energy-combat.Energy)<.001f&&
                    Mathf.Abs(control.Recovery-combat.Recovery)<.001f&&Mathf.Abs(control.Cooldown-combat.Cooldown)<.001f,
                    "identical actual player movement, telegraph, enemy hit, own damage and paid timing across all quality tiers");
                tiers.Add(new(tier.ToString(),root.Scaling3DScale,(int)root.Msaa3D,before.Amount,after.Amount,before.Emitting,after.Emitting,
                    before.InternalProcessing,after.InternalProcessing,before.Visible,after.Visible,combat));

                // Controlled native shelter: current authored scene otherwise
                // stays unchanged. Existing actual upward ray must suppress
                // and then resume rain; a dry clock must not emit.
                stage=tier+" actual existing shelter/dry controls";
                var roof=new StaticBody3D{Position=body.Position+Vector3.Up*7,CollisionLayer=1,CollisionMask=0};
                roof.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(3,.3f,3)}});worldActors.AddChild(roof);await Physics(3);
                for(int i=0;i<16;i++)await Tick("roof");
                Need(TownPlan.Sky(TownClock).Rain>.98f&&!rain.Emitting&&!rain.Visible&&rain.Amount==Wanted(tier),
                    "original roof ray suppresses heavy weather emission at each tier");
                roof.QueueFree();await Physics(3);
                for(int i=0;i<16;i++)await Tick("roof-removed");
                Need(rain.Emitting&&rain.Visible&&rain.Amount==Wanted(tier),"original shelter exit resumes selected real emitter");
                world.LocalTimeOffset=-WorldTime;
                for(int i=0;i<3;i++)await Tick("dry");
                Need(TownPlan.Sky(TownClock).Rain<.01f&&!rain.Emitting&&rain.Amount==Wanted(tier),
                    "original dry phase capacity idle, no rain forced");
                world.LocalTimeOffset=168-WorldTime;
                for(int i=0;i<16;i++)await Tick("rain-restored");
                Need(rain.Emitting&&rain.Visible&&rain.Amount==Wanted(tier),"original wet phase restores selected real emitter");
                Need(File.ReadAllBytes(seed).SequenceEqual(disk)&&Ui(root)==originalUi,"isolated seed and root UI preserved");
                GD.Print($"PIPE11 {(requested?"candidate":"old")} {tier} scale={root.Scaling3DScale:F2} rain={before.Amount}->{after.Amount} emit={before.Emitting}/{after.Emitting} processing={before.InternalProcessing}/{after.InternalProcessing} moved={movement:F2} tell={warn.Duration:F3} hit={damage:F2} own={combat.OwnDamage} otherCPU={warningWorld.OtherCpuSlots}");
                previous=tier;iteration++;

                if(tier==GameGraphicsQuality.Tier.Low)
                {
                    stage="Low actual realm rebuild";
                    var old=world;
                    Need(j.CanTravel(1),"actual travel eligibility");j.Travel(1);Build();await Frames(6);
                    Need(!GodotObject.IsInstanceValid(old)&&j.Realm==1&&
                        world.GetChildren().OfType<CpuParticles3D>().Single().Amount==220&&
                        !world.GetChildren().OfType<CpuParticles3D>().Any(n=>n.Name.ToString()=="Sun shower")&&
                        graphicsQuality?.Selection==tier,"actual Society ambient unchanged, Low session selection retained");
                    old=world;
                    Need(j.CanTravel(0),"actual return eligibility");j.Travel(0);Build();await Frames(6);
                    Need(!GodotObject.IsInstanceValid(old)&&Rain().Amount==Wanted(tier)&&graphicsQuality?.Selection==tier,
                        "actual new Karakura owner retains selected rain budget");
                }
            }
            Need(tiers.Count==choices.Length&&Rain().Amount==1900&&GameGraphicsQuality.State.Read(root)==original,
                "original explicit Quality restored exactly");
            var dir=Path.Combine(ProjectSettings.GlobalizePath("user://"),"rain-budget-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"summary.json"),JsonSerializer.Serialize(new{
                Description="Configured native CPU particle slots during actual movement/attack and warning; flags, node/mesh/material counts are scene inventory only. Physics tick timings are diagnostic, exclude native engine particle/render work. No actual per-frame alive particle count, FPS or GPU conclusion.",
                Requested=requested,Menu=menu,Tiers=tiers,Frames=result,Host=OS.GetProcessorName(),Godot=Engine.GetVersionInfo()["string"].AsString()},
                new JsonSerializerOptions{WriteIndented=true,IncludeFields=true}));
            GD.Print($"PIPE11 RAIN BUDGET PASS {choices.Length} quality arms {iteration} real movement/combat profiles, original restore; {dir}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{KeyState(Key.W,false);}
    }
}

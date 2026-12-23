using Godot;
using System.IO;
namespace Adventure;

public partial class SaltCrownBreakCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/salt-crown-break-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Salt Crown profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckSaltCrownBreak(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSaltCrownBreak()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int count){for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int test=0;test<3;test++)
            {
                bool broken=test<2,safe=test==0;
                int tier=test==2?100:30;
                string file=ProjectSettings.GlobalizePath("user://salt-"+test+".json");
                File.WriteAllText(file,
                    """
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                     "Realm":2,"Cleared":3,"SurveyRank":2,"Remembered":7}
                    """);
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(test==0)SetupNetwork();
                await Frames(4);
                LoadContractWave(tier,2,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==11);
                Need(f.ContractTier==tier&&f.ContractGuardian&&f.ContractStats.Name=="The Salt Crown","authored final wave");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                Need(!Online,"solo authoritative replay");
                var upper=f.A.Rig.UpperBodyPivot;
                // Baseline-safe node identification: actual third spire
                // geometry from StyleContractFoe, not test-only fields.
                var spire=upper.GetChildren().OfType<MeshInstance3D>().Single(m=>
                    m.Mesh is PrismMesh p&&Mathf.Abs(p.Size.Y-1.23f)<.001f&&
                    m.Position.IsEqualApprox(new Vector3(0,1.05f,.36f)));
                var sideSpires=upper.GetChildren().OfType<MeshInstance3D>().Where(m=>
                    m.Mesh is PrismMesh p&&Mathf.Abs(p.Size.Y-.91f)<.001f&&
                    Mathf.Abs(Mathf.Abs(m.Position.X)-.41f)<.001f&&Mathf.Abs(m.Position.Y-1.05f)<.001f).ToArray();
                Need(spire.Visible&&sideSpires.Length==2&&sideSpires.All(s=>s.Visible),"three intact authored spires");
                var origin=f.Home;f.A.Pos=origin;f.Delay=0;
                if(tier==100)f.Hp=f.Max/2; // real existing faster second-half recovery
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                var aim=axes.FirstOrDefault(a=>new[]{a,a.Cross(Vector3.Up),-a.Cross(Vector3.Up)}.All(v=>
                    ClearTownPath(origin,origin+v*3.1f)&&!InsideRaid(origin+v*3.1f)));
                Need(aim!=Vector3.Zero,"clear real ground for initial/redirected wedge");
                var breaker=aim.Cross(Vector3.Up);
                body.Position=origin+aim*3.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=f;time=10+20*test;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;flow=new();Array.Clear(cooldown);
                Need(Engaged(f),"actual encounter engaged");
                void Tick(){time+=dt;TickFoe(f,dt);}
                Tick();
                Need(f.Warning!=null&&f.Windup>1.39f&&f.Pattern.Width==8&&f.Pattern.Recovery==1.85f&&
                    ContractThreat(f,body.Position),"real first 1.4s ground-wave tell");
                var mark=f.ContractCenter;
                var heading=f.ContractHeading;
                if(broken)
                {
                    // Move across the initial aim, then land the actual slot4
                    // heavy hit. No direct assignment of Broken or heading.
                    body.Position=origin+breaker*3.1f;body.ResetPhysicsInterpolation();
                    int before=f.Hp;
                    Attack(4);
                    Need(f.Hp<before&&f.Broken&&f.Windup>0&&f.ContractCenter==mark&&
                        Mathf.Abs(Mathf.AngleDifference(heading,f.ContractHeading))>1.5f,
                        "real heavy hit rotates the authored safe gap");
                    Need(!ContractThreat(f,body.Position)&&ContractThreat(f,origin-breaker*3.1f),
                        "actual safe wedge tracks breaker, opposite side dangerous");
                    Need(((ShaderMaterial)f.Warning!.MaterialOverride).GetShaderParameter("gap").AsBool(),
                        "existing warning gap state");
                    if(baseline)Need(spire.Visible,"baseline break leaves full body spire intact");
                    else
                    {
                        var fracture=upper.GetNodeOrNull<Node3D>("SaltCrown_Fracture");
                        Need(!spire.Visible&&fracture is {Visible:true}&&sideSpires.All(s=>s.Visible),
                            "one spire immediately shatters while the other two remain");
                        // The same replication path must present the existing
                        // Broken bit without a new field or synthetic host hit.
                        Need((ContractFlags(f)&2)!=0,"existing replicated Broken flag");
                    }
                    if(!safe){body.Position=origin-breaker*3.1f;body.ResetPhysicsInterpolation();}
                }
                else Need(!f.Broken&&ContractThreat(f,body.Position),"unbroken ring threatens player");
                var committedHeading=f.ContractHeading;
                float hp=life;
                var oldRoot=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                var oldWorld=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                int ticks=0;
                while(f.Windup>0&&ticks++<120)
                {
                    Need(f.ContractCenter==mark&&f.ContractHeading==committedHeading,"no retarget after legal break");
                    Tick();
                }
                Need(ticks<120&&f.Warning==null&&(safe?life==hp:life<hp),"real wedge escape versus danger damage");
                float expectedDelay=tier==100?1.85f*.7f:1.85f;
                Need(Mathf.Abs(f.Delay-expectedDelay)<.02f,"existing recovery and champion cadence");
                MeshInstance3D fx;
                if(baseline)
                {
                    fx=GetChildren().OfType<MeshInstance3D>().Single(m=>!oldRoot.Contains(m.GetInstanceId())&&
                        m.Mesh is TorusMesh mesh&&Mathf.Abs(mesh.OuterRadius-2)<.001f&&
                        m.Position.IsEqualApprox(mark+Vector3.Up*.2f));
                    Need(fx.Mesh is TorusMesh,"baseline paints full circle even for a broken wedge");
                }
                else
                {
                    fx=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>!oldWorld.Contains(m.GetInstanceId())&&
                        m.Name.ToString().StartsWith("SaltCrown_Impact",StringComparison.Ordinal));
                    Need(fx.GlobalPosition.IsEqualApprox(mark)&&Mathf.Abs(Mathf.AngleDifference(fx.Rotation.Y,committedHeading))<.001f,
                        "wave retains committed heading and center");
                    var pts=fx.Mesh!.GetFaces();
                    Need(pts.Length is >=600 and <=1000&&pts.All(v=>float.IsFinite(v.X+v.Y+v.Z)&&
                        new Vector2(v.X,v.Z).Length()<=8.001f&&v.Y<=.7f),"bounded authored radius and low ground silhouette");
                    Need(pts.All(v=>!broken||v.Z>=0||Mathf.Abs(v.X)>-v.Z*.57735f),"no geometry in actual safe sector");
                    Need(pts.Max(v=>new Vector2(v.X,v.Z).Length())>7.99f,"wave reaches real threat boundary");
                    if(!broken)Need(pts.Any(v=>v.Z< -7.99f&&Mathf.Abs(v.X)<.02f),"intact wave includes forward sector");
                }
                GD.Print($"SALT CROWN {(baseline?"BASELINE":"PASS")} tier={tier} broken={broken} safe={safe} "+
                    $"damage={hp-life:F3} tellTicks={ticks} recovery={f.Delay:F3} spireVisible={spire.Visible}");
                await Frames(24);
                Need(!GodotObject.IsInstanceValid(fx),"impact lifetime cleanup");
                if(broken)
                {
                    Need(f.Broken&&f.Windup==0,"broken state persists through impact");
                    // Use actual next commitment, not a test assignment.
                    body.Position=f.A.Pos+breaker*3.1f;body.ResetPhysicsInterpolation();
                    int wait=0;
                    while(f.Windup<=0&&wait++<150)Tick();
                    Need(f.Windup>0&&!f.Broken&&spire.Visible&&
                        (baseline||upper.GetNodeOrNull<Node3D>("SaltCrown_Fracture") is {Visible:false}),
                        "spire reconstructs only at next real tell");
                }
            }
            GD.Print(baseline?"SALT CROWN BASELINE COMPLETE 3":"SALT CROWN BREAK COMPLETE 3");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

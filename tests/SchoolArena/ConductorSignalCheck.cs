using Godot;
using System.IO;
namespace Adventure;

public partial class ConductorSignalCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/conductor-signal-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Conductor signal fixture.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckConductorSignal(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckConductorSignal()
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
            string file=ProjectSettings.GlobalizePath("user://conductor.json");
            File.WriteAllText(file,
                """
                {"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Realm":0,"Cleared":3}
                """);
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();
            await Frames(4);
            for(int test=0;test<2;test++)
            {
                bool bait=test==0;
                LoadContractWave(18,2,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==3);
                Need(f.ContractGuardian&&f.ContractStats.Name=="The Last Conductor","actual 18 final-wave boss");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                // Same real marker before and after: node owns the static
                // signal cylinder, glow ring, sphere and label.
                var marker=f.A.Root.GetChildren().OfType<MeshInstance3D>().Single(m=>m.TopLevel&&
                    m.Mesh is CylinderMesh c&&Mathf.Abs(c.Height-2)<.001f&&
                    m.GlobalPosition.IsEqualApprox(f.Signal+Vector3.Up));
                var label=marker.GetChildren().OfType<Label3D>().Single();
                string Text(string post)=>baseline?"BAIT CHARGE":post;
                var home=f.Home;var along=Flat(f.Signal-home).Normalized();
                float sign=bait?1:-1;
                f.A.Pos=home;f.Delay=0;
                focus=f;time=10+20*test;life=MaxLife;energy=100;
                guard=false;dodge=dash=ward=recovery=0;flow=new();Array.Clear(cooldown);
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(home+along*sign*5.8f);await Frames(2);
                Need(Engaged(f)&&ClearTownPath(home,body.Position)&&ClearTownPath(home,f.Signal),
                    "clear actual train/signal corridor");
                void Tick(){time+=dt;TickFoe(f,dt);}
                Tick();
                Need(f.Warning!=null&&f.Windup>1.34f&&!f.SecondBeat&&ContractThreat(f,body.Position),
                    "actual first committed train lane");
                Need(ContractThreat(f,f.Signal)==bait&&label.Text==Text(bait?"SIGNAL IN LINE":"LINE LOCKED · DODGE"),
                    "display matches actually locked lane, not player moving later");
                var paint=(ShaderMaterial)f.Warning!.MaterialOverride;
                Need(paint.GetShaderParameter("interruptible").AsBool()==baseline,
                    "Conductor must not draw false heavy-interrupt target");
                if(!bait)
                {
                    // Actual heavy hit is not the signal mechanic and must
                    // not cancel the first lane in either version.
                    int hp=f.Hp;
                    Attack(4);
                    Need(f.Hp<hp&&f.Windup>0&&!f.Broken&&f.Warning!=null,
                        "true ordinary heavy cast cannot interrupt conductor");
                }
                var committed=f.ContractCenter;var heading=f.ContractHeading;
                var side=along.Cross(Vector3.Up);
                var safe=body.Position+side*3.2f;
                if(!ClearTownPath(home,safe))safe=body.Position-side*3.2f;
                Place(safe);
                Need(!ContractThreat(f,body.Position)&&ClearTownPath(home,body.Position),"actual sidestep");
                float before=life;int ticks=0;
                while(!f.SecondBeat&&f.Windup>0&&ticks++<120)
                {
                    Need(f.ContractCenter==committed&&f.ContractHeading==heading,"locked first tell");
                    Tick();
                }
                Need(ticks<120&&life==before&&Mathf.Abs(ticks*dt-1.35f)<=dt+.004f,"original tell and real miss");
                if(bait)
                {
                    Need(!f.SecondBeat&&f.Windup==0&&f.Exposed&&
                        f.A.Pos.IsEqualApprox(f.Signal)&&Mathf.Abs(f.ExposedUntil-time-3f)<.02f&&
                        Mathf.Abs(f.Delay-3f)<.02f&&label.Text==Text("SIGNAL GROUNDED · OPEN"),
                        "actual successful train bait cancels echo and earns existing 3s opening");
                    // Stand within reach after the real opening expires.
                    // Remaining at the signal is explicitly ineligible for
                    // a new bait, even though its first lane contains it.
                    Place(f.Signal+along*4.5f);
                    Need(ClearTownPath(f.A.Pos,body.Position),"clear next near-signal lane");
                    int wait=0;
                    while(f.Windup<=0&&wait++<240)Tick();
                    Need(wait<240&&f.Warning!=null&&f.A.Pos.DistanceSquaredTo(f.Signal)<=4&&
                        ContractThreat(f,f.Signal)&&!f.SecondBeat&&!f.Exposed&&
                        label.Text==Text("TOO CLOSE · DODGE"),
                        "near signal still cannot ground another train");
                }
                else
                {
                    Need(f.SecondBeat&&f.Windup>.90f&&!f.Exposed&&f.Warning!=null&&
                        label.Text==Text("ECHO · NO BAIT")&&
                        !((ShaderMaterial)f.Warning!.MaterialOverride).GetShaderParameter("interruptible").AsBool(),
                        "real mandatory echo after missed signal; not baitable");
                }
                GD.Print($"CONDUCTOR {(baseline?"BASELINE":"PASS")} bait={bait} firstFrames={ticks} "+
                    $"secondBeat={f.SecondBeat} nearSignal={f.A.Pos.DistanceSquaredTo(f.Signal)<=4} label={label.Text}");
            }
            // Control authored banner guardian: the gold heavy-interrupt
            // annotation is real for kind7 and must remain enabled.
            ResetContract();await Frames(4);
            string control=ProjectSettings.GlobalizePath("user://conductor-control.json");
            File.WriteAllText(control,
                """
                {"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Realm":1,"Cleared":3}
                """);
            j=Journey.Load(control);j.StartTestRun();Build();await Frames(3);
            LoadContractWave(26,2,true);await Frames(3);
            var banner=foes.Single(x=>x.ContractKind==7);banner.Delay=0;
            body.Position=banner.Home+Vector3.Back*3.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            time=65;life=MaxLife;
            Need(Engaged(banner)&&ClearTownPath(banner.A.Pos,body.Position),"actual banner control");
            TickFoe(banner,dt);
            Need(banner.Warning!=null&&((ShaderMaterial)banner.Warning.MaterialOverride).GetShaderParameter("interruptible").AsBool(),
                "real interruptible banner still advertised");
            GD.Print(baseline?"CONDUCTOR BASELINE COMPLETE 2 + control":"CONDUCTOR SIGNAL COMPLETE 2 + control");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

// Test-only extension. See tests/SchoolArena/README.md.
using Godot;
using System.IO;

namespace Adventure;

// No world simulation or input. Render state still goes through the same
// release methods and rig as the field, including the real V unlock check.
public partial class ReleaseCheck : Expedition
{
    public override void _Ready()=>ExerciseReleases();
    public override void _PhysicsProcess(double dt){}
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    // The origin paths bypass SchoolCatalog. Exercise them separately,
    // including the Academy's concealed look and joining mid-release.
    async Task CheckPressure()
    {
        for(int race=1;race<=5;race++)
        for(int style=0;style<Look.Effects.Length;style++)
        {
            var look=Look.Default(race) with {PressureStyle=style,Aura=8};
            var actor=new Actor(worldActors,race,"",look:look);
            var aura=actor.AttachPressure();
            var socket=actor.Rig.WeaponSocket;
            var original=socket.FindChildren("*","MeshInstance3D",true,false)
                .Cast<MeshInstance3D>().Where(n=>!actor.BowString(n)).ToDictionary(n=>n,n=>n.Layers);
            void VerifyLayers(bool hidden)
            {
                if(original.Count==0 || original.Any(pair=>pair.Key.Layers!=(hidden?0:pair.Value)))
                    throw new Exception($"Weapon masking failed for race {race}, style {style}");
            }
            aura.Burst(intentional:true);
            aura._Process(1);
            if(aura.GetChild<MeshInstance3D>(0).Visible!=(style!=4))throw new Exception("Concealment");
            foreach(float expected in race==2 ? new[]{0f,.55f,1f} : new[]{0f,1f})
            {
                bool advanced=expected>0;
                var visual=new ReleaseVisual(race,Motif.Petal,Pattern.Duel,0,Bankai:race==1 && advanced,
                    FinalForm:race==2 && expected==.55f,Vollstandig:race==2 && expected==1,
                    Segunda:race==5 && advanced,
                    Progress:race is 3 or 4 && advanced ? 5 : 0);
                actor.WearRelease(visual,advanced?6:0);
                aura.InRelease(true);
                if(!advanced)actor.AdvanceRelease(.37f);
                actor.Pose(1,.016f,false);
                var root=actor.Root.GetNode<Node3D>("Manifestation");
                var field=root.GetChild<MeshInstance3D>(0);
                if(field.GetInstanceShaderParameter("burst_power").AsSingle()!=expected)
                    throw new Exception($"Burst strength for race {race}");
                aura.Burst(intentional:true,power:visual.BurstPower);
                aura._Process(.81);
                if(aura.GetChild<MeshInstance3D>(0).Visible!=advanced)
                    throw new Exception("Incorrect second surge duration");
                aura._Process(.4);
                if(aura.GetChild<MeshInstance3D>(0).Visible)throw new Exception("Lingering burst");
                if(race!=4 && (field.GetInstanceShaderParameter("style").AsInt32()!=(style==4?0:style) ||
                    field.GetInstanceShaderParameter("race").AsInt32()!=race ||
                    !field.GetInstanceShaderParameter("tone").AsColor().IsEqualApprox(look.AuraColor)))
                    throw new Exception("Release lost wardrobe pressure");
                if(race==1 && root.GetChildCount()!=1)throw new Exception("Extra default swords");
                if(race is 1 or 2)
                {
                    VerifyLayers(true);
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    if(!weapon.Visible || weapon.GetChildCount()!=1)throw new Exception("Missing weapon");
                    if(race==2 && (!field.GetInstanceShaderParameter("grip").AsVector3()
                        .IsEqualApprox(actor.Root.ToLocal(socket.GlobalPosition)) ||
                        (advanced ? weapon.Scale.Y!=1 : weapon.Scale.Y is <=0 or >=1)))
                        throw new Exception("Reishi failed to follow the forming bow");
                }
                actor.RegaliaFx!.Fold();
                actor.AdvanceRelease(1);
                aura.InRelease(false);
                VerifyLayers(false);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            actor.Root.QueueFree();
        }
        GD.Print("PRESSURE CHECK COMPLETE");
    }

    protected async void ExerciseReleases()
    {
        try
        {
            if(DisplayServer.GetName()!="headless")throw new Exception("Use headless mode");
            var folder=ProjectSettings.GlobalizePath("res://.godot/release-check");
            Directory.CreateDirectory(folder);
            // Keep audio outside the tree. This fixture compresses 42 minutes
            // of sounds into seconds, faster than the dummy driver can mix.
            AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            hud.Hide();hud.Cooldowns=cooldown;
            worldActors=new();AddChild(worldActors);
            await CheckPressure();
            int passed=0;
            for(int race=1;race<=5;race++)
            {
                int count=SchoolCatalog.Routes[race].Length;
                for(int index=0;index<count;index++)
                {
                    if(index==0 || race==5 && index<6)
                    {
                        string file=Path.Combine(folder,"test.json");
                        File.WriteAllText(file,$$"""
                        {"Route":{{race}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Beast":{{index%3}},"Remembered":{{(index>=3?7:0)}}}
                        """);
                        j=Journey.Load(file);
                        release=new();
                        Refit();
                        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    }
                    if(!j.Study(index))throw new Exception("Locked school "+index);
                    var name=j.ReleaseTitle;
                    // Audit actual release -> local camera cue on the first
                    // school of each origin, including the reduced preference.
                    if(index==0){cinematic=race!=2;ClearCamera();}
                    release.Land(true,false,false,false);
                    ActivateRelease();
                    if(!Released || player.RegaliaFx==null)throw new Exception("Activation "+name);
                    if(index==0 && releaseRevealPower!=(cinematic?CurrentVisual.BurstPower:-1f))
                        throw new Exception("Local release camera failed to arm "+name);
                    int children=player.Root.GetChildCount();
                    for(int step=1;step<=48;step++)
                    {
                        TickRelease(.25f);
                        time+=.25f;
                        player.Pose(time,1/60f,false);
                        if(index==0 && step<=4)
                        {
                            var aim=Vector3.Up*1.48f;float tilt=.44f;
                            var lens=FrameCombat(.25f,ref aim,ref tilt);
                            bool open=cinematic && step is 1 or 2;
                            if(open ? lens.X<=1.015f || lens.X>1.15f :
                                (!cinematic || step==4) && Mathf.Abs(lens.X-1f)>.003f)
                                throw new Exception($"Release reveal distance {name} at {step}: {lens.X}");
                            if(Mathf.Abs(lens.Y)>.001f || Mathf.Abs(lens.Z)>.001f || Mathf.Abs(camera.Fov-62)>.001f)
                                throw new Exception("Release modified orbit/roll/FOV "+name);
                        }
                        var fx=player.RegaliaFx;
                        if(fx==null || fx.Stage!=CurrentVisual.At(step*.25f) ||
                           fx.Visual.Theme!=j.ActiveSchool!.Motif || fx.Ending!=(step==48))
                            throw new Exception("Stage mismatch "+name+" at "+step);
                    }
                    if(Released)throw new Exception("Release failed to expire "+name);
                    if(releaseRevealPower!=-1)throw new Exception("Release camera failed to disarm "+name);
                    if(index==0){cinematic=true;ClearCamera();GD.Print($"RELEASE CAMERA PASS {race}");}
                    TickRelease(.5f);
                    TickRelease(.5f);
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(player.RegaliaFx!=null || player.Root.GetChildCount()!=children-1 ||
                        player.Rig.WeaponSocket.HasNode("SpiritEdge") || spirit.Scale!=Vector3.One)
                        throw new Exception("Lingering geometry "+name);
                    passed++;
                }
                GD.Print($"RACE {race} COMPLETE {count}");
            }
            GD.Print($"RELEASE CHECK COMPLETE {passed}");
            GetTree().Quit(passed==209?0:1);
        }
        catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

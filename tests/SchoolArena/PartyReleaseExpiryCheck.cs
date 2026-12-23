using Godot;
using System.IO;
using System.Reflection;
namespace Adventure;

public partial class PartyReleaseExpiryCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/party-release-expiry-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated replica presentation profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckPartyReleaseExpiry(); }).CallDeferred();
    }
}

public partial class Expedition
{
    // No peer, socket, RPC, simulated authority or save. Actual actor rig
    // receives the production bit-packed movement release flags. Reflection
    // permits this same fixture to compile in the unpatched baseline where
    // the factored production helpers do not yet exist.
    protected async Task CheckPartyReleaseExpiry()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Flush(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        try
        {
            // Expedition's base constructor eagerly creates these nodes.
            // Even a no-network, no-world fixture must give them scene-tree
            // ownership, including HUD's nested portrait viewport/camera.
            hud.Visible=false;
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            var apply=typeof(Expedition).GetMethod("ApplyReplicaRelease",BindingFlags.Instance|BindingFlags.NonPublic);
            var tick=typeof(Expedition).GetMethod("TickReplicaRelease",BindingFlags.Instance|BindingFlags.NonPublic);
            // The pre-patch phase logic below is the two relevant original
            // PartyMotion/TickParty lines, not an invented network transport.
            Need(baseline||apply!=null&&tick!=null,"production mirror helpers missing");
            var stage=new Node3D();AddChild(stage);
            (int race,string school)[] cases=[(1,"Rime Crown"),(2,"Polar Shift"),(4,"Pocket Room"),(5,"Black Antlers")];
            foreach(var sample in cases)
            {
                int race=sample.race;
                int index=Array.FindIndex(SchoolCatalog.Routes[race],s=>s.Name==sample.school);
                var school=School.Find(race,index)??throw new InvalidOperationException("actual canonical school missing");
                var advanced=new ReleaseVisual(race,school.Motif,school.Pattern,0,index,
                    Bankai:race==1,Vollstandig:race==2,Segunda:race==5,Progress:race==4?5:0);
                var look=Look.Default(race) with {PressureStyle=0};
                var actor=new Actor(stage,race,sample.school,look:look);
                var aura=actor.AttachPressure();
                var m=new PartyMember{Form=race,Model=actor,Spirit=aura,Look=look};
                var field=aura.GetChild<MeshInstance3D>(0);
                bool Quiet()=>field.GetInstanceShaderParameter("quiet").AsBool();
                partyClock=10;
                void Receive(int flags)
                {
                    m.Hidden=(flags&8)!=0;
                    if(!baseline){apply!.Invoke(this,new object[]{m,flags});return;}
                    // Exact relevant prior receive-side visual logic.
                    aura.Visible=!m.Hidden;
                    aura.Scale=Vector3.One*(m.Form==4&&(flags&16)!=0?1.35f:1);
                    aura.InRelease((flags&16)!=0);
                    if((flags&16)!=0&&!m.Hidden&&m.Form is >=1 and <=5)
                    {
                        var visual=ReleaseVisual.Read(m.Form,flags,out float age);
                        if(actor.RegaliaFx is not {Ending:false} fx||fx.Visual!=visual)actor.WearRelease(visual,age);
                        else if(visual.At(age)!=fx.Stage)fx.Change(age);
                    }
                    else if(m.Hidden)actor.ClearRelease();
                    else actor.RegaliaFx?.Fold();
                }
                void Tick(int frames)
                {
                    for(int i=0;i<frames;i++)
                    {
                        partyClock+=dt;
                        if(baseline)actor.AdvanceRelease(dt);
                        else tick!.Invoke(this,new object[]{m,dt});
                        actor.Pose(partyClock,dt,false);
                    }
                }
                // Real age encoded with the existing signed school ID and
                // stage bits. No invisible age counter fabricated in the rig.
                Receive(16|advanced.Flags(11.5f));
                Need(actor.RegaliaFx is {Ending:false} fx&&fx.Visual==advanced&&fx.Stage==advanced.At(11.5f)&&Quiet(),
                    "real packed stage and release aura");
                Need(Mathf.Abs(aura.Scale.X-(race==4?1.35f:1f))<.001f,"existing released aura scale");
                Tick(6);
                Receive(16|advanced.Flags(11.6f)); // one normal renewal
                Tick(32); // elapsed 0.633s < local grace: no premature fold
                Need(actor.RegaliaFx is {Ending:false}&&Quiet(),"active grace boundary");
                Tick(4); // elapsed 0.700s: release already expired, no clear packet
                var ended=actor.RegaliaFx?.Ending==true;
                if(baseline)Need(!ended&&Quiet(),"baseline indefinite release without inactive snapshot");
                else Need(ended&&!Quiet()&&aura.Scale==Vector3.One,"replica deadline folds and restores base pressure");
                Tick(62);await Flush();
                if(baseline)
                    Need(actor.RegaliaFx is {Ending:false}&&Quiet(),"baseline still incorrectly in released model after actual 12s");
                else
                    Need(actor.RegaliaFx==null&&!Quiet()&&aura.Scale==Vector3.One&&
                        !actor.Root.HasNode("Manifestation")&&!actor.Rig.WeaponSocket.HasNode("SpiritEdge"),
                        "real native model, joint attachments and weapon cleared after original fold lifetime");
                GD.Print($"PARTY RELEASE {(baseline?"BASELINE":"PASS")} {race}/{school.Name} stage={advanced.At(0)} timeoutFold={ended}");

                // A normal explicit inactive sample remains valid/idempotent.
                Receive(0);Tick(64);await Flush();
                Need(actor.RegaliaFx==null&&!Quiet()&&aura.Scale==Vector3.One,"ordinary inactive sample still clears");
                // A real next release / advanced stage can arrive while the
                // previous estimated deadline was about to expire. Its age
                // renews the clock, not the player combat state.
                if(race!=4)
                {
                    var first=advanced with {Bankai=false,Vollstandig=false,FinalForm=race==2,Segunda=false};
                    Receive(16|first.Flags(11.75f));Tick(10);
                    Receive(16|advanced.Flags(0));Tick(50);
                    Need(actor.RegaliaFx is {Ending:false} fresh&&fresh.Stage==advanced.At(0)&&Quiet(),
                        "new actual stage keeps full fresh release instead of expiring at earlier deadline");
                }
                else
                {
                    Receive(16|advanced.Flags(0));Tick(50);
                    Need(actor.RegaliaFx is {Ending:false}&&Quiet()&&Mathf.Abs(aura.Scale.X-1.35f)<.001f,
                        "fresh Fullbring release does not inherit old deadline");
                }
                Receive(0);Tick(64);await Flush();
                Need(actor.RegaliaFx==null&&!Quiet(),"normal subsequent fold");
                actor.Root.QueueFree();await Flush();
            }
            GD.Print(baseline?"PARTY RELEASE BASELINE COMPLETE 4":"PARTY RELEASE EXPIRY COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

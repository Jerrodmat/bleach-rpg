using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class SpiritChronicleCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/chronicle-smoke");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated chronicle-smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(CheckChronicle).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckChronicle()
    {
        string stage="start";
        bool walking=false,sensing=false;
        static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void SenseKey(bool yes){if(sensing==yes)return;sensing=yes;KeyState(Key.Q,yes);}
        async Task Wait(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int frames,string why){
            for(int i=0;i<frames&&!done();i++)await Wait(1);Check(done(),why);
        }
        void Click(string label)
        {
            Check(panel!=null,"expected native menu "+label);
            var buttons=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(x=>x.IsVisibleInTree()&&!x.Disabled).ToArray();
            var matches=buttons.Where(x=>x.Text.StartsWith(label,StringComparison.Ordinal)).ToArray();
            Check(matches.Length==1,"expected single "+label+" in "+string.Join(" | ",buttons.Select(x=>x.Text)));
            matches[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        void StageApproach(Vector3 p,string why)
        {
            Walk(false);SenseKey(false);
            if(focus!=null)ToggleFocus();
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY CELL APPROACH "+why+" "+p);
        }
        async Task WalkTo(Vector3 point)
        {
            Check(panel==null,"walk requires free field");
            float initial=Flat(body.Position-point).Length();
            Check(initial>3.6f,"must actually walk between sites");
            for(int i=0;i<1800&&Flat(body.Position-point).Length()>1.2f;i++)
            {
                yaw=Facing(Flat(point-body.Position));
                Walk(true);await Wait(1);
            }
            Walk(false);await Wait(8);
            Check(Near(point)&&body.IsOnFloor(),$"actual grounded approach {point}, reached {body.Position}");
            GD.Print($"CHRONICLE WALK {initial:F1}m → {point}");
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Check(j.ChronicleTotal==0&&j.ChronicleOpen,"genuine pre-chronicle completed campaign");
            int original=j.Coins;
            for(int realm=0;realm<3;realm++)
            {
                stage="realm gate "+realm;
                if(j.Realm!=realm)
                {
                    StageApproach(gatePos+Vector3.Back*5.6f,"existing realm gate");
                    await Wait(8);await WalkTo(gatePos);Tap(Key.E);await Wait(4);
                    Click(new[]{"Human World","Soul Society","Hueco Mundo"}[realm]);await Wait(10);
                    Check(j.Realm==realm,"actual realm travel");Close();
                }
                int startCoins=j.Coins,priorKills=j.Kills,priorCleared=j.Cleared;
                foreach(var site in SpiritChronicle.For(realm))
                {
                    stage="atlas "+site.Name;
                    Tap(Key.I);await Wait(4);Click("Spirit Chronicle");await Wait(4);
                    Click((site.Id%3+1)+"  ·  "+site.Name);await Wait(4);
                    Check(townPin?.Point==ChroniclePoint(site,0),"actual atlas pin");
                    var anchor=ChroniclePoint(site,0);
                    // Only the long journey to the outer cell is staged.
                    // The initial 10m and the subsequent 22+44m site route
                    // use the actual movement physics and collision.
                    StageApproach(anchor+Vector3.Back*9,"outer cell "+site.Name);await Wait(12);
                    await WalkTo(anchor);
                    Check(ChroniclePrompt().StartsWith("E Investigate"),"native investigation prompt");
                    Tap(Key.E);await Wait(4);Click("Follow the trace");await Wait(4);
                    Check(j.ChronicleStage(site.Id)==1,"native first step");
                    await WalkTo(ChroniclePoint(site,1));
                    stage="interrupted Reikaku "+site.Name;
                    SenseKey(true);await Wait(10);SenseKey(false);await Wait(7);
                    Check(j.ChronicleStage(site.Id)==1&&chronicleScan==-1,"short scan has no credit");
                    stage="full Reikaku "+site.Name;
                    SenseKey(true);
                    await Until(()=>j.ChronicleStage(site.Id)==2,100,"actual sustained Q scan");
                    SenseKey(false);await Wait(4);
                    Check(townPin?.Point==ChroniclePoint(site,2),"actual resolution pin");
                    await WalkTo(ChroniclePoint(site,2));
                    stage="wrong answer "+site.Name;
                    int before=j.Coins;Tap(Key.E);await Wait(4);
                    Click(site.Choices[(site.Correct+1)%3]);await Wait(4);
                    Check(j.ChronicleStage(site.Id)==2&&j.Coins==before,"wrong answer cannot grant reward");
                    stage="resolve "+site.Name;
                    Click(site.Choices[site.Correct]);await Wait(6);
                    Check(j.ChronicleStage(site.Id)==3&&j.Coins==before+(j.ChronicleCount(realm)==3?23:8),
                        "actual one-time reward");
                    Click("Return to field");await Wait(6);
                    Check(ChronicleRefuge(body.Position)&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2,
                        "actual restored refuge");
                    before=j.Coins;Tap(Key.E);await Wait(4);Click("Return to field");await Wait(4);
                    Check(j.Coins==before,"replaying memory cannot grant reward twice");
                    GD.Print("CHRONICLE RESTORED "+site.Name+" "+j.ChronicleCount(realm)+"/3");
                }
                Check(j.ChronicleCount(realm)==3&&j.Coins==startCoins+39&&j.Kills==priorKills&&j.Cleared==priorCleared,
                    "real region reward, no guardian/hunt injection");
            }
            Check(j.ChronicleTotal==9&&j.Coins==original+117,"all nine actual discoveries");
            // Load this exact isolated profile again through the normal archive.
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Check(reload.Journey.ChronicleTotal==9&&reload.Journey.Coins==j.Coins,"actual archive persisted");
            GD.Print("WORLD-01 CHRONICLE COMPLETE nine sites, 27 destinations, all routes walked inside cells, one-time rewards, durable refuges");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("CHRONICLE FAILED "+stage+": "+ex);GetTree().Quit(1);}
        finally{Walk(false);SenseKey(false);}
    }
}

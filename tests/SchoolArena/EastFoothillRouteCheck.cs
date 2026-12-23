using Godot;
using System.IO;
namespace Adventure;

public partial class EastFoothillRouteCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/east-foothill-route-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated East foothill route profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckEastFoothillRoute();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckEastFoothillRoute()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("East foothill route: "+why);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        }
        void StopKeys(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames();}
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        async Task WalkTo(Vector3 point,bool sprint=false)
        {
            float initial=Flat(body.Position-point).Length();
            Need(initial>3.6f&&panel==null,"actual physical approach begins outside E radius");
            float height=0,maxSpeed=0;int air=0,k=0;bool sprintHeld=sprint;
            if(sprint)KeyState(Key.Shift,true);
            for(;k<4200&&Flat(body.Position-point).Length()>1.2f;k++)
            {
                // At Grandmaster travel speed, braking at 1.2m is too late.
                if(sprintHeld&&Flat(body.Position-point).Length()<24f){KeyState(Key.Shift,false);sprintHeld=false;}
                yaw=Facing(Flat(point-body.Position));KeyState(Key.W,true);await Frames(1);
                maxSpeed=Mathf.Max(maxSpeed,TravelSpeed);
                height=Mathf.Max(height,Mathf.Abs(body.Position.Y));if(!body.IsOnFloor())air++;
            }
            KeyState(Key.W,false);if(sprint)KeyState(Key.Shift,false);await Frames(8);
            Need(body.IsOnFloor()&&Near(point)&&height<.08f&&air==0,
                $"actual original flat grounded approach to {point} from {initial}m final {body.Position} distance {body.Position.DistanceTo(point):F2} speed {maxSpeed:F2} frames {k} wall {body.IsOnWall()} height {height} air {air}");
            Need(!sprint||maxSpeed>12f,"actual Shift+W exceeds walk speed");
            GD.Print($"EAST FOOTHILL actual grounded {(sprint?"sprint":"walk")} {initial:F1}m -> {point} reached {body.Position}, peak {maxSpeed:F2}m/s, frames {k}");
        }
        async Task RidgeWalk(Vector3 point,bool climb,bool raised)
        {
            float initial=Flat(body.Position-point).Length(),peak=body.Position.Y;int air=0,k=0;
            Need(panel==null&&initial>20,"physical ridge route begins well outside target");
            for(;k<2000&&Flat(body.Position-point).Length()>1.05f;k++)
            {
                yaw=Facing(Flat(point-body.Position));KeyState(Key.W,true);await Frames(1);
                peak=Mathf.Max(peak,body.Position.Y);if(!body.IsOnFloor())air++;
            }
            KeyState(Key.W,false);await Frames(8);
            float expected=climb&&raised?6.996f:0;
            Need(body.IsOnFloor()&&Flat(body.Position-point).Length()<1.5f&&Mathf.Abs(body.Position.Y-expected)<.65f&&
                (raised?peak>6.2f:peak<.08f)&&air==0,
                $"actual ridge {(climb?"ascent":"descent")} from {initial:F1}m reached {body.Position} peak {peak:F2}m air frames {air} k={k}");
            GD.Print($"EAST FOOTHILL real player ridge {(climb?"ascent":"descent")} {initial:F1}m peak {peak:F3}m final {body.Position} air frames {air}");
        }
        async Task RidgeFlight()
        {
            var ground=body.Position;float peak=ground.Y;
            await Tap(Key.F);Need(Flying,"actual player F takeoff at ridge summit");
            KeyState(Key.Space,true);
            for(int i=0;i<140&&body.Position.Y<ground.Y+8;i++){await Frames(1);peak=Mathf.Max(peak,body.Position.Y);}
            KeyState(Key.Space,false);await Frames(10);
            Need(Flying&&!body.IsOnFloor()&&peak-ground.Y>7.5f,"actual Space held airborne above actual ridge ground");
            KeyState(Key.Ctrl,true);
            for(int i=0;i<360&&Flying;i++)await Frames(1);
            KeyState(Key.Ctrl,false);await Frames(8);
            Need(!Flying&&body.IsOnFloor()&&Mathf.Abs(body.Position.Y-ground.Y)<.24f&&Flat(body.Position-ground).Length()<.6f,
                $"actual Ctrl descend/flare and physical touchdown {body.Position}, expected same summit {ground}");
            GD.Print($"EAST FOOTHILL actual flight summit departure {ground}, peak {peak:F3}m and native touchdown {body.Position}");
        }
        void HideFoes()
        {foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}}
        async Task Place(Vector3 start)
        {
            StopKeys();Close();ResetFlow();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;HideFoes();
            world.Stream(start,Vector3.Zero);body.Position=start+Vector3.Up*.22f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(12);
            Need(body.IsOnFloor(),"actual flat road nav-only placement outside local route");
        }
        try
        {
            Need(OS.GetCmdlineUserArgs().Contains("east-foothill-baseline"),"explicit isolated baseline quest check");
            string seed=ProjectSettings.GlobalizePath("user://east-foothill-route-source.json");
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":2,"Realm":1,"Cleared":1,"Examined":[true,true,true],"MovementXp":450}""");
            var next=Journey.Load(seed);
            Need(next.ChronicleOpen&&next.Realm==1&&next.ChronicleTotal==0,"existing legal awakened Seireitei frontier");
            var look=Wardrobe.Starter(1);look.Name="East foothill route QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,next,look);await Frames(12);Close();HideFoes();
            var site=SpiritChronicle.All[4];var anchor=ChroniclePoint(site,0);
            var start=anchor+Vector3.Back*8;await Place(start);
            Need(ChronicleReady&&ChronicleQuiet&&j.ChronicleStage(4)==0,"actual original nearby grove-independent check");
            int coins=j.Coins,xp=j.Xp,kills=j.Kills,clear=j.Cleared,level=j.Level;
            await WalkTo(anchor);
            Need(NearChronicle()?.Id==4&&ChroniclePrompt().StartsWith("E Investigate"),"actual original Bamboo Seal discovery");
            await Tap(Key.E);await Click("Follow the trace");
            Need(j.ChronicleStage(4)==1&&!j.ChroniclePathOpen(4)&&townPin?.Point==ChroniclePoint(site,1),"actual original first pin");
            await WalkTo(ChroniclePoint(site,1));KeyState(Key.Q,true);await Frames(10);KeyState(Key.Q,false);await Frames(8);
            Need(j.ChronicleStage(4)==1&&chronicleScan==-1,"actual interrupted held Q cannot claim progress");
            KeyState(Key.Q,true);
            for(int i=0;i<100&&j.ChronicleStage(4)!=2;i++)await Frames(1);
            KeyState(Key.Q,false);await Frames();
            Need(j.ChronicleStage(4)==2&&townPin?.Point==ChroniclePoint(site,2)&&!j.ChroniclePathOpen(4),"actual sustained Q and correct final marker");
            await WalkTo(ChroniclePoint(site,2));await Tap(Key.E);await Click(site.Choices[(site.Correct+1)%3]);
            Need(j.ChronicleStage(4)==2&&j.Coins==coins&&j.Xp==xp&&!j.ChroniclePathOpen(4),"actual incorrect memory rejected");
            await Click(site.Choices[site.Correct]);
            Need(j.ChronicleStage(4)==3&&j.ChroniclePathOpen(4)&&j.ChronicleCount(1)==1&&j.Coins==coins+8&&j.Xp==xp+18&&
                j.Level==level&&j.Kills==kills&&j.Cleared==clear&&townPin==null,"actual unchanged one-time original nearby refuge reward only");
            await Click("Return to field");
            Need(ChronicleRefuge(body.Position)&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2,"actual native restored refuge");
            await Tap(Key.E);await Click("Return to field");
            Need(j.Coins==coins+8&&j.Xp==xp+18,"actual nearby memory cannot pay twice");
            // Only stage the long approach to the new candidate cell; use
            // actual movement controls to cross both original boundaries.
            await Place(new Vector3(444,0,0));
            Need(world.GetNodeOrNull<StaticBody3D>("Block_4_0")!=null,"candidate block prefetched by existing streamer");
            await WalkTo(new Vector3(580,0,0),true);
            await WalkTo(new Vector3(444,0,0),true);
            bool raised=WorldArt.EastFoothillTerrainRequested;
            Need((world.GetNodeOrNull<MeshInstance3D>("EastFoothillTerrain")!=null)==raised,"actual live Expedition optional terrain mode");
            await WalkTo(new Vector3(470,0,0));
            await RidgeWalk(new Vector3(470,raised?6.996f:0,-48),true,raised);
            await RidgeFlight();
            await RidgeWalk(new Vector3(470,0,0),false,raised);
            Need(j.ChronicleStage(4)==3&&j.ChronicleCount(1)==1&&j.Coins==coins+8&&j.Kills==kills&&j.Cleared==clear&&
                ExistingCharacters().Single(s=>s.Path==slot).Journey.ChronicleStage(4)==3,"actual crossing no extra rewards or altered saved story");
            GD.Print("EAST FOOTHILL ROUTE PASS original Bamboo Seal E/Q/E, interrupted and wrong answer denied, +8 coins/+18 XP once, real grounded refuge and archive. Actual input sprint across full candidate cell in both directions, both original boundaries and flat y0 retained. Actual player ridge ascent/descent and F/Space/Ctrl flight landing passed.");
            StopKeys();SetPhysicsProcess(false);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
            audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{StopKeys();}
    }
}

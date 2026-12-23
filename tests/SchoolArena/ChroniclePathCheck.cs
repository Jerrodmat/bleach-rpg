using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ChroniclePathCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/chronicle-path-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated chronicle-path-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckChroniclePaths();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckChroniclePaths()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        }
        void StopKeys(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames();}
        Button[] PathButtons()=>panel!.FindChildren("ChroniclePath*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        Button PathButton(int id)=>PathButtons().Single(b=>b.Name=="ChroniclePath"+(id==-1?"Gate":id.ToString()));
        async Task Click(string prefix)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(x=>
                x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text.StartsWith(prefix,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        async Task ClickPath(int id)
        {
            var b=PathButton(id);Need(!b.Disabled,"Actual earned quiet path available: "+b.Text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(12);
            Need(panel==null&&body.IsOnFloor()&&Near(ChroniclePathPoint(id)),"Actual path grounded arrival "+id+" at "+body.Position);
            if(id!=-1)Need(ChronicleRefuge(body.Position),"Actual landing in existing restored refuge circle "+id);
        }
        void HideFoes()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}
        }
        async Task Approach(Vector3 point,string why)
        {
            StopKeys();Close();ResetFlow();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;HideFoes();
            // Only the native fixture's initial outer-cell approach is staged;
            // the actual site sequence, all travel purchases, and arrival use real controls.
            var p=point+Vector3.Back*8;
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Frames(12);Need(body.IsOnFloor(),"Actual ground at staged cell approach "+why+" "+body.Position);
            await WalkTo(point);
        }
        async Task WalkTo(Vector3 point)
        {
            float initial=Flat(body.Position-point).Length();
            Need(initial>3.6f&&panel==null,"Actual physical approach must start outside E range");
            for(int i=0;i<1800&&Flat(body.Position-point).Length()>1.2f;i++)
            {yaw=Facing(Flat(point-body.Position));KeyState(Key.W,true);await Frames(1);}
            KeyState(Key.W,false);await Frames(8);
            Need(Near(point)&&body.IsOnFloor(),"Actual walked to "+point+" reached "+body.Position);
        }
        async Task Restore(ChronicleSite site)
        {
            int coins=j.Coins;await Approach(ChroniclePoint(site,0),site.Name);
            Need(NearChronicle()?.Id==site.Id&&ChroniclePrompt().StartsWith("E Investigate"),"Actual site has original investigation");
            await Tap(Key.E);await Click("Follow the trace");
            Need(j.ChronicleStage(site.Id)==1&&!j.ChroniclePathOpen(site.Id),"Actual unearned first stage not travel node");
            await WalkTo(ChroniclePoint(site,1));
            KeyState(Key.Q,true);for(int n=0;n<110&&j.ChronicleStage(site.Id)!=2;n++)await Frames(1);
            KeyState(Key.Q,false);await Frames();
            Need(j.ChronicleStage(site.Id)==2&&!j.ChroniclePathOpen(site.Id),"Actual sustained Q trace but not yet restored");
            await WalkTo(ChroniclePoint(site,2));await Tap(Key.E);await Click(site.Choices[(site.Correct+1)%3]);
            Need(j.ChronicleStage(site.Id)==2&&j.Coins==coins&&!j.ChroniclePathOpen(site.Id),"Actual wrong E memory not a path");
            await Click(site.Choices[site.Correct]);
            Need(j.ChroniclePathOpen(site.Id)&&j.ChronicleStage(site.Id)==3&&j.Coins==coins+8&&
                PathButtons().Any(b=>b.Name=="ChroniclePathGate"),"Actual correct E restores original 8 coins and opens earned local route");
            GD.Print($"CHRONICLE PATH actual restored {site.Name} with native E/Q/E, coins {coins}->{j.Coins}");
        }
        async Task OpenRefuge(int id)
        {
            Need(NearChronicle()?.Id==id&&j.ChroniclePathOpen(id)&&ChronicleRefuge(body.Position),"Actual at earned local refuge "+id);
            await Tap(Key.E);Need(panel!=null&&PathButtons().Any(p=>p.Name=="ChroniclePathGate"),"Actual E at earned refuge opens local path");
        }
        async Task OpenGate()
        {
            Need(Near(gatePos)&&Prompt().StartsWith("E Cross the realm gate"),"Actual local realm gate E prompt");
            await Tap(Key.E);Need(panel!=null,"Actual gate menu");
        }
        try
        {
            string file=ProjectSettings.GlobalizePath("user://chronicle-path-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var fresh=Journey.Load(file);Need(fresh.Awakened&&fresh.ChronicleTotal==0,"Legal existing awakened journey before Chronicle");
            var look=Wardrobe.Starter(1);look.Name="Spirit paths QA";
            string slot=characters.Create(fresh,look)??throw new InvalidOperationException("Isolated Chronicle path profile");
            EnterJourney(slot,fresh,look);await Frames(12);HideFoes();
            await Approach(gatePos,"initial gate");await OpenGate();
            Need(PathButtons().Length==0,"No unearned or foreign spirit paths from actual gate");Close();
            await Restore(SpiritChronicle.All[0]);
            Need(PathButtons().Select(b=>b.Name.ToString()).SequenceEqual(new[]{"ChroniclePathGate"}),"First refuge can only travel to the actual local gate");
            int xp=j.Xp,coins=j.Coins;byte[] archive=File.ReadAllBytes(slot);
            await ClickPath(-1);Need(j.Realm==0&&j.Xp==xp&&j.Coins==coins&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual earned return to gate, no progression/save mutation");
            await OpenGate();Need(PathButtons().Select(b=>b.Name.ToString()).SequenceEqual(new[]{"ChroniclePath0"}),"Actual gate sees only earned local refuge");
            // Actual stale-button safety. An ordinary hostile has committed
            // a real attack while the open choice is waiting. Recheck refuses.
            var stale=PathButton(0);var before=body.Position;var foe=foes.First(f=>f.WorldId==1);
            foe.Recover();foe.Hp=foe.Max;foe.A.Root.Show();foe.A.Pos=before+Vector3.Back*1.8f;foe.Delay=100;
            Need(!Friendly(foe)&&Engaged(foe),"Actual hostile in gate range");Warn(foe);
            Need(foe.Windup>0&&InsideAttack(foe),"Actual incoming hostile attack");
            stale.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(3);
            Need(panel==null&&body.Position.DistanceTo(before)<.3f&&hud.Message.Contains("combat"),"Actual stale gate path refused under live danger");
            await OpenGate();Need(PathButton(0).Disabled&&PathButton(0).TooltipText.Contains("combat"),"Actual combat path control disabled");Close();
            HideFoes();ResetFlow();ResetReiatsu();await Frames(6);
            // Actual F takeoff near gate: an in-air gate interaction cannot
            // erase motion or transport the player to the refuge.
            await Tap(Key.F);Need(Flying&&Near(gatePos),"Actual low flight at gate");
            await OpenGate();Need(PathButton(0).Disabled&&PathButton(0).TooltipText.Contains("Land"),"Actual airborne gate path control disabled");Close();
            await Tap(Key.F);for(int n=0;n<180&&!body.IsOnFloor();n++)await Frames(1);
            Need(body.IsOnFloor()&&Near(gatePos),"Actual landed near gate");
            await Tap(Key.N);await Click("Start course");Need(courseGate!=null,"Actual active other field activity");
            await OpenGate();Need(PathButton(0).Disabled&&PathButton(0).TooltipText.Contains("activity"),"Actual activity-gated control disabled");Close();await Tap(Key.Backspace);
            // Existing atlas tracking remains just a physical destination.
            await Tap(Key.I);await Click("Spirit Chronicle");await Click("2  ·  "+SpiritChronicle.All[1].Name);
            Need(townPin?.Point==ChroniclePoint(SpiritChronicle.All[1],0),"Actual unearned atlas pin independent");
            archive=File.ReadAllBytes(slot);await OpenGate();await ClickPath(0);
            Need(j.Realm==0&&j.Coins==coins&&j.Xp==xp&&townPin?.Point==ChroniclePoint(SpiritChronicle.All[1],0)&&archive.SequenceEqual(File.ReadAllBytes(slot)),
                "Actual outward gate path preserves unrelated manual pin and archive");
            await OpenRefuge(0);await ClickPath(-1);Need(archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual reverse earned path no save mutation");
            await Restore(SpiritChronicle.All[1]);
            Need(PathButtons().Select(b=>b.Name.ToString()).SequenceEqual(new[]{"ChroniclePathGate","ChroniclePath0"}),"Second actual earned node links first and gate, not unearned or foreign nodes");
            xp=j.Xp;coins=j.Coins;archive=File.ReadAllBytes(slot);
            await ClickPath(0);await OpenRefuge(0);await ClickPath(1);await OpenRefuge(1);await ClickPath(-1);
            await OpenGate();Need(PathButtons().Select(b=>b.Name.ToString()).SequenceEqual(new[]{"ChroniclePath0","ChroniclePath1"}),"Actual gate links both restored local nodes only");
            await ClickPath(1);
            Need(j.Xp==xp&&j.Coins==coins&&j.ChronicleCount(0)==2&&j.Cleared==1&&archive.SequenceEqual(File.ReadAllBytes(slot)),
                "Actual linked refuge and gate paths retain all existing progression/reward and archive exactly");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;EnterJourney(slot,saved,look);await Frames(12);HideFoes();
            await Approach(gatePos,"reloaded actual earned nodes");await OpenGate();
            Need(PathButtons().Length==2&&!PathButton(0).Disabled&&!PathButton(1).Disabled,"Actual old saved restored paths need no new state or unlock");await ClickPath(0);
            GD.Print("CHRONICLE PATH PASS genuine two E/Q/E restorations, exact original rewards, native gate/refuge/linked refuge actions both directions, actual grounded circle, unearned/flight/combat/activity blocks and stale click, no extra XP/coins/archive mutation, preserved pin and reload");
            StopKeys();SetPhysicsProcess(false);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{StopKeys();}
    }
}

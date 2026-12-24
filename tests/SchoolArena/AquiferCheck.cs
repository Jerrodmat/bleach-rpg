using Godot;
using System.IO;

namespace Adventure;

public partial class AquiferCheck:Expedition
{
    public override void _Ready()
    {
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/aquifer-test"));
        var profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use a headless isolated aquifer-test profile.");
            SetPhysicsProcess(false);GetTree().Quit(1);return;
        }
        base._Ready();Callable.From(()=>{_=CheckAquifer();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckAquifer()
    {
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException("Aquifer · "+text);}
        var held=new HashSet<Key>();
        void Press(Key key,bool down)
        {
            if(down?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        }
        void ReleaseKeys(){foreach(var k in held.ToArray())Press(k,false);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key k){Press(k,true);await Wait(1);Press(k,false);await Wait();}
        Godot.Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled).ToArray();
        async Task Click(string prefix)
        {
            Need(panel!=null,"no menu for "+prefix);
            var matches=Buttons().Where(x=>x.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            Need(matches.Length==1,"button "+prefix+" among "+string.Join(", ",Buttons().Select(x=>x.Text)));
            matches[0].EmitSignal(Godot.Button.SignalName.Pressed);await Wait(6);
        }
        void Quiet()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}
            ResetFlow();ResetReiatsu();guard=false;ward=recovery=0;
        }
        // Stage only the gaps between districts. The full river, both in-world
        // basin approaches, Chronicle clues and all menu actions use native input.
        async Task Stage(Vector3 point)
        {
            ReleaseKeys();Close();Quiet();
            world.Stream(point,Vector3.Zero);
            body.Position=point+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(15);Need(body.IsOnFloor()&&Near(point),"grounding at "+point+" got "+body.Position);
        }
        async Task Walk(Vector3 point)
        {
            Need(panel==null&&body.IsOnFloor(),"walk start");
            for(int n=0;n<2000&&Flat(body.Position-point).Length()>.28f;n++)
            {
                yaw=Facing(Flat(point-body.Position));Press(Key.W,true);await Wait(1);
            }
            Press(Key.W,false);await Wait(9);
            Need(body.IsOnFloor()&&Flat(body.Position-point).Length()<.48f,"walk to "+point+" got "+body.Position);
        }
        async Task Finish()
        {
            ReleaseKeys();SetPhysicsProcess(false);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await ToSignal(GetTree().CreateTimer(.3),SceneTreeTimer.SignalName.Timeout);
            audio.QueueFree();await Wait(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio cleanup");
            GetTree().Quit();
        }
        Journey Saved(string path)=>ExistingCharacters().Single(x=>x.Path==path).Journey;
        async Task Reload(string path)
        {
            var slot=ExistingCharacters().Single(x=>x.Path==path);
            EnterJourney(path,slot.Journey,slot.Wardrobe);Close();Quiet();await Wait(14);
        }
        async Task Trace()
        {
            Press(Key.Q,true);await Wait(3);
            Need(aquiferTrace.Front>=0,"acquire the lip");
            for(int n=0;n<1450&&j.Aquifer==AquiferStage.Tracing;n++)
            {
                var p=body.Position-RiverStart;
                float x=MathF.Min(p.X+.85f,AquiferTrace.Length);
                var aim=RiverStart+new Vector3(x,0,AquiferTrace.Bend(x));
                yaw=Facing(Flat(aim-body.Position));Press(Key.W,true);await Wait(1);
                Need(j.Aquifer==AquiferStage.Released||aquiferTrace.Front>=0,"lost current at "+p);
            }
            ReleaseKeys();await Wait(9);
            Need(j.Aquifer==AquiferStage.Released&&Near(RiverEnd)&&Prompt()=="E Follow the underground river","unbroken grounded Q walk");
        }
        async Task Arrival(AquiferStage site)
        {
            var target=SpringPoint(site);
            var approach=site==AquiferStage.Orrery?Vector3.Forward:Vector3.Back;
            await Stage(target+approach*6);
            await Walk(target);
            Need(NearFieldSite()==null&&NearVisit()<0&&NearChronicle()==null,"no interaction overlap at "+target);
        }
        async Task Gate(string name,int realm)
        {
            await Stage(gatePos);await Tap(Key.E);
            Need(Buttons().Count(x=>x.Name.ToString().StartsWith("ChroniclePath"))==(j.Realm==2?1:0),
                "only the existing earned local path");
            await Click(name);Close();Quiet();await Wait(12);Need(j.Realm==realm,"realm gate "+name);
        }
        try
        {
            var fresh=new Journey();fresh.Choose(1);
            for(int n=0;n<3;n++){fresh.RecordUse((Discipline)n,true);fresh.Defeat();}
            for(int realm=0;realm<2;realm++)
            {
                fresh.Investigate();for(int n=0;n<fresh.Goal;n++)fresh.Defeat();
                fresh.Defeat(true);fresh.Travel(realm+1);
            }
            fresh.Investigate();
            var look=Wardrobe.Starter(1);look.Name="Aquifer QA";
            string path=characters.Create(fresh,look)??throw new InvalidOperationException("isolated archive");
            await Reload(path);
            Need(j.Realm==2&&!j.AquiferAvailable&&!j.AcceptAquifer(),"prerequisites initially missing");
            await Tap(Key.I);await Click("Spirit Chronicle");
            Need(Buttons().Any(x=>x.Text.Contains("Help Vela first"))==AquiferRequested,"atlas opt-in");
            Close();
            await Stage(Center(District.Station));Need(NearFieldSite()==0,"Vela interaction");
            await Tap(Key.E);await Click(District.Action);
            Need(j.HasDeed(0)&&!j.AquiferAvailable,"real assisted alignment alone insufficient");
            var site8=SpiritChronicle.All[8];
            await Stage(ChroniclePoint(site8,0));await Tap(Key.E);await Click("Follow the trace");
            await Walk(ChroniclePoint(site8,1));Press(Key.Q,true);
            for(int n=0;n<230&&j.ChronicleStage(8)!=2;n++)await Wait(1);
            Press(Key.Q,false);await Wait();
            Need(j.ChronicleStage(8)==2&&!j.AquiferAvailable,"trace alone insufficient");
            await Walk(ChroniclePoint(site8,2));await Tap(Key.E);int prior=j.Coins;
            await Click(site8.Choices[site8.Correct]);
            Need(j.AquiferAvailable&&j.Coins==prior+8&&j.ChroniclePathOpen(8),"only original restoration pays");
            Need(Buttons().Any(x=>x.Text.StartsWith(AquiferName))==AquiferRequested,"restored bowl opt-in");
            if(!AquiferRequested)
            {
                Need(aquiferArt==null&&!File.ReadAllText(path).Contains("AquiferStep"),"unchanged archive and visuals");
                GD.Print("AQUIFER OFF PASS · Vela and Chronicle 8 unchanged");await Finish();return;
            }
            var original=(j.Coins,j.Xp,j.Cleared,j.ChronicleTotal,j.Scouts,j.LocalPassage);
            await Click(AquiferName);await Click("Open the channel");
            Need(Saved(path).Aquifer==AquiferStage.Tracing&&IsInstanceValid(aquiferArt),"accepted work saved");
            await Walk(RiverStart);Press(Key.Q,true);await Wait(4);
            Need(aquiferTrace.Front>=0,"real Q acquired");
            Press(Key.Q,false);await Wait();Need(aquiferTrace.Front<0,"interrupt Q drops the stroke");
            Press(Key.Q,true);await Wait();yaw=Facing(Vector3.Right);Press(Key.W,true);
            for(int n=0;n<230&&body.Position.X<RiverStart.X+4;n++)await Wait(1);
            Need(body.Position.X>RiverStart.X+3&&aquiferTrace.Front<0,"walking straight leaves the painted banks");
            ReleaseKeys();await Wait(9);Need(aquiferTrace.Front<0&&j.Aquifer==AquiferStage.Tracing,"straight shortcut refused");
            await Walk(RiverStart);await Trace();
            Need(Saved(path).Aquifer==AquiferStage.Released,"proof checkpoint");
            await Tap(Key.E);await Click("Pin Broken Orrery");
            Need(townPin?.Point==SpringPoint(AquiferStage.Orrery),"east bank pin");
            await Gate("Soul Society",1);
            Need(!j.AquiferAvailable&&aquiferArt==null&&!j.WaterSpring(AquiferStage.Quartz),"no foreign spring");
            await Gate("Hueco Mundo",2);
            Need(AquiferLive&&j.Aquifer==AquiferStage.Released,"return restores pending decision");
            string other=characters.Create(Saved(path),look)??throw new InvalidOperationException("second isolated branch");
            foreach(var site in Springs)
            {
                string branch=site==AquiferStage.Orrery?path:other;
                await Reload(branch);
                Need(j.Aquifer==AquiferStage.Released,"reload original proof");
                await Tap(Key.I);await Click("Spirit Chronicle");await Click(AquiferName);await Click("Pin "+SpringName(site));
                Need(townPin?.Point==SpringPoint(site),"atlas branch pin");
                await Arrival(site);
                Need(Prompt().StartsWith("E Inspect dry basin")&&FieldAtPlayer().Healing==0,"unclaimed site inactive");
                byte[] before=File.ReadAllBytes(branch);
                await Tap(Key.E);combatUntil=time+1;await Click("Permanently water");
                Need(j.Aquifer==AquiferStage.Released&&panel==null&&before.SequenceEqual(File.ReadAllBytes(branch)),"stale combat click denied");
                combatUntil=0;await Tap(Key.E);body.Position+=Vector3.Right*5;
                await Click("Permanently water");
                Need(j.Aquifer==AquiferStage.Released&&before.SequenceEqual(File.ReadAllBytes(branch)),"stale distance click denied");
                await Walk(SpringPoint(site));await Tap(Key.E);await Click("Permanently water");
                Need(Saved(branch).Aquifer==site&&j.Aquifer==site,"persist "+site);
                await Click("Return to field");
                Need(!j.WaterSpring(AquiferStage.Orrery)&&!j.WaterSpring(AquiferStage.Quartz),"no second spring");
                await Reload(branch);await Arrival(site);
                Need(j.Aquifer==site&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2&&
                    aquiferArt?.GetNodeOrNull<Node3D>(site+"Basin")!=null,"chosen spring after rebuild "+site);
                life=MaxLife-30;energy=10;float began=time,hp=life,sp=energy;await Wait(24);
                Need(Mathf.Abs(life-hp-8*(time-began))<.02f&&Mathf.Abs(energy-sp-22*(time-began))<.02f,"single real field tick "+site);
                combatUntil=time+1;Need(FieldAtPlayer().Healing==0,"combat suppresses healing");combatUntil=0;
                // Admission probes only, no peer or network session is created.
                Online=true;try{Need(!AquiferLive&&FieldAtPlayer().Healing==0,"no online effect");}finally{Online=false;}
                await Tap(Key.F);Need(Flying&&FieldAtPlayer().Healing==0,"flight suppresses spring");await Tap(Key.F);
                await Arrival(site==AquiferStage.Orrery?AquiferStage.Quartz:AquiferStage.Orrery);
                Need(FieldAtPlayer().Healing==0&&AquiferPrompt()==""&&NearSpring()==AquiferStage.Invalid,"dry branch stays dry");
                Need(original==(j.Coins,j.Xp,j.Cleared,j.ChronicleTotal,j.Scouts,j.LocalPassage)&&j.RealmVisitStep(2)==0,
                    "no economy, travel, escort or story mutation");
                GD.Print("AQUIFER BRANCH PASS · "+site);
            }
            GD.Print("AQUIFER PASS · E/Q/E, continuous walk, realm gate, exclusions, archives and both exclusive springs");
            await Finish();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{ReleaseKeys();}
    }
}

using Godot;
using System.IO;

namespace Adventure;

public partial class BackwardArrowCheck:Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/backward-arrow-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated backward-arrow-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckBackwardArrow();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBackwardArrow()
    {
        string stage="legacy";
        bool enabled=OS.GetCmdlineUserArgs().Contains("backward-arrow");
        bool shadow=OS.GetCmdlineUserArgs().Contains("--shadow");
        bool walking=false;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool on){if(walking!=on){walking=on;KeyState(Key.W,on);}}
        async Task Wait(int frames=4){for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> ok,int budget,string why)
        {
            for(int i=0;i<budget&&!ok();i++)await Wait(1);
            Need(ok(),why+" at "+body.Position+" train "+world.RailTrainPosition+" prompt "+Prompt()+" state "+j.BackwardArrow);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&!b.IsQueuedForDeletion()).ToArray();
        async Task Click(string prefix)
        {
            var b=Buttons().Single(x=>x.Text.StartsWith(prefix,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        async Task Track()
        {
            Tap(Key.J);await Wait();Need(panel?.Name=="JourneyOverview","Native J");
            await Click(ArrowTitle);
            Need(panel?.Name=="BackwardArrowJournal"&&panel.FindChildren("*","Label",true,false)
                .OfType<Label>().Any(line=>line.Text==ArrowLead),"Exact current objective from the save");
            await Click(ArrowDone?"Pin the painted pillar":"Track the next scene");
        }
        // Only relocate to a road approach when no trial or activity is live.
        // No resident, foe, clock, train, quest record or proof is injected.
        async Task Approach(Vector3 point)
        {
            Need(panel==null&&arrowTrial==null&&!HasFieldActivity&&!MovementCombat&&!Flying,"Safe navigation setup");
            world.Stream(point,Vector3.Zero);
            body.Position=point+Vector3.Up*.16f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(16);Need(ArrowGround&&(!enabled||ArrowQuiet),"Real grounded approach "+point);
        }
        async Task Speak(int road,string name)
        {
            await Approach(road==1?new(5.5f,0,4.5f):new(-6,0,-4.5f));
            var w=walkers[road];
            Need(w.Person.Name==name,"Original walker "+name);
            if(enabled)
            {
                Need(townPin is {} p&&p.ArrowRoad==road&&p.Point.DistanceTo(w.Spot)<.02f,"Current scheduled resident pin");
                KeyState(Key.Q,true);await Wait();
                var relative=Flat(w.Spot-body.Position).Rotated(Vector3.Up,-yaw);
                Need(hud.Signals.Any(s=>s.Strong&&s.Tint==new Color("96ffac")&&
                    s.Offset.DistanceTo(new Vector2(relative.X,relative.Z))<.36f),"Live Q points to "+name);
                KeyState(Key.Q,false);
            }
            for(int i=0;i<700;i++)
            {
                if(Prompt()=="E Speak with "+name&&NearbyResident()==road&&CanReadHere&&townPin==null)break;
                var to=Flat(w.Spot-body.Position);
                if(to.Length()>.6f){yaw=Facing(to);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);
            Need(Prompt()=="E Speak with "+name&&NearbyResident()==road&&townPin==null,"Live arrival "+name);
            Tap(Key.E);await Wait();
        }
        async Task Pillar()
        {
            Need(townPin?.Point==ArrowPrint,"Existing map pin at south pier");
            await Approach(ArrowStreet+Vector3.Forward*2);
            for(int x=-1;x<=1;x++)for(int z=10;z<=22;z++)
            {
                var p=new Vector3(48+x,0,z);
                using var ray=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*2,p-Vector3.Up,1,[body.GetRid()]);
                using var result=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                Need(result.Count>0&&result["collider"].AsGodotObject() is StaticBody3D&&
                    Mathf.Abs(result["position"].AsVector3().Y)<.035f,"Existing native sidewalk clearance "+p);
            }
            KeyState(Key.Q,true);await Wait(10);KeyState(Key.Q,false);
            Need(!AtArrow&&arrowTrial==null,"Remote sense cannot begin");
            yaw=Facing(ArrowPrint-body.Position);Walk(true);
            await Until(()=>body.Position.Z>=20.55f,240,"Walk beneath the railway");
            Walk(false);await Wait(14);
            Need(AtArrow&&ArrowGround&&ArrowQuiet&&townPin==null&&arrowPaint!.Visible,"Actual print approach");
            GD.Print("RPG03 south pier · 39 native rays, real W arrival "+body.Position);
        }
        try
        {
            string path=ProjectSettings.GlobalizePath("user://backward-arrow-legacy.json");
            // A real Lantern pledge keeps the eastern and western patrols allied.
            File.WriteAllText(path,"""{"Route":1,"Awakened":true,"Training":3,"Level":8,"Cleared":1,"Pages":2,"OriginStep":3,"Oath":2,"Coins":84,"Xp":17}""");
            var old=Journey.Load(path);var look=Wardrobe.Starter(1);look.Name="Rui QA";
            string slot=characters.Create(old,look)??throw new InvalidOperationException("Isolated character");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            async Task Reenter()
            {
                var saved=Reload();EnterJourney(slot,saved.Journey,saved.Wardrobe);await Wait(16);Close();
            }
            await Reenter();
            var original=(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.NextBusSite,j.Level,j.Allegiance,j.PatrolCount);
            Need(j.Route==1&&!j.HeardResident(1)&&j.BackwardArrow==BackwardArrowStage.Offered&&
                !j.BeginBackwardArrow(1)&&!File.ReadAllText(slot).Contains("BackwardArrowRecord"),"Voice prerequisite and untouched legacy schema");
            stage="native J and Rui";
            if(enabled)await Track();
            else
            {
                Tap(Key.J);await Wait();Need(!Buttons().Any(b=>b.Text.Contains(ArrowTitle)),"No default-off journal");Close();
            }
            await Speak(1,"Rui");
            Need(!Buttons().Any(b=>b.Text.Contains(ArrowTitle)),"Cannot skip Rui's story");
            await Click("Listen to Rui");
            Need(j.HeardResident(1)&&j.LocalVoices==1,"Existing street story authority");
            if(!enabled)
            {
                Need(arrowPaint==null&&!Buttons().Any(b=>b.Text.Contains(ArrowTitle))&&!j.BeginBackwardArrow(1)&&
                    !File.ReadAllText(slot).Contains("BackwardArrowRecord"),"No default-off sign, offer or receipt");
                GD.Print("RPG03 DEFAULT-OFF PASS · Rui E and J unchanged");GetTree().Quit();return;
            }
            await Click("Local story");await Click("Read the print for Rui");
            Need(Reload().Journey.BackwardArrow==BackwardArrowStage.Commissioned&&!j.FinishBackwardArrow(1),"Accepted only");
            await Click("Track the south pillar");
            Need(townPin?.Point==ArrowPrint,"First pin");await Reenter();await Track();
            stage="interruption";
            await Pillar();
            Need(Prompt()=="E Inspect the wet print","Original E priority");
            Tap(Key.E);await Wait();Need(panel?.Name=="BackwardArrowDecision","Real choice ledger");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(820,620)})
            {
                panel!.Size=size;await Wait(5);
                var scroll=(ScrollContainer)panel.FindChild("LedgerScroll",true,false);
                foreach(var b in Buttons())
                {
                    var box=b.GetGlobalRect();var parent=scroll.GetGlobalRect();
                    Need(box.Position.X>=parent.Position.X-1&&box.End.X<=parent.End.X+1,"Visible choice "+b.Text);
                }
            }
            await Click("Wait with the shadow");Need(arrowTrial is {Shadow:true},"Real shadow attempt");
            Tap(Key.J);await Wait();Tap(Key.J);await Wait();
            Need(arrowTrial==null&&j.BackwardArrow==BackwardArrowStage.Commissioned,"Menu gap discarded incomplete proof");
            Tap(Key.E);await Wait();await Click("Wait with the shadow");
            Tap(Key.Space);await Until(()=>!body.IsOnFloor(),30,"Real jump");
            await Until(()=>ArrowGround&&arrowTrial==null,240,"Flight breaks proof");
            Need(j.BackwardArrow==BackwardArrowStage.Commissioned&&AtArrow,"Retry after jumping");
            stage=shadow?"actual passing train":"actual north walk";
            if(shadow)
            {
                await Until(()=>world.RailTrainPosition.Z is >=-370 and <=-25,2350,"Next real approach");
                Tap(Key.E);await Wait();await Click("Wait with the shadow");
                KeyState(Key.Q,true);await Until(()=>arrowTrial?.Held>.18f,1300,"Witness first carriage");
                KeyState(Key.Q,false);await Wait();
                Need(arrowTrial?.Held==0&&j.BackwardArrow==BackwardArrowStage.Commissioned,"Q release breaks hold");
                KeyState(Key.Q,true);await Until(()=>j.BackwardArrow==BackwardArrowStage.ShadowProof,220,"Final carriage clears");
                KeyState(Key.Q,false);
                Need(world.RailTrainPosition.Z>ArrowPrint.Z+BackwardArrowTrial.HalfTrain&&AtArrow,"Authentic tail at commit");
            }
            else
            {
                await Until(()=>world.RailTrainPosition.Z is < -90 or >55,510,"Clear train gap");
                Tap(Key.E);await Wait();await Click("Trace the street");
                Need(arrowRoute.Visible&&arrowTrial is {Shadow:false},"Actual chalk appears");
                yaw=Facing(ArrowStreet-body.Position);Walk(true);
                await Until(()=>j.BackwardArrow==BackwardArrowStage.StreetProof,220,"Continuous grounded W crossing");
                Walk(false);Need(ArrowGround&&body.Position.Z<=10.01f&&BackwardArrowTrial.Clear(world.RailTrainPosition.Z),"True north exit");
            }
            Need(arrowTrial==null&&Reload().Journey.BackwardArrow==j.BackwardArrow&&!j.FinishBackwardArrow(shadow?1:2),"Branch locked, wrong resident rejected");
            await Click("Track the next scene");await Reenter();
            stage="resident outcome";await Track();await Speak(shadow?2:1,shadow?"Mei":"Rui");
            await Click("Local story");await Click(shadow?"Give Mei the brass button":"Make room");
            Need(ArrowDone&&ArrowShadow==shadow&&!j.BeginBackwardArrow(1)&&!j.FinishBackwardArrow(shadow?2:1),"One ending only");
            await Click("Visit the finished sign");
            var receipt=Reload();BackwardArrowTrial.Enabled=false;
            Need(!receipt.Journey.BackwardArrowAvailable&&characters.Write(slot,receipt.Journey,receipt.Wardrobe),"Disabled rewrite");
            await Reenter();Need(ArrowDone&&ArrowShadow==shadow,"Ending survives rebuild");
            stage="durable directions";await Track();await Pillar();
            Need(arrowRoute.Visible==!shadow&&arrowSign.Visible==!shadow,"Only the chosen sign persists");
            if(shadow)
            {
                Tap(Key.E);await Wait();Need(panel==null&&townPin==null,"Hidden sign cannot be read without sense");
                KeyState(Key.Q,true);await Wait();Need(arrowSign.Visible,"Reikaku reveals sealed print");
            }
            Tap(Key.E);await Wait();KeyState(Key.Q,false);await Click(shadow?"Pin Realm gate":"Pin Route 7");
            Need(townPin?.Point==(shadow?gatePos:BusPoints[(int)j.NextBusSite]),"Real branch-specific route");
            Need(j.LocalVoices==1&&original==(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.NextBusSite,j.Level,j.Allegiance,j.PatrolCount),
                "No reward, hunt, faction, bus or chapter changes");
            GD.Print("RPG03 "+j.BackwardArrow+" PASS · J, Rui E, physical proof, outcome, disabled archive rewrite and branch pin");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("RPG03 "+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);KeyState(Key.Q,false);BackwardArrowTrial.Enabled=enabled;}
    }
}

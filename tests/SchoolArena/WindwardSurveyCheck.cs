using Godot;
using System.IO;
namespace Adventure;

public partial class WindwardSurveyCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/windward-survey-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Windward Survey QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckWindwardSurvey();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckWindwardSurvey()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Windward Survey QA: "+why);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed){if(pressed?!held.Add(key):!held.Remove(key))return;Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});}
        void Stop(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames();}
        async Task Click(string label)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==label);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        bool ButtonContains(string label)=>panel?.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>!b.IsQueuedForDeletion()&&b.Text.Contains(label,StringComparison.Ordinal))==true;
        void HideFoes(){foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}}
        const string OldSeed="""{"Route":1,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true],"MovementXp":100,"Coins":50,"Xp":37,"ChronicleBits":49152}""";
        Vector3[] route=[
            new(640,0f,448),
            new(642,0f,448),
            new(644,0f,448),
            new(646,0f,448),
            new(648,0f,448),
            new(650,0f,448),
            new(652,0f,448),
            new(654,0f,448),
            new(656,0.289f,448),
            new(658,1.148f,448),
            new(660,2.43f,450),
            new(662,3.806f,452),
            new(664,5.172f,454),
            new(666,6.39f,456),
            new(668,7.723f,458),
            new(670,8.676f,456),
            new(672,9.009f,458),
            new(674,10.003f,460),
            new(676,10.977f,460),
            new(678,11.95f,460),
            new(680,12.924f,460),
            new(682,13.898f,460),
            new(684,14.872f,460),
            new(686,15.845f,460),
            new(688,16.368f,460),
            new(690,16.8f,460),
            new(692,18.3f,458),
            new(694,19.801f,456),
            new(696,21.095f,454),
            new(698,21.301f,454),
            new(700,21.773f,452),
            new(702,21.917f,452),
            new(704,21.995f,452),
            new(706,22f,452)
        ];
        const int Lower=12,Upper=24,Summit=33;
        const int priorChronicle=7;
        int cases=0;
        async Task<string> Fresh(string label)
        {
            string file=ProjectSettings.GlobalizePath("user://windward-legacy-seed.json");File.WriteAllText(file,OldSeed);
            var legacy=Journey.Load(file);
            Need(legacy.Route==1&&legacy.Realm==2&&legacy.Awakened&&legacy.WindwardSurveyStage==0&&legacy.ChronicleStage(priorChronicle)==3&&legacy.ChronicleTotal==1&&legacy.Coins==50&&legacy.Xp==37&&legacy.MovementXp==100,"actual old save without additive field loads old receipts and counters unchanged");
            var outfit=Wardrobe.Starter(1);outfit.Name=label;string slot=characters.Create(legacy,outfit)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,legacy,outfit);await Frames(12);Close();HideFoes();return slot;
        }
        async Task ApproachStart()
        {
            // One navigation-only staging point on the old protected road,
            // outside actual E radius. All survey progression thereafter is
            // earned through real Expedition input, no direct transform writes.
            Stop();Close();ResetFlow();ResetTraversal();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;HideFoes();
            var start=route[0]-Vector3.Right*7;world.Stream(start,Vector3.Zero);body.Position=start+Vector3.Up*.22f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(12);
            Need(body.IsOnFloor()&&!Near(route[0]),"actual original road staging outside survey radius");
            await WalkStep(route[0]);Stop();await Frames(8);Need(Near(route[0])&&body.IsOnFloor(),"actual physical road approach to survey post");
        }
        async Task WalkStep(Vector3 goal)
        {
            int k=0;
            for(;k<600&&Flat(goal-body.Position).Length()>.49f;k++)
            {
                yaw=Facing(Flat(goal-body.Position));KeyState(Key.W,true);await Frames(1);
                Need(body.IsOnFloor()&&!Flying&&!AirWalking,"actual native grounded walk to survey waypoint "+goal+" current "+body.Position);
            }
            Need(k<600&&Flat(goal-body.Position).Length()<=.55f,"actual native waypoint reached "+goal+" current "+body.Position);
        }
        async Task WalkRoute(int from,int to)
        {
            Need(Flat(body.Position-route[from]).Length()<1.5f&&body.IsOnFloor(),"actual route starts at previously reached sampled point");
            int dir=to>=from?1:-1;float peak=body.Position.Y,dist=0;
            for(int i=from+dir;dir>0?i<=to:i>=to;i+=dir)
            {var before=body.Position;await WalkStep(route[i]);dist+=body.Position.DistanceTo(before);peak=Mathf.Max(peak,body.Position.Y);}
            Stop();await Frames(8);
            Need(Flat(body.Position-route[to]).Length()<1.35f&&Mathf.Abs(body.Position.Y-route[to].Y)<.45f&&body.IsOnFloor(),"actual native scenic route end "+route[to]+" actual "+body.Position);
            GD.Print($"WINDWARD actual W route {from}->{to}: {dist:F2}m peak {peak:F3}m, grounded, final {body.Position}");
        }
        void PriorStoryUnchanged(int kills,int cleared)
        {Need(j.ChronicleTotal==1&&j.ChronicleStage(priorChronicle)==3&&j.Kills==kills&&j.Cleared==cleared,"existing Chronicle/encounter/story receipt parity");}
        void MarkerAt(int stage)
        {
            Need(j.WindwardSurveyStage==stage&&IsInstanceValid(windwardMarker)&&windwardMarker!.GetParent()==worldActors&&
                windwardMarker.Position==WindwardSurveyPoints[Math.Clamp(stage,0,3)],"actual active local marker follows persistent stage on the native sample");
        }
        void PinAt(int stage)
        {
            var expected=WindwardSurveyPoints[Math.Clamp(stage,0,3)];
            Need(townPin?.Point==expected,"actual next map pin points at exact real terrain sample");UpdateStoryObjective();
            Need(trackedMapGoal==expected&&hud.Tracked is not null,"actual HUD resolves same map pin, not alternate quest");
        }
        async Task AirborneCannotMark()
        {
            var at=body.Position;int stage=j.WindwardSurveyStage,coins=j.Coins,xp=j.Xp;await Tap(Key.F);
            Need(Flying,"actual takeoff beside cairn");KeyState(Key.Space,true);
            for(int i=0;i<100&&body.Position.Y<at.Y+1.25f;i++)await Frames(1);
            KeyState(Key.Space,false);await Frames(2);
            Need(Flying&&!body.IsOnFloor()&&Near(WindwardSurveyGoal)&&WindwardSurveyPrompt().Contains("Land",StringComparison.Ordinal),"actual airborne nearby cairn prompts landing");
            await Tap(Key.E);Need(j.WindwardSurveyStage==stage&&j.Coins==coins&&j.Xp==xp,"actual airborne E grants nothing");
            KeyState(Key.Ctrl,true);for(int i=0;i<240&&Flying;i++)await Frames(1);KeyState(Key.Ctrl,false);await Frames(8);
            Need(!Flying&&body.IsOnFloor()&&body.Position.DistanceTo(at)<.4f,"actual landing returns to physical cairn");
        }
        async Task RunChoice(bool chart,bool proveEarly)
        {
            string slot=await Fresh(chart?"Windward route chart QA":"Windward mineral QA");
            int kills=j.Kills,cleared=j.Cleared,coins=j.Coins,xp=j.Xp;
            Need(WindwardSurveyReady&&IsInstanceValid(windwardMarker),"actual explicit survey enabled with real terrain");
            Need(!j.AdvanceWindwardSurvey(1)&&j.FinishWindwardSurvey(chart).Length==0&&j.WindwardSurveyStage==0&&j.Coins==coins&&j.Xp==xp,"domain early/out-of-order stage and reward denied");
            // Real map button and district discovery pin, preserving all old
            // fixed central destinations and no off-atlas hidden trap.
            OpenDistrict();await Frames(3);Need(ButtonContains("Windward Survey"),"discovery entry in real district menu");Close();
            OpenTownMap();await Frames(3);
            var button=panel!.FindChildren("WindwardSurveyMapButton","Button",true,false).OfType<Button>().Single();
            Need(button.Visible&&button.Position.Y>=423&&button.Position.Y+button.Size.Y<=465,"real additional map button fits reserved gap");
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(4);PinAt(0);
            await ApproachStart();MarkerAt(0);Need(WindwardSurveyPrompt()=="E Discover the Windward Survey","actual in-world survey discovery prompt");
            await Tap(Key.E);Need(ButtonContains("Begin the survey")&&j.WindwardSurveyStage==0,"reading isn't yet acceptance");
            await Click("Begin the survey");MarkerAt(1);PinAt(1);Need(j.Coins==coins&&j.Xp==xp,"acceptance is not a reward");
            if(proveEarly)
            {
                // Walk physically PAST the lower cairn without E. Arrival,
                // navigation or pressing E at the wrong upper point cannot
                // make a route receipt or grant a reward.
                await WalkRoute(0,Upper);Need(j.WindwardSurveyStage==1&&WindwardSurveyPrompt()=="","actual movement alone and skipped lower point denied");
                await Tap(Key.E);Close();Need(j.WindwardSurveyStage==1&&j.Coins==coins&&j.Xp==xp,"actual wrong-stage E did not record upper cairn");
                await WalkRoute(Upper,Lower);await AirborneCannotMark();
            }
            else await WalkRoute(0,Lower);
            UpdateStoryObjective();Need(hud.QuestTitle=="Windward Survey"&&hud.Objective.Contains("E Record",StringComparison.Ordinal)&&trackedMapGoal==WindwardSurveyPoints[1],"real nearby HUD tells exact next E action after map-pin arrival");
            await Tap(Key.E);MarkerAt(2);PinAt(2);Need(j.Coins==coins&&j.Xp==xp,"actual lower cairn advances once without reward");
            await WalkRoute(Lower,Upper);await Tap(Key.E);MarkerAt(3);PinAt(3);Need(j.Coins==coins&&j.Xp==xp,"actual upper cairn advances without reward");
            await WalkRoute(Upper,Summit);Need(j.WindwardSurveyStage==3&&j.Coins==coins&&j.Xp==xp,"actual summit arrival alone cannot claim reward");
            await Tap(Key.E);Need(ButtonContains("Route chart")&&ButtonContains("Moonbone sample"),"actual summit presents distinct one-time build/cash rewards");
            int oldMove=j.MovementXp,expectedMove=j.WindwardSurveyChartMovement,oldCoins=j.Coins,oldXp=j.Xp;
            string label=chart?$"Route chart · +{expectedMove} movement · +4 coins · +20 XP":"Moonbone sample · +18 coins · +20 XP";
            await Click(label);int receipt=chart?4:5;
            Need(j.WindwardSurveyStage==receipt&&j.Coins==oldCoins+(chart?4:18)&&j.Xp==oldXp+20&&j.MovementXp==oldMove+(chart?expectedMove:0),"actual selected UI reward parity, exact coin/character/movement XP deltas");
            Need(!ButtonContains("Route chart · +")&&!ButtonContains("Moonbone sample · +")&&j.FinishWindwardSurvey(!chart).Length==0,"actual completed reward menu cannot grant alternate choice");
            Close();PriorStoryUnchanged(kills,cleared);
            int finalCoins=j.Coins,finalXp=j.Xp,finalMove=j.MovementXp;
            var saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.WindwardSurveyStage==receipt&&saved.Journey.Coins==finalCoins&&saved.Journey.Xp==finalXp&&saved.Journey.MovementXp==finalMove&&saved.Journey.ChronicleStage(priorChronicle)==3&&saved.Journey.ChronicleTotal==1,"actual durable character archive reread, receipt and old story/reward parity");
            // Re-enter the deserialized disk character, rebuild actual world,
            // then re-visit summit through physical input before duplicate E.
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Frames(12);Close();HideFoes();MarkerAt(receipt);
            await ApproachStart();await WalkRoute(0,Summit);await Tap(Key.E);
            Need(ButtonContains("Return to field")&&!ButtonContains("Route chart · +")&&!ButtonContains("Moonbone sample · +"),"actual reloaded summit offers completed record only");
            Close();Need(j.WindwardSurveyStage==receipt&&j.Coins==finalCoins&&j.Xp==finalXp&&j.MovementXp==finalMove,"actual persisted reload and physical revisit cannot pay reward twice");
            PriorStoryUnchanged(kills,cleared);cases++;
            GD.Print($"WINDWARD reward case {(chart?"chart":"sample")}: actual receipt {receipt}, +{(chart?4:18)} coins/+20 XP/+{(chart?expectedMove:0)} movement, exact disk reread and real reloaded summit duplicate denied.");
        }
        try
        {
            Need(OS.GetCmdlineUserArgs().Contains("windward-survey-qa"),"explicit isolated Windward QA argument");
            // Existing save loads even with no optional field. A malformed
            // additive receipt fails closed without resetting old fields.
            string corrupt=ProjectSettings.GlobalizePath("user://windward-corrupt-seed.json");File.WriteAllText(corrupt,OldSeed[..^1]+",\"WindwardSurveyReceipt\":999}");
            var malformed=Journey.Load(corrupt);Need(malformed.WindwardSurveyStage==-1&&!malformed.WindwardSurveyAllowed&&!malformed.AdvanceWindwardSurvey(0)&&malformed.FinishWindwardSurvey(true).Length==0&&malformed.ChronicleStage(priorChronicle)==3&&malformed.Coins==50,"malformed independent receipt fails safely, old progress loads");
            bool shouldRun=OS.GetCmdlineUserArgs().Contains("hueco-sandsea-survey")&&OS.GetCmdlineUserArgs().Contains("hueco-sandsea-terrain");
            if(!shouldRun)
            {
                await Fresh("Windward disabled QA");Need(!WindwardSurveyReady&&!IsInstanceValid(windwardMarker)&&j.WindwardSurveyStage==0,"disabled or terrain-off world cannot expose survey");
                OpenDistrict();await Frames(3);Need(!ButtonContains("Windward Survey"),"disabled district has no survey entry");Close();
                OpenTownMap();await Frames(3);Need(panel!.FindChildren("WindwardSurveyMapButton","Button",true,false).Count==0,"disabled map has no survey entry");Close();
                GD.Print("WINDWARD SURVEY DISABLED PASS optional feature and terrain both required; old save/progression and map unchanged.");
            }
            else
            {
                await RunChoice(true,true);await RunChoice(false,false);Need(cases==2,"both actual reward choice cases and disk reload validated");
                GD.Print("WINDWARD SURVEY PASS actual old-save compatibility, real map/HUD and sequential grounded E marker route, movement-only/wrong-stage/airborne/early reward denied; two actual distinct single-claim rewards, physical post-load revisits and persistent archive parity, old story unchanged.");
            }
            Stop();SetPhysicsProcess(false);await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}finally{Stop();}
    }
}

using Godot;
using System.IO;
namespace Adventure;
public partial class ReturnRoutesContinuityCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/return-routes-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use an isolated return-routes QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckReturnRoutesContinuity();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckReturnRoutesContinuity()
    {
        static void Need(bool pass,string reason){if(!pass)throw new InvalidOperationException(reason);}
        var args=OS.GetCmdlineUserArgs();
        bool enabled=ReturnRoutesBook.Enabled,alternate=args.Contains("--alternate"),locked=args.Contains("--locked"),walking=false;
        const string source="RPG05 RETURN ROUTES";
        string stage="archive";
        int society=alternate?4:3,scouts=alternate?4:3;
        Passage societyRoute=alternate?Passage.Approach:Passage.NorthGate,
            scoutRoute=alternate?Passage.Ribs:Passage.Moonwell;
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Turn(Vector3 point){var d=Flat(point-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string reason){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),reason);}
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        string Text()=>string.Join("\n",panel!.FindChildren("*","Label",true,false).OfType<Label>().Select(l=>l.Text));
        async Task Click(Func<Button,bool> predicate,string why)
        {
            Need(panel!=null,"Actual "+why+" menu");
            var button=Buttons().Single(b=>predicate(b));Need(!button.Disabled,"Actual permitted "+why);
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(6);
        }
        Task Named(string name)=>Click(b=>b.Name.ToString()==name,name);
        async Task Stage(Vector3 p,string why)
        {
            // Navigation staging is only between normal interactions. The
            // fixture never assigns Realm, passage authority, route intent,
            // enemy health, skill sets or an earned destination after a ride.
            Walk(false);Close();if(focus!=null)Tap(Key.Tab);
            Need(!Flying&&!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),"No staging out of combat");
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(16);Need(body.IsOnFloor(),"Actual grounded navigation-only "+why);
            GD.Print(source+" navigation-only "+why+" "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=.55f,int max=700)
        {
            for(int i=0;i<max&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);Need(Flat(body.Position-p).Length()<close+.8f&&body.IsOnFloor(),"Actual W reaches "+p+" at "+body.Position);
        }
        async Task Rui()
        {
            await Stage(new Vector3(38,0,6.8f),"east road's real Rui approach");
            var npc=walkers[1].Model;
            Need(walkers[1].Person.Name=="Rui","Actual existing sign painter");
            await Until(()=>npc.Pos.DistanceTo(body.Position)<9&&CanReadHere,3000,"Real schedule brings Rui to safe east road");
            for(int i=0;i<700&&Prompt()!="E Speak with Rui";i++)
            {
                var near=npc.Pos+Vector3.Back*1.7f;
                if(Flat(near-body.Position).Length()>1&&CanReadHere){Turn(near);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);Need(Prompt()=="E Speak with Rui"&&NearbyResident()==1&&body.IsOnFloor(),"Actual native moving Rui interaction");
            Tap(Key.E);await Wait(4);
        }
        async Task JournalLedger()
        {
            Close();Tap(Key.J);await Wait(6);
            Need(panel?.Name=="JourneyOverview"&&panel.FindChild("ReturnRoutesJournalCard",true,false)!=null,"Actual J remembers earlier choices");
            await Named("ReturnRoutesJournalOpen");Need(panel?.Name=="ReturnRoutesLedger","Actual ledger UI opened; no free ride mutation");
        }
        async Task AtGate()
        {
            await Stage(gatePos+Vector3.Back*5,"existing realm gate approach");
            await WalkTo(gatePos,.6f);
            Need(Near(gatePos)&&Prompt().StartsWith("E Cross the realm gate"),"Actual native E gate");
            Tap(Key.E);await Wait(4);
        }
        async Task Cross(int realm)
        {
            await AtGate();
            if(realm==2&&j.Realm==1)
            {
                Need(townPin==null&&body.Position.DistanceSquaredTo(gatePos)<=12.25f&&
                    returnRoutesPinOwner==j&&returnRoutesPinRealm==2,
                    "Actual W arrival clears the gate pin but keeps the Hueco itinerary through E");
                GD.Print(source+" Society gate arrival cleared pin and retained Hueco intent");
            }
            string title=realm switch{0=>"Human World",1=>"Soul Society",_=>"Hueco Mundo"};
            await Click(b=>b.Text.StartsWith(title,StringComparison.Ordinal),"native realm choice "+title);await Wait(20);
            Need(j.Realm==realm,"Actual existing realm crossing");
            Close();
        }
        async Task Ride(Passage expected)
        {
            await AtGate();var stop=PassageDestination(expected)!.Value;
            Need(j.LocalPassage==expected&&PassageStop()==stop,
                "Existing native authority owns the precise saved branch");
            await Click(b=>b.Text=="Free ride   ·   "+stop.Name,"original earned outbound ride");await Wait(8);
            Need(Flat(body.Position-stop.Point).Length()<3.5f&&Prompt().Contains("Free ride")&&Near(stop.Point),"Actual old ride takes player to matching destination, never a new teleport");
            Tap(Key.E);await Wait(4);
            await Click(b=>b.Text=="Free ride   ·   Realm gate","original earned return ride");await Wait(8);
            Need(Near(gatePos),"Actual return trip to existing gate");
            GD.Print(source+" native old ride "+expected+" at "+stop.Point+" and returned");
        }
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://return-routes-old.json");
            // Existing terminal aftermath receipts and completed visits from a
            // valid earlier character; no new fields added. Locked scenario has
            // crossed into Society before but has not beaten that guardian.
            string later=locked?"":",\"DuneSong\":3,\"Scouts\":"+scouts;
            File.WriteAllText(seed,"{\"Route\":1,\"Realm\":0,\"Cleared\":"+(locked?1:3)+
                ",\"Awakened\":true,\"Level\":60,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"WatchLetter\":3,\"Dispatch\":"+society+later+
                ",\"RoostFlags\":4,\"SelectedSpirit\":2}");
            var legacy=Journey.Load(seed);
            Need(legacy.Realm==0&&legacy.Awakened&&legacy.Dispatch==(DispatchCase)society&&legacy.RealmVisitStep(1)==3&&
                legacy.Cleared==(locked?1:3),"Actual legal legacy archive and terminal Society choice");
            if(!locked)Need(legacy.Scouts==(ScoutPack)scouts&&legacy.RealmVisitStep(2)==3,"Actual old Hueco choice");
            var appearance=Wardrobe.Starter(1);appearance.Name="Return routes QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("isolated archive");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(16);Close();
            int coins=j.Coins,xp=j.Xp;var equipped=j.EquippedSkills();var build=j.ActiveTraining;var signature=j.ActivePlan.Signature;
            int originalCleared=j.Cleared,originalChapter=j.StoryChapter;
            bool learned=j.LearnedSkill(7);
            void Same()
            {
                Need(j.Coins==coins&&j.Xp==xp&&j.Cleared==originalCleared&&j.StoryChapter==originalChapter&&
                    j.Dispatch==(DispatchCase)society&&j.EquippedSkills().SequenceEqual(equipped)&&
                    j.ActiveTraining.Equals(build)&&j.ActivePlan.Signature==signature&&j.LearnedSkill(7)==learned&&
                    (locked||j.Scouts==(ScoutPack)scouts),
                    "Only existing navigation/story context; saved guardian, skill/build, branches and economy unchanged");
            }
            stage="flag and Rui later response";
            Tap(Key.J);await Wait(5);
            Need((panel?.FindChild("ReturnRoutesJournalCard",true,false)!=null)==enabled,"Default-off/opt-in actual journal card");
            Close();
            await Rui();
            Need(Buttons().Any(b=>b.Name=="ReturnRoutesRuiOffer")==enabled,"Actual later NPC interaction follows recorded choices/flag");
            if(!enabled)
            {
                Need(!IsInstanceValid(returnRoutesRuiBoard)&&j.RememberedRoute(1)==null,"No added scene or projection default off");
                Close();await Cross(1);
                Need(j.LocalPassage==societyRoute&&returnRoutesPinRealm==-1,"Old route authority unchanged with flag absent");
                Same();GD.Print(source+" DEFAULT-OFF PASS");GetTree().Quit();return;
            }
            stage="Rui original correspondence";
            await Named("ReturnRoutesRuiOffer");
            Need(panel?.Name=="ReturnRoutesLedger"&&(locked||Text().Contains(alternate?"quiet approach":"relief watch",StringComparison.OrdinalIgnoreCase)),
                "Actual later branch-selected Rui reply");
            var actualRoute=j.RememberedRoute(1);
            Need(actualRoute is not null&&actualRoute.Route==societyRoute&&actualRoute.Earned==!locked,
                "Read-only remote route uses correct old guardian and choice");
            if(locked)
            {
                Need(!IsInstanceValid(returnRoutesRuiBoard)&&Text().Contains("Guardian still blocks")&&
                    !Buttons().Any(b=>b.Name=="ReturnRoutesTrack1")&&returnRoutesPinRealm==-1,
                    "Locked choice may be remembered, cannot offer a ride or earned sign");
                Close();await Cross(1);
                Need(j.LocalPassage==Passage.None&&PassageStop()==null,"Existing guardian blocks actual local ride");
                await AtGate();Need(!Buttons().Any(b=>b.Text.StartsWith("Free ride"))&&Buttons().Any(b=>b.Name=="ReturnRoutesGateOffer"),
                    "No unearned ride in actual native gate");
                Same();GD.Print(source+" GUARDIAN-LOCKED PASS");GetTree().Quit();return;
            }
            Need(IsInstanceValid(returnRoutesRuiBoard)&&returnRoutesRuiBoard!.GetParent()==walkers[1].Model.Rig.UpperBodyPivot&&
                returnRoutesRuiBoard.FindChild(alternate?"IndigoCourierMark":"ReliefDiamond0",true,false)!=null&&
                returnRoutesRuiBoard.FindChild(alternate?"FangPath-1":"EchoCairn0",true,false)!=null,
                "Actual later NPC carries branch-specific mesh notices");
            Need(Text().Contains(alternate?"Two white fangs":"three echo cairns",StringComparison.OrdinalIgnoreCase),
                "Actual second realm's outcome changes Rui's words");
            var stopped=walkers[1].Model.Pos;await Wait(40);
            Need(NameResidentPaused(1)&&walkers[1].Model.Pos.DistanceTo(stopped)<.2f,"Actual existing resident conversation pause");
            Same();
            stage="selected Society route follows actual gate";
            await Named("ReturnRoutesTrack1");
            Need(returnRoutesPinOwner==j&&returnRoutesPinRealm==1&&townPin?.Point==gatePos,
                "Actual remote selection pins only current real gate");
            if(args.Contains("--misroute"))
            {
                await Cross(2);
                Need(returnRoutesPinRealm==-1&&returnRoutesPinOwner==null&&j.LocalPassage==scoutRoute&&
                    townPin?.Name.Contains(PassageDestination(societyRoute)!.Value.Name)!=true,
                    "Actual different realm crossing clears selected itinerary; cannot inject wrong destination");
                Same();GD.Print(source+" WRONG-REALM INTENT PASS");GetTree().Quit();return;
            }
            await Cross(1);
            var stop=PassageDestination(societyRoute)!.Value;
            Need(j.LocalPassage==societyRoute&&returnRoutesPinRealm==-1&&townPin?.Point==gatePos&&townPin?.Name.Contains(stop.Name)==true,
                "Explicit itinerary survives Build/Guide crossing and pins the real earned local departure gate");
            await Ride(societyRoute);Same();
            // The ride returns 1.9 m from the gate. A static pin inside
            // 3.5 m is consumed on the next active physics tick.
            stage="walk clear of Society arrival before remote tracking";
            Need(j.Realm==1&&body.Position.DistanceSquaredTo(gatePos)<=12.25f&&
                returnRoutesPinOwner==null&&returnRoutesPinRealm==-1&&townPin==null,
                "Returned inside the gate arrival radius with no stale route");
            await WalkTo(gatePos+Vector3.Back*5,.35f,120);
            Need(!Near(gatePos)&&body.Position.DistanceSquaredTo(gatePos)>12.25f&&ReturnRoutesQuiet,
                "Actual W leaves gate arrival and interaction range before J");
            stage="Hueco linked route from journal";
            await JournalLedger();
            Need(Text().Contains(alternate?"Scout escort":"Echo cairns"),"Actual J includes remote earned scout branch");
            await Named("ReturnRoutesTrack2");
            Need(returnRoutesPinRealm==2&&townPin?.Point==gatePos,"Actual remote Hueco plan");
            Need(returnRoutesPinOwner==j&&townPin?.Name=="Realm gate · Hueco Mundo"&&
                body.Position.DistanceSquaredTo(gatePos)>12.25f,
                "Same character has a visible Hueco gate pin after six physics frames");
            GD.Print(source+" Hueco gate pin visible outside arrival d="+body.Position.DistanceTo(gatePos));
            await Cross(2);
            var laterStop=PassageDestination(scoutRoute)!.Value;
            Need(j.LocalPassage==scoutRoute&&townPin?.Point==gatePos&&townPin?.Name.Contains(laterStop.Name)==true&&returnRoutesPinRealm==-1,
                "Actual existing Hueco gate carries selected earned-route intent");
            await Ride(scoutRoute);Same();
            stage="return to Rui and existing save reload";
            await Cross(0);
            Need(returnRoutesPinRealm==-1&&IsInstanceValid(returnRoutesRuiBoard),"Original journey returns to real sign painter");
            var reload=Reload();Need(reload.Journey.Dispatch==(DispatchCase)society&&reload.Journey.Scouts==(ScoutPack)scouts&&
                reload.Journey.EquippedSkills().SequenceEqual(equipped)&&reload.Journey.Coins==coins&&reload.Journey.Xp==xp,
                "Actual persisted old branch outcomes and build after crossing");
            EnterJourney(slot,reload.Journey,reload.Wardrobe);await Wait(16);Close();
            Need(returnRoutesPinRealm==-1&&returnRoutesPinOwner==null&&IsInstanceValid(returnRoutesRuiBoard),
                "Reload restores original derived physical records, not stale transient navigation");
            await JournalLedger();Need(Buttons().Any(b=>b.Name=="ReturnRoutesTrack1")&&Buttons().Any(b=>b.Name=="ReturnRoutesTrack2"),
                "Native journal still offers both genuinely earned routes after reload");Same();
            GD.Print(source+" PASS Society="+societyRoute+" Hueco="+scoutRoute+" old guardian/build/XP/coins unchanged");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(source+" FAIL stage="+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);SetPhysicsProcess(false);}
    }
}

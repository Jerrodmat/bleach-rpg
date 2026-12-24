using Godot;
using System.IO;
namespace Adventure;
public partial class WatchLanternCharterCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/watch-lantern-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use an isolated watch-lantern QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckWatchLantern();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckWatchLantern()
    {
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        var args=OS.GetCmdlineUserArgs();bool enabled=WatchLanternBook.Enabled,warden=args.Contains("--warden"),
            spring=args.Contains("--spring"),walking=false,holdingGuard=false;
        var role=warden?WatchLanternRole.Warden:WatchLanternRole.Wayfinder;
        var destination=spring?WatchLanternSite.Spring:WatchLanternSite.Wharf;
        string stage="legacy";
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        static void Mouse(MouseButton button,bool pressed)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=button,Pressed=pressed});
        void Guard(bool yes){if(holdingGuard==yes)return;holdingGuard=yes;Mouse(MouseButton.Right,yes);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Turn(Vector3 point){var d=Flat(point-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        async Task Click(string name)
        {
            Need(panel!=null,"Actual menu "+name);
            var b=Buttons().Single(b=>b.Name.ToString()==name);
            Need(!b.Disabled,"Actual permitted button "+name);b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
        }
        async Task Stage(Vector3 p,string why)
        {
            // Only between objectives. No teleport ever credits a route or
            // defense. Each actual proof interval begins via native E and moves W.
            Need(!WatchRunActive,"No navigation staging during a live watch");
            Walk(false);Guard(false);Close();if(focus!=null)Tap(Key.Tab);
            Need(!Flying&&!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),"No staging from active fight");
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(16);Need(body.IsOnFloor(),"Actual grounded navigation-only "+why);
            GD.Print("RPG01 navigation-only "+why+" "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=.55f,int max=700)
        {
            for(int i=0;i<max&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);Need(Flat(body.Position-p).Length()<close+.65f&&body.IsOnFloor(),"Actual W reaches "+p+" at "+body.Position);
        }
        async Task Talk(int step)
        {
            var center=Center(step==2?District.Haven:District.Station);
            await Stage(center+Vector3.Back*5.5f,step==2?"spring approach":"wharf cart lane");
            var actor=step==2?keeper:worker;
            for(int i=0;i<300&&NearFieldSite()!=step;i++){Turn(actor.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(NearFieldSite()==step&&body.IsOnFloor(),"Actual grounded conversation "+actor.Pos);
            Tap(Key.E);await Wait(4);
        }
        async Task OpenDuty(int step){await Talk(step);await Click("WatchLanternOffer");Need(panel?.Name=="WatchLantern","Native charter page");}
        async Task BeginProof()
        {
            Need(WatchLanternBook.Accepted(j.WatchLantern),"Actual accepted role before proof");
            var start=WatchStart;
            if(!WatchNearStart)await WalkTo(start,.5f);
            Need(WatchNearStart&&WatchLanternPrompt().StartsWith("E Begin"),"actual marked start interaction");
            Tap(Key.E);await Wait(3);Need(WatchRunActive&&watchLanternRun!.Role==role,"actual E creates run");
        }
        async Task Retreat()
        {
            if(focus!=null)Tap(Key.Tab);Guard(false);
            var c=Center(District.Danger);
            // Southern apron is open and has no side posts in its central lane.
            await WalkTo(c+Vector3.Back*15,.9f,1200);
            Need(!InDanger(body.Position),"Actual W exit from danger ring");
            await Until(()=>!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),430,"Actual enemies disengage");
        }
        async Task<Foe> ProveDefense(bool evade,Foe? other)
        {
            // Use real telegraph, input timing and accepted precision result.
            // Approach the required other guard rather than injecting target,
            // hit, timing, guard HP, cooldown or movement state.
            int oldParry=watchLanternRun?.ParryGuard??0,oldDodge=watchLanternRun?.DodgeGuard??0;
            for(int attempt=0;attempt<8;attempt++)
            {
                Foe? target=null;
                for(int k=0;k<450;k++)
                {
                    Need(WatchRunActive&&WatchHealthy,"Live healthy pair and active watch");
                    target=foes.FirstOrDefault(f=>f.FieldGuard&&f.Hp>0&&f!=other&&
                        f.Windup>0&&f.Windup<=.075f&&InsideAttack(f));
                    // A simultaneous earlier guard in the real dodge selector
                    // can take priority; wait for a distinct threat window.
                    if(evade&&target!=null&&other!=null&&other.Windup>0&&other.Windup<=.16f&&InsideAttack(other))target=null;
                    if(target!=null){Walk(false);break;}
                    var wanted=foes.Where(f=>f.FieldGuard&&f.Hp>0&&f!=other)
                        .OrderBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).First();
                    if(Flat(wanted.A.Pos-body.Position).Length()>2.35f){Turn(wanted.A.Pos);Walk(true);}else Walk(false);
                    await Wait(1);
                }
                Walk(false);Need(target!=null,"Actual committed live guard windup");
                if(evade)Tap(Key.Shift);else Guard(true);
                for(int k=0;k<25&&WatchRunActive&&
                    (evade?watchLanternRun!.DodgeGuard==oldDodge:watchLanternRun!.ParryGuard==oldParry);k++)await Wait(1);
                Guard(false);await Wait(4);
                Need(WatchRunActive&&WatchHealthy,"No attack may wound either guard");
                int id=evade?watchLanternRun!.DodgeGuard:watchLanternRun!.ParryGuard;
                if(id!=(evade?oldDodge:oldParry)&&id!=0)
                {
                    var actual=foes.Single(x=>x.WorldId==id);
                    Need(actual!=other&&actual.Hp==actual.Max&&InDanger(body.Position),"actual distinct unwounded guard proof");
                    GD.Print("RPG01 actual "+(evade?"dodge":"parry")+" guard="+id+" HP="+actual.Hp);
                    return actual;
                }
                await Until(()=>dodge<=0&&recovery<=0,120,"Actual defensive recovery");
            }
            throw new InvalidOperationException("No distinct authentic guard defense resolved.");
        }

        try
        {
            string seed=ProjectSettings.GlobalizePath("user://watch-lantern-legacy.json");
            // Progressed old-character archive, no watch receipt/mutation,
            // original completed local rescue, no injected combat stats.
            File.WriteAllText(seed,"{\"Route\":1,\"Realm\":1,\"Cleared\":3,\"Awakened\":true,\"Level\":60,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"DistrictDeeds\":56,\"SelectedSpirit\":2}");
            var legacy=Journey.Load(seed);Need(legacy.Route==1&&legacy.Realm==1&&legacy.WatchLanternAvailable&&legacy.NextDeed==3&&
                legacy.WatchLantern==WatchLanternStage.Offered,"actual legal old completed Soul Society rescue");
            var appearance=Wardrobe.Starter(1);appearance.Name="Watch lantern QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("isolated archive");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(16);Close();
            stage="old Suzu conversation";
            await Talk(2);Need(Buttons().Any(x=>x.Name=="WatchLanternOffer")==enabled,"Feature flag controls native conversation");
            if(!enabled)
            {
                Need(!IsInstanceValid(watchLanternArt)&&j.WatchLantern==WatchLanternStage.Offered&&j.NextDeed==3,"Default-off no scene or receipt change");
                GD.Print("RPG01 WATCH LANTERN DEFAULT-OFF PASS");GetTree().Quit();return;
            }
            stage="commission Suzu";
            await Click("WatchLanternOffer");Need(panel?.Name=="WatchLantern","actual charter menu from Suzu");
            int coins=j.Coins,xp=j.Xp,kills=j.Kills;
            await Click("WatchLanternCommission");Need(j.WatchLantern==WatchLanternStage.Commissioned&&
                Reload().Journey.WatchLantern==WatchLanternStage.Commissioned&&townPin?.Point==Center(District.Station)&&j.Coins==coins&&j.Xp==xp,
                "actual one-time commission save, Kinu pin, no reward");
            stage="Kinu branch";
            await OpenDuty(0);
            Need(Buttons().Count(b=>b.Name.ToString() is "WatchLanternWayfinder" or "WatchLanternWarden")==2,
                "actual mutually exclusive duty branches");
            await Click("WatchLantern"+role);
            Need(WatchRole==role&&WatchLanternBook.Accepted(j.WatchLantern)&&Reload().Journey.WatchLantern==j.WatchLantern&&
                j.Coins==coins&&j.Xp==xp&&townPin?.Point==WatchStart,"Actual choice saved and live physical start marked");
            stage="journal objective";
            Tap(Key.J);await Wait(6);Need(panel!=null&&panel.FindChild("WatchLanternJournal",true,false)!=null,"Actual native journal objective");
            await Click("WatchLanternTrack");Need(townPin?.Point==WatchStart,"Actual journal pin");
            stage="native negative proof";
            await Stage(WatchStart+Vector3.Back*3.5f,warden?"south dojo approach":"wharf start approach");
            await WalkTo(WatchStart,.5f);await BeginProof();
            if(!warden)
            {
                // Actual jump cannot carry a grounded lantern. Failure never
                // updates a durable receipt even if the next ring is touched.
                Tap(Key.Space);await Until(()=>watchLanternRun is {Failure.Length:>0},70,"Actual airborne interruption");
                Need(WatchLanternBook.Accepted(j.WatchLantern)&&Reload().Journey.WatchLantern==j.WatchLantern,"No early credit");
                await Until(()=>body.IsOnFloor(),150,"Actual landing");
                await WalkTo(WatchStart,.45f);await BeginProof();
                stage="four actual route posts";
                for(int k=0;k<WatchLanternRoute.Waypoints.Length;k++)
                {
                    await WalkTo(CharterWatchPoint(WatchLanternRoute.Waypoints[k]),.45f);
                    await Until(()=>watchLanternRun==null||watchLanternRun.Waypoint>k,100,"Actual steady native post "+(k+1));
                    GD.Print("RPG01 actual wayfinder post "+(k+1)+" @ "+body.Position);
                }
                Need(j.WatchLantern==WatchLanternStage.WayfinderProven,"Actual four grounded holds earned proof");
            }
            else
            {
                await WalkTo(Center(District.Danger)+Vector3.Back*8,.5f);
                Need(watchLanternRun is {BellEntered:true},"Actual grounded entry");
                await Retreat();
                Need(watchLanternRun is {Failure.Length:>0}&&WatchLanternBook.Accepted(j.WatchLantern),"Actual early exit cannot prove");
                await WalkTo(WatchStart,.45f);await BeginProof();
                stage="two authentic distinct defenses";
                await WalkTo(Center(District.Danger)+Vector3.Back*4.5f,.5f);
                Need(watchLanternRun is {BellEntered:true}&&WatchHealthy,"Actual fresh untouched native guards");
                var first=await ProveDefense(false,null);var second=await ProveDefense(true,first);
                Need(first!=second&&watchLanternRun is {ParryGuard:>0,DodgeGuard:>0}&&WatchHealthy&&j.WatchLantern==WatchLanternStage.Warden,
                    "Two distinct authentic defenses, no early proof or health change");
                await Retreat();
                Need(j.WatchLantern==WatchLanternStage.WardenProven&&WatchHealthy,"Actual grounded exit commits completed nonlethal proof");
            }
            Need(Reload().Journey.WatchLantern==j.WatchLantern&&j.NextDeed==3&&j.Kills==kills&&j.Coins==coins&&j.Xp==xp,
                "Actual proof saves only receipt; old rescue/XP/coins/kills unchanged");
            stage="Suzu permanent placement";
            await OpenDuty(2);Need(Buttons().Any(b=>b.Name=="WatchLanternSpring")&&Buttons().Any(b=>b.Name=="WatchLanternWharf"),
                "Actual two consequential placement choices");
            await Click("WatchLantern"+destination);
            Need(WatchLanternBook.Role(j.WatchLantern)==role&&WatchLanternBook.Site(j.WatchLantern)==destination&&
                watchLanternArt is {Visible:true}&&watchLanternArt.Position==CharterWatchPoint(WatchLanternRoute.Lamp(destination))&&
                j.Coins==coins&&j.Xp==xp&&j.Kills==kills&&j.NextDeed==3,
                "Actual durable branch role and visible chosen lantern; no extra reward or old change");
            var final=j.WatchLantern;
            Need(!Buttons().Any(b=>b.Name.ToString() is "WatchLanternSpring" or "WatchLanternWharf" or "WatchLanternCommission"),
                "No repeatable reward menu");
            stage="real archive reload";
            var reload=Reload();Need(reload.Journey.WatchLantern==final&&reload.Journey.Xp==xp&&reload.Journey.Coins==coins,
                "Actual saved placement and role");
            EnterJourney(slot,reload.Journey,reload.Wardrobe);await Wait(16);Close();
            Need(j.WatchLantern==final&&watchLanternArt is {Visible:true}&&
                watchLanternArt.Position==CharterWatchPoint(WatchLanternRoute.Lamp(destination))&&
                watchLanternPosts.All(p=>!p.Visible)&&watchBellPost is {Visible:false},"Actual loaded physical lantern and no repeat route");
            var lamp=CharterWatchPoint(WatchLanternRoute.Lamp(destination));
            await Stage(lamp+Vector3.Back*4.2f,"chosen lantern location");
            await WalkTo(lamp,.9f);
            Need(WatchNearLamp&&Prompt()=="E Read the watch lantern's charter","Actual completed marker interaction");
            Tap(Key.E);await Wait(4);
            Need(panel?.Name=="WatchLanternRecord"&&j.WatchLantern==final,"Actual distinct durable lantern inscription");
            Close();
            await OpenDuty(0);
            Need(!Buttons().Any(b=>b.Name.ToString() is "WatchLanternWayfinder" or "WatchLanternWarden"),
                "Actual final role cannot be changed/reclaimed at Kinu");
            GD.Print("RPG01 WATCH LANTERN PASS role="+role+" placement="+destination+" receipt="+final+" coins="+j.Coins+" xp="+j.Xp+" oldDeeds="+j.NextDeed);
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("RPG01 WATCH LANTERN FAIL stage="+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);Guard(false);SetPhysicsProcess(false);}
    }
}

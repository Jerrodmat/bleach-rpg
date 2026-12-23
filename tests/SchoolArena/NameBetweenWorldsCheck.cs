using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class NameBetweenWorldsCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/name-trail-smoke");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated name-trail-smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(CheckNameBetweenWorlds).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckNameBetweenWorlds()
    {
        string stage="start";bool walking=false,guarded=false;
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException(text);}
        static void KeyState(Key key,bool press)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=press});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        async Task Wait(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> ready,int frames,string why){
            for(int i=0;i<frames&&!ready();i++)await Wait(1);Need(ready(),why);
        }
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Guard(bool yes){
            if(guarded==yes)return;guarded=yes;
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=yes});
        }
        void StageApproach(Vector3 point,string why)
        {
            Walk(false);Guard(false);if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+why+" "+point);
        }
        void TurnTo(Vector3 point){var delta=Flat(point-body.Position);if(delta.LengthSquared()>.02f)yaw=Facing(delta);}
        void Click(string prefix)
        {
            Need(panel!=null,"native menu "+prefix);
            var choices=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            Need(choices.Length==1,"single native button "+prefix);
            choices[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task GoRealm(int realm)
        {
            if(j.Realm==realm)return;
            stage="actual realm gate "+realm;
            StageApproach(gatePos+Vector3.Back*1.8f,"existing realm gate");await Wait(8);
            Tap(Key.E);await Wait(4);Click(new[]{"Human World","Soul Society","Hueco Mundo"}[realm]);await Wait(10);
            Need(j.Realm==realm,"actual realm travel");Close();
        }
        async Task TrackHana()
        {
            stage="live Hana pin from beyond resident render range";
            // Stage only the distant route entrance, not the resident or their
            // schedule. This leaves the native town streaming/physics intact.
            StageApproach(BusPoints[3]+Vector3.Back*1.8f,"distant clinic bus approach");await Wait(12);
            var walker=walkers[0];var npc=walker.Model;
            Need(walker.Person.Name=="Hana"&&!npc.Root.Visible&&NameTrailQuiet,
                "actual distant named resident is not rendered");
            async Task Mark()
            {
                Tap(Key.J);await Wait(4);
                Click("Map, skills & activities");await Wait(4);
                Click("District   ·   I");await Wait(4);
                Click("Optional story   ·   "+NameTrailTitle);await Wait(4);
                Click("Track the next scene");await Wait(4);
                Need(townPin is {} p&&p.NameRoad==0&&p.NameRealm==0&&
                    p.NameStage==NameTrailStage.Offered&&p.Point.DistanceTo(walker.Spot)<.01f,
                    "actual selected story resident position, not renderer transform");
            }
            await Mark();
            Tap(Key.Z);await Wait(4);Click("1    Nao");await Wait(4);
            Need(townPin is {} staticPin&&staticPin.NameRoad==-1,"explicit static map pin replaces live resident");
            var fixedPin=townPin;await Wait(30);
            Need(townPin==fixedPin,"ordinary static pin remains fixed after walking schedule ticks");
            Tap(Key.Z);await Wait(4);Click("Clear pin");await Wait(4);Tap(Key.Z);await Wait(4);
            Need(townPin==null,"actual map clear ends resident tracking");

            // Select at her real southern-road start, so the old pin can be
            // visited more than the entire old 3.5m arrival radius away.
            await Until(()=>walker.Spot.Z<8.15f&&!npc.Root.Visible,2700,"wait for actual hidden Hana's route start");
            await Mark();
            var obsolete=townPin!.Value.Point;
            var asleep=npc.Pos;
            await Until(()=>townPin is {} p&&p.Point.DistanceTo(obsolete)>8f&&
                !npc.Root.Visible,1500,"actual moving hidden resident's pin travels the south road");
            Need(npc.Pos.DistanceTo(asleep)<.01f&&townPin is {} moved&&
                moved.Point.DistanceTo(walker.Spot)<.01f&&
                Math.Max(obsolete.DistanceTo(asleep),moved.Point.DistanceTo(asleep))>4f,
                "pin tracks actual hidden schedule independently of render transform");
            var target=townPin!.Value.Point;
            KeyState(Key.Q,true);await Wait(4);
            var offset=Flat(townPin!.Value.Point-body.Position).Rotated(Vector3.Up,-yaw);
            Need(hud.Signals.Any(s=>s.Strong&&s.Tint==new Color("96ffac")&&
                s.Offset.DistanceTo(new Vector2(offset.X,offset.Z))<.3f),
                "actual green Reikaku signal follows the hidden resident");
            KeyState(Key.Q,false);
            GD.Print($"NAME TRAIL moving pin {obsolete} -> {target}, hidden model {npc.Pos}");
            StageApproach(obsolete+Vector3.Right*1.1f,"obsolete sampled pin position");await Wait(8);
            Need(townPin is {} current&&current.NameRoad==0&&current.Point.DistanceTo(obsolete)>7f&&
                NearbyResident()!=0&&hud.Message!="Arrived   ·   Hana · South road",
                "old sampled map point is not a genuine arrival");

            // The final approach is ordinary W movement toward the live pin.
            // No resident, clock, interaction or quest state is injected.
            for(int n=0;n<1200&&!(townPin==null&&Prompt()=="E Speak with Hana"&&NameTrailQuiet);n++)
            {
                var near=walker.Spot+Vector3.Right*1.5f;
                var delta=Flat(near-body.Position);
                if(delta.Length()>1.0f){TurnTo(near);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);
            Need(townPin==null&&Prompt()=="E Speak with Hana"&&NearbyResident()==0&&NameTrailQuiet,
                "actual named E conversation reached by live pin, not old sampling");
            GD.Print("NAME TRAIL live resident pin native arrival and static replacement verified");
        }

        async Task ResidentScene(int road,string whom,string action,bool trackedArrival=false)
        {
            stage="resident "+whom+" / "+action;
            // A safe endpoint on the existing road, not a teleport onto the
            // NPC. Wait for their real schedule and walk up to them.
            var npc=walkers[road].Model;
            Need(walkers[road].Person.Name==whom,"correct actual named resident");
            if(!trackedArrival)
            {
                var approach=road==0?new Vector3(9,0,9):new Vector3(38,0,6.8f);
                StageApproach(approach,"resident road approach");await Wait(8);
                await Until(()=>npc.Pos.DistanceTo(body.Position)<9&&CanReadHere,3000,"actual resident passes safe endpoint");
                for(int i=0;i<600&&Prompt()!="E Speak with "+whom;i++)
                {
                    var near=npc.Pos+(road==0?Vector3.Right:Vector3.Back)*1.7f;
                    var delta=Flat(near-body.Position);
                    if(delta.Length()>1.0f&&CanReadHere){TurnTo(near);Walk(true);}else Walk(false);
                    await Wait(1);
                }
            }
            Walk(false);Need(Prompt()=="E Speak with "+whom&&NearbyResident()==road&&NameTrailQuiet,
                "actual named resident prompt; current "+Prompt());
            Tap(Key.E);await Wait(4);Click("Optional story   ·   "+NameTrailTitle);await Wait(4);
            var stopped=npc.Pos;await Wait(50);
            Need(npc.Pos.DistanceTo(stopped)<.15f&&NameResidentPaused(road),"native resident conversation pause");
            Click(action);await Wait(4);Click("Return to the field");await Wait(4);
        }
        async Task WalkToGuest()
        {
            StageApproach(HaruSite+Vector3.Back*6,"Moonwell road approach");await Wait(8);
            for(int i=0;i<600&&Flat(body.Position-HaruSite).Length()>1.7f;i++){TurnTo(HaruSite);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(NameGuestPrompt().StartsWith("E Speak with")&&Prompt().StartsWith("E Speak with Haru")&&body.IsOnFloor(),
                "actual grounded Haru approach");
        }
        try
        {
            bool chosenOnly=OS.GetCmdlineUserArgs().Contains("--chosen-only");
            bool liveResidentPin=OS.GetCmdlineUserArgs().Contains("--live-resident-pin");
            var answer=chosenOnly?NameTrailDecision.ChosenName:NameTrailDecision.LinkNames;
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.NameTrailAvailable&&j.NameTrail==NameTrailStage.Offered,"actual pre-sidequest campaign checkpoint");
            var original=(j.Cleared,j.StoryChapter);
            await GoRealm(0);
            if(liveResidentPin)await TrackHana();
            await ResidentScene(0,"Hana","Carry Hana's letter",liveResidentPin);
            Need(j.NameTrail==NameTrailStage.Letter,"native first scene");
            if(liveResidentPin)
            {
                // After the real letter is accepted, tracking the next
                // resident in a different realm is an ordinary gate pin.
                Tap(Key.J);await Wait(4);Click("Optional story   /   "+NameTrailTitle);await Wait(4);
                Click("Track the next scene");await Wait(4);
                Need(townPin is {} gate&&gate.NameRoad==-1&&gate.Point==gatePos,
                    "actual next-realm tracking uses the original static gate");
            }
            await GoRealm(1);
            if(liveResidentPin)Need(townPin==null,"actual realm travel clears previous tracking");
            await ResidentScene(1,"Suzu","Take the unfinished archive page");
            Need(j.NameTrail==NameTrailStage.Archive,"native archive scene");
            await GoRealm(2);await ResidentScene(1,"Oren","Promise to listen before striking");
            Need(j.NameTrail==NameTrailStage.AwaitEcho,"native echo commission");
            stage="listen through actual Hunter defense";
            var target=foes.Where(f=>(f.WorldId is 1 or 4)&&f.Hp==f.Max&&!Friendly(f)&&!f.A.InAir)
                .OrderBy(f=>f.WorldId).First();
            StageApproach(target.A.Pos+Vector3.Back*2.1f,"initial live Hunter encounter");
            TurnTo(target.A.Pos);await Wait(3);
            Need(ClearTownPath(body.Position,target.A.Pos),"actual clear encounter");
            int oldHp=target.Hp,kills=j.Kills;float playerHp=life;
            await Until(()=>target.Windup>0&&InsideAttack(target),240,"actual Hunter attack tell");
            await Until(()=>target.Windup>0&&target.Windup<=.08f,120,"actual perfect guard window");
            Need(InsideAttack(target)&&flow.NextParry<=time,"actual threatened and parry available");
            Guard(true);
            await Until(()=>j.NameTrail==NameTrailStage.HeardEcho,20,"actual perfect defense records heard name");
            Need(precision=="Perfect parry"&&life>=playerHp&&target.Hp==oldHp&&j.Kills==kills,
                "real non-damaging defense, no kill");
            Guard(false);
            // Leave the live hostile unharmed using ordinary feet; only the
            // next location's initial approach may be staged after disengage.
            for(int n=0;n<480&&(Engaged(target)||MovementCombat||!CanReadHere);n++)
            {
                TurnTo(body.Position+Flat(body.Position-target.A.Pos));
                Walk(true);await Wait(1);
            }
            Walk(false);await Wait(8);
            Need(!Engaged(target)&&!MovementCombat&&CanReadHere,"native withdrawal from live encounter");
            GD.Print("NAME TRAIL native Hunter parry and withdrawal without kill");
            stage="Haru decision";
            await WalkToGuest();Tap(Key.E);await Wait(4);
            Click(chosenOnly?"Record Haru only":"Link both names");await Wait(4);
            Need(j.NameTrailChoice==answer&&j.NameTrail==NameTrailStage.Chosen,"actual chosen narrative branch");
            Click("Return to the field");await Wait(4);
            await GoRealm(1);await ResidentScene(1,"Suzu","Record Haru's decision");
            Need(j.NameTrail==NameTrailStage.Recorded&&j.NameTrailEnding.Contains(chosenOnly?"stays sealed":"golden line"),
                "actual branch-specific archive result");
            await GoRealm(0);int before=j.Coins;
            await ResidentScene(0,"Hana","Deliver the letter and share the tea");
            Need(j.NameTrail==NameTrailStage.Complete&&j.Coins==before+45&&original==(j.Cleared,j.StoryChapter),
                "actual one-time reward, main journey unmodified");
            stage="reopen completed memory";
            before=j.Coins;
            // The resident stopped beside the avatar throughout the final panel.
            await Until(()=>Prompt()=="E Speak with Hana"&&NameTrailQuiet,180,"return to actual resident");
            Tap(Key.E);await Wait(4);Click("Remember   ·   "+NameTrailTitle);await Wait(4);
            Click("Return to the field");await Wait(4);
            Need(j.Coins==before,"actual repeat story not another reward");
            // Visit Haru again through the real gate. Her name and carried
            // archival copies reflect the branch in the actual world.
            await GoRealm(2);await WalkToGuest();
            Need(nameGuest!=null&&nameGuest.Root.Visible&&nameGuest.Tag.Text.StartsWith(chosenOnly?"Haru · traveler":"Haru · Koharu")&&
                oldNamePage!=null&&oldNamePage.Visible==!chosenOnly,"persistent branch-specific world feedback");
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(reload.Journey.NameTrail==NameTrailStage.Complete&&reload.Journey.NameTrailChoice==answer&&reload.Journey.Coins==before,
                "real archived ending persisted");
            GD.Print($"WORLD-03 NAME BETWEEN WORLDS COMPLETE {answer}, all native scenes/defense/revisit/one-time reward");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("NAME TRAIL FAILED "+stage+": "+ex);GetTree().Quit(1);}
        finally{Walk(false);Guard(false);}
    }
}

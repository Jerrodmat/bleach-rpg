using Godot;
using System.IO;
namespace Adventure;

public partial class WatchSightlineCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/watch-sightline-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Watch sightline smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckWatchSightline();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWatchSightline()
    {
        bool walking=false,sensing=false;
        string stage="start";
        static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
        static void KeyState(Key key,bool press)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=press});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Reikaku(bool yes){if(sensing==yes)return;sensing=yes;KeyState(Key.Q,yes);}
        async Task Wait(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why)
        {for(int k=0;k<n&&!done();k++)await Wait(1);Need(done(),why);}
        void Click(string text)
        {
            Need(panel!=null,"actual field menu");
            var matches=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(text,StringComparison.Ordinal)).ToArray();
            Need(matches.Length==1,"actual single native button: "+text);
            matches[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        void Approach(Vector3 point,string reason)
        {
            Walk(false);Reikaku(false);if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+reason+" "+point);
        }
        async Task WalkTo(Vector3 target,float close=1.1f,int frames=1000)
        {
            Need(panel==null,"free walking");
            for(int k=0;k<frames&&Flat(target-body.Position).Length()>close;k++)
            {
                yaw=Facing(Flat(target-body.Position));Walk(true);await Wait(1);
            }
            Walk(false);await Wait(10);
            Need(Flat(target-body.Position).Length()<close+.55f,"actual physical walk to "+target+" reached "+body.Position);
        }
        // Each authored realm-visit post has a solid .7 m radius, 1.92 m
        // tall cylinder (RealmVisitsArt). A chest ray to its exact center
        // MUST hit it. The real E radius is 3.6 m; walk to legal sidewalk
        // space beside it and leave the post solid.
        async Task ApproachVisit(RealmVisit visit,string reason)
        {
            var dirs=new[]{Vector3.Back,Vector3.Right,Vector3.Left,Vector3.Forward,
                Vector3.Back+Vector3.Right,Vector3.Back+Vector3.Left,
                Vector3.Forward+Vector3.Right,Vector3.Forward+Vector3.Left};
            foreach(var d in dirs)
            {
                var axis=d.Normalized();
                var from=visit.Point+axis*5.2f;
                var to=visit.Point+axis*2.25f;
                var side=axis.Cross(Vector3.Up)*.42f;
                if(!ClearTownPath(from,to)||!ClearTownPath(from+side,to+side)||
                    !ClearTownPath(from-side,to-side))continue;
                Approach(from,reason);await Wait(12);
                await WalkTo(to,.38f);
                Need(Near(visit.Point)&&body.IsOnFloor(),
                    "actual grounded E radius beside the solid visit post: "+body.Position);
                GD.Print("WATCH LETTER WALK "+visit.Name+" from="+from+" to="+body.Position);
                return;
            }
            throw new InvalidOperationException("no actual clear sidewalk beside "+visit.Name);
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.Awakened&&!j.OpeningActive&&j.Cleared==3&&j.WatchSightStage==0,
                "actual completed campaign before optional puzzle");
            if(j.Realm!=1)
            {
                stage="actual realm crossing";
                Approach(gatePos+Vector3.Back*4.8f,"existing realm gate approach");await Wait(10);
                await WalkTo(gatePos);
                Tap(Key.E);await Wait(4);Click("Soul Society");await Wait(10);
                Need(j.Realm==1,"actual realm travel");Close();
            }
            // The earned campaign can call Shino through ordinary hunts, not
            // the optional courier-letter route. Read the two prerequisite
            // memories through their actual E menus, never inject WatchLetter.
            while(j.RealmVisitStep(1)<2)
            {
                int i=j.RealmVisitStep(1);
                var visit=RealmVisits.For(1)[i];
                stage="actual prior watch letter "+visit.Name;
                await ApproachVisit(visit,"existing letter sidewalk approach");
                Need(NearVisit()==i&&CanReadHere&&!HasFieldActivity&&invader==null,
                    "actual clear ordered letter stop");
                Tap(Key.E);await Wait(4);Click(visit.Action);await Wait(4);
                Need(j.RealmVisitStep(1)==i+1,"actual earned letter recollection");
                Click("Return");await Wait(4);
            }
            Need(j.WatchSightAvailable&&j.WatchSightStage==0,"actual earned optional prerequisite");
            var primary=(j.Cleared,j.StoryChapter,j.Kills,j.RealmVisitStep(1));int coins=j.Coins;
            stage="Sōkyoku optional offer";
            if(NearVisit()!=1)
                await ApproachVisit(RealmVisits.For(1)[1],"existing Sōkyoku sidewalk, not summit");
            Need(NearVisit()==1&&WatchSightQuiet&&body.IsOnFloor(),"actual approach quiet");
            Tap(Key.E);await Wait(4);Click("Optional survey");await Wait(4);Click("Survey the ridge");await Wait(8);
            Need(j.WatchSightStage==1&&j.Coins==coins&&townPin?.Point==WatchPoint(WatchSightline.Approach),
                "actual accepted quest, stair pin not the solution");
            // Ground Q cannot solve. The beacons are real, but not a quest stamp.
            Reikaku(true);await Wait(85);Reikaku(false);
            Need(j.WatchSightStage==1&&watchSightHeld==0,"ground scan fails");
            stage="actual west ascent";
            await WalkTo(WatchPoint(WatchSightline.Approach),.40f);
            Need(body.IsOnFloor()&&body.Position.Y<.5f,"real stair foot");
            await WalkTo(WatchPoint(WatchSightline.Landing),.22f,1800);
            Need(body.IsOnFloor()&&body.Position.Y>=17.35f&&!Flying&&WatchSightReading().Ridge,
                "actual 18m physical stair ascent "+body.Position);
            GD.Print("WATCH STAIR reached "+body.Position);
            stage="wrong-facing and off-axis tests";
            yaw=Facing(Vector3.Back);
            Reikaku(true);await Wait(85);
            Need(j.WatchSightStage==1&&watchSightHeld==0&&watchSightPair is {Visible:true}&&
                hud.WatchSightlineHint.Length>0,"visible Q echoes, wrong facing no credit");
            Reikaku(false);await Wait(6);
            // Walk onto the existing summit and physically off the line before returning.
            var ridge=new Vector3(-45,18,-104.5f);
            await WalkTo(ridge,.35f);
            await WalkTo(ridge+Vector3.Back*3.5f,.35f);
            yaw=Facing(Vector3.Right);
            Reikaku(true);await Wait(85);
            Need(j.WatchSightStage==1&&watchSightHeld==0&&!WatchSightReading().Paired&&
                hud.WatchSightlineHint.Contains("Echo split"),"actual off-axis position has no reward");
            Reikaku(false);
            await WalkTo(ridge,.20f);
            Need(WatchSightGround&&WatchSightReading().Paired&&WatchSightClear(),"actual two visible summit sightlines");
            yaw=Facing(Vector3.Right);
            // Native held Q is continuous. Releasing early must discard partial time.
            Reikaku(true);await Wait(12);Reikaku(false);await Wait(6);
            Need(j.WatchSightStage==1&&watchSightHeld==0&&j.Coins==coins,"interrupted aligned listen cannot grant credit");
            stage="actual held aligned Q";
            Reikaku(true);
            await Until(()=>j.WatchSightStage==2,120,"actual fully aligned Reikaku held");
            Reikaku(false);await Wait(8);
            Need(j.Coins==coins+20&&primary==(j.Cleared,j.StoryChapter,j.Kills,j.RealmVisitStep(1))&&
                watchSightLine is {Visible:true}&&watchSightSeal is {Visible:true},
                "one reward and joined visual memory, main state untouched");
            coins=j.Coins;Reikaku(true);await Wait(85);Reikaku(false);
            Need(j.Coins==coins&&j.WatchSightStage==2,"repeat Q cannot repay");
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(reload.Journey.WatchSightStage==2&&reload.Journey.Coins==coins,"actual archived sightline");
            // Rebuild via normal field composition; restored visuals remain from save.
            Build();await Wait(6);Approach(WatchPoint(WatchSightline.Landing),"visual-only restored memory revisit");
            await Wait(10);
            Need(watchSightLine is {Visible:true}&&watchSightSeal is {Visible:true},"restored memory remains after rebuild");
            GD.Print("WORLD-06 WATCH SIGHTLINE COMPLETE actual E acceptance, stair climb, wrong facing/off-axis/interrupt, aligned Q, one reward and durable art");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WATCH SIGHTLINE FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Walk(false);Reikaku(false);}
    }
}

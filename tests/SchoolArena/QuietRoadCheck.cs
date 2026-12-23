using Godot;
using System.IO;
namespace Adventure;

public partial class QuietRoadCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/quiet-road-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Quiet Road smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckQuietRoad();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckQuietRoad()
    {
        bool lure=OS.GetCmdlineUserArgs().Contains("--lure"),walking=false;
        string stage="start";
        bool reroute=OS.GetCmdlineUserArgs().Contains("--alternate-road");
        bool baseline=OS.GetCmdlineUserArgs().Contains("--alternate-road-baseline");
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        async Task Wait(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why)
        {for(int k=0;k<n&&!done();k++)await Wait(1);Need(done(),why);}
        void Turn(Vector3 to){var delta=Flat(to-body.Position);if(delta.LengthSquared()>.01f)yaw=Facing(delta);}
        void Approach(Vector3 point,string why)
        {
            Walk(false);if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+why+" "+point);
        }
        async Task WalkTo(Vector3 point,float tolerance=1.1f,int frames=700)
        {
            for(int k=0;k<frames&&Flat(point-body.Position).Length()>tolerance;k++)
            {Turn(point);Walk(true);await Wait(1);}
            Walk(false);await Wait(6);
            Need(Flat(point-body.Position).Length()<=tolerance+.55f,
                "actual ground walk to "+point+" reached "+body.Position);
        }
        void Click(string text)
        {
            Need(panel!=null,"actual menu "+text);
            var choices=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(text,StringComparison.Ordinal)).ToArray();
            Need(choices.Length==1,"actual single button "+text);
            choices[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        bool HasButton(string prefix)=>panel!=null&&panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(prefix,StringComparison.Ordinal));
        async Task WoundAndWithdraw(Foe f,QuietRoadRoute route)
        {
            // Navigation-only placement near the authored road patrol;
            // no health, foe transform, timer, target, or receipt is injected.
            Approach(f.A.Pos+Vector3.Back*5,"ordinary patrol approach for an accidental wound");
            await Wait(6);
            for(int n=0;n<90&&Flat(body.Position-f.A.Pos).Length()>2.5f;n++)
            {Turn(f.A.Pos);Walk(true);await Wait(1);}
            Walk(false);Turn(f.A.Pos);await Wait(2);
            int hp=f.Hp;
            Need(hp==f.Max&&f.Max>0&&!Friendly(f)&&ClearTownPath(body.Position,f.A.Pos),
                "actual live full-health hostile prior to accidental contact");
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            Need(pending!=null&&pending.Target==f&&!pending.Counter,"actual admitted LMB targets selected watcher");
            await Until(()=>f.Hp<hp,90,"actual accepted ordinary LMB wounds watcher");
            Need(f.Hp>0&&f.Hp<f.Max,"real wound without kill");
            int woundedHp=f.Hp;
            // Walk away from the real pursuit; never reset the living foe.
            for(int n=0;n<600&&(Engaged(f)||MovementCombat||!CanReadHere);n++)
            {
                var away=(Flat(body.Position-f.A.Pos)+Vector3.Back*7).Normalized();
                yaw=Facing(away);Walk(true);if(n%60==0)Tap(Key.Shift);await Wait(1);
            }
            Walk(false);await Wait(12);
            Need(!Engaged(f)&&CanReadHere&&f.Hp==woundedHp,"real retreat does not heal the wounded watcher");
            GD.Print($"QUIET ROAD ACTUAL WOUND road={route.WorldId} HP={hp}->{woundedHp}; ordinary disengagement");
        }
        async Task TalkNima()
        {
            var spot=Center(District.Haven);
            Approach(spot+Vector3.Forward*5.2f,"Moonwell approach");await Wait(10);
            for(int k=0;k<300&&NearFieldSite()!=2;k++)
            {Turn(keeper.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(NearFieldSite()==2&&QuietRoadQuiet&&body.IsOnFloor(),"actual grounded Nima conversation");
            Tap(Key.E);await Wait(4);
            Click(j.QuietRoadComplete?"Remember · The Quiet Road":"Optional journey · The Quiet Road");
            await Wait(4);
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.QuietRoadAvailable&&j.QuietRoad==QuietRoadStage.Offered,"actual pre-sidequest campaign");
            if(j.Realm!=2)
            {
                Approach(gatePos+Vector3.Back*5,"existing realm gate");await Wait(10);await WalkTo(gatePos);
                Tap(Key.E);await Wait(4);Click("Hueco Mundo");await Wait(10);Need(j.Realm==2,"actual realm travel");Close();
            }
            int coins=j.Coins;var primary=(j.Cleared,j.StoryChapter,j.Kills);
            stage="Nima chooses route";
            await TalkNima();Click(lure?"Diversion · Burst":"Silent passage · Suppress");await Wait(10);
            Need(j.QuietRoad==(lure?QuietRoadStage.Lure:QuietRoadStage.Stealth)&&j.Coins==coins&&
                QuietRoute.Valid&&townPin?.Point==QuietPoint(QuietRoute.Start),"native accepted choice and real route pin");
            var f=quietRoadPatrol??throw new InvalidOperationException("actual patrol absent");
            var route=QuietRoute;
            Need(f.WorldId==route.WorldId&&f.Home.IsEqualApprox(QuietPoint(route.Home))&&
                f.Hp==f.Max&&!Friendly(f),"actual fresh hostile ordinary road patrol");
            Foe? oldWatcher=null;int oldWatcherHp=0;
            if(reroute||baseline)
            {
                stage="wounded road cannot start after an ordinary retry";
                var alternate=foes.Single(x=>x.WorldId==(f.WorldId==1?2:1));
                Need(alternate.Hp==alternate.Max&&!Friendly(alternate)&&!HasFieldActivity,
                    "actual untouched alternate ordinary road");
                await WoundAndWithdraw(f,route);
                oldWatcher=f;oldWatcherHp=f.Hp;
                // A normal re-selection still means retry the same patrol.
                await TalkNima();Click(lure?"Diversion · Burst":"Silent passage · Suppress");await Wait(6);
                Need(quietRoadPatrol==f&&f.Hp==oldWatcherHp&&alternate.Hp==alternate.Max&&
                    quietRoadRun==null&&townPin?.Point==QuietPoint(route.Start)&&j.Coins==coins&&
                    primary==(j.Cleared,j.StoryChapter,j.Kills),"normal retry preserves wounded road and no reward");
                Approach(QuietPoint(route.Start-route.Outward*4),"wounded road start approach");await Wait(8);
                await WalkTo(QuietPoint(route.Start),.45f);
                Need(!QuietRoadPrompt().StartsWith("E Begin")&&f.Hp==oldWatcherHp,"wounded road cannot earn nonlethal proof");
                Tap(Key.E);await Wait(4);
                Need(quietRoadRun==null&&j.QuietRoadAccepted&&j.Coins==coins,"actual E refuses wounded patrol");
                await TalkNima();
                if(baseline)
                {
                    Need(!HasButton("Keep your choice · Use the other"),"baseline has no alternate despite living untouched road");
                    GD.Print("QUIET ROAD BASELINE RETRY BLOCKED real wounded watcher, untouched alternative, no alternate action");
                    GetTree().Quit();return;
                }
                stage="explicit other road at Nima";
                Need(HasButton("Keep your choice · Use the other"),"actual Nima alternative");
                Click("Keep your choice · Use the other");await Wait(8);
                f=quietRoadPatrol??throw new InvalidOperationException("alternate road absent");route=QuietRoute;
                Need(f==alternate&&f.Hp==f.Max&&!Friendly(f)&&quietRoadRun==null&&
                    oldWatcher.Hp==oldWatcherHp&&townPin?.Point==QuietPoint(route.Start)&&
                    j.QuietRoad==(lure?QuietRoadStage.Lure:QuietRoadStage.Stealth)&&
                    primary==(j.Cleared,j.StoryChapter,j.Kills)&&j.Coins==coins,
                    "actual alternate choice retains mode and no heal/kill/reward");
                GD.Print($"QUIET ROAD SWITCHED road={oldWatcher.WorldId}->{f.WorldId}, old HP={oldWatcherHp}, fresh HP={f.Hp}");
            }
            stage="starting ring";
            Approach(QuietPoint(route.Start-route.Outward*4),"road approach, before start");await Wait(10);
            await WalkTo(QuietPoint(route.Start),.45f);
            Need(QuietRoadPrompt().StartsWith("E Begin")&&body.IsOnFloor()&&!Engaged(f),"actual start ring");
            Tap(Key.E);await Wait(4);
            Need(quietRoadRun!=null&&!quietRoadRun.Started&&reiatsu.Hidden<=0,"actual E begins waiting passage");
            // A normal unsuppressed walk past the starting ring cannot
            // manufacture the proof; restart at the actual ring.
            await WalkTo(QuietPoint(route.Start-route.Outward*3.6f),.4f);
            Need(quietRoadRun==null&&j.QuietRoadAccepted&&j.Coins==coins,"unsuppressed departure has no credit");
            await WalkTo(QuietPoint(route.Start),.45f);Tap(Key.E);await Wait(4);
            Need(quietRoadRun!=null,"native retry");
            int patrolHp=f.Hp;float startHp=life;
            stage="actual suppression";
            Tap(Key.R);
            await Until(()=>quietRoadRun is {Started:true}&&reiatsu.Hidden>0,20,"actual R starts hidden passage");
            Need(Mathf.Abs(DetectionRadius(f)-2.5f)<.01f&&!Engaged(f),"actual reduced live patrol detection, no synthetic stealth");
            if(!lure)
            {
                stage="actual silent crossing";
                bool witness=false;
                for(int k=0;k<480&&!j.QuietRoadProven;k++)
                {
                    Need(quietRoadRun!=null,"live silent route failed: "+hud.Message);
                    if(quietRoadRun!.Witnessed)
                    {
                        witness=true;
                        Need(f.Hp==patrolHp&&!Engaged(f)&&reiatsu.Hidden>0,"actual live undetected witness");
                    }
                    Turn(QuietPoint(route.Exit));Walk(true);await Wait(1);
                }
                Walk(false);Need(witness&&j.QuietRoad==QuietRoadStage.StealthProof&&
                    life>=startHp-.05f&&f.Hp==patrolHp&&route.NearExit(QuietValue(body.Position)),
                    "actual undetected full traversal 32m; no patrol wound, no player hit");
            }
            else
            {
                stage="actual burst approach";
                var target=QuietPoint(route.Home-route.Outward*1.5f+System.Numerics.Vector3.UnitZ*4.5f);
                for(int k=0;k<240&&Flat(body.Position-f.A.Pos).Length()>5.55f;k++)
                {
                    Need(quietRoadRun!=null&&reiatsu.Hidden>0&&!Engaged(f),"native concealed burst approach");
                    Turn(target);Walk(true);await Wait(1);
                }
                Walk(false);await Wait(3);
                Need(quietRoadRun is {Started:true,Burst:false}&&
                    Flat(body.Position-f.A.Pos).Length()<=6&&ClearTownPath(body.Position,f.A.Pos)&&
                    route.Projection(QuietValue(body.Position))<route.Projection(QuietValue(f.A.Pos))-.4f,
                    "actual visible inner-side burst range");
                var burstAt=f.A.Pos;
                Tap(Key.R);await Wait(2);
                Need(quietRoadRun is {Burst:true}&&reiatsu.Loud>0&&f.Stun>0&&f.Hp==patrolHp,
                    "actual R burst reached and staggered the real patrol without damage");
                stage="actual retreat and pursuit";
                await WalkTo(QuietPoint(route.Lure),.7f,180);
                await Until(()=>j.QuietRoadProven,130,"actual live patrol follows away; "+hud.Message);
                Need(j.QuietRoad==QuietRoadStage.LureProof&&f.Hp==patrolHp&&life>=startHp-.05f&&
                    route.NearLure(QuietValue(body.Position))&&route.Projection(QuietValue(f.A.Pos))<=-5.5f&&
                    route.Projection(QuietValue(burstAt))-route.Projection(QuietValue(f.A.Pos))>=5,
                    "actual undamaged pursuit displaced past witness, no kill");
                GD.Print("QUIET ROAD ACTUAL LURE burst="+burstAt+" patrol="+f.A.Pos+" player="+body.Position);
            }
            Need(primary==(j.Cleared,j.StoryChapter,j.Kills)&&j.Coins==coins,"proof is not a hunt or premature reward");
            if(oldWatcher!=null)Need(oldWatcher.Hp==oldWatcherHp&&f.Hp==patrolHp,
                "original wounded watcher and new live watcher unchanged by actual passage");
            // Leave the genuine patrol before staging the long road return.
            stage="withdraw without killing";
            for(int k=0;k<600&&(Engaged(f)||MovementCombat||!CanReadHere);k++)
            {
                var outwards=(Flat(body.Position-f.A.Pos)+Vector3.Back*7f).Normalized();
                yaw=Facing(outwards);Walk(true);
                if(k%60==0)Tap(Key.Shift);
                await Wait(1);
            }
            Walk(false);await Wait(10);
            Need(f.Hp==patrolHp&&!Engaged(f)&&CanReadHere,"actual unharmed disengagement");
            stage="Nima claim";
            await TalkNima();Click("Bring the echo");await Wait(8);
            Need(j.QuietRoad==(lure?QuietRoadStage.LureComplete:QuietRoadStage.StealthComplete)&&
                j.Coins==coins+30&&primary==(j.Cleared,j.StoryChapter,j.Kills)&&quietRoadEcho is {Visible:true},
                "actual one-time reward and distinct persistent echo");
            if(oldWatcher!=null)Need(oldWatcher.Hp==oldWatcherHp&&f.Hp==patrolHp,
                "neither actual watcher was healed or killed by alternate route claim");
            Click("Return to field");await Wait(4);
            var tag=quietRoadEcho!.GetNode<Label3D>("EchoTag");
            Need(tag.Text==(lure?"◆ A borrowed voice":"◆ A silent passage"),"actual branch-specific world memory");
            int after=j.Coins;
            await TalkNima();Click("Return to field");await Wait(4);Need(j.Coins==after,"repeat visit has no reward");
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(reload.Journey.QuietRoad==j.QuietRoad&&reload.Journey.Coins==after,"actual saved choice and reward");
            GD.Print($"WORLD-08 QUIET ROAD COMPLETE {(lure?"DIVERSION":"STEALTH")} live patrol={f.WorldId} no wound/kill, actual R and travel, reward once");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("QUIET ROAD FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Walk(false);KeyState(Key.Shift,false);}
    }
}

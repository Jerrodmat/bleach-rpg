using Godot;
using System.IO;
namespace Adventure;

public partial class SkylineRelayCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/skyline-relay-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Skyline relay profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckSkylineRelay();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSkylineRelay()
    {
        string stage="start";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Turn(Vector3 p){var dir=Flat(p-body.Position);if(dir.LengthSquared()>.006f)yaw=Facing(dir);}
        async Task Wait(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why)
        {for(int k=0;k<n&&!done();k++)await Wait(1);Need(done(),why+" at "+body.Position);}
        void StagePosition(Vector3 p,string why)
        {
            KeyState(Key.W,false);KeyState(Key.Space,false);KeyState(Key.Ctrl,false);
            if(focus!=null)ToggleFocus();
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION/NEGATIVE-STAGING ONLY "+why+" "+p);
        }
        async Task WalkTo(Vector3 p,float close=.8f)
        {
            for(int k=0;k<550&&Flat(p-body.Position).Length()>close;k++)
            {Turn(p);KeyState(Key.W,true);await Wait(1);}
            KeyState(Key.W,false);await Wait(10);
            Need(Flat(p-body.Position).Length()<close+.55f&&body.IsOnFloor(),"real W to grounded "+p);
        }
        void Click(string prefix)
        {
            Need(panel!=null,"actual menu for "+prefix);
            var buttons=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            Need(buttons.Length==1,"actual unique menu option "+prefix);
            buttons[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        void RelayFeed(bool restored)
        {
            var pivot=world.FindChild("Relay array",true,false) as Node3D;
            Need(pivot!=null,"actual streamed existing relay rotor");
            var feed=pivot!.GetNodeOrNull<MeshInstance3D>("HillRelaySignalFeed");
            if(!HillRelayDishArt.Enabled){Need(feed==null&&pivot.GetChildCount()==5,"actual legacy rotor remains on old arm");return;}
            Need(feed!=null&&pivot.GetChildCount()==2&&feed.MaterialOverride is StandardMaterial3D m&&
                m.EmissionEnabled==restored&&m.AlbedoColor.IsEqualApprox(restored?HillRelayDishArt.Restored:HillRelayDishArt.Dormant),
                "actual rotor feed display follows existing earned flight authority");
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.SkylineRelay==SkylineRelayStage.New&&j.SkylineRelayAvailable,
                "actual old earned campaign, no relay progress");
            if(j.Realm!=0)
            {
                StagePosition(gatePos+Vector3.Back*5,"existing realm gate");await Wait(12);await WalkTo(gatePos);
                Tap(Key.E);await Wait(5);Click("Human World");await Wait(12);
                Need(j.Realm==0,"actual gated return to Karakura");Close();
            }
            var primary=(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.Level);
            stage="actual Daichi offer";
            StagePosition(Center(District.Station)+Vector3.Back*9,"local station sidewalk, not launch");
            await Wait(20);
            await WalkTo(Center(District.Station)+Vector3.Back*1.8f);
            Need(NearFieldSite()==0&&SkylineQuiet,"actual ground Daichi conversation");
            RelayFeed(false);
            Tap(Key.E);await Wait(5);Click("Optional flight · Skyline relay");await Wait(5);
            Click("Accept flight · Mark launch ring");
            Need(townPin?.Point==SkylineGround,"actual accepted world map pin");
            await Wait(8);
            Need(j.SkylineRelay==SkylineRelayStage.Accepted&&
                skylineLaunch!.Visible&&skylineDeck!.Visible&&!skylineBeacon!.Visible,"actual optional accepted and ground/deck markers");
            RelayFeed(false);
            var accepted=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(accepted.Journey.SkylineRelay==SkylineRelayStage.Accepted,"actual accepted state saved");

            stage="native roof geometry and false claim";
            using(var ray=PhysicsRayQueryParameters3D.Create(SkylineDeck+Vector3.Up*3,SkylineDeck-Vector3.Up*1.2f,1,[body.GetRid()]))
            using(var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray))
            {
                Need(hit.Count>0&&hit["collider"].AsGodotObject() is StaticBody3D&&
                    Mathf.Abs(hit["position"].AsVector3().Y-SkylineDeck.Y)<.035f,
                    "actual existing 35.845m authored service roof collision");
                GD.Print("SKYLINE ACTUAL EXISTING COLLIDER "+hit["position"].AsVector3());
            }
            // Deliberate negative test only. A real landing without the
            // continuous flight from the ring cannot earn a reward.
            StagePosition(SkylineDeck+Vector3.Up*.3f,"negative roof staging without flight");await Wait(30);
            Need(SkylineOnDeck&&skylineFlight.Phase==SkylineFlightPhase.Ground&&!SkylineReady,
                "grounded direct roof placement cannot create flight proof");
            int negative=j.MovementScore;
            Tap(Key.E);await Wait(5);
            Need(j.SkylineRelay==SkylineRelayStage.Accepted&&j.MovementScore==negative&&!skylineBeacon!.Visible,
                "actual E rejects direct roof placement");
            RelayFeed(false);
            if(panel!=null)Close();

            stage="actual ground launch and flight ascent";
            StagePosition(SkylineGround+Vector3.Back*3.4f,"return to streets after negative check");await Wait(20);
            await WalkTo(SkylineGround,.7f);
            Need(SkylineFlightRun.NearGround(SkylineValue(body.Position))&&!Flying&&SkylineQuiet,
                "real walk into ground takeoff ring");
            Tap(Key.F);await Until(()=>Flying,30,"actual F flight accepted");
            KeyState(Key.Space,true);
            await Until(()=>body.Position.Y>=SkylineDeck.Y+4.5f,850,"actual Space flight above upper roof");
            KeyState(Key.Space,false);await Wait(12);
            Need(Flying&&!body.IsOnFloor()&&skylineFlight.Phase==SkylineFlightPhase.Climbing&&
                Flat(body.Position-SkylineGround).Length()<2.3f,"real vertical rise beside the tower, not through the deck");
            GD.Print($"SKYLINE ACTUAL F+SPACE altitude={body.Position.Y:F2}");
            stage="actual horizontal approach and hover rejection";
            for(int tries=0;tries<5&&Flat(body.Position-SkylineDeck).Length()>.95f;tries++)
            {
                for(int k=0;k<450&&Flat(body.Position-SkylineDeck).Length()>.6f;k++)
                {Turn(SkylineDeck);KeyState(Key.W,true);await Wait(1);}
                KeyState(Key.W,false);await Wait(14);
            }
            Need(Flat(body.Position-SkylineDeck).Length()<1.2f&&Flying&&
                skylineFlight.Phase==SkylineFlightPhase.AboveDeck&&!SkylineReady,
                "actual W alignment above roof, not landed");
            Tap(Key.E);await Wait(4);
            Need(j.SkylineRelay==SkylineRelayStage.Accepted&&!SkylineReady&&!skylineBeacon!.Visible,
                "actual E while hovering cannot claim");
            RelayFeed(false);
            if(panel!=null)Close();
            stage="actual Ctrl precision landing";
            KeyState(Key.Ctrl,true);
            await Until(()=>body.IsOnFloor()&&!Flying,400,"actual Ctrl landing through native body collider");
            KeyState(Key.Ctrl,false);await Wait(8);
            Need(SkylineReady&&SkylineOnDeck&&Mathf.Abs(body.Position.Y-SkylineDeck.Y)<.15f&&
                skylineFlight.Phase==SkylineFlightPhase.Landed&&
                SkylineRelayPrompt().Contains("Restore skyline relay"),"actual grounded landed proof and E cue");
            GD.Print($"SKYLINE ACTUAL CTRL LAND {body.Position} floor={body.IsOnFloor()}");
            stage="actual E reward and persistence";
            int before=j.MovementScore;
            Tap(Key.E);await Wait(6);
            Need(j.SkylineRelay==SkylineRelayStage.Complete&&j.MovementScore==Math.Min(450,before+20)&&
                skylineBeacon!.Visible&&!skylineLaunch!.Visible&&primary==(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.Level),
                "actual one-time movement reward, permanent lamp, no main or combat rewards");
            RelayFeed(true);
            int rewarded=j.MovementScore;
            Tap(Key.E);await Wait(6);
            Need(j.MovementScore==rewarded&&j.SkylineRelay==SkylineRelayStage.Complete,"real repeat E cannot farm reward");
            var reloaded=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(reloaded.Journey.SkylineRelay==SkylineRelayStage.Complete&&reloaded.Journey.MovementScore==rewarded,
                "actual private save round trip");
            EnterJourney(reloaded.Path,reloaded.Journey,reloaded.Wardrobe);await Wait(15);
            Need(skylineBeacon!.Visible&&skylineDeck!.Visible&&!skylineLaunch!.Visible&&
                j.SkylineRelay==SkylineRelayStage.Complete,"actual rebuilt world retains restored lamp");
            // Navigation-only streamed geometry after actual private save reload,
            // not credit for a flight or an additional reward.
            world.Stream(SkylineDeck,Vector3.Zero);RelayFeed(true);
            GD.Print($"WORLD10 SKYLINE COMPLETE ground={SkylineGround} roof={SkylineDeck} movement={before}->{rewarded}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("SKYLINE FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{KeyState(Key.W,false);KeyState(Key.Space,false);KeyState(Key.Ctrl,false);}
    }
}

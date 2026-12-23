using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RoofWayfindingCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/roof-wayfinding-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated roof-wayfinding-test profile.");
            GetTree().Quit(1);
            SetPhysicsProcess(false);
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckRoofWayfinding).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckRoofWayfinding()
    {
        static void Check(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task PhysicsFrames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{
            Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        async Task Press(Key key)
        {
            KeyState(key,true);await Frames(1);KeyState(key,false);await Frames(2);
        }
        Button FindButton(string text)=>panel!.FindChildren("*","Button",true,false)
            .OfType<Button>().FirstOrDefault(b=>!b.IsQueuedForDeletion()&&b.IsVisibleInTree()&&!b.Disabled&&
                b.Text.Contains(text,StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Missing visible button "+text);
        async Task Click(string text)
        {
            FindButton(text).EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task PickMap(string text)
        {
            await Press(Key.Z);
            Check(panel?.Name=="KarakuraMap","Z did not open real map");
            await Click(text);
            Check(panel==null&&townPin!=null,"Map button did not select pin");
        }
        async Task Place(Vector3 p)
        {
            world.Stream(p,Vector3.Zero);
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await PhysicsFrames();
            CheckTownPin();UpdateHud();
        }
        void Verify(Vector3 final,Vector3 aim,string hint)
        {
            Check(townPin is {} pin && pin.Point.IsEqualApprox(final),"Final quest pin was overwritten");
            var step=MapApproach(townPin!.Value);
            Check(step.Point.IsEqualApprox(aim)&&step.Hint==hint,"Wrong actual approach point");
            UpdateHud();
            Check(hud.QuestTitle=="Map pin"&&hud.Bearing==BearingTo(aim)&&
                (hint.Length==0 || hud.Objective.Contains(hint)), "Actual HUD did not use current approach");
            if(hint.Length>0)Check(!hud.Objective.Contains("Space   ·   Ascend"),
                "Stair route advertised unrelated flight control");
            Check(IsInstanceValid(storyMarker)&&storyMarker!.Visible &&
                Flat(storyMarker.Position-aim).Length()<.01f,
                "World diamond did not use same approach");
        }
        async Task SensePin(Vector3 aim)
        {
            KeyState(Key.Q,true);await Frames();Sense();
            var v=Flat(aim-body.Position).Rotated(Vector3.Up,-yaw);
            Check(hud.Sensing&&hud.Signals.Any(s=>s.Strong&&s.Tint.IsEqualApprox(new Color("96ffac"))&&
                s.Offset.IsEqualApprox(new Vector2(v.X,v.Z))),"Actual held Q signal disagrees with approach");
            KeyState(Key.Q,false);await Frames();Sense();
        }
        Vector3 Surface(Vector3 p)
        {
            using var ray=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*20,
                new Vector3(p.X,-3,p.Z),1,[body.GetRid()]);
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            Check(hit.Count>0,"Existing school floor/stair contact missing at "+p);
            return hit["position"].AsVector3();
        }

        try
        {
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://roof-wayfinding-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":1,"WindChime":1,"Cleared":2}""");
            var next=Journey.Load(seed);
            Check(next.Route==2&&next.Awakened&&!next.OpeningActive&&next.ChimeStep==1&&
                next.CanTravel(2)&&next.StoryChapter==1,"Invalid isolated route profile");
            var look=Wardrobe.Starter(2);look.Name="Roof guide QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);
            await Frames(4);
            Check(panel==null,"Unexpected opening modal");
            Vector3 foot=new(-180.8f,0,-135.7f),landing=new(-180.8f,13,-156.75f);
            await PickMap("School roof");
            Verify(SchoolChime,foot,"Go to the west stair entrance");
            await SensePin(foot);

            // Actual F control bypasses the grounded approach. Stop flight
            // and the same unchanged pin again guides toward the safe stairs.
            await Press(Key.F);Check(Flying,"Existing flight toggle did not start");
            Verify(SchoolChime,SchoolChime,"");
            await SensePin(SchoolChime);
            await Press(Key.F);Check(!Flying,"Flight toggle did not stop");
            Verify(SchoolChime,foot,"Go to the west stair entrance");

            // Under the roof and under the upper stair, the guide must not
            // assume the player is standing on that elevated surface.
            await Place(new(-179.9f,0,-150));
            Verify(SchoolChime,foot,"Go to the west stair entrance");
            await Place(new(-185f,0,-135.7f));
            Verify(SchoolChime,foot,"Go to the west stair entrance");
            await Place(foot);
            Verify(SchoolChime,landing,"Climb the west stairs");
            await SensePin(landing);
            for(int i=0;i<3;i++)
            {
                float z=-141-i*5;
                var hit=Surface(new Vector3(-180.8f,0,z));
                Check(Mathf.Abs(hit.Y-13*(-137-z)/19)<.06f,"Actual stair slope differs from guide");
                await Place(hit);
                Verify(SchoolChime,landing,"Climb the west stairs");
            }
            var top=Surface(new Vector3(landing.X,0,landing.Z)); // physical landing, not fabricated height
            Check(Mathf.Abs(top.Y-13)<.04f,"Actual landing lost");
            await Place(top);
            Verify(SchoolChime,SchoolChime,"");
            await Place(SchoolChime);
            Check(townPin==null&&j.ChimeStep==1,"Arrival did not clear final pin or silently advanced quest");

            // Second independently-authored roof quest enters via its actual J
            // journal, not the map button or a direct test-write to townPin.
            await Place(new(-175,0,-137));
            await Press(Key.J);Check(panel?.Name=="JourneyOverview","J did not open actual Journey");
            await Click("A crooked north");await Click("Pin School roof");
            Verify(EchoSite,foot,"Go to the west stair entrance");
            await Press(Key.Z);await Click("Clear pin");
            Check(townPin==null,"Clear pin action changed");
            await Press(Key.Z);Check(panel==null,"Map close changed");

            // Other realms retain exact direct objective markers. Travel
            // changes the actual active realm and rebuilds normal world state.
            Check(j.Travel(1).Length>0&&j.Realm==1,"Soul Society route gate");
            Build();await Frames(4);await PickMap("Sōkyoku approach");
            var hill=RealmVisits.For(1)[1].Point;
            Verify(hill,hill,"");
            Check(j.Travel(2).Length>0&&j.Realm==2,"Hueco route gate");
            Build();await Frames(4);await PickMap("Leviathan Ribs");
            var ribs=RealmVisits.For(2)[1].Point;
            Verify(ribs,ribs,"");
            Check(j.ChimeStep==1&&j.EchoProgress==0,"Wayfinding wrote quest progress");
            GD.Print("ROOF WAYFINDING COMPLETE Z=school stairs/landing/target Q=matching F=direct J=echo direct realms=2 quest progress unchanged");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{KeyState(Key.Q,false);audio.Free();}
    }
}

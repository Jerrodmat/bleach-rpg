using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class PitchFieldCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pitch-field-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated pitch-field-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckPitchField();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckPitchField()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        bool Has(string value)=>panel!=null&&panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&b.Text==value);
        async Task Click(string value)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&n.Text==value);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void HideAll()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
        }
        async Task GroundAt(Vector3 point)
        {
            Close();ResetFlow();ResetReiatsu();time+=4;guard=false;recovery=dodge=dash=ward=0;focus=null;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<15;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying&&body.Position.DistanceTo(point)<.7f,"Actual native ground at "+point+" got "+body.Position);
            TickPitchRally();UpdateHud();
        }
        async Task WalkTo(Vector3 point)
        {
            var before=body.Position;
            for(int i=0;i<180&&Flat(body.Position-point).Length()>.10f;i++)
            {
                await Frames(1);
                var prior=body.Position;var d=Flat(point-prior);
                body.Velocity=d.Normalized()*Mathf.Min(5,d.Length()*9)+Vector3.Down*4;body.MoveAndSlide();
                Need(body.IsOnFloor()&&body.Position.DistanceTo(prior)<.3f,"Actual grounded swept seat step");
                time+=1f/60;TickPitchRally();
            }
            body.Velocity=Vector3.Zero;UpdateHud();
            Need(Flat(body.Position-point).Length()<.15f&&body.Position.DistanceTo(before)>.35f,"Actual physical lateral move "+before+" -> "+body.Position+" target "+point);
        }
        async Task OpenBench()
        {
            Need(NearPitchBench()&&Prompt().StartsWith("E Inspect the glove"),"Actual glove interaction "+Prompt());
            await Press(Key.E);
        }
        async Task BeginPhysical()
        {
            await OpenBench();Need(Has("Call her from the stands")&&Has("Try the cheer on the field"),"Original accessible menu and optional field choice both present");
            await Click("Try the cheer on the field");
            Need(PitchFieldActive&&panel==null&&pitchField!.GetChildCount()==3,"Actual explicit optional three-ground-seat interaction");
            foreach(var seat in Enum.GetValues<PitchSeat>())
            {
                var mark=pitchField.GetNode<Node3D>("PitchSeat"+seat);
                Need(mark.Position==PitchFieldPoint(seat)&&mark.GetChildren().OfType<MeshInstance3D>().Count()==4&&
                    mark.GetChildren().OfType<Label3D>().Single().Text==seat.ToString().ToUpperInvariant()&&
                    !mark.GetChildren().Any(n=>n is CollisionObject3D),"Actual optional original seat stripe art, no new collisions "+seat);
                using var ray=PhysicsRayQueryParameters3D.Create(mark.Position+Vector3.Up*2,mark.Position-Vector3.Up,1,[body.GetRid()]);
                using var floor=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                Need(floor.Count>0&&Mathf.Abs(floor["position"].AsVector3().Y)<.2f,"Actual native field floor under seat "+seat);
            }
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://pitch-field-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var next=Journey.Load(file);Need(next.Awakened&&next.AtPitchRally&&next.TownVisits==0&&!next.SevenLit,"Legal existing stamp journey beginning");
            var look=Wardrobe.Starter(1);look.Name="Pitch field QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated actual character slot");
            EnterJourney(slot,next,look);await Frames();HideAll();
            int initialCoins=j.Coins;
            var benchApproach=PitchBench.Point+Vector3.Back*2.7f;
            await GroundAt(benchApproach);await OpenBench();
            Need(!Has("Try the cheer on the field")&&!Has("Call her from the stands"),"No physical or menu answer before all three real stamps");
            Close();
            for(int i=0;i<3;i++)
            {
                await GroundAt(StampSites[i].Point);Need(NearbyStamp()==i&&Prompt()=="E "+StampActions[i],"Actual authored stamp "+i+" prompt "+Prompt());
                await Press(Key.E);Need(Has(StampActions[i]),"Actual stamp interaction "+i);
                await Click(StampActions[i]);
                Need(j.VisitedTownSite(i)&&j.TownVisits==i+1&&!j.SevenLit,"Actual original one-time stamped site "+i);
            }
            Need(j.CanCallFromStands&&j.Coins==initialCoins+10,"Actual three stamps pay exact original reward");
            int xp=j.Xp,coins=j.Coins;var story=(j.StoryChapter,j.Cleared,j.Kills);
            byte[] archive=File.ReadAllBytes(slot);
            var preAnswer=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            var legacyLook=Wardrobe.Starter(1);legacyLook.Name="Menu solver QA";
            string menuSlot=characters.Create(preAnswer,legacyLook)??throw new InvalidOperationException("Isolated legacy path slot");
            await GroundAt(benchApproach);Need(park!=null&&park.Unlit.Visible&&!park.Number.Visible,"Actual park unlit number before answer");
            await BeginPhysical();Need(PitchFieldSeat()==null,"Actual initial field position not a seat");
            // Real Q still opens the authored existing line/seat clue, never an automatic answer.
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=true});await Frames(1);TickPitchRally();
            Need(park!.Sight.Visible&&!j.SevenLit&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual Q physical sightline, no automatic progress");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=false});await Frames();TickPitchRally();
            await WalkTo(PitchFieldPoint(PitchSeat.Left));
            Need(PitchFieldSeat()==PitchSeat.Left&&Prompt()=="E Call from the left seat","Actual left physically selected");
            await Press(Key.E);Need(PitchFieldActive&&!j.SevenLit&&hud.Message==OneMorePitch.Hint(PitchSeat.Left)&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual wrong left E rejected without payout/save");
            await WalkTo(PitchFieldPoint(PitchSeat.Right));
            Need(PitchFieldSeat()==PitchSeat.Right&&Prompt()=="E Call from the right seat","Actual right physically selected");
            await Press(Key.E);Need(PitchFieldActive&&!j.SevenLit&&hud.Message==OneMorePitch.Hint(PitchSeat.Right)&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual wrong right E rejected without payout/save");
            await WalkTo(benchApproach);Need(PitchFieldSeat()==null,"Actual off-seat position");
            await Press(Key.E);Need(!PitchFieldActive&&Has("Call her from the stands")&&Has("Try the cheer on the field")&&!j.SevenLit,"Actual off-seat E returns to original menu, no forced new interaction");
            await Click("Try the cheer on the field");
            await WalkTo(PitchFieldPoint(PitchSeat.Middle));
            Need(PitchFieldSeat()==PitchSeat.Middle&&Prompt()=="E Call from the middle seat"&&!j.SevenLit&&archive.SequenceEqual(File.ReadAllBytes(slot)),"Actual physical middle arrival is not proof until E");
            await Press(Key.E);TickPitchRally();
            Need(j.SevenLit&&!PitchFieldActive&&park!.Number.Visible&&!park.Unlit.Visible&&cheerEnds>time&&
                j.Xp==xp&&j.Coins==coins&&story==(j.StoryChapter,j.Cleared,j.Kills)&&j.LocalPassage==Passage.Ballpark,
                "Actual middle E lights existing Seven, same free passage and no extra reward or progression");
            time+=1.7f;Need(TickPitchFamily(.05f)&&gathering=="Pitch"&&friends.All(a=>a.Root.Visible),"Actual original family cheer scene runs from physical proof");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.SevenLit&&saved.TownVisits==3&&saved.Xp==xp&&saved.Coins==coins&&saved.LocalPassage==Passage.Ballpark,
                "Actual physical answer persisted original earned number and passage");
            await OpenBench();Need(!Has("Try the cheer on the field")&&!Has("Call her from the stands")&&Has("Remember the wave"),"Actual completed answer cannot repeat; original replay remains");
            Close();
            GD.Print("PITCH FIELD actual three native stamp collections, 3 foot-collision marks, Q sightline, physical left/right wrong, physical middle E, original family/number/free passage and unchanged XP/coins");
            // Enter a real isolated copy of the earned pre-answer journey to
            // prove the accessible legacy menu solver was not replaced.
            EnterJourney(menuSlot,preAnswer,legacyLook);await Frames();HideAll();
            await GroundAt(benchApproach);await OpenBench();await Click("Call her from the stands");
            await Click("Left seat   ·   "+OneMorePitch.Stripes(PitchSeat.Left));
            Need(!j.SevenLit&&Has("Middle seat   ·   "+OneMorePitch.Stripes(PitchSeat.Middle)),"Actual original menu wrong seat retry unchanged");
            await Click("Middle seat   ·   "+OneMorePitch.Stripes(PitchSeat.Middle));TickPitchRally();
            var old=ExistingCharacters().Single(s=>s.Path==menuSlot).Journey;
            Need(j.SevenLit&&old.SevenLit&&old.LocalPassage==Passage.Ballpark&&j.Xp==xp&&j.Coins==coins&&
                old.Xp==xp&&old.Coins==coins&&!PitchFieldActive,"Actual original menu answer still pays same exact saved outcome");
            GD.Print("PITCH FIELD PASS actual optional physical and original menu routes, no alternate rewards/save schema");
            if(IsInstanceValid(pitchMoment))pitchMoment!.QueueFree();
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

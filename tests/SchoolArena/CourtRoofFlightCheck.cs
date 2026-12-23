using Godot;
using System.IO;
namespace Adventure;
public partial class CourtRoofFlightCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/court-roof-flight-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Court of Souls flight/visit QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCourtRoofFlight();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}
public partial class Expedition
{
    protected async Task CheckCourtRoofFlight()
    {
        const float dt=1f/60f;
        static void Need(bool ok,string detail){if(!ok)throw new InvalidOperationException("Court roof flight: "+detail);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        async Task Click(string text)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&b.Text==text);
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var next=new Journey();next.Choose(1);
            for(int i=0;i<3;i++){next.RecordUse((Discipline)i,true);next.Defeat();}
            next.Investigate();for(int i=0;i<next.Goal;i++)next.Defeat();next.Defeat(true);next.Travel(1);next.Investigate();
            Need(next.Realm==1&&next.TrailAvailable&&!next.NeedsClue&&next.RealmVisitStep(1)==0&&next.Awakened,
                "actual existing Seireitei frontier");
            var look=Wardrobe.Starter(1);look.Name="Court roof flight QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames(6);Close();
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
            var roof=CourtTiledRoofArtCheck.Roofs().Where(r=>r.Top).MaxBy(r=>r.At.Origin.Y);
            Need((world.GetNode<StaticBody3D>("Architecture").GetChildren().OfType<MultiMeshInstance3D>()
                .Count(m=>m.Name.ToString().StartsWith("CourtTiledRoofBatch",StringComparison.Ordinal))==7)==CourtTiledRoofArt.Enabled,
                "optional replacement literal mode in actual game world");
            ResetFlow();ResetTraversal();ResetReiatsu();time+=10;guard=false;recovery=dodge=dash=ward=0;focus=null;energy=100;
            var start=roof.At*new Vector3(0,roof.Rise+5,roof.D*.36f);
            body.Position=start;body.ResetPhysicsInterpolation();world.Stream(start,Vector3.Zero);await Frames(2);
            body.Velocity=Vector3.Down*2;body.MoveAndSlide();
            Need(!body.IsOnFloor(),"real airborne starting point");
            ToggleFlight();Need(Flying&&!traversal.TakingOff,"actual flight enabled while airborne");
            for(int f=0;f<360&&Flying;f++)
            {
                await Frames(1);time+=dt;bool airborne=!body.IsOnFloor();
                body.Velocity=Fly(Vector3.Zero,Vector3.Zero,dt,j.Mobility,false,false,true);
                body.MoveAndSlide();
                if(body.IsOnFloor())
                {
                    if(Flying&&(!traversal.TakingOff||airborne))TouchDown();
                    flow.Land();
                }
            }
            float expected=roof.At.Origin.Y+CourtTiledRoofArtCheck.Surface(roof.Rise,.36f);
            Need(!Flying&&body.IsOnFloor()&&Mathf.Abs(body.Position.Y-expected)<.24f&&start.Y-body.Position.Y>4&&
                Flat(body.Position-start).Length()<.7f,"actual flight descend, flare, swept contact and touchdown on existing roof");
            GD.Print($"COURT actual flight touchdown {body.Position} authored surface {expected:F3}");
            // Navigation-only placement back on the central road; then
            // physical continuous walking under the original arch and into
            // the first Division courtyard interaction.
            ResetFlow();ResetTraversal();ResetReiatsu();time+=10;
            var road=new Vector3(0,.08f,-19);
            body.Position=road;body.ResetPhysicsInterpolation();world.Stream(road,Vector3.Zero);
            for(int i=0;i<8;i++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
            Need(body.IsOnFloor()&&NearVisit()==-1,"actual road outside the letter interaction radius");
            foreach(var target in new[]{new Vector3(0,0,-33.5f),new Vector3(18.75f,0,-33.5f)})
                for(int i=0;i<420&&body.Position.DistanceTo(target)>.14f;i++)
                {
                    await Frames(1);var d=Flat(target-body.Position);
                    body.Velocity=d.Normalized()*Mathf.Min(5,d.Length()*12)+Vector3.Down*3;body.MoveAndSlide();
                    Need(body.IsOnFloor()&&j.RealmVisitStep(1)==0,"actual native walk along existing courtyard approach");
                }
            body.Velocity=Vector3.Zero;UpdateHud();
            Need(NearVisit()==0&&RealmVisitPrompt()=="E Inspect the dispatch box","actual initial letter prompt");
            var original=RealmVisits.For(1)[0];int coins=j.Coins,xp=j.Xp;
            await Press(Key.E);await Click(original.Action);
            Need(panel!=null&&j.RealmVisitStep(1)==1&&j.Coins==coins&&j.Xp==xp&&
                ExistingCharacters().Single(s=>s.Path==slot).Journey.RealmVisitStep(1)==1,"actual original letter step persists without new payout");
            await Click("Return");await Press(Key.E);
            Need(panel!=null&&!panel.FindChildren("*","Button",true,false).OfType<Button>()
                .Any(b=>b.IsVisibleInTree()&&b.Text==original.Action),"actual completed first letter step cannot repeat");
            await Click("Leave");
            GD.Print("COURT ROOF FLIGHT PASS: real Soul Reaper flight descent/landing at actual unchanged roof, continuous ground road to first Division courier visit, E/action persisting original story step exactly once.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

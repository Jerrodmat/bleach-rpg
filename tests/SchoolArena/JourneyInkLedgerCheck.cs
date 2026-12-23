using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class JourneyInkLedgerCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/journey-ledger-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated journey ledger test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckJourneyInkLedger();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckJourneyInkLedger()
    {
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=5)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames();
        }
        Godot.Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        string[] Labels()=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Where(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()).Select(l=>l.Text).ToArray();
        T Node<T>(string name)where T:Node=>
            panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing native node "+name);
        async Task Click(string text)
        {
            var b=Buttons().Single(x=>x.Text.Contains(text,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Width(int width,int height,int columns)
        {
            // The actual sheet receives a viewport-sized layout rectangle;
            // renderer/window resizing itself is tested on Windows separately.
            panel!.Size=new Vector2(width,height);await Frames(7);
            var grid=Node<GridContainer>("LedgerColumns");
            var scroll=Node<ScrollContainer>("LedgerScroll");
            Need(Mathf.Abs(panel.Size.X-width)<1&&grid.Columns==columns,"Actual responsive column breakpoint");
            Need(scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"No horizontal scrolling at tested width");
            var bounds=grid.GetGlobalRect();
            Need(bounds.Size.X<=scroll.Size.X+1&&bounds.Size.X>200,"Native grid stays within visible width");
            var children=grid.GetChildren().OfType<Control>().ToArray();
            foreach(var child in children)
            {
                var rect=child.GetGlobalRect();
                Need(rect.Size.X>100&&rect.Position.X>=bounds.Position.X-.5f&&rect.End.X<=bounds.End.X+1,
                    "No column/card horizontal overflow");
            }
            if(children.Length>1)
            {
                var a=children[0].GetGlobalRect();var b=children[1].GetGlobalRect();
                Need(columns==2?b.Position.X>a.Position.X&&Mathf.Abs(a.Position.Y-b.Position.Y)<1:
                    Mathf.Abs(a.Position.X-b.Position.X)<1&&b.Position.Y>=a.End.Y-1,
                    "Actual geometry is side-by-side or vertically stacked");
            }
            if(columns==1)Need(scroll.GetVScrollBar().MaxValue>scroll.GetVScrollBar().Page,
                "Narrow long sheet is vertically scrollable");
        }
        void VerifyBar(string name,int[] ids)
        {
            var grid=Node<GridContainer>(name);
            Need(grid.Columns==5&&grid.GetChildCount()==Journey.BarSize,"Actual compact full ten-key layout");
            for(int i=0;i<ids.Length;i++)
            {
                var tile=grid.GetChild<Control>(i);
                Need(tile.GetMeta("skill_id").AsInt32()==ids[i]&&tile.Size.X>=38&&tile.Size.Y>=40,
                    "Actual read-only hotbar tile key/size");
            }
        }
        Journey Seed(string file,string json)
        {
            string path=ProjectSettings.GlobalizePath("user://"+file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,json);
            return Journey.Load(path);
        }
        void Safe()
        {
            Close();focus=allyFocus=null;flow=new();guard=false;recovery=dodge=dash=0;time+=10;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            UpdateHud();
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var next=Seed("ledger-travel.json","""{"Route":4,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":3,"Realm":0,"Cleared":1,"Errands":[3,0,0]}""");
            Need(next.Route==4&&next.CanManageBattleSets,"Valid post-guardian character");
            var look=Wardrobe.Starter(4);look.Name="Journey ink QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            Need(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Folded Page"))&&
                j.ChooseDiscipline(Array.FindIndex(j.Disciplines,d=>d.Name=="Loose Thread"))&&j.StoreBattleSet(0),
                "Actual first legal recorded kit");
            var first=j.CurrentBattleSet();
            Need(j.Study(Array.FindIndex(j.Schools,s=>s.Name=="Flower Pins"))&&
                j.ChooseDiscipline(Array.FindIndex(j.Disciplines,d=>d.Name=="Three Leaves"))&&j.StoreBattleSet(1),
                "Actual second recorded kit");
            RefreshSkills();
            Need(hud.Tracked is {Target:StoryTarget.Gate}&&trackedMapGoal==gatePos&&townPin==null,
                "Real resolved story gate, no explicit pin");
            await Press(Key.J);Need(panel?.Name=="JourneyOverview","Native J shell");
            await Width(1440,900,2);VerifyBar("JourneyHotbar",j.EquippedSkills());
            Need(Labels().Any(l=>l.Contains("Story guardians   1/3"))&&
                Labels().Any(l=>l.Contains("Spirit Chronicle   ·   0/9"))&&
                Node<GridContainer>("RealmTrail").GetChildCount()==3,
                "Derived three-realm/Chronicle progress");
            Need(Node<Control>("ChronicleProgress").GetMeta("total").AsInt32()==9,"Actual segmented progress source");
            await Width(820,620,1);VerifyBar("JourneyHotbar",j.EquippedSkills());

            await Click("Map & current route");
            var marker=Node<Control>("TrackedObjectiveMapMarker");
            var expected=new Vector2(324+gatePos.X*1.32f,368+gatePos.Z*1.32f)
                .Clamp(new Vector2(41,120),new Vector2(711,556));
            Need(marker.GetMeta("world_goal").AsVector3().IsEqualApprox(gatePos)&&
                (marker.Position+Vector2.One*14).IsEqualApprox(expected)&&
                Node<Label>("TrackedObjectiveMapCaption").Text.Contains("Realm gate")&&townPin==null,
                "Actual current gate marker in map at correct authored projection");
            await Click("Nao  /  Crossing");
            Need(panel==null&&townPin?.Point==mentorPos,"Normal explicit waypoint action unchanged");
            await Press(Key.Z);
            Need(panel?.FindChild("TrackedObjectiveMapMarker",true,false)==null&&townPin?.Point==mentorPos,
                "Explicit green pin retains precedence without duplicate gold marker");
            await Click("Clear pin");
            Need(townPin==null&&Node<Control>("TrackedObjectiveMapMarker").GetMeta("world_goal").AsVector3()
                .IsEqualApprox(gatePos),"Clear pin immediately restores actual story objective marker");

            Need(panel?.Name=="KarakuraMap","Replacement map kept toggle name");
            await Press(Key.Z);Need(panel==null,"Actual Z closes replacement");Safe();await Press(Key.J);
            await Click("Battle sets");
            Need(panel?.Name=="BattleSets","Actual direct battle-set route");
            await Width(1440,900,2);
            Need(Node<GridContainer>("LedgerColumns").GetChildCount()==4,"Actual current plus three inscriptions");
            VerifyBar("ActiveSetHotbar",j.EquippedSkills());
            VerifyBar("SetHotbar1",first.Bar);
            await Width(820,620,1);VerifyBar("SetHotbar1",first.Bar);
            await Click("Skills & hotbar");Need(panel is SkillBook,"Actual direct F1 control from ledger");
            await Press(Key.Escape);Need(panel==null,"Native close");

            var ready=Seed("ledger-ready.json","""{"Route":4,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"Cleared":1,"Errands":[3,0,0]}""");
            Need(ready.StoryReady,"Actual ready chapter seed");
            var readySlot=characters.Create(ready,look)??throw new InvalidOperationException("Second isolated slot");
            EnterJourney(readySlot,ready,look);await Frames();Safe();
            await Press(Key.J);await Width(1440,900,2);
            string title=$"Read chapter {j.StoryChapter+1}   ·   {j.SceneAt(j.StoryChapter).Title}";
            Need(Buttons().Count(b=>b.Text==title)==1&&Buttons()[0].Text==title,
                "Ready chapter remains first action");
            var progress=Node<Control>("ObjectiveProgress");
            Need(progress.GetMeta("done").AsInt32()==j.StoryChapter&&
                progress.GetMeta("total").AsInt32()==Journey.StoryLength,"Actual chapter progress bar");
            await Click("Read chapter");Need(Labels().Any(t=>t.Contains("Chapter 3")),"Actual branch opens story page");
            GD.Print("JOURNEY INK LEDGER CHECK COMPLETE 1440×900 two columns and 820×620 stacked; actual hotbars, chapter priority, map objective/pin/clear, F1 route");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class TownMapHeaderCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/town-map-header-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated town map header test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckTownMapHeader();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckTownMapHeader()
    {
        static void Need(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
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
            await Frames(2);
        }
        async Task Click(string text)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&
                    b.Text.Contains(text,StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        T Node<T>(string name) where T:Godot.Node=>
            panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing "+name);

        async Task Layout(int width,int height,bool field)
        {
            Need(panel?.Name=="KarakuraMap","Exact Z-toggle node name survives mode replacement");
            // Test actual native control size and transforms, independent of
            // headless OS's synthetic window; real Windows pixels separate.
            panel!.Size=new Vector2(width,height);await Frames(6);
            var sheet=Node<Control>("TownMapSheet");
            float scale=Mathf.Min(width/1150f,height/690f);
            Need(Mathf.IsEqualApprox(sheet.Scale.X,scale)&&Mathf.IsEqualApprox(sheet.Scale.Y,scale),
                "Actual fixed map projection scale");
            Need(sheet.Position.X>=0&&sheet.Position.Y>=0&&
                sheet.Position.X+sheet.Size.X*scale<=width+1&&sheet.Position.Y+sheet.Size.Y*scale<=height+1,
                "Actual whole map stays within viewport");
            var controls=sheet.GetChildren().OfType<Control>()
                .Where(c=>c.Name.ToString().StartsWith("MapHeader")||
                    c.Name.ToString() is "MapModeButton" or "MapTimeButton").ToArray();
            int expected=j.Realm==0?(field?7:8):5;
            Need(controls.Length==expected,"All applicable native header controls");
            for(int i=0;i<controls.Length;i++)
            {
                var item=controls[i];
                var rect=new Rect2(item.Position,item.Size);
                Need(rect.Position.X>=28&&rect.End.X<=1082&&rect.Position.Y>=15&&rect.End.Y<=103,
                    "Header never invades map content: "+item.Name);
                for(int k=i+1;k<controls.Length;k++)
                    Need(!rect.Intersects(new Rect2(controls[k].Position,controls[k].Size)),
                        $"No header rectangle overlap: {item.Name} vs {controls[k].Name}");
                if(item is Label label)
                {
                    var font=label.GetThemeFont("font");int size=label.GetThemeFontSize("font_size");
                    float textWidth=font.GetStringSize(label.Text,fontSize:size).X;
                    Need(textWidth<=rect.Size.X-2&&font.GetHeight(size)<=rect.Size.Y&&size*scale>=9.2f,
                        $"Full current label fits at scale, no ellipsis needed: {label.Text} width={textWidth}/{rect.Size.X}");
                }
            }
            Need(Node<Label>("MapHeaderContext").Text.Contains("NORTH UP"),"Orientation text complete");
            if(j.Realm==0&&!field)
                Need(Node<Label>("MapHeaderStamps").Text.Contains($"{j.TownVisits} / 3"),"Real stamp count retained");
            if(j.Realm==0)
                Need(Node<Label>("MapHeaderClock").Text.EndsWith(TownPlan.Clock(TownClock)),"Actual current time retained");
            GD.Print($"TOWN MAP HEADER PASS realm={j.Realm} field={field} viewport={width}x{height} scale={scale:0.000} native controls={controls.Length}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://town-map-header.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":3,"Realm":0,"Cleared":1,"Errands":[3,0,0],"WindChime":1}""");
            var next=Journey.Load(seed);
            Need(next.Route==4&&next.Cleared==1&&next.ChimeStep==1,"Actual isolated roof and gate state");
            var look=Wardrobe.Starter(4);look.Name="Town map header QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames();
            // Real current objective is gate, not manually fabricated map pin.
            UpdateHud();await Press(Key.Z);
            var marker=Node<Control>("TrackedObjectiveMapMarker");
            var expected=new Vector2(324+gatePos.X*1.32f,368+gatePos.Z*1.32f)
                .Clamp(new Vector2(41,120),new Vector2(711,556));
            Need(marker.GetMeta("world_goal").AsVector3().IsEqualApprox(gatePos)&&
                (marker.Position+Vector2.One*14).IsEqualApprox(expected),"Gold objective projection preserved");
            await Layout(1280,720,false);await Layout(820,620,false);

            // Actual map mode button replaces panel; Z still closes it.
            await Click("Field sites");await Layout(1280,720,true);await Layout(820,620,true);
            await Click("Central map");Need(panel?.Name=="KarakuraMap","Actual central mode replacement");
            await Press(Key.Z);Need(panel==null,"Z closes replaced mode");
            await Press(Key.Z);await Click("School roof");
            Need(panel==null&&townPin?.Point==SchoolChime&&MapApproach(townPin!.Value).Hint=="Go to the west stair entrance",
                "Actual elevated roof button keeps original stair approach");
            await Press(Key.Z);Need(panel!.FindChild("TrackedObjectiveMapMarker",true,false)==null,"Explicit roof pin takes precedence");
            await Click("Clear pin");Need(townPin==null&&panel?.Name=="KarakuraMap"&&
                Node<Control>("TrackedObjectiveMapMarker").GetMeta("world_goal").AsVector3().IsEqualApprox(gatePos),
                "Clear pin restores gold target and Z toggle name");
            await Press(Key.Z);Need(panel==null,"Z after clear pin");

            // Advance only the fixture's region availability using a legal
            // historical cleared-campaign seed; verify same header geometry in
            // the other two authored maps without changing their projections.
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":30,"Training":3,"OriginStep":3,"Pages":5,"Realm":1,"Cleared":3}""");
            var all=Journey.Load(seed);
            Need(all.Cleared==3&&all.Realm==1,"Valid historic cleared-campaign map state");
            var allSlot=characters.Create(all,look)??throw new InvalidOperationException("Second isolated slot");
            EnterJourney(allSlot,all,look);await Frames();
            for(int realm=1;realm<=2;realm++)
            {
                if(realm!=j.Realm){Need(j.Travel(realm).Length>0,"Actual realm unlock");Build();await Frames();}
                await Press(Key.Z);await Layout(1280,720,false);await Layout(820,620,false);
                await Click("Field sites");await Layout(1280,720,true);await Layout(820,620,true);
                await Press(Key.Z);Need(panel==null,"Z closes each alternate map mode");
            }
            GD.Print("TOWN MAP HEADER CHECK COMPLETE 12 layouts, full text, no overlaps, map mode/goal/roof/clear untouched");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

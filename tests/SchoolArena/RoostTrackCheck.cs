using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RoostTrackCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/roost-track-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated roost-track-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRoostTrack();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckRoostTrack()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Node=>panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing native "+name);
        async Task Click(string name)
        {
            var b=Find<Button>(name);Need(b.IsVisibleInTree()&&!b.Disabled,"Actual button available: "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Choose(int id)
        {
            if(panel==null)await Press(Key.F1);
            Need(panel is SkillBook,"Actual F1 skill book");
            await Click("SkillChoice"+id);
            Need(Find<Label>("SelectedSkillTitle").Text==j.TechniqueName(id),"Selected exact existing skill");
        }
        async Task SkillLayout(int width,int height,string action)
        {
            panel!.Size=new(width,height);await Frames(6);
            var sheet=Find<Control>("SkillHotbarSheet");var button=Find<Button>("SkillContextAction");
            var hint=Find<Label>("SelectedSkillHint");var message=Find<Label>("SelectedSkillMessage");
            Need(button.Text==action&&!button.Disabled,"Actual contextual button");
            float scale=Mathf.Min(width/1160f,height/710f);
            Need(Mathf.IsEqualApprox(sheet.Scale.X,scale)&&sheet.Position.X>=0&&sheet.Position.Y>=0&&
                sheet.Position.X+sheet.Size.X*scale<=width+.5f&&sheet.Position.Y+sheet.Size.Y*scale<=height+.5f,"Existing native card geometry fits viewport");
            Need(button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8&&
                button.GetThemeFontSize("font_size")*scale>=11,"Precise action label fits without clipping");
            var rect=new Rect2(button.Position,button.Size);
            foreach(var adjacent in sheet.GetChildren().OfType<Button>().Where(b=>b.Text is "Art mastery" or "Training"))
                Need(!rect.Intersects(new Rect2(adjacent.Position,adjacent.Size)),"Contextual action stays clear of other actions");
            Need(hint.Position.Y+hint.Size.Y<button.Position.Y&&message.Position.Y>button.Position.Y+button.Size.Y&&
                message.GetThemeFont("font").GetStringSize(message.Text,fontSize:message.GetThemeFontSize("font_size")).X<=message.Size.X,
                "Actual route instruction fits and does not overlap controls");
            GD.Print($"ROOST F1 {width}x{height} {button.Text} scale {scale:F3}");
        }
        async Task MapLayout(int width,int height)
        {
            Need(panel?.Name=="KarakuraMap","Actual Z map");panel!.Size=new(width,height);await Frames(6);
            var marker=Find<Control>("TrackedRoostMapMarker");var goal=RoostSites[1];
            var projected=new Vector2(324+goal.X*1.32f,368+goal.Z*1.32f).Clamp(new Vector2(41,120),new Vector2(711,556));
            Need(marker.GetMeta("roost_index").AsInt32()==1&&marker.GetMeta("world_goal").AsVector3()==goal&&
                marker.Position+new Vector2(12,12)==projected,"Actual green map target is selected Raincoat roost, not nearest");
            var caption=Find<Label>("TrackedRoostMapCaption");Need(caption.Text.Contains(j.TechniqueName(6))&&
                Find<Label>("MapHeaderHint").Text.Contains("Green roost"),"Actual labeled green roost and field key cue");
            var r=marker.GetGlobalRect();Need(r.Position.X>=0&&r.Position.Y>=0&&r.End.X<=width&&r.End.Y<=height,"Visible native map marker in viewport");
            GD.Print($"ROOST MAP {width}x{height} selected {marker.GetMeta("roost_index")} at {marker.Position} world {goal}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://roost-track-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var next=Journey.Load(file);Need(next.CanTravel(1)&&!next.CanTravel(2)&&!next.FoundRoost(0)&&!next.FoundRoost(1),"Actual earned realm1 gate, realm2 sealed, both local roosts undiscovered");
            var look=Wardrobe.Starter(1);look.Name="Roost route QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated real character slot");
            EnterJourney(slot,next,look);await Frames();body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();time=20;focus=null;UpdateHud();
            int xp=j.Xp,coins=j.Coins;var initialBar=j.EquippedSkills();
            // A reachable foreign realm can only pin the real current realm
            // gate, never coordinates in the other realm.
            await Choose(7);await SkillLayout(1280,720,"Track realm gate");
            Need(Find<Label>("SelectedSkillMessage").Text.Contains(Journey.RealmLabel(1)),"Exact destination realm shown");
            await Click("SkillContextAction");Need(panel==null&&townPin?.Point==gatePos&&j.Realm==0&&!j.LearnedSkill(7),"Actual cross-realm gate pin only");
            await Choose(9);Need(Find<Button>("SkillContextAction") is {Disabled:true,Text:"Realm sealed"}&&
                Find<Label>("SelectedSkillMessage").Text.Contains("story guardians")&&townPin?.Point==gatePos,"Real sealed realm cannot create invalid pin");
            // Choose the FAR local east roost rather than the nearest north
            // roost. Explicit tracking requires the button, not Delete/key bind.
            await Click("SkillChoice6");await SkillLayout(1280,720,"Track roost");await SkillLayout(820,620,"Track roost");
            Need(Find<Label>("SelectedSkillHint").Text.Contains("East road")&&body.Position.DistanceTo(RoostSites[0])<body.Position.DistanceTo(RoostSites[1]),"Selected non-nearest actual local roost");
            await Press(Key.Delete);Need(townPin?.Point==gatePos&&initialBar.SequenceEqual(j.EquippedSkills()),"Delete stays unbind; no accidental tracking or equip");
            await Click("SkillContextAction");UpdateHud();
            Need(panel==null&&PinnedRoostIndex()==1&&townPin?.Point==RoostSites[1]&&hud.Tracked?.Heading=="Map pin"&&hud.Bearing==BearingTo(RoostSites[1])&&!j.LearnedSkill(6),
                "Actual selected local pin and objective, no free discovery");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=true});await Frames(1);UpdateHud();
            var offset=Flat(RoostSites[1]-body.Position).Rotated(Vector3.Up,-yaw);var selected=new Vector2(offset.X,offset.Z);
            Need(hud.Sensing&&hud.NearestRoost.StartsWith("Pinned roost")&&hud.NearestRoost.Contains(BearingTo(RoostSites[1]))&&
                hud.Signals.Count(s=>s.Offset.IsEqualApprox(selected)&&s.Tint==new Color("96ffac"))==1&&
                !hud.Signals.Any(s=>s.Offset.IsEqualApprox(selected)&&s.Tint==RoostColor),"Actual Q green selected roost replaces duplicate pink and wrong nearest label");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=false});await Frames();UpdateHud();
            await Press(Key.Z);await MapLayout(1280,720);await MapLayout(820,620);await Press(Key.Z);Need(panel==null,"Actual Z toggles closed without changing pin");
            // Position at the real E interaction range rather than call the
            // discovery directly. The outer .05 m band still completes its pin.
            body.Position=RoostSites[1]+Vector3.Back*3.55f;body.ResetPhysicsInterpolation();UpdateHud();
            Need(hud.Prompt=="E Learn "+j.TechniqueName(6)&&!j.FoundRoost(1)&&townPin?.Point==RoostSites[1],"Actual authored roost E prompt");
            await Press(Key.E);UpdateHud();
            Need(j.FoundRoost(1)&&j.LearnedSkill(6)&&!j.FoundRoost(0)&&j.HasCompanion(1)&&j.Companion==1&&townPin==null&&j.Xp==xp&&j.Coins==coins,
                "Actual E grants only original skill/companion; resolved pin clears");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.FoundRoost(1)&&saved.Companion==1&&!saved.FoundRoost(0),"Actual discovery SaveJourney persisted existing archive; no synthetic save");
            await Choose(6);Need(Find<Button>("SkillContextAction") is {Disabled:false,Text:"Unequip"},"Learned skill restores real equip/remove action");
            await Click("SkillContextAction");Need(!j.EquippedSkills().Contains(6)&&townPin==null&&Find<Button>("SkillContextAction").Disabled,"Actual Unequip not translated to tracking");
            await Press(Key.Key0);Need(j.EquippedSkills()[9]==6&&townPin==null,"Actual 0 binds learned selected skill using existing rules");
            saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.EquippedSkills()[9]==6&&saved.FoundRoost(1)&&saved.Companion==1&&saved.Xp==xp&&saved.Coins==coins,"Actual binding and discovery persisted together");
            GD.Print("ROOST TRACK PASS sealed/gate/local F1 routing, real Q/Z and native geometry, actual E discover/companion and 0 bind persisted; no rendered pixels claimed");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

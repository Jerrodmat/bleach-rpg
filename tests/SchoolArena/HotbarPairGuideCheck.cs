using Godot;
using System.IO;

namespace Adventure;

// Isolated native menu. Does not boot Expedition, load a real character or simulate a cast.
public partial class HotbarPairGuideCheck : Node
{
    public override void _Ready() => Callable.From(()=>{_=CheckGuide();}).CallDeferred();

    static void Need(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("RENDER05 hotbar pair: "+message);
    }

    async Task CheckGuide()
    {
        try
        {
            string isolated=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hotbar-pair-test"));
            string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            Need(DisplayServer.GetName()=="headless" && profile.StartsWith(isolated+Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase),"use isolated .godot/hotbar-pair-test profile");
            GetTree().Root.Size=new Vector2I(1280,720);
            Directory.CreateDirectory(profile);
            string file=Path.Combine(profile,"pair-qa.json");
            Journey Load(string json){File.WriteAllText(file,json);return Journey.Load(file);}
            var j=Load("""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true],"Coins":80,"Xp":15,"ChronicleBits":192}""");
            void Study(string name)=>Need(j.Study(Array.FindIndex(j.Schools,s=>s.Name==name))&&
                j.ActiveSchool?.Name==name,"study "+name);
            Study("Folded Page");
            int saves=0;
            bool locked=false;
            var book=new SkillBook();
            void Open()
            {
                if(book.IsInsideTree()){book.Hide();book.QueueFree();book=new SkillBook();}
                AddChild(book);
                book.Open(j,new Color("191a28"),()=>locked,()=>{saves++;Need(j.Save(file),"isolated save");},
                    _=>"test roost",_=>"test spirit",_=>false,_=>false,()=>{},()=>{},()=>{});
            }
            async Task Frames(){for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
            T Find<T>(string name) where T:Control=>(T)book.FindChild(name,true,false);
            void Click(string name)
            {
                var b=Find<Button>(name);
                Need(!b.Disabled&&b.IsVisibleInTree(),"usable "+name);
                b.EmitSignal(Button.SignalName.Pressed);
            }
            void Pick(int id,string child)
            {
                // Exercise native hit testing through the keycap or move label.
                var step=Find<Button>("PairStep"+id);
                Need(!step.Disabled&&step.IsVisibleInTree(),"clickable role "+id);
                var point=step.GetNode<Label>(child).GetGlobalRect().GetCenter();
                var viewport=GetViewport();
                viewport.NotifyMouseEntered();
                viewport.PushInput(new InputEventMouseMotion{Position=point,GlobalPosition=point},true);
                foreach(bool down in new[]{true,false})
                    viewport.PushInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,
                        Position=point,GlobalPosition=point,Pressed=down,ButtonMask=down?MouseButtonMask.Left:0},true);
                Need(Find<Label>("SelectedSkillTitle").Text==j.TechniqueName(id),"native pointer selects "+id);
            }
            string TextOf(int id,string child)=>Find<Button>("PairStep"+id).GetNode<Label>(child).Text;
            void VerifyPair(string first,string second)
            {
                Need(Find<Control>("HotbarPair").IsVisibleInTree()&&!Find<Label>("SelectedSkillHint").Visible,
                    "only one guidance surface");
                foreach(int id in new[]{11,12})
                {
                    string key=id==11?first:second;
                    string role=id==11?"OPENER":"FINALE";
                    Need(TextOf(id,"Keycap")==key && TextOf(id,"Role")==((key=="+"?"BIND ":"")+role)
                        && TextOf(id,"Move")==j.TechniqueName(id) && TextOf(id,"Cost")==$"{j.TechniqueFor(id).Cost} SP",
                        $"step {id} should be {key} {role}");
                }
                Need(Find<Label>("PairBonus").Text==j.ActiveSchool!.Combo,"authoritative condition and payoff");
            }
            async Task Layout(int w,int h)
            {
                book.Size=new(w,h);await Frames();
                var pair=Find<Control>("HotbarPair");
                var rect=pair.GetGlobalRect();
                Need(Find<Control>("SkillHotbarSheet").GetGlobalRect().Encloses(rect)&&
                    rect.End.Y<Find<Button>("SkillContextAction").GetGlobalRect().Position.Y,
                    $"inside sheet above editing controls at {w}x{h}");
                foreach(var label in pair.FindChildren("*","Label",true,false).OfType<Label>())
                {
                    int size=label.GetThemeFontSize("font_size");
                    Need(label.GetThemeFont("font").GetStringSize(label.Text,fontSize:size).X<=label.Size.X+1,
                        "no text truncation: "+label.Text);
                    Need(label.Position.Y+label.Size.Y<=label.GetParent<Control>().Size.Y+1,"vertical fit "+label.Name);
                }
                Need(!Find<Button>("PairStep11").GetGlobalRect().Intersects(Find<Button>("PairStep12").GetGlobalRect()),
                    "separate controls");
            }
            int[] initial=j.EquippedSkills();
            Open();await Frames();
            Need(initial.SequenceEqual(j.EquippedSkills())&&saves==0,"preview cannot equip");
            if(OS.GetCmdlineUserArgs().Contains("--legacy-hotbar-pair-guide"))
            {
                Need(book.FindChild("HotbarPair",true,false)==null&&Find<Label>("SelectedSkillHint").Visible&&
                    Find<Label>("SelectedSkillHint").Text=="Dog Ear → Rewrite within 5 s\n"+j.ActiveSchool!.Combo,"v123 default");
                GD.Print("RENDER05 HOTBAR PAIR OFF PASS");GetTree().Quit();return;
            }
            VerifyPair("5","6");
            Need(Find<Label>("PairWindow").Text=="< 5 s"&&Find<Label>("PairCue").Text.Contains("release (V)"),"release gate");
            await Layout(1280,720);await Layout(820,620);
            Pick(11,"Keycap");
            Need(Find<Label>("SelectedSkillTitle").Text=="Dog Ear"&&saves==0,"select only");
            Click("SkillContextAction");VerifyPair("+","6");
            Pick(12,"Move");book.Handle(Key.Delete);VerifyPair("+","+");
            await Layout(1280,720);
            Pick(11,"Role");book.Handle(Key.Key0);VerifyPair("0","+");
            Pick(12,"Cost");book.Handle(Key.Key6);VerifyPair("0","6");
            Click("PairStep11");book.Handle(Key.Key6);VerifyPair("6","0");
            Need(saves==5&&Journey.Load(file).EquippedSkills().SequenceEqual(j.EquippedSkills()),"one save per edit, persisted swap");
            locked=true;
            Click("PairStep12");book.Handle(Key.Key1);book.Handle(Key.Delete);VerifyPair("6","0");
            Need(saves==5&&Find<Label>("SelectedSkillMessage").Text.Contains("Finish combat"),"busy guard");
            locked=false;
            book.Handle(Key.Tab);await Frames();
            Need(!Find<Control>("HotbarPair").IsVisibleInTree(),"library hides pair");
            Click("SkillLibraryTab1"); // Previous page is hidden and queued until end of frame.
            Need(!Find<Control>("HotbarPair").Visible,"pair hidden across library tabs");
            book.Handle(Key.Key2);
            book.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>
                b.Text=="Back to hotbar"&&b.IsVisibleInTree()&&!b.IsQueuedForDeletion())
                .EmitSignal(Button.SignalName.Pressed);
            await Frames();VerifyPair("6","0");
            Need(saves==5&&!book.FindChildren("*","Button",true,false).OfType<Button>()
                .Any(b=>b.Text=="Back to hotbar"),"library removed and numeric edit suppressed");
            Click("SkillChoice1");
            Need(Find<Label>("SelectedSkillHint").Visible&&!Find<Control>("HotbarPair").Visible,"core keeps original hint");
            Click("SkillChoice12");VerifyPair("6","0");
            Study("Lucky Charm");Open();await Frames();VerifyPair("6","0");
            Need(Find<Label>("PairWindow").Text=="≤ 2 s","inclusive Blitz boundary");
            Study("Pocket Room");Open();await Frames();VerifyPair("6","0");
            Need(Find<Label>("PairBonus").Text.Contains("1.5 s")&&Find<Label>("PairWindow").Text=="< 5 s","Trap minimum and maximum");
            Need(j.Study(-1),"return to origin");Open();await Frames();
            Need(!Find<Control>("HotbarPair").Visible&&Find<Label>("SelectedSkillHint").Visible,"no school");
            j=Load("""{"Route":4,"Level":1}""");
            Need(j.Route==4&&!j.Study(0)&&!j.LearnedSkill(11)&&!j.LearnedSkill(12),"locked school");
            Open();Click("SkillChoice12");
            Need(!Find<Control>("HotbarPair").Visible&&Find<Label>("SelectedSkillHint").Text.StartsWith("Unlock"),"locked art");
            j=Load("""{"Route":5,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":0,"Cleared":3,"Remembered":7}""");
            Study("Black Antlers");Open();await Frames();
            Need(Find<Label>("PairCue").Text.Contains("V again for Segunda Etapa")&&saves==5,"second V and no incidental edits");
            await Layout(820,620);
            GD.Print("RENDER05 HOTBAR PAIR ON PASS");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}

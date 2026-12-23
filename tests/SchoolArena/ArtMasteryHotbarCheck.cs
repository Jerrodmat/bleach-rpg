using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ArtMasteryHotbarCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/art-mastery-hotbar-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated art-mastery-hotbar-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckArtMasteryHotbar();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckArtMasteryHotbar()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(string name)
        {
            var b=Find<Button>(name);Need(!b.Disabled,"Actual button enabled: "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Fitted(Label label)
        {
            var font=label.GetThemeFont("font");int size=label.GetThemeFontSize("font_size");
            var lines=label.Text.Split('\n');
            Need(lines.All(l=>font.GetStringSize(l,fontSize:size).X<=label.Size.X+.5f)&&font.GetHeight(size)*lines.Length<=label.Size.Y+.5f,
                "Actual art label fits without clipping: "+label.Text);
        }
        async Task Layout(int width,int height)
        {
            panel!.Size=new(width,height);await Frames(6);
            var sheet=Find<Control>("ArtMasterySheet");
            var button=Find<Button>("ArtMasteryHotbar");var rect=button.GetGlobalRect();
            float scale=Mathf.Min(width/1140f,height/700f);
            Need(Mathf.IsEqualApprox(sheet.Scale.X,scale)&&sheet.Position.X>=0&&sheet.Position.Y>=0&&
                sheet.Position.X+sheet.Size.X*scale<=width+.5f&&sheet.Position.Y+sheet.Size.Y*scale<=height+.5f,
                "Actual sheet within viewport");
            Need(button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8&&
                button.GetThemeFontSize("font_size")*scale>=11,"Action readable at actual viewport");
            Need(rect.End.X<=width&&rect.End.Y<=height,"Native action in bounds");
            foreach(var b in sheet.GetChildren().OfType<Button>().Where(b=>b!=button))
                Need(!rect.Intersects(b.GetGlobalRect()),"Action does not overlap other native buttons");
            foreach(var id in new[]{"ArtMasteryBinding","ArtMasteryRank1","ArtMasteryRank2","ArtMasteryPerk1","ArtMasteryPerk2","ArtMasteryKey1"})
                Fitted(Find<Label>(id));
            GD.Print($"ART MASTERY LAYOUT {width}x{height} scale {scale:F3} action {button.Text}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // A legal returning player's partial mastery; do not set rank2 or
            // call CreditArt/RecordArt to manufacture the milestone below.
            string file=ProjectSettings.GlobalizePath("user://art-mastery-hotbar-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":4,"Training":3,"OriginStep":3,"Pages":1,"Casts":[4,0,0,0]}""");
            var next=Journey.Load(file);Need(next.ArtUses(1)==4&&next.ArtRank(1)==0&&next.SuggestedArt==1&&
                next.LearnedSkill(1)&&!next.LearnedSkill(4)&&!next.OpeningActive,"Legal returning field profile");
            var look=Wardrobe.Starter(1);look.Name="Art mastery QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();time=20;focus=null;UpdateHud();

            // Real F1 editing removes the core art, rather than seed an
            // artificial bar. Its mastery counters and all other slots remain.
            var original=j.EquippedSkills();
            await Press(Key.F1);Need(panel is SkillBook,"Actual F1 book");
            await Click("SkillChoice1");await Click("SkillContextAction");
            Need(!j.EquippedSkills().Contains(1)&&j.KeyForArt(1)=="Equip via F1"&&j.ArtUses(1)==4,"Actual explicit Unequip preserves mastery");
            var unbound=j.EquippedSkills();await Press(Key.F1);Need(panel==null,"Actual F1 toggle closes");
            await Press(Key.L);Need(panel is ArtsBook,"Actual L art mastery");
            Need(Find<Label>("ArtMasteryBinding").Text=="Not on hotbar   /   Rank 1 next"&&
                Find<Label>("ArtMasteryRank1").Text=="◇    1 left\n5 casts total"&&
                Find<Label>("ArtMasteryRank2").Text=="◇    11 left\n15 casts total"&&
                Find<Label>("ArtMasteryPerk1").Text==j.PreviewPerk(1,1).Describe(1)&&
                Find<Label>("ArtMasteryKey1").Text.StartsWith("UNBOUND")&&Find<Button>("ArtMasteryHotbar").Text=="F1   Bind selected",
                "Actual suggestion communicates unavailable key, exact remaining casts and genuine effect");
            await Layout(1280,720);await Layout(820,620);
            // Inspect a different locked art: F1 selects it but never bypasses
            // unlock. Back to L defaults to the actual next mastery.
            await Click("ArtMasteryChoice4");Need(Find<Label>("ArtMasteryBinding").Text=="Unlock   /   Level 6","Actual locked slot");
            await Click("ArtMasteryHotbar");Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(4),"Actual selected locked art opens exact preview");
            await Press(Key.Key0);Need(unbound.SequenceEqual(j.EquippedSkills()),"Cannot bind locked art");
            await Press(Key.F1);await Press(Key.L);Need(Find<Button>("ArtMasteryHotbar").Text=="F1   Bind selected","Suggested art remains relevant");
            await Press(Key.F1);
            Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(1)&&unbound.SequenceEqual(j.EquippedSkills()),
                "Actual F1 from L opens same unbound art without auto equipping");
            await Press(Key.Key0);
            Need(j.EquippedSkills()[9]==1&&j.KeyForArt(1)=="0"&&j.ArtUses(1)==4,"Real explicit 0 binding, counters unchanged");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.EquippedSkills()[9]==1&&saved.ArtUses(1)==4,"Actual binding preserved by existing archive");
            await Press(Key.F1);await Press(Key.L);await Click("ArtMasteryChoice1");
            Need(Find<Label>("ArtMasteryBinding").Text=="Key 0   /   Rank 1 next"&&Find<Button>("ArtMasteryHotbar").Text=="F1   View selected",
                "Actual bound key now displayed");
            await Press(Key.Escape);Need(panel==null,"Actual Escape returns to field");

            // Actual hotbar hit path: PressSkillKey -> InputStrike -> Attack
            // -> ApplyDamage -> CreditArt. No damage, rank, cooldown, or perk
            // setters are invoked to grant the earned mastery.
            ResetFlow();EndRegalia();release=new();ResetReiatsu();ward=recovery=dodge=0;guard=false;energy=50;life=MaxLife;
            Array.Clear(cooldown);
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            body.Position=new Vector3(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(x=>ClearTownPath(body.Position,body.Position+x*3.7f));
            Need(axis!=Vector3.Zero,"Actual clear art lane");
            target.A.Pos=body.Position+axis*3.7f;target.Hp=target.Max=100000;target.Delay=100;focus=target;
            int hp=target.Hp;
            Need(!Friendly(target)&&!Shielded(target)&&!Released&&hud.SkillIds[9]==1,"Actual live non-practice target and mapping");
            await Press(Key.Key0);
            Need(target.Hp<hp&&j.ArtUses(1)==5&&j.ArtRank(1)==1&&Mathf.IsEqualApprox(energy,42)&&cooldown[0]>0,
                "Real 0 cast hits and grants exactly +2 SP rank perk (50−10+2)");
            saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.ArtUses(1)==5&&saved.ArtRank(1)==1&&saved.EquippedSkills()[9]==1,"Actual CreditArt rank save retains custom binding");
            await Press(Key.L);await Click("ArtMasteryChoice1");
            Need(Find<Label>("ArtMasteryBinding").Text=="Key 0   /   Rank 2 next"&&
                Find<Label>("ArtMasteryRank1").Text=="◆    Earned"&&Find<Label>("ArtMasteryRank2").Text=="◇    10 left\n15 casts total",
                "Actual rank gained, next reward visibly updated");
            await Press(Key.Escape);Need(panel==null,"Actual mastery panel closes after earned hit");await Frames(6);
            GD.Print("ART MASTERY HOTBAR PASS L actual selected unbound skill, locked preview, manual 0 binding, genuine live hit and +2 SP rank save; two native layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

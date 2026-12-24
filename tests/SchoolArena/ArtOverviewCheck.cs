using Godot;
using System.IO;

namespace Adventure;

public partial class ArtOverviewCheck:Expedition
{
    public override void _Ready()
    {
        var safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/art-overview-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(safe+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Use isolated art-overview-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckArtOverview();}).CallDeferred();
    }
    // Hold the simulation clock fixed. A cooldown delta cannot hide behind elapsed time.
    public override void _PhysicsProcess(double delta){}
}

public partial class Expedition
{
    protected async Task CheckArtOverview()
    {
        static void Need(bool ok,string what){if(!ok)throw new InvalidOperationException("Art overview · "+what);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            foreach(bool down in new[]{true,false})
            {
                Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
                await Frames(down?1:4);
            }
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false)
            .OfType<T>().Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion());
        async Task Click(string name)
        {
            var b=Find<Godot.Button>(name);Need(!b.Disabled,"disabled "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Layout(int w,int h)
        {
            panel!.Size=new(w,h);await Frames(6);
            var sheet=Find<Control>("ArtMasterySheet");
            var rect=sheet.GetGlobalRect();
            Need(rect.Position.X>=0&&rect.Position.Y>=0&&rect.End.X<=w+.5f&&rect.End.Y<=h+.5f,"sheet bounds");
            var items=sheet.FindChildren("ArtCompare*","",true,false).OfType<Control>()
                .Where(x=>x.IsVisibleInTree()&&(x is Label or Godot.Button)).ToArray();
            Need(items.Length>=21,"comparison text visible");
            foreach(var item in items)
            {
                string text=item is Label label?label.Text:((Godot.Button)item).Text;
                int size=item.GetThemeFontSize("font_size");var font=item.GetThemeFont("font");
                Need(size*sheet.Scale.X>=11&&font.GetHeight(size)<=item.Size.Y+.5f&&
                    font.GetStringSize(text,fontSize:size).X<=item.Size.X-(item is Label?0:8)+.5f,"font fit "+text);
                var bounds=item.GetGlobalRect();
                Need(rect.Encloses(bounds),"in sheet "+text);
                Need(!items.Any(x=>x!=item&&x.GetGlobalRect().Intersects(bounds)),"comparison overlap "+text);
                Need(!sheet.GetChildren().OfType<Godot.Button>().Any(x=>x!=item&&x.GetGlobalRect().Intersects(bounds)),
                    "tab or footer overlap "+text);
            }
            GD.Print("ART OVERVIEW LAYOUT "+w+"x"+h+" · "+items.Length+" controls");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://art-overview-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":1,"Casts":[15,4,2,5]}""");
            var profile=Journey.Load(file);var look=Wardrobe.Starter(1);look.Name="Core art comparison";
            var slot=characters.Create(profile,look)??throw new InvalidOperationException("isolated archive");
            Journey Saved()=>ExistingCharacters().Single(s=>s.Path==slot).Journey;
            EnterJourney(slot,profile,look);await Frames();body.Position=mentorPos+Vector3.Back;time=20;focus=null;UpdateHud();
            var original=j.EquippedSkills();Need(j.ArtUses(2)==4&&j.SuggestedArt==2,"legal near-rank profile");
            await Press(Key.F1);await Click("SkillChoice2");await Click("SkillContextAction");await Press(Key.F1);
            Need(!j.EquippedSkills().Contains(2)&&j.ArtUses(2)==4,"explicit unbind through F1");
            byte[] unbound=File.ReadAllBytes(slot);
            await Press(Key.L);
            Need(panel is ArtsBook&&Find<Label>("ArtMasteryBinding").Text=="Not on hotbar   /   Rank 1 next",
                "original suggested detail on entry");
            await Press(Key.C);
            if(OS.GetCmdlineUserArgs().Contains("--legacy-art-overview"))
            {
                Need(panel is ArtsBook&&!panel!.FindChildren("ArtCompare*","",true,false).Any()&&
                    Find<Label>("ArtMasteryKey2").Text.StartsWith("UNBOUND")&&unbound.SequenceEqual(File.ReadAllBytes(slot)),
                    "flag off leaves original L book intact");
                GD.Print("ART OVERVIEW OFF PASS");GetTree().Quit();return;
            }
            Need(Find<Label>("ArtCompareCount").Text=="3 / 8 effects earned    ·    3 / 4 learned arts equipped"&&
                Find<Label>("ArtCompareNext").Text.Contains(j.Skill(3))&&Find<Godot.Button>("ArtCompareLink1_2").Text=="Unbound"&&
                Find<Label>("ArtCompareEffect1_2").Text==j.PreviewPerk(1,2).Describe(1)&&
                Find<Label>("ArtCompareState1_2").Text.Contains("Earned"),"unbound receiver and next equipped milestone");
            await Layout(1280,720);await Layout(820,620);
            await Click("ArtCompareLink1_2");
            Need(Find<Label>("ArtMasteryBinding").Text.StartsWith("Not on hotbar")&&unbound.SequenceEqual(File.ReadAllBytes(slot)),
                "follow cooldown target without save or equip");
            await Press(Key.F1);Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(2),"original F1 target");
            await Press(Key.Key0);await Press(Key.F1);
            Need(j.KeyForArt(2)=="0"&&hud.SkillIds[9]==2&&Saved().EquippedSkills()[9]==2,"explicit bind 0 persisted");
            await Press(Key.L);await Click("ArtCompareToggle");
            Need(Find<Godot.Button>("ArtCompareLink1_2").Text=="Key 0"&&
                Find<Label>("ArtCompareNext").Text.Contains("Bell Sweep [0]")&&Find<Label>("ArtCompareNext").Text.Contains("1 more cast"),"custom key milestone");
            await Click("ArtMasteryChoice4");Need(Find<Label>("ArtMasteryBinding").Text.StartsWith("Key 4"),"source tab returns to detail");
            await Press(Key.Escape);

            // Use the actual second core art on key 0. Its fifth hit earns the
            // existing self-recast perk. Neither CreditArt nor RecordArt is called by QA.
            ResetFlow();EndRegalia();release=new();ResetReiatsu();ward=recovery=dodge=0;guard=false;energy=50;
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(x=>ClearTownPath(body.Position,body.Position+x*3.7f));
            Need(axis!=Vector3.Zero,"clear attack lane");
            target.A.Pos=body.Position+axis*3.7f;target.Hp=target.Max=100000;target.Delay=100;focus=target;
            int hp=target.Hp;
            await Press(Key.Key0);
            Need(target.Hp<hp&&j.ArtUses(2)==5&&j.ArtRank(2)==1&&Saved().ArtRank(2)==1&&
                Mathf.IsEqualApprox(energy,30)&&Mathf.IsEqualApprox(cooldown[1],4.5f),"actual attack and earned half-second reduction");
            var recasts=cooldown.ToArray();var extras=extraCooldowns.ToArray();float spiritBefore=energy;
            var bound=File.ReadAllBytes(slot);
            await Press(Key.L);await Press(Key.C);
            Need(Find<Label>("ArtCompareCount").Text.StartsWith("4 / 8")&&Find<Label>("ArtCompareState2_1").Text.Contains("Earned")&&
                Find<Godot.Button>("ArtCompareLink2_1").Text=="Key 0","rank and self-link updated");
            await Click("ArtCompareLink2_1");await Press(Key.F1);await Press(Key.Delete);
            Need(hud.SkillIds[9]==2&&bound.SequenceEqual(File.ReadAllBytes(slot))&&
                Find<Label>("SelectedSkillMessage").Text.Contains("Finish combat"),"comparison cannot bypass combat lock");
            await Press(Key.F1);target.Hp=0;target.A.Root.Hide();ResetFlow();recovery=0;
            Need(!SkillEditLocked(),"quiet for existing reset");
            await Press(Key.F1);
            var restore=panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
                .Single(x=>x.IsVisibleInTree()&&x.Text=="Reset layout");
            restore.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();await Press(Key.F1);
            Need(j.EquippedSkills().SequenceEqual(original)&&hud.SkillIds[1]==2&&Saved().EquippedSkills().SequenceEqual(original),"restore default via original action");
            await Press(Key.Key2);
            Need(cooldown.SequenceEqual(recasts)&&extraCooldowns.SequenceEqual(extras)&&energy==spiritBefore&&j.ArtUses(2)==5,
                "move ID keeps the actual cooldown after restore and rejects recast");
            var saved=Saved();EnterJourney(slot,saved,look);await Frames();await Press(Key.L);await Press(Key.C);
            Need(Find<Godot.Button>("ArtCompareLink1_2").Text=="Key 2"&&Find<Label>("ArtCompareState2_1").Text.Contains("Earned"),"archive restored binding and perk");
            await Press(Key.C);Need(Find<Label>("ArtMasteryBinding").IsVisibleInTree(),"return to selected view");
            await Press(Key.Escape);
            File.WriteAllText(file,"""{"Route":5,"Awakened":true,"Level":4,"Training":3,"OriginStep":3,"Pages":1}""");
            var gated=Journey.Load(file);var secondLook=Wardrobe.Starter(5);secondLook.Name="Locked receiver";
            var gatedSlot=characters.Create(gated,secondLook)??throw new InvalidOperationException("isolated locked profile");
            EnterJourney(gatedSlot,gated,secondLook);await Frames();body.Position=mentorPos+Vector3.Back;UpdateHud();
            var reserve=j.EquippedSkills();byte[] locked=File.ReadAllBytes(gatedSlot);
            await Press(Key.L);await Press(Key.C);
            Need(Find<Godot.Button>("ArtCompareLink1_2").Text=="Locked"&&Find<Godot.Button>("ArtCompareLink3_2").Text=="Locked",
                "both linked Cero previews ignore its reserved key");
            await Click("ArtCompareLink1_2");Need(Find<Label>("ArtMasteryBinding").Text=="Unlock   /   Level 6","locked details");
            await Press(Key.F1);await Press(Key.Key0);
            Need(Find<Label>("SelectedSkillTitle").Text==j.Skill(4)&&j.EquippedSkills().SequenceEqual(reserve)&&
                locked.SequenceEqual(File.ReadAllBytes(gatedSlot)),"locked target cannot be assigned");
            GD.Print("ART OVERVIEW PASS · live fifth hit, key 0, lock, restore, cooldown, archive, two layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

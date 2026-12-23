using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class TechniqueDiscoveryCheck : Expedition
{
    public override void _Ready()
    {
        // Check before opening a save or marking the test Journey.
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/technique-discovery-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use an isolated technique-discovery-test profile.");
            GetTree().Quit(1);
            SetPhysicsProcess(false);
            return;
        }
        // Exercise actual keyboard handling and UI. A frozen world keeps the
        // progression cause reproducible; _UnhandledInput remains inherited.
        SetPhysicsProcess(false);
        Callable.From(CheckTechniqueDiscovery).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckTechniqueDiscovery()
    {
        static void Check(bool pass,string msg)
        {
            if(!pass)throw new InvalidOperationException(msg);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        static void Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=true});
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=false});
        }
        Label[] VisibleLabels()
        {
            return panel!.FindChildren("*","Label",true,false).OfType<Label>()
                .Where(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()).ToArray();
        }
        bool LabelIs(string text)=>VisibleLabels().Any(x=>x.Text==text);
        Button VisibleButton(string title)
        {
            return panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .FirstOrDefault(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&x.Text==title)
                ??throw new InvalidOperationException("No visible button: "+title);
        }
        void CheckHotbar()
        {
            Check(panel is SkillBook,"F1 did not open SkillBook");
            Check(LabelIs("Skills & hotbar")&&!LabelIs("Schools & perks")&&!LabelIs("NEW TECHNIQUE"),
                "Normal hotbar not restored");
            Check(!VisibleButton("Schools & perks").Disabled,"Normal library navigation missing");
        }
        void CheckDetail(string name,string source)
        {
            Check(panel is SkillBook,"F1 did not open SkillBook");
            Check(LabelIs("Schools & perks")&&LabelIs("NEW TECHNIQUE")&&LabelIs(name)&&LabelIs(source),
                "Wrong technique detail or heading: "+name);
            Check(!VisibleButton("Equip   /   "+name).Disabled,"New art not actually equippable: "+name);
            var art=j.Disciplines.Single(x=>x.Name==name);
            Check(art.Learned(j)&&LabelIs(j.DisciplineGuide(art)),"Detail did not show real learned technique stats");
            Check(!VisibleButton("Back to hotbar").Disabled,"No path back to ordinary skills");
        }
        try
        {
            // Follow leak-free ReleaseCheck pattern: real HUD owns its own
            // viewport/portrait/canvas, sound node is never prewarmed.
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork(); // local signals only; never joins multiplayer.
            string seed=ProjectSettings.GlobalizePath("user://technique-discovery-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":1}""");
            var next=Journey.Load(seed);
            Check(next.Route==1&&next.Awakened&&!next.OpeningActive&&!next.IsTestRun&&
                next.Level==6&&next.Rank(Discipline.Arts)==0&&next.StoryChapter==1,"Invalid field profile");
            var look=Wardrobe.Starter(1);
            look.Name="Discovery QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot create failed");
            EnterJourney(slot,next,look);
            await Frames(4);
            // Body near mentor is the existing safe area. No enemies, XP or
            // hunt objectives are artificially killed to achieve the unlock.
            body.Position=mentorPos+Vector3.Back;
            body.ResetPhysicsInterpolation();
            await Frames(3);
            UpdateHud();
            Check(panel==null&&!Released&&!MovementCombat&&!foes.Any(f=>f!=practice&&f.Hp>0&&Engaged(f)),
                "Fixture unexpectedly in combat or modal");
            Check(hud.NewTechniqueCount==0&&newTechniques.Count==0&&newTechniques.Next(j)<0,
                "Preexisting available arts falsely advertised");
            var before=j.EquippedSkills();
            Check(j.DisciplineIndex==-1&&!j.LearnedSkill(14),"Fixture already has optional art equipped");

            // No unread discoveries: actual F1 opens normal hotbar.
            Press(Key.F1);
            await Frames();
            CheckHotbar();
            Press(Key.F1);
            await Frames();
            Check(panel==null,"F1 close before unlock");

            // Use the existing rank-credit path. This does not bypass the
            // actual Arts unlock predicates or inject unread names directly.
            Learn(Discipline.Arts,false);
            await Frames();
            UpdateHud();
            Check(j.Rank(Discipline.Arts)==1&&j.Count(Discipline.Arts)==1,"Real rank1 not earned");
            Check(newTechniques.Count==2&&hud.NewTechniqueCount==2&&
                hud.SkillNames.Length==Journey.BarSize&&!hud.OpeningScene&&!hud.Rehearsing&&!hud.Sensing&&
                !hud.GuardianEncounter,"HUD F1 two-new-art badge state/gating");
            Check(j.Disciplines.Single(a=>a.Name=="Pale Spark").Learned(j)&&
                j.Disciplines.Single(a=>a.Name=="Sun Rope").Learned(j),"Actual rank gate did not unlock both");

            Press(Key.F1);
            await Frames();
            UpdateHud();
            CheckDetail("Pale Spark","Hadō 4 · Arts rank 1");
            Check(hud.NewTechniqueCount==1&&newTechniques.Count==1,"One-card review did not leave one unread");
            Check(j.DisciplineIndex==-1&&!j.LearnedSkill(14)&&before.SequenceEqual(j.EquippedSkills()),"Preview auto-equipped or changed hotbar");

            // Use actual visible menu button to return to ordinary bar,
            // proving the automatic discovery view doesn't trap the player.
            VisibleButton("Back to hotbar").EmitSignal(Godot.Button.SignalName.Pressed);
            await Frames();
            CheckHotbar();
            Check(newTechniques.Count==1,"Back to hotbar consumed remaining discovery");
            Press(Key.F1);
            await Frames();
            Check(panel==null,"F1 close after hotbar return");

            Press(Key.F1);
            await Frames();
            UpdateHud();
            CheckDetail("Sun Rope","Bakudō 4 · Arts rank 1");
            Check(hud.NewTechniqueCount==0&&newTechniques.Count==0,"Second review did not clear pending count");
            Check(j.DisciplineIndex==-1&&!j.LearnedSkill(14)&&before.SequenceEqual(j.EquippedSkills()),"Second review auto-equipped or changed hotbar");
            Press(Key.F1);
            await Frames();
            Check(panel==null,"F1 close after second card");

            // Subsequent F1 is ordinary again; rank/skill refresh doesn't
            // reannounce already reviewed arts.
            RefreshSkills();UpdateHud();
            Check(hud.NewTechniqueCount==0&&newTechniques.Count==0,"Refresh repeated earned card");
            Press(Key.F1);
            await Frames();
            CheckHotbar();
            Check(j.DisciplineIndex==-1&&!j.LearnedSkill(14)&&before.SequenceEqual(j.EquippedSkills()),
                "Review-only journey altered existing equipment");
            Press(Key.F1);
            await Frames();
            Check(panel==null,"Final F1 close");
            GD.Print("TECHNIQUE DISCOVERY COMPLETE rank=1 badge=2->1->0 cards=Pale Spark,Sun Rope hotbar=unchanged");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

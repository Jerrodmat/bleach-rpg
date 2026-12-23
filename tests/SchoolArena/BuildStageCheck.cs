using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BuildStageCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/build-stage-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated build-stage-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckBuildStages).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckBuildStages()
    {
        static void Check(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{
            Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        async Task Press(Key key)
        {
            KeyState(key,true);await Frames(1);KeyState(key,false);await Frames(2);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>!b.IsQueuedForDeletion()&&b.IsVisibleInTree()&&!b.Disabled).ToArray();
        async Task Click(Func<Button,bool> match)
        {
            var b=Buttons().FirstOrDefault(match)??throw new InvalidOperationException("Missing actual UI button");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        Label FindLabel(string name)=>panel!.FindChildren(name,"Label",true,false)
            .OfType<Label>().FirstOrDefault(l=>!l.IsQueuedForDeletion()&&l.IsVisibleInTree())
            ??throw new InvalidOperationException("Missing visible label "+name);
        void CompareText(string releaseLine,TrainingStats prior,TrainingStats draft)
        {
            Check(panel is TrainingMenu,"B did not open native TrainingMenu");
            var line=FindLabel("BuildReleaseComparison");
            Check(line.Text==releaseLine,"Stage preview mismatch: "+line.Text);
            var health=FindLabel("BuildSurvivalComparison");
            Check(health.Text==$"HP {j.BaseHp+prior.Health} → {j.BaseHp+draft.Health}  ·  Dodge {prior.DodgeCost} → {draft.DodgeCost} SP",
                "Survival preview mismatch");
            foreach(var label in new[]{line,health})
                Check(ThemeDB.FallbackFont.GetStringSize(label.Text,fontSize:label.GetThemeFontSize("font_size")).X<=label.Size.X+1,
                    "Comparison label does not fit assigned bounds");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://build-stage-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":5,"Awakened":true,"Level":40,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"Remembered":7}""");
            var next=Journey.Load(seed);
            Check(next.Route==5&&next.Awakened&&!next.OpeningActive&&next.SegundaEtapa&&
                next.ActiveSchool==null&&next.TrainingBudget==17,"Valid earned legacy stage state");
            Check(next.EquipAspect(ArrancarAspect.Toro),"Actual Toro equip");
            var a=new Build(3,0,0,3);var b=new Build(0,0,3,3);
            var planA=new TrainingPlan(new(12,0,0,5));var planB=new TrainingPlan(new(0,0,12,5));
            Check(next.EquipPlans(a,b,false,planA,planB),"Actual build fixture equip");
            // Demonstrate old presentation error without changing authority:
            // old B/F1 displayed ReleaseStat for *all* V, despite split.
            Check(next.ReleaseStat==Discipline.Zanjutsu &&
                next.AttackStat(Discipline.Arts,true,false)==Discipline.Hakuda &&
                next.AttackStat(Discipline.Arts,true,true)==Discipline.Zanjutsu,
                "Baseline default vs actual first V mismatch no longer reproducible");
            GD.Print("BUILD STAGE BASELINE legacy default Zanjutsu / first V actual Hakuda / second V actual Zanjutsu");

            var look=Wardrobe.Starter(5);look.Name="Build stage QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);
            Check(panel==null,"Unexpected opening modal");
            body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();
            UpdateHud();
            var equipped=j.Stats;
            var draftB=equipped with{Points=b,Training=planB.Points};
            int xp=j.Xp,level=j.Level,cleared=j.Cleared,coins=j.Coins;

            await Press(Key.B);
            CompareText("V · Resurrección Hakuda +0% → +0% · Segunda Zanjutsu +40% → +40%",equipped,equipped);
            await Click(x=>x.Text=="Build B");
            CompareText("V · Resurrección Hakuda +0% → +40% · Segunda Zanjutsu +40% → +0%",equipped,draftB);
            Check(!j.UsingB&&j.ActiveBuild==a&&j.ActivePlan==planA,"Tab preview committed a build");
            await Click(x=>x.Position.IsEqualApprox(new Vector2(852,401))); // refund one Hakuda training
            await Click(x=>x.Position.IsEqualApprox(new Vector2(932,201))); // invest one Zanjutsu training
            var edited=planB with{Points=new Build(1,0,11,5)};
            var changed=draftB with{Training=edited.Points};
            CompareText("V · Resurrección Hakuda +0% → +39% · Segunda Zanjutsu +40% → +2%",equipped,changed);
            Check(j.TrainingB==planB&&!j.UsingB,"Draft investment persisted before equip");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("B"));
            Check(panel==null&&j.UsingB&&j.ActiveBuild==b&&j.ActivePlan==edited&&j.TrainingA==planA,
                "Actual equip did not commit exact draft");
            Check(j.Xp==xp&&j.Level==level&&j.Cleared==cleared&&j.Coins==coins&&j.SegundaEtapa,
                "Build UI changed progression");

            await Press(Key.B);
            CompareText("V · Resurrección Hakuda +39% → +39% · Segunda Zanjutsu +2% → +2%",j.Stats,j.Stats);
            await Click(x=>x.Text=="Refund all");
            Check(j.ActivePlan==edited&&j.ActiveBuild==b,"Refund draft persisted early");
            await Click(x=>x.Text.Contains("Cancel"));
            Check(panel==null&&j.ActivePlan==edited&&j.ActiveBuild==b,"Cancel did not preserve active build");

            await Press(Key.F1);
            Check(panel is SkillBook&&FindLabel("ReleaseStageSummary").Text==
                "Resurrección Hakuda +39% · Segunda Zanjutsu +2%","F1 contradicted B stage stats");
            await Click(x=>x.Text=="Schools & perks");
            await Click(x=>x.Position.IsEqualApprox(new Vector2(34,142))); // Origin path
            var labels=panel!.FindChildren("*","Label",true,false).OfType<Label>()
                .Where(l=>!l.IsQueuedForDeletion()&&l.IsVisibleInTree()).Select(l=>l.Text).ToArray();
            Check(labels.Contains("First V    ·    "+j.TechniqueFor(12,false).Name) &&
                labels.Contains("Second V    ·    "+j.TechniqueFor(12,true).Name),"Origin card omitted stage-specific move");
            await Press(Key.F1);
            Check(j.ReleaseStyleGuide.Contains("First V · Resurrección: all attacks use Hakuda (+39%)") &&
                j.ReleaseStyleGuide.Contains("Second V · Segunda Etapa: all attacks use Zanjutsu (+2%)"),
                "Identity guide collapsed both V stages");

            // Actual release logic still uses the same two authoritative stats.
            release.Land(true,false,false,false);
            ActivateRelease();
            Check(Released&&!release.Segunda&&j.AttackStat(Discipline.Arts,Released,release.Segunda)==Discipline.Hakuda,
                "First V combat scaling changed");
            ActivateRelease();
            Check(Released&&release.Segunda&&j.AttackStat(Discipline.Arts,Released,release.Segunda)==Discipline.Zanjutsu,
                "Second V combat scaling changed");

            string save=ProjectSettings.GlobalizePath("user://build-stage-roundtrip.json");
            Check(j.Save(save),"Roundtrip isolated save");
            var copy=Journey.Load(save);
            Check(copy.UsingB&&copy.ActivePlan==edited&&copy.TrainingA==planA&&copy.SegundaEtapa&&
                copy.Aspect==ArrancarAspect.Toro&&copy.Level==level&&copy.Xp==xp&&copy.Coins==coins,
                "Existing save/progression roundtrip changed");
            GD.Print("BUILD STAGE CHECK COMPLETE B A/B draft/edit/equip/cancel; F1 and origin stage card; first V Hakuda second V Zanjutsu; exact save");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

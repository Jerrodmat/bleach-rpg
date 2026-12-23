using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class SignatureTrialCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/signature-trial-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated signature-trial-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckSignatureTrials).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckSignatureTrials()
    {
        static void Check(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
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
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        async Task Click(Func<Button,bool> match)
        {
            var b=Buttons().FirstOrDefault(match)??throw new InvalidOperationException("Missing actual button");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        Label Caption(Discipline stat,string expected)
        {
            Check(panel is TrainingMenu,"B did not open native TrainingMenu");
            var label=panel!.FindChildren("SignatureTrial"+stat,"Label",true,false).OfType<Label>()
                .FirstOrDefault(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion())
                ??throw new InvalidOperationException("Missing native trial label");
            Check(label.Text==expected,"Trial status mismatch: "+label.Text);
            Check(ThemeDB.FallbackFont.GetStringSize(label.Text,fontSize:label.GetThemeFontSize("font_size")).X<=label.Size.X+1,
                "Trial label overflows");
            return label;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://signature-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3}""");
            var next=Journey.Load(seed);
            Check(next.Level==60&&next.Awakened&&next.Cleared==3&&!next.OpeningActive,"Valid late-game journey");
            var look=Wardrobe.Starter(1);look.Name="Signature trial QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);
            body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();UpdateHud();
            var d=Discipline.Zanjutsu;
            int xp=j.Xp,coins=j.Coins,level=j.Level;
            Check(!j.RecordSignatureTrial(d,true,false,true).Changed,"Uninvested trial baseline unexpectedly advanced");
            GD.Print("SIGNATURE BASELINE Lv60 qualifying finisher with 0 equipped training earned 0/5.");

            await Press(Key.B);
            Caption(d,"Invest 8 · 0/5");
            Caption(Discipline.Hoho,"Invest 8 · 0/5");
            Caption(Discipline.Hakuda,"Invest 8 · 0/5");
            Caption(Discipline.Arts,"Invest 8 · 0/5");
            for(int i=0;i<8;i++)await Click(x=>x.Position.IsEqualApprox(new Vector2(932,201)));
            var pending=Caption(d,"Equip draft · 0/5");
            Check(pending.TooltipText.Contains("Equipped training: 0/8 required")&&
                !j.RecordSignatureTrial(d,true,false,true).Changed,"Uncommitted draft changed trial authority");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("A"));
            Check(panel==null&&j.ActivePlan.Points.Zanjutsu==8,"Equip exact draft");

            // Call the real progression authority for confirmed non-practice
            // actions. This is a menu/eligibility fixture, not an actual hit test.
            Check(j.RecordSignatureTrial(d,true,false,true).Changed,"Equipped trial eligibility");
            await Press(Key.B);
            Caption(d,"Ground finish · 1/5");
            // Showing the uninvested B draft does not alter the active A's trial.
            await Click(x=>x.Text=="Build B");Caption(d,"Ground finish · 1/5");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("B"));
            Check(j.ActiveTraining.Zanjutsu==0&&!j.RecordSignatureTrial(d,true,false,true).Changed,
                "Switch away must pause rather than erase the trial");
            await Press(Key.B);Caption(d,"Invest 8 · 1/5");
            await Click(x=>x.Text=="Build A");Caption(d,"Equip draft · 1/5");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("A"));

            j.SyncContract(8);
            Check(j.CombatPlan.Points.Zanjutsu==1&&j.CanTrainSignature(d),"Existing full-plan trial during sync");
            await Press(Key.B);
            var synced=Caption(d,"Ground finish · 1/5");
            Check(synced.TooltipText.Contains("full saved build"),"Sync explanation missing");
            await Click(x=>x.Text.Contains("Cancel"));
            j.SyncContract(0);
            for(int i=1;i<5;i++)Check(j.RecordSignatureTrial(d,true,false,true).Changed,"Qualifying trial completion");
            Check(j.AlternateUnlocked(d),"Alternate was not permanently learned");
            await Press(Key.B);Caption(d,"Anchor ready");
            // Cycle to first, then alternate using the real signature button.
            await Click(x=>x.Position.IsEqualApprox(new Vector2(988,194)));
            await Click(x=>x.Position.IsEqualApprox(new Vector2(988,194)));
            Caption(d,"Selected");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("A"));
            Check(j.ActiveSignature==TrainingSignature.Anchor&&j.Xp==xp&&j.Coins==coins&&j.Level==level,
                "UI changed cost, XP or selected gameplay signature");
            await Press(Key.B);await Click(x=>x.Text=="Build B");
            Caption(d,"Learned · needs 8");
            await Click(x=>x.Text.Contains("Cancel"));

            string save=ProjectSettings.GlobalizePath("user://signature-roundtrip.json");
            Check(j.Save(save),"Isolated save");
            var copy=Journey.Load(save);
            Check(copy.AlternateUnlocked(d)&&copy.ActiveSignature==TrainingSignature.Anchor&&
                copy.Level==level&&copy.Xp==xp&&copy.Coins==coins,"Trial/save regression");
            GD.Print("SIGNATURE TRIAL CHECK COMPLETE four native row labels; draft/equip/pause/resume/sync; select Anchor; exact save");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

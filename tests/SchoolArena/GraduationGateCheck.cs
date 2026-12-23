using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class GraduationGateCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/graduation-gate-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated graduation gate test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckGraduationGate).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckGraduationGate()
    {
        static void Check(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-graduation-senkaimon");
            GD.Print(post?"GRADUATION GATE POST MODE":"GRADUATION GATE BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=Journey.Begin(1);j.StartTestRun();
            Check(j.AcceptOpening()&&j.FinishOpeningFight().Length>0&&j.ReadStory(0,false).Length>0&&
                j.FinishOpeningFight().Length>0,"actual academy progression");
            j.OriginHit(0,1,false,false,1);j.OriginHit(1,1,false,false,2);j.OriginHit(0,3,false,false,1);
            Check(j.AcademyLesson,"completed sword forms");
            var trial=new BellflowerTrial(1);
            while(!trial.Won){trial.Tick(trial.Impact);Check(trial.Answer(),"lesson guard");}
            Check(j.AcceptBellflower(trial)&&j.ShowShikai,"real Shikai lesson complete");
            wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var expected=OpeningStart+new Vector3(0,0,-13);
            Check(passage.Position==expected&&!passage.Visible&&j.ShowShikai,
                "gate remains hidden until real graduation demonstration");
            int rings=passage.GetChildren().OfType<MeshInstance3D>().Count(x=>x.Mesh is TorusMesh);
            var model=passage.GetNodeOrNull<Node3D>("GraduationSenkaimon");
            if(post)
            {
                Check(model!=null && rings==0 && !model.IsVisibleInTree(),"new model replaces generic rings, obeys parent visibility");
                var left=model!.GetNode<Node3D>("LeftShoji");
                var right=model.GetNode<Node3D>("RightShoji");
                var leftPaper=left.GetNode<MeshInstance3D>("Paper");
                var rightPaper=right.GetNode<MeshInstance3D>("Paper");
                float innerL=left.Position.X+leftPaper.Mesh.GetAabb().End.X;
                float innerR=right.Position.X+rightPaper.Mesh.GetAabb().Position.X;
                Check(innerR-innerL is >1.25f and <1.55f,"readable physical open center gap");
                var lintel=model.GetNode<MeshInstance3D>("Frame/Eave");
                Check(lintel.Mesh.GetAabb().Size.X<4.8f&&lintel.Position.Y<4f,"bounded gate footprint");
                Check(left.GetNode<MultiMeshInstance3D>("Lattice").Multimesh.InstanceCount==28&&
                    right.GetNode<MultiMeshInstance3D>("Lattice").Multimesh.InstanceCount==28,"bounded two lattice batches");
                Check(model.GetNode<MeshInstance3D>("OpenLight").MaterialOverride is ShaderMaterial,
                    "central portal native shader");
                GD.Print($"GRADUATION GATE paper gap={innerR-innerL:F2}m, frame={lintel.Mesh.GetAabb().Size.X:F2}m, lattice batches=2");
            }
            else Check(model==null&&rings==3,"baseline original three generic torus rings");
            Check(passage.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                passage.FindChildren("*","CollisionShape3D",true,false).Count==0,"visual only, no new collider");
            ActivateRelease();await Frames(2);
            Check(!j.ShowShikai&&passage.Visible&&j.Opening==OpeningStep.Crossing,
                "real V demonstration reveals existing crossing");
            if(post)Check(model!.IsVisibleInTree(),"native attached model actually visible");
            body.Position=expected+Vector3.Back*2.1f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(2);
            Check(ClearTownPath(body.Position,expected)&&Near(expected)&&OpeningTarget==expected,
                "existing passage approach and exact interaction anchor");
            UpdateHud();
            Check(hud.Prompt.Contains("E")&&hud.Objective.Contains("Karakura"),"actual objective and arrival prompt");
            InteractOpening();await Frames(2);
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.Text.StartsWith("Enter Karakura"));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(4);
            Check(!j.OpeningActive&&j.Realm==0&&j.StoryReady,"actual travel and chapter readiness unchanged");
            Close();
            // Another origin keeps the already-existing generic passage; do
            // not impose Soul Reaper gear on a different canon path.
            j=Journey.Begin(2);j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();await Frames(4);
            Check(passage.GetNodeOrNull<Node3D>("GraduationSenkaimon")==null&&
                passage.GetChildren().OfType<MeshInstance3D>().Count(x=>x.Mesh is TorusMesh)==3,
                "other origin unchanged");
            GD.Print($"GRADUATION GATE {(post?"POST":"BASELINE")} COMPLETE");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

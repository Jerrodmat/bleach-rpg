using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class PlatformWayfindingCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/platform-wayfinding-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated platform wayfinding test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckPlatformWayfinding).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckPlatformWayfinding()
    {
        static void Check(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToArray();
        void Click(string label)=>Buttons().Single(b=>b.Text.StartsWith(label)).EmitSignal(Godot.Button.SignalName.Pressed);
        Journey Prepare(bool signal)
        {
            var state=Journey.Begin(4);
            state.StartTestRun();
            Check(state.AcceptOpening()&&state.FinishOpeningFight().Length>0&&
                state.ReadStory(0,signal).Length>0&&state.FinishOpeningFight().Length>0&&
                state.CrossOpening().Length>0&&state.ReadStory(1).Length>0,"valid origin story");
            state.OriginHit(1,1,false,false,2);
            state.OriginHit(0,1,false,false,2);
            state.OriginHit(2,1,false,false,2);
            Check(state.ReleaseUnlocked,"Last Link");
            if(signal)
            {
                for(int i=0;i<Journey.AttunementGoal;i++)state.TouchKeepsake(2,1,false,false);
                Check(state.StoryMastery,"real keepsake mastery prerequisite");
                // Players can clear the gate before answering Neri. Stage
                // this reachable route without inventing a quest state.
                state.Investigate();
                while(state.Kills<state.Goal)state.Defeat();
                Check(state.BossReady&&state.Defeat(true).Contains("Seireitei"),"first guardian");
                state.Travel(1);
            }
            else
            {
                state.Errands[0]=1;state.Errands[0]=2;
                Check(state.Collect(false).Contains("Memory restored")&&state.HasStub,
                    "actual Aya stub prerequisite");
            }
            Check(state.PlatformPending&&state.Platform==PlatformStage.Blank&&state.StoryChapter==2,
                "required rail puzzle, not optional destination");
            return state;
        }
        try
        {
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-platform-marker");
            GD.Print(post?"PLATFORM WAYFINDING POST MODE":"PLATFORM WAYFINDING BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            int tested=0;
            foreach(bool signal in new[]{false,true})
            {
                j=Prepare(signal);wardrobe=Wardrobe.Starter(4);Build();
                if(tested==0)SetupNetwork();
                await Frames(4);
                if(signal)
                {
                    foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
                    UpdateHud();
                    Check(hud.Tracked is { Target:StoryTarget.Gate }&&hud.Objective.Contains("Karakura")&&
                        hud.Bearing.Length>0&&GodotObject.IsInstanceValid(storyMarker)&&storyMarker!.Visible,
                        "existing cross-realm gate marker preserved");
                    body.Position=gatePos+Vector3.Back*1.3f;
                    body.ResetPhysicsInterpolation();await Frames(2);
                    Check(StoryPrompt().Contains("realm gate"),"actual gate interaction");
                    StoryInteract();await Frames(2);
                    Click("Human World  /  Karakura");await Frames(4);
                    Check(j.Realm==0&&j.PlatformPending,"returned through actual gate");
                    Close();
                }
                foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
                var start=new Vector3(0,0,10.5f);
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(2);
                void VerifyMarker(string stage)
                {
                    UpdateHud();
                    Check(hud.Tracked is { Heading:"Neri’s train" }&&hud.Objective.Contains("01")&&
                        j.PlatformPending&&townPin==null,"actual main platform quest without manual pin "+stage);
                    bool visible=GodotObject.IsInstanceValid(storyMarker)&&storyMarker!.Visible;
                    if(post)
                    {
                        Check(hud.Tracked?.Target.ToString()=="Platform"&&visible&&
                            Flat(storyMarker!.Position-PlatformSite).Length()<.02f&&
                            hud.Bearing==BearingTo(PlatformSite)&&hud.Objective.Contains("E"),
                            "actual marker/bearing resolve to live rail panel "+stage);
                    }
                    else Check(hud.Tracked?.Target==StoryTarget.None&&!visible&&hud.Bearing.Length==0&&
                        hud.Objective.Contains("J to pin"),"baseline missing marker requires manual pin "+stage);
                    GD.Print($"PLATFORM {signal} {stage} target={hud.Tracked?.Target} mark={visible} bearing={hud.Bearing} cue={hud.Objective}");
                }
                Check(railPanel!=null&&railPanel.Visible&&
                    Flat(railPanel.Position-PlatformSite).Length()<.01f,"actual installed rail panel");
                VerifyMarker("blank");
                body.Position=PlatformSite+Vector3.Back*1.25f;
                body.ResetPhysicsInterpolation();await Frames(2);
                UpdateHud();
                Check(AtPlatform&&StoryPrompt().Contains("rail panel"),"actual native arrival prompt");
                StoryInteract();await Frames(2);
                Click(signal?"·  ·      Short, short":"Turn the stamp toward me");
                await Frames(2);
                Check(j.Platform==PlatformStage.Found&&j.PlatformPending,"native puzzle correct");
                Close();
                body.Position=start;body.ResetPhysicsInterpolation();await Frames(2);
                VerifyMarker("found");
                body.Position=PlatformSite+Vector3.Back*1.25f;
                body.ResetPhysicsInterpolation();await Frames(2);
                Check(StoryPrompt().Contains("Answer the bracelet"),"actual reply interaction");
                StoryInteract();await Frames(2);
                Click(signal?"Four pulls. Remember":"Two pulls. I’m safe.");
                await Frames(2);
                Click(signal?"Send four pulls":"Send two pulls");
                await Frames(2);
                Check(j.Platform==(signal?PlatformStage.Joke:PlatformStage.Safe)&&!j.PlatformPending,
                    "existing reply and main gate resolution");
                Close();
                body.Position=start;body.ResetPhysicsInterpolation();await Frames(2);
                UpdateHud();
                Check(hud.Tracked?.Heading!="Neri’s train"&&
                    (signal?j.StoryReady&&hud.Tracked is { Heading:"Chapter 3" }:
                        hud.Tracked is { Target:StoryTarget.Clue }),"actual main story advances after reply");
                tested++;
            }
            GD.Print($"PLATFORM WAYFINDING {(post?"POST":"BASELINE")} COMPLETE {tested}/2");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

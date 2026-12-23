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
        static (Vector3[] V,Vector2[] Tags) Model(MeshInstance3D node,int tris)
        {
            Check(node.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1,"actual one authored clue surface "+node.Name);
            using var data=node.Mesh.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var tags=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var normals=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
            Check(v.Length==tris*3&&v.Length==tags.Length&&v.Length==normals.Length,
                $"actual clue art triangle count {node.Name} {v.Length/3}");
            for(int i=0;i<v.Length;i+=3)Check((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(normals[i])<-.98f,
                "actual clockwise clue geometry");
            return(v,tags);
        }
        void CheckClueArt(PlatformStage stage,bool ending=false)
        {
            Check(railPanel!=null&&world.PlatformClueKit==PlatformClueArt.Enabled&&paintedStage==stage&&paintedEnding==ending,
                "actual original story render owner and flag");
            var fitted=railPanel!.GetNodeOrNull<MeshInstance3D>("PlatformTicketReader");
            if(world.PlatformClueKit)
            {
                Check(fitted!=null&&fitted.Position==Vector3.Zero,"actual fitted reader at old clue anchor");
                var r=Model(fitted!,180);
                Check(r.V.Min(p=>p.Y)==0&&r.V.Max(p=>p.Y)>1.89f&&r.V.Max(p=>p.X)==.71f&&
                    r.Tags.Any(t=>t.X==3)&&r.V.Where((v,i)=>r.Tags[i].X==3).Max(v=>v.Z)<.185f&&
                    r.V.Where((v,i)=>r.Tags[i].X==2).Max(v=>v.Z)>.199f,
                    "actual reader recess and physical old panel proportions");
            }
            else Check(fitted==null,"actual old reader default");
            Check(panelLight.Position==new Vector3(0,1.83f,.18f)&&panelLight.Mesh is BoxMesh light&&
                light.Size==new Vector3(1.45f,.055f,.045f)&&
                railPanel.GetChildren().OfType<Label3D>().Any(l=>l.Text=="01    /    SERVICE"&&l.Position==new Vector3(0,1.62f,.19f)),
                "actual existing pulse and ordinary label unchanged");
            if(stage==PlatformStage.Blank){Check(platformTrace==null,"no clue before actual acquisition");return;}
            Check(platformTrace!=null&&platformTrace.GetChildren().OfType<Label3D>().Any(l=>l.Text=="00"&&l.Position==new Vector3(2,.02f,1.1f)),
                "actual previously authored second number on pavement");
            var trace=platformTrace!;
            var soles=trace.GetNodeOrNull<MeshInstance3D>("PlatformWetSoles");
            if(world.PlatformClueKit)
            {
                Check(soles!=null,"actual earned six wet soles");
                var s=Model(soles!,108);
                foreach(int row in new[]{0,1,2})foreach(int side in new[]{0,1})
                {
                    Vector3 pos=PrintPosition(row)+new Vector3(0,.030f,side==0?-.13f:.13f);
                    var foot=s.V.Where((q,i)=>s.Tags[i]==new Vector2(row,side)).ToArray();
                    Check(foot.Length==18*3&&foot.All(v=>Mathf.Abs(v.Y-pos.Y)<.001f&&Mathf.Abs(v.Z-pos.Z)<.056f)&&
                        foot.Min(v=>v.X-pos.X)<-.134f&&foot.Max(v=>v.X-pos.X)>.164f,
                        "actual six original directional shoe anchors/heel and toe geometry");
                }
            }
            else Check(soles==null,"actual old wet marks default");
            var lamps=trace.GetChildren().OfType<OmniLight3D>().ToArray();
            var lamp=trace.GetNodeOrNull<MeshInstance3D>("PlatformPaperLantern");
            var ribs=trace.GetNodeOrNull<MeshInstance3D>("PlatformLanternRibs");
            var chalk=trace.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Mesh is BoxMesh b&&b.Size.X==.04f).ToArray();
            if(stage==PlatformStage.Safe)
            {
                Check(lamps.Length==1&&lamps[0].Position==new Vector3(-1.16f,1.25f,.38f)&&lamps[0].OmniRange==3&&chalk.Length==0&&
                    trace.GetChildren().OfType<Label3D>().Any(l=>l.Text==(ending?"Neri\n"+wardrobe.Name:"Neri")),
                    "actual existing Safe branch light and name(s), no Joke marks");
                if(world.PlatformClueKit)
                {
                    Check(lamp!=null&&ribs!=null,"actual earned paper lamp and frame");
                    var shell=Model(lamp!,224);var frame=Model(ribs!,352);
                    Check(shell.V.Min(p=>p.Y)==.915f&&shell.V.Max(p=>p.Y)==1.745f&&shell.V.Max(v=>v.Z)<=.2351f&&
                        frame.Tags.Where(t=>t.X==3).Select(t=>t.Y).Distinct().Count()==6,
                        "actual curved lamp shell, six physical paper ribs, original text remains in front");
                }
                else Check(lamp==null&&ribs==null,"actual old box lamp default");
            }
            else Check(lamp==null&&ribs==null&&lamps.Length==0&&chalk.Length==(stage==PlatformStage.Joke?(ending?10:8):0),
                "actual no premature lamp and exact old four/five chalk tallies");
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
                VerifyMarker("blank");CheckClueArt(PlatformStage.Blank);
                body.Position=PlatformSite+Vector3.Back*1.25f;
                body.ResetPhysicsInterpolation();await Frames(2);
                UpdateHud();
                Check(AtPlatform&&StoryPrompt().Contains("rail panel"),"actual native arrival prompt");
                StoryInteract();await Frames(2);
                Click(signal?"—  ·      Long, short":"Hold the stamp toward the sign");
                await Frames(2);
                Check(j.Platform==PlatformStage.Blank&&j.PlatformPending,"actual wrong rail clue cannot progress");
                CheckClueArt(PlatformStage.Blank);
                Click(signal?"·  ·      Short, short":"Turn the stamp toward me");
                await Frames(2);
                Check(j.Platform==PlatformStage.Found&&j.PlatformPending,"native puzzle correct");
                CheckClueArt(PlatformStage.Found);
                var foundTrace=platformTrace;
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
                CheckClueArt(j.Platform);
                Check(!GodotObject.IsInstanceValid(foundTrace),"old discovered only trace retired after true branch choice");
                Close();
                body.Position=start;body.ResetPhysicsInterpolation();await Frames(2);
                UpdateHud();
                Check(hud.Tracked?.Heading!="Neri’s train"&&
                    (signal?j.StoryReady&&hud.Tracked is { Heading:"Chapter 3" }:
                        hud.Tracked is { Target:StoryTarget.Clue }),"actual main story advances after reply");
                // Presentation-only legal progression API staging for the
                // ending look, distinct from the actual native menu clue and
                // from FirstRealmSmoke's separately played full campaign.
                void AdvanceGuardian()
                {
                    j.Investigate();while(j.Kills<j.Goal)j.Defeat();
                    Check(j.BossReady&&j.Defeat(true).Contains("defeated"),"legal ending guardian stage");
                }
                if(j.Cleared==0)AdvanceGuardian();
                Check(j.ReadStory(2).Length>0&&j.StoryChapter==3,"legal next chapter");
                j.Travel(1);j.Errands[1]=1;j.Errands[1]=2;
                Check(j.Collect(false).Contains("Memory restored"),"legal Ren seal stage");
                AdvanceGuardian();
                Check(j.ReadStory(3).Length>0&&j.StoryChapter==4,"legal final chapter");
                if(!j.StoryMastery)for(int i=0;i<Journey.AttunementGoal;i++)j.TouchKeepsake(2,1,false,false);
                j.Travel(2);AdvanceGuardian();
                Check(j.ReadStory(4).Length>0&&j.StoryChapter==Journey.StoryLength,"legal actual story ending");
                j.Travel(0);var retiredPanel=railPanel;Build();await Frames(4);
                Check(j.Realm==0&&!GodotObject.IsInstanceValid(retiredPanel),"actual new world owner on earned ending");
                CheckClueArt(j.Platform,true);
                GD.Print($"PLATFORM CLUE ACTUAL {signal} native wrong/correct/choice and legal ending presentation stage={j.Platform}");
                tested++;
            }
            GD.Print($"PLATFORM WAYFINDING {(post?"POST":"BASELINE")} COMPLETE {tested}/2");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class RealmChapterCueCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/realm-chapter-cue-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated realm chapter cue test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckRealmChapterCue).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckRealmChapterCue()
    {
        static void Check(bool pass,string msg)
        {
            if(!pass)throw new InvalidOperationException(msg);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToArray();
        void Click(Button button)=>button.EmitSignal(Godot.Button.SignalName.Pressed);
        Journey AtFirstGate(int route)
        {
            var state=Journey.Begin(route);
            state.StartTestRun();
            if(route!=3)Check(state.AcceptOpening(),"briefing "+route);
            Check(state.FinishOpeningFight().Length>0,"opening hunt "+route);
            Check(state.ReadStory(0,false).Length>0,"story echo "+route);
            Check(state.FinishOpeningFight().Length>0,"opening ambush "+route);
            if(route==1)
            {
                state.OriginHit(0,1,false,false,1);
                state.OriginHit(1,1,false,false,2);
                state.OriginHit(0,3,false,false,1);
                var trial=new BellflowerTrial(1);
                while(!trial.Won){trial.Tick(trial.Impact);Check(trial.Answer(),"academy lesson");}
                Check(state.AcceptBellflower(trial),"learn Shikai");
                var demonstration=new ReleaseState();
                demonstration.Land(true,false,false,false);
                Check(demonstration.Start()&&state.DemonstrateShikai(demonstration),"show Shikai");
            }
            Check(state.CrossOpening().Length>0&&state.Realm==0,"Karakura crossing "+route);
            Check(state.ReadStory(1).Length>0,"chapter two "+route);
            if(route==2)
            {
                state.OriginHit(1,1,false,false,12);
                state.OriginHit(0,1,true,false,2);
                state.OriginHit(2,1,false,false,3);
            }
            else if(route==3)
            {
                state.OriginHit(0,1,true,false,1);
                state.OriginHit(0,1,false,false,1);
                state.OriginHit(2,1,false,false,1);
            }
            else if(route==4)
            {
                state.OriginHit(1,1,false,false,3);
                state.OriginHit(0,1,false,false,1);
                state.OriginHit(2,1,false,false,2);
            }
            else if(route==5)
            {
                state.OriginHit(1,1,false,false,3);
                state.OriginHit(2,1,false,false,2);
                state.OriginHit(0,1,true,false,1);
                var inactive=new ReleaseState();
                Check(state.BeginArrancarQuest(),"first price quest");
                Check(state.RecordArrancarHit(1,false,false,false,10,inactive)&&
                    state.RecordArrancarHit(0,false,true,false,1,inactive)&&
                    state.ClaimArrancarQuest(),"earn Resurrección");
            }
            Check(state.OriginComplete&&state.ReleaseUnlocked,"each origin earned first release "+route);
            // These are the exact public errand state transitions used by the
            // courier interact menu and memory pickup. Collect owns reward.
            state.Errands[0]=1;state.Errands[0]=2;
            Check(state.Collect(false).Contains("Memory restored"),"Aya errand");
            if(route==4)
                Check(state.UncoverPlatform(PlatformInput.StampIn)&&state.AnswerPlatform(PlatformStage.Safe),
                    "required Fullbring rail chapter");
            Check(state.Investigate().Contains("Found"),"cracked bell");
            while(state.Kills<state.Goal)state.Defeat();
            Check(state.BossReady,"Tollkeeper ready "+route);
            Check(state.Defeat(true).Contains("Seireitei")&&state.Cleared==1&&
                state.StoryReady&&state.StoryChapter==2,"first guardian and chapter 3 ready "+route);
            return state;
        }
        try
        {
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-chapter-primary");
            GD.Print(post?"REALM CHAPTER POST MODE":"REALM CHAPTER BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            int tested=0;
            foreach(int route in new[]{1,2,3,4,5})
            {
                j=AtFirstGate(route);
                wardrobe=Wardrobe.Starter(route);Build();
                if(tested==0)SetupNetwork();
                await Frames(4);
                foreach(var foe in foes){foe.Hp=0;foe.A.Root.Hide();}
                body.Position=new(0,0,10.5f);
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(2);
                UpdateHud();
                string optional=j.PendingReleaseQuest;
                Check(hud.Tracked is { Heading:"Chapter 3" }&&hud.Objective.Contains("Read"),
                    "ready main chapter actual HUD "+route);
                Check(post?hud.Objective.Contains("J   ·   Read")&&hud.PendingReleaseQuest.Length==0:
                    !hud.Objective.Contains("J   ·   Read")&&hud.PendingReleaseQuest==optional,
                    "main vs optional HUD direction "+route);
                GD.Print($"REALM CHAPTER {route} HUD={hud.Objective} optional={hud.PendingReleaseQuest}");
                JourneyOverview();await Frames(2);
                var buttons=Buttons();
                string newAction=$"Read chapter 3   ·   {j.SceneAt(2).Title}";
                string oldAction=j.StoryLabel;
                string wanted=post?newAction:oldAction;
                Check(buttons.Count(b=>b.Text==wanted)==1,"single ready chapter entry");
                int chapterIndex=Array.FindIndex(buttons,b=>b.Text==wanted);
                Check(post?chapterIndex==0:chapterIndex>0,"main chapter ordering "+route);
                // Preserve all actual optional quest entries for the origins that
                // have them. In post, they stay below the story button.
                if(optional.Length>0)
                    Check(buttons.Any(b=>b.Text.Contains(optional)&&b.Text!=wanted)&&
                        j.PendingReleaseQuest==optional,"optional quest not removed or accepted");
                GD.Print($"REALM CHAPTER {route} button={chapterIndex} first={buttons[0].Text}");
                Click(buttons[chapterIndex]);await Frames(2);
                var choice=Buttons().Single(b=>b.Text==j.SceneAt(2).First);
                int coins=j.Coins;
                Click(choice);await Frames(2);
                Check(j.StoryChapter==3&&j.Coins==coins+j.GiftAt(2).Coins&&
                    j.Cleared==1&&j.Realm==0,"story choice, normal reward, realm unchanged");
                Close();
                UpdateHud();
                Check(hud.Tracked is { Target:StoryTarget.Gate }&&hud.Objective.Contains("Seireitei"),
                    "primary route now actually points to next realm "+route);
                // Travel via the actual gate menu, not directly via state.
                body.Position=gatePos+Vector3.Back*1.3f;body.ResetPhysicsInterpolation();await Frames(2);
                Check(StoryPrompt().Contains("realm gate"),"native crossing interaction prompt");
                StoryInteract();await Frames(2);
                Click(Buttons().Single(b=>b.Text.StartsWith("Soul Society  /  Seireitei")));
                await Frames(4);
                Check(j.Realm==1&&j.Cleared==1&&j.StoryChapter==3,"real gate arrived Seireitei");
                Close();UpdateHud();
                Check(hud.Tracked is { Target:StoryTarget.Courier }&&hud.Objective.Contains("Ren"),
                    "actual next quest Ren in correct realm "+route);
                GD.Print($"REALM CHAPTER {route} next={hud.Objective} realm={j.Realm}");
                tested++;
            }
            GD.Print($"REALM CHAPTER {(post?"POST":"BASELINE")} COMPLETE {tested}/5");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class OuterRoadCompanyCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/outer-road-smoke");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated outer-road-smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(CheckOuterRoadCompany).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckOuterRoadCompany()
    {
        string stage="start";bool walking=false;
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException(text);}
        static void KeyState(Key k,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=k,Pressed=pressed});
        static void Tap(Key k){KeyState(k,true);KeyState(k,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        async Task Wait(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void StageApproach(Vector3 p,string why)
        {
            Walk(false);if(focus!=null)ToggleFocus();
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+why+" "+p);
        }
        void Click(string prefix)
        {
            Need(panel!=null,"actual menu "+prefix);
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(x=>x.IsVisibleInTree()&&!x.Disabled&&x.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            Need(b.Length==1,"single menu choice "+prefix);
            b[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task FollowLead(Actor lead,int frames,Func<bool> done,bool beside=false)
        {
            for(int n=0;n<frames&&!done();n++)
            {
                // The existing scout route runs north/south at x=+7.21m.
                // Walk on its inward side rather than directly down the
                // NPC/camera line. Read the native scheduled position,
                // never set either position or advance the scene directly.
                var goal=beside&&roadWalkEligible[1]?roadWalkAt[1]+Vector3.Left*2.4f:lead.Pos;
                Vector3 delta=Flat(goal-body.Position);
                if(delta.Length()>(beside?.8f:2.4f)&&delta.Length()<48)
                {yaw=Facing(delta);Walk(true);}
                else Walk(false);
                if(beside&&n%120==0)GD.Print($"ROAD FOLLOW n={n} scene={roadWalk} progress={roadWalkDistance:F2} away={roadWalkAway:F2} eligible={roadWalkEligible[1]} visible={lead.Root.Visible} step={roadSteps[1]} combat={MovementCombat} player={body.Position} route={roadWalkAt[1]}");
                await Wait(1);
            }
            Walk(false);
            Need(done(),$"actual approach/follow reached; distance={lead.Pos.DistanceTo(body.Position)} scene={roadWalk} progress={roadWalkDistance:F2} away={roadWalkAway:F2} eligible={roadWalkEligible[1]} step={roadSteps[1]} combat={MovementCombat} line={roadWalkLine}");
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            for(int realm=1;realm<=2;realm++)
            {
                stage="realm gate "+realm;
                if(j.Realm!=realm)
                {
                    StageApproach(gatePos+Vector3.Back*1.8f,"existing realm gate");
                    await Wait(8);Tap(Key.E);await Wait(4);
                    Click(realm==1?"Soul Society":"Hueco Mundo");await Wait(10);
                    Need(j.Realm==realm,"real realm crossing");Close();
                }
                var record=(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter);
                stage="outer approach "+realm;
                Need(spiritTravelers.Count==3&&roadCompanion!=null,"bounded 3+1 actor pool");
                var (x,z,_)=SpiritRoutes[1].At(WorldTime,640,640);
                StageApproach(new Vector3(x,0,z+10),"outer cell approach");
                await Wait(16);
                var lead=spiritTravelers[1];
                Need(OuterRoad(lead.Pos)&&lead.Root.Visible,"actual remote traveler");
                // Wait for real path movement; neither NPC nor avatar is
                // teleported once the initial outer-cell approach is staged.
                bool sawCompanion=roadCompanion!.Root.Visible;
                Vector3 start=lead.Pos;
                for(int i=0;i<420&&lead.Pos.DistanceTo(start)<.5f;i++)
                {
                    sawCompanion|=roadCompanion.Root.Visible;await Wait(1);
                }
                Need(lead.Pos.DistanceTo(start)>=.5f&&sawCompanion,"actual paired group walks");
                await FollowLead(lead,600,()=>NearSpiritTraveler()==1);
                stage="road conversation "+realm;
                Need(SpiritTravelerPrompt().StartsWith("E Speak with"),"actual outer conversation prompt");
                Tap(Key.E);await Wait(5);
                Need(roadTalk==1&&roadTalkPanel==panel,"native E opens courier conversation");
                var stopped=lead.Pos;
                await Wait(70);
                Need(lead.Pos.DistanceTo(stopped)<.15f,"actual travel pause while talking");
                stage="walk-along "+realm;
                Click("Walk with ");await Wait(2);
                Need(roadWalk==1&&panel==null,"actual walk-with action");
                // Real movement input follows the moving couple for its
                // first and second conversation beats, without any warp.
                await FollowLead(lead,1800,()=>roadWalkDistance>=12.1f&&roadWalkLine==RoadVoice(1).WalkEnd&&roadAside!.Visible,true);
                Need(roadAside!.Visible&&roadAside.Text==RoadVoice(1).WalkEnd,"actual final conversation beat");
                GD.Print($"ROAD COMPANY {realm} walked {roadWalkDistance:F1}m, dialogue={roadAside.Text}");
                stage="leave company "+realm;
                // Walk away along the road, not into the dunes/lots.
                yaw=Facing(-Vector3.Back*roadDirections[1]);
                Walk(true);
                for(int i=0;i<300&&roadWalk>=0;i++)await Wait(1);
                Walk(false);Need(roadWalk<0,"walking away ends temporary scene");
                Need((j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter)==record,"ambient no quest/reward mutation");
            }
            GD.Print("WORLD-02 OUTER ROAD COMPANY COMPLETE, both spirit realms, actual pause, walk and dialogue, no save reward");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("ROAD COMPANY FAILED "+stage+": "+ex);GetTree().Quit(1);}
        finally{Walk(false);}
    }
}

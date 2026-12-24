using Godot;
using System.IO;
namespace Adventure;

public partial class PaleCourtGateGuideCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pale-court-gate-guide-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Pale Court gate guide profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckPaleCourtGateGuide();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckPaleCourtGateGuide()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Pale Court gate guide: "+why);}
        var held=new HashSet<Key>();string phase="frontier";
        void KeyState(Key key,bool state)
        {
            if(state?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=state});
        }
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Wait(1);KeyState(key,false);await Wait(4);}
        async Task Click(string text)
        {
            Need(panel!=null,"actual live existing menu "+text);
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(6);
        }
        static Journey Frontier()
        {
            var j=new Journey();j.Choose(1);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            for(int realm=0;realm<2;realm++)
            {
                j.Investigate();for(int k=0;k<j.Goal;k++)j.Defeat();j.Defeat(true);j.Travel(realm+1);
            }
            j.Investigate();
            Need(j.Realm==2&&j.TrailAvailable&&!j.NeedsClue&&j.RealmVisitStep(2)==0,"original legal Hueco frontier");
            return j;
        }
        async Task Place(RealmVisit visit)
        {
            // Only setup before first and second actual E interactions, same
            // legal setup point as the original baseline. After Ribs all
            // flight, landing and gate passage use actual player input.
            var p=visit.Point+Vector3.Back*2.25f;
            world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(12);Need(Near(visit.Point)&&body.IsOnFloor(),"native existing grounded setup "+visit.Name);
        }
        async Task Melody(int site,bool wrong)
        {
            var visit=RealmVisits.For(2)[site];
            Need(NearVisit()==site&&j.RealmVisitStep(2)==site&&RealmVisitPrompt()=="E "+visit.Prompt,
                "actual existing next visit");
            await Tap(Key.E);await Click(visit.Action);
            if(wrong){await Click("Middle");Need(j.RealmVisitStep(2)==site&&panel!=null,"wrong note remains uncredited");}
            string[] labels=["Low","Middle","High"];
            for(int n=0;n<=site;n++)await Click(labels[DuneMelody.Note(n)]);
            Need(j.RealmVisitStep(2)==site+1&&panel!=null,"actual native melody completion "+site);
            Close();await Wait(5);
        }
        bool HasSignal(Vector3 point,Color tone)
        {
            var local=Flat(point-body.Position).Rotated(Vector3.Up,-yaw);
            return hud.Sensing&&hud.Signals.Any(s=>s.Tint==tone&&s.Strong&&s.Offset.DistanceTo(new Vector2(local.X,local.Z))<.016f);
        }
        async Task SenseAt(Vector3 point,Color color,string hint)
        {
            KeyState(Key.Q,true);await Wait(7);
            Need(HasSignal(point,color)&&hud.PaleCourtGateHint==hint,
                $"actual Q signal={point} color={color} expected gate hint='{hint}' got '{hud.PaleCourtGateHint}'");
            KeyState(Key.Q,false);await Wait(4);
        }
        async Task MapPin(string text)
        {
            await Tap(Key.Z);Need(panel?.Name=="KarakuraMap","actual Z map");
            await Click(text);Need(panel==null,"actual selected destination closes map");
        }
        try
        {
            bool enabled=OS.GetCmdlineUserArgs().Contains("--pale-court-gate-guide");
            Need(PaleCourtGateGuideRequested==enabled,"actual default-off/explicit opt-in");
            var state=Frontier();var look=Wardrobe.Starter(1);look.Name="Pale gate guide QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("isolated character archive");
            EnterJourney(slot,state,look);await Wait(14);Close();await Wait();
            var visits=RealmVisits.For(2);var goal=visits[2].Point;var legal=new Vector3(38,0,-91.75f);
            var main=(j.Cleared,j.StoryChapter,j.Kills);int coins=j.Coins;
            Need(PaleCourtGateApproach(goal)==null,"actual first story phase unchanged");
            // Source decision-table negatives without injecting a real
            // network peer or pretending an online session ran.
            Need(PaleCourtGateRoute(legal,goal,true,2,2,true,true)?.Point==PaleGateLane&&
                PaleCourtGateRoute(legal,goal,false,2,2,true,true)==null&&
                PaleCourtGateRoute(legal,goal,true,2,2,false,true)==null&&
                PaleCourtGateRoute(legal,goal,true,2,2,true,false)==null&&
                PaleCourtGateRoute(legal,goal,true,2,1,true,true)==null&&
                PaleCourtGateRoute(legal,goal,true,2,3,true,true)==null&&
                PaleCourtGateRoute(legal,goal,true,1,2,true,true)==null&&
                PaleCourtGateRoute(legal,visits[0].Point,true,2,2,true,true)==null&&
                PaleCourtGateRoute(new(38,0,-109),goal,true,2,2,true,true)==null&&
                PaleCourtGateRoute(new(0,0,-126),goal,true,2,2,true,true)==null,
                "exact no-guide guards disabled/airborne/non-solo/other realm/phase/goal/outside tested corridor/inside arch");
            await Place(visits[0]);await Melody(0,true);
            Need(PaleCourtGateApproach(goal)==null,"actual second story phase unchanged");
            await Place(visits[1]);await Melody(1,true);
            Need(j.RealmVisitStep(2)==2&&j.Coins==coins&&main==(j.Cleared,j.StoryChapter,j.Kills),
                "original real first two melody receipts and no early reward");
            phase="actual Q unpinned and independent map pins";
            await SenseAt(enabled?PaleGateLane:goal,VisitColour,enabled?"West path · Main gate":"");
            await MapPin("2    Quartz Hollow");
            Need(townPin?.Point==visits[0].Point&&MapApproach(townPin!.Value).Point==visits[0].Point&&MapApproach(townPin.Value).Hint=="",
                "actual unrelated green map destination unchanged");
            await SenseAt(visits[0].Point,new("96ffac"),"");
            await MapPin("4    Las Noches · Pale Court");
            Need(townPin?.Point==goal&&MapApproach(townPin!.Value).Point==(enabled?PaleGateLane:goal),
                "actual final map pin unchanged while optional guide chooses intermediate");
            if(!enabled)
            {
                await SenseAt(goal,new("96ffac"),"");
                Need(trackedMapGoal==goal&&MapApproach(townPin!.Value).Hint.Length==0&&j.RealmVisitStep(2)==2&&j.Coins==coins,
                    "actual old Q/Z/HUD direct, no quest or saved state mutation");
                GD.Print("WORLD54 PALE COURT GUIDE OFF PASS original actual Q/Z/HUD direct and unrelated pin/old story unchanged");
                GetTree().Quit();return;
            }
            Need(MapApproach(townPin.Value).Caption=="Via main gate"&&trackedMapGoal==PaleGateLane&&
                hud.Objective.Contains("West path · Main gate"),"actual HUD stage and caption");
            await SenseAt(PaleGateLane,new("96ffac"),"West path · Main gate");
            await Tap(Key.Z);
            Need(panel?.Name=="KarakuraMap"&&townPin?.Point==goal,"actual reopened map preserves final selection");
            string caption="Tracking   /   "+townPin!.Value.Name+"   ·   "+MapApproach(townPin.Value).Caption;
            Need(ThemeDB.FallbackFont.GetStringSize(caption,fontSize:16).X<=425,
                "actual guide map footer fits existing left-side available width");
            await Tap(Key.Z);Need(panel==null&&townPin?.Point==goal,"actual close map preserves final selection");
            phase="actual flight bypass and landing";
            var launch=body.Position;await Tap(Key.F);Need(Flying&&MapApproach(townPin!.Value).Point==goal,"actual F flight bypasses ground guide");
            KeyState(Key.Space,true);for(int n=0;n<80&&body.Position.Y<2;n++)await Wait(1);KeyState(Key.Space,false);await Wait(5);
            Need(Flying&&body.Position.Y>1.2f&&MapApproach(townPin.Value).Point==goal,"actual airborne direct original point");
            KeyState(Key.Ctrl,true);for(int n=0;n<300&&Flying;n++)await Wait(1);KeyState(Key.Ctrl,false);await Wait(12);
            Need(!Flying&&body.IsOnFloor()&&Flat(body.Position-launch).Length()<.3f&&
                MapApproach(townPin!.Value).Point==PaleGateLane,"actual grounded return restores tested guide");
            phase="actual W follows live guide";
            var points=new List<Vector3>();var previous=body.Position;float length=0,height=0;int air=0,sideHits=0,frames=0;
            for(;frames<2800&&townPin!=null;frames++)
            {
                var approach=MapApproach(townPin.Value);
                if(points.Count==0||points[^1]!=approach.Point)
                {
                    points.Add(approach.Point);
                    GD.Print($"PALE GUIDE actual route stage {points.Count} target={approach.Point} hint={approach.Hint} at={body.Position}");
                    Need(townPin.Value.Point==goal&&j.RealmVisitStep(2)==2&&j.Coins==coins,
                        "no intermediate final pin/old quest/reward mutation");
                }
                var direction=Flat(approach.Point-body.Position);
                if(direction.LengthSquared()>.0001f)yaw=Facing(direction);
                KeyState(Key.W,true);await Wait(1);
                length+=Flat(body.Position-previous).Length();previous=body.Position;
                height=Mathf.Max(height,Mathf.Abs(body.Position.Y));if(!body.IsOnFloor())air++;
                for(int n=0;n<body.GetSlideCollisionCount();n++)
                {
                    using var contact=body.GetSlideCollision(n);
                    if(contact.GetCollider() is StaticBody3D&&Mathf.Abs(contact.GetNormal().Y)<.4f)sideHits++;
                }
            }
            KeyState(Key.W,false);await Wait(10);
            Need(points.SequenceEqual(new[]{PaleGateLane,PaleGateThrough,goal})&&townPin==null&&NearVisit()==2&&Near(goal)&&
                body.IsOnFloor()&&!Flying&&air==0&&sideHits==0&&height<.14f&&length>100&&length<122&&j.RealmVisitStep(2)==2&&j.Coins==coins,
                $"actual continuous W route live intermediate stages and only original final arrival, length={length} air={air} hits={sideHits} height={height} frames={frames} points={string.Join(";",points)} at={body.Position}");
            phase="actual original final E ritual and disk";
            await Melody(2,true);
            Need(j.RealmVisitStep(2)==3&&j.TrailComplete&&j.BossReady&&j.Coins==coins+15&&main==(j.Cleared,j.StoryChapter,j.Kills)&&PaleCourtGateApproach(goal)==null,
                "old actual finale/reward/complete fallback exact");
            var archive=characters.List(()=>Wardrobe.Starter(1)).Single(s=>s.Path==slot);
            Need(archive.Journey.RealmVisitStep(2)==3&&archive.Journey.Coins==coins+15,"actual old isolated archive");
            GD.Print($"WORLD54 PALE COURT GUIDE ON PASS actual Q/Z/HUD 3 waypoint stages, real F bypass/land, grounded continuous W {length:F2}m air={air} wall={sideHits}, original ritual+15 coins and archive");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("WORLD54 GUIDE "+phase+" "+e);GetTree().Quit(1);}
        finally{foreach(var key in held.ToArray())KeyState(key,false);}
    }
}

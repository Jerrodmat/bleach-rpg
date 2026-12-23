using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class StoryChoiceCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/story-choice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated story-choice-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckStoryChoice();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckStoryChoice()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&pred(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        bool LabelHas(string text)=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&n.Text.Contains(text));
        void Place(Vector3 p){world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
        void ChoiceContent(int page)
        {
            Need(panel?.Name=="StoryChoice","Actual choice sheet from E/J");
            var scene=j.SceneAt(page);var gift=j.GiftAt(page);
            Need(Find<Label>("StoryChoiceReward").Text.Contains($"+{gift.Coins} coins"),"Exact common choice reward");
            for(int id=0;id<2;id++)
            {
                bool second=id==1;var talent=page==0?second?Talent.Edge:Talent.Mercy:second?Talent.Patrol:Talent.Archive;
                var perk=Passive.Book[(int)talent];
                Need(Find<Label>("StoryConsequence"+id).Text==j.StoryConsequence(page,second)&&
                    Find<Label>("StoryPassive"+id).Text.EndsWith(perk.Name)&&Find<Label>("StoryPassiveEffect"+id).Text==perk.Effect&&
                    Find<Button>("StoryAnswer"+id).Text==(second?scene.Second:scene.First),
                    "Actual dialogue, permanent branch and correct perk");
            }
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("StoryChoiceGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive choices");
            var bounds=scroll.GetGlobalRect();var a=Find<PanelContainer>("StoryChoiceCard0").GetGlobalRect();
            var b=Find<PanelContainer>("StoryChoiceCard1").GetGlobalRect();
            Need(a.Position.X>=bounds.Position.X-.5f&&a.End.X<=bounds.End.X+.5f&&b.Position.X>=bounds.Position.X-.5f&&
                b.End.X<=bounds.End.X+.5f&&(columns==2?b.Position.X>=a.End.X:b.Position.Y>=a.End.Y),
                "Native two nonoverlapping choice cards");
            for(int id=0;id<2;id++)
            {
                var detail=Find<Label>("StoryPassiveEffect"+id);var consequence=Find<Label>("StoryConsequence"+id);
                var button=Find<Button>("StoryAnswer"+id);
                Need(detail.GetThemeFontSize("font_size")>=16&&consequence.GetThemeFontSize("font_size")>=16&&
                    detail.GetGlobalRect().End.Y<=button.GetGlobalRect().Position.Y&&
                    consequence.GetGlobalRect().End.Y<=button.GetGlobalRect().Position.Y&&
                    button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8,
                    "Material consequences appear before explicit action and fit");
            }
            GD.Print($"STORY CHOICE GRID {width}x{height} columns {columns}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // Two genuine new origins go through actual E briefing, first
            // accepted hit, Echo interaction, preview and explicit answer.
            for(int example=0;example<2;example++)
            {
                int route=example==0?4:2;bool second=example==1;
                var next=Journey.Begin(route);var look=Wardrobe.Starter(route);look.Name="Story choice QA "+route;
                string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
                EnterJourney(slot,next,look);await Frames();
                Place(OpeningTarget+Vector3.Back*1.5f);await Press(Key.E);
                await Click(b=>b.Text=="Go after the Hollow");
                Need(j.Opening==OpeningStep.Hunt,"Actual accepted briefing");
                var enemy=foes[^1];var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(enemy.A.Pos+v*2,enemy.A.Pos));
                Need(dir!=Vector3.Zero,"Actual first hunt lane");
                Place(enemy.A.Pos+dir*2);focus=enemy;yaw=Facing(-dir);enemy.Hp=1;energy=100;recovery=dodge=0;guard=false;cooldown[0]=0;
                await Press(Key.Key1);
                Need(j.Opening==OpeningStep.Echo&&j.StoryChapter==0&&!j.Awakened&&j.ActiveTalent==Talent.None,"Actual hunter defeated; Echo before choice");
                Place(OpeningTarget+Vector3.Back*1.5f);
                int coins=j.Coins,xp=j.Xp;
                await Press(Key.E);ChoiceContent(0);
                Need(Find<Label>("StoryChoicePassiveRule").Text.Contains("equips with your answer"),"Actual auto-equipped first passive only after answer");
                for(int id=0;id<2;id++)
                {
                    int art=new RelicDrain(id==1).BreakArt;
                    Need(Find<Label>("StoryRescue"+id).Text.Contains($"{art}   {Journey.ArtName(route,art-1)}")&&
                        Find<Label>("StoryRescue"+id).Text.Contains($"{RelicDrain.Window:0.#} s"),"Actual future awakened rescue art and window");
                }
                await Layout(1280,720,2);await Layout(820,620,1);
                var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
                Need(j.StoryChapter==0&&j.Opening==OpeningStep.Echo&&j.Coins==coins&&j.Xp==xp&&
                    j.ActiveTalent==Talent.None&&saved.StoryChapter==0&&saved.Opening==OpeningStep.Echo,
                    "Preview changes neither real branch nor archive");
                await Press(Key.Escape);
                Need(panel==null&&j.Opening==OpeningStep.Echo,"Later/Escape does not select");
                await Press(Key.E);ChoiceContent(0);
                await Click(b=>b.Name=="StoryAnswer"+(second?1:0));
                Need(panel==null&&j.StoryChapter==1&&j.SecondAnswer(0)==second&&j.Opening==OpeningStep.Ambush&&j.Awakened&&
                    j.ActiveTalent==(second?Talent.Edge:Talent.Mercy)&&j.Coins==coins+j.GiftAt(0).Coins&&j.Xp==xp&&
                    drain!=null&&drain.BreakArt==(second?1:2)&&foes[^1].WorldId==(second?3:4),
                    "Real explicit answer, original reward, awakening, passive and distinct ambush");
                saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
                Need(saved.SecondAnswer(0)==second&&saved.ActiveTalent==j.ActiveTalent&&saved.Coins==j.Coins&&saved.Opening==OpeningStep.Ambush,
                    "Actual chosen branch saved exactly once");
                GD.Print($"STORY OPENING CHOICE PASS route={route} answer={second} passive={j.ActiveTalent} drain={drain!.BreakArt}");
            }
            // Legal returning player at the next branching chapter. A prior
            // passive is already equipped, so the new choice must not equip it.
            string path=ProjectSettings.GlobalizePath("user://story-choice-chapter3.json");
            File.WriteAllText(path,"""{"Route":2,"Awakened":true,"Level":5,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"Cleared":1,"Errands":[3,0,0],"Examined":[true,false,false],"ChosenTalent":2}""");
            var continued=Journey.Load(path);
            Need(continued.StoryChapter==2&&continued.StoryReady&&continued.ActiveTalent==Talent.Mercy&&!continued.Unlocked(4),
                "Legal next branch with existing passive");
            var other=Wardrobe.Starter(2);other.Name="Story continuation QA";
            string archive=characters.Create(continued,other)??throw new InvalidOperationException("Isolated continuation slot");
            EnterJourney(archive,continued,other);await Frames();Place(mentorPos+Vector3.Back);UpdateHud();
            int priorCoins=j.Coins,priorXp=j.Xp;
            await Press(Key.J);await Click(b=>b.Text.StartsWith("Read chapter 3"));
            ChoiceContent(2);
            Need(Find<Label>("StoryChoicePassiveRule").Text.Contains("current passive stays equipped")&&
                LabelHas("fourth core art unlocks at level 6")&&
                !panel!.FindChildren("StoryRescue0","",true,false).Any(),"Actual chapter3 unlock caveat, no irrelevant opening bonus");
            await Layout(1280,720,2);await Layout(820,620,1);
            await Click(b=>b.Name=="StoryAnswer1");
            Need(j.StoryChapter==3&&j.SecondAnswer(2)&&j.HasTalent(Talent.Patrol)&&j.ActiveTalent==Talent.Mercy&&
                j.Coins==priorCoins+j.GiftAt(2).Coins&&j.Xp==priorXp+j.GiftAt(2).Xp&&j.StoryGoal.Contains("T   ·   Join a faction"),
                "Actual next choice preserves existing passive, earns only original gift, sets real next faction path");
            var copy=ExistingCharacters().Single(s=>s.Path==archive).Journey;
            Need(copy.StoryChapter==3&&copy.SecondAnswer(2)&&copy.ActiveTalent==Talent.Mercy,"Actual later branch persists");
            await Press(Key.J);await Click(b=>b.Text=="Story & chapter history");
            var scene=j.SceneAt(2);await Click(b=>b.Text.Contains("Read again")&&b.Text.Contains(scene.Title));
            Need(panel?.Name!="StoryChoice"&&LabelHas("You   /   "+scene.Second)&&
                !panel!.FindChildren("StoryAnswer1","",true,false).Any()&&j.Coins==priorCoins+j.GiftAt(2).Coins&&j.Xp==priorXp+j.GiftAt(2).Xp,
                "Actual story replay preserves chosen answer, never reclaims reward");
            GD.Print("STORY CHOICE COMPLETE 2 real opening branches + later J choice, native layouts, actual rewards/perks and archive/replay");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

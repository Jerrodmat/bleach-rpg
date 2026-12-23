using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FirstSchoolChoiceCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/first-school-choice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated first-school-choice-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFirstSchoolChoice();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFirstSchoolChoice()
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
        void Safe()
        {
            ResetFlow();ResetReiatsu();time+=6;recovery=dodge=dash=0;guard=false;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
            Need(!PathBusy(),"Actual safe choice location");
        }
        async Task SchoolArt(int id)
        {
            Need(int.TryParse(j.KeyForArt(id),out int key),"Actual assigned school key");
            await Press((Key)((int)Key.Key0+key));
        }
        async Task Layout(int width,int height,int columns,int[] expected)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("FirstSchoolGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Native responsive school card grid");
            Need(grid.GetChildren().OfType<PanelContainer>().Select(c=>c.Name.ToString()).SequenceEqual(expected.Select(i=>"FirstSchoolCard"+i)),
                "Actual eligible pin first; no duplicate recommended cards");
            var bounds=scroll.GetGlobalRect();Rect2? prior=null;
            for(int row=0;row<expected.Length;row++)
            {
                int i=expected[row];var card=Find<PanelContainer>("FirstSchoolCard"+i).GetGlobalRect();
                Need(card.Position.X>=bounds.Position.X-.5f&&card.End.X<=bounds.End.X+.5f,"Native card fits scroll width");
                if(prior is {} before)
                    Need(columns==1||row%columns==0?card.Position.Y>=before.End.Y:card.Position.X>=before.End.X,
                        "Actual ordered cards do not overlap");
                prior=card;
                var condition=Find<Label>("FirstSchoolCondition"+i);var button=Find<Button>("FirstSchoolEquip"+i);
                Need(condition.GetThemeFontSize("font_size")>=16&&condition.GetGlobalRect().End.Y<=button.GetGlobalRect().Position.Y&&
                    button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8,
                    "Actual condition visible above explicit action with readable font");
            }
            GD.Print($"FIRST SCHOOL GRID {width}x{height} cols={columns} offers={expected.Length}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://first-school-choice-source.json");
            // Legal returning Fullbringer, first two actual origin steps
            // recorded previously, one final Pulse Reel before first release.
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":2,"Pages":2,"Realm":0}""");
            var next=Journey.Load(file);
            var pin=Array.FindIndex(next.Schools,s=>s.Name=="Flower Pins");
            int pick=Array.FindIndex(next.Schools,s=>s.Name=="Folded Page");
            Need(next.OriginStep==2&&!next.ReleaseUnlocked&&next.ActiveSchool==null&&
                !next.CanStudy(next.Schools[pin])&&next.PinSchool(pin),"Valid earlier pinned aspiration, not yet equipable");
            var look=Wardrobe.Starter(4);look.Name="First school QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            await Press(Key.J);Need(!panel!.FindChildren("JourneyFirstSchool","",true,false).Any(),"No choose shortcut before real release");
            await Press(Key.J);
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>ClearTownPath(origin,origin+v*3.3f));
            Need(axis!=Vector3.Zero,"Actual clear first trial lane");
            void ReadyTarget()
            {
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                target.A.Pos=origin+axis*3.3f;target.Hp=target.Max=100000;target.Delay=100;target.Recover();ClearWarning(target);
                focus=target;yaw=Facing(axis);guard=false;recovery=dodge=0;energy=100;
            }
            ReadyTarget();int before=target.Hp;
            await SchoolArt(2);
            Need(target.Hp<before&&j.OriginStep==3&&j.ReleaseUnlocked&&release.Charge==100&&j.ActiveSchool==null&&
                j.CanStudy(j.Schools[pin]),"Actual final qualifying Pulse Reel unlocks first release and pinned school");
            Safe();int xp=j.Xp,coins=j.Coins;var bar=j.EquippedSkills();
            await Press(Key.J);await Click(b=>b.Name=="JourneyFirstSchool");
            Need(panel?.Name=="FirstSchoolChoice","Actual J reopens first-school chooser");
            int[] expected=[pin,..j.FirstSchools.Where(i=>i!=pin)];
            foreach(int i in expected)
            {
                var s=j.Schools[i];
                Need(Find<Label>("FirstSchoolTitle"+i).Text==s.Title&&
                    Find<Label>("FirstSchoolStat"+i).Text==$"{s.Stat}   ·   +{j.Stats.Bonus(s.Stat)}% in release"&&
                    Find<Label>("FirstSchoolCondition"+i).Text==s.Condition&&
                    Find<Label>($"FirstSchoolMove{i}_11").Text.EndsWith(s.Starter.Name)&&
                    Find<Label>($"FirstSchoolMove{i}_12").Text.EndsWith(s.Finale.Name)&&
                    Find<Label>($"FirstSchoolDetail{i}_11").Text==s.Starter.AtHealth(j.BaseHp).AreaGuide(s.Play.Opener)&&
                    Find<Label>($"FirstSchoolDetail{i}_12").Text==s.Finale.AtHealth(j.BaseHp).AreaGuide(s.Play.Finale),
                    "Actual authored school, scaling, two moves/effects and qualified condition");
                var payoff=s.Payoff.Describe(j.Route);
                if(payoff.Length>0)Need(Find<Label>("FirstSchoolPayoff"+i).Text==payoff,"Actual qualified payoff");
            }
            await Layout(1280,720,2,expected);await Layout(820,620,1,expected);
            Need(j.ActiveSchool==null&&j.PinIndex==pin&&bar.SequenceEqual(j.EquippedSkills())&&j.Xp==xp&&j.Coins==coins,
                "Preview and layout do not equip or grant anything");
            await Click(b=>b.Text.StartsWith("Keep "));
            Need(panel==null&&j.ActiveSchool==null,"Dismiss offer without choosing");
            await Press(Key.J);await Click(b=>b.Name=="JourneyFirstSchool");
            await Click(b=>b.Name=="FirstSchoolEquip"+pick);
            var school=j.ActiveSchool??throw new InvalidOperationException("Explicit choose did not equip");
            Need(panel==null&&j.SchoolIndex==pick&&school.Name=="Folded Page"&&j.PinIndex==pin&&bar.SequenceEqual(j.EquippedSkills())&&
                j.Xp==xp&&j.Coins==coins&&j.ReleaseUnlocked,"Actual selected free school, unchanged other pin/bar/progression");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.SchoolIndex==pick&&saved.PinIndex==pin&&saved.EquippedSkills().SequenceEqual(bar),"Actual explicit choice archive");
            await Press(Key.J);Need(!panel!.FindChildren("JourneyFirstSchool","",true,false).Any(),"No first-school prompt once equipped");
            await Press(Key.J);

            // Actual release charge was earned above. Real V and both bound
            // learned keys exercise the selected Echo school's same-target pair.
            ReadyTarget();Array.Clear(extraCooldowns);
            Need(release.Charge==100,"Actual earned gauge retained after viewing and equipping");
            await Press(Key.V);Need(Released,"Actual V invokes selected first release");
            int openHp=target.Hp;await SchoolArt(11);
            Need(target.Hp<openHp&&sequence.Marked(target,time),"Actual selected school opener hits and marks");
            time+=.45f;recovery=dodge=0;focus=target;int closeHp=target.Hp;
            UpdateHud();Need(hud.SchoolLinkReady,"Actual same-target finale ready");
            await SchoolArt(12);
            Need(target.Hp<closeHp&&!sequence.Marked(target,time)&&j.Proven(school)&&j.Xp==xp+Journey.ProofXp&&
                j.Coins==coins+Journey.ProofCoins,"Real qualified pair earns only original school mastery XP/coin");
            saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.SchoolIndex==pick&&saved.Proven(school)&&saved.Coins==j.Coins,"Actual school and proof archived");
            GD.Print("FIRST SCHOOL CHOICE PASS real first release hit, pinned-first cards, dismiss/reopen/choose and actual V pair proof; native 1280/820 layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

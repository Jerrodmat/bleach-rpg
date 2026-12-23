using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class SchriftLedgerCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/schrift-ledger-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated schrift-ledger-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckSchriftLedger();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckSchriftLedger()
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
            ResetFlow();ResetReiatsu();time+=6;guard=false;recovery=dodge=dash=0;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
        }
        void Horizon(int count,bool equipped)
        {
            Need(Find<Label>("SchriftCountHorizon").Text==$"Proof   {count}/{SchriftBook.Goal}"&&
                Find<Control>("SchriftProgressHorizon").GetMeta("done").AsInt32()==count&&
                Find<Control>("SchriftProgressHorizon").GetMeta("total").AsInt32()==SchriftBook.Goal&&
                Find<Label>("SchriftEffectHorizon").Text==SchriftBook.Description(Schrift.Horizon)&&
                Find<Button>("SchriftEquipHorizon").Disabled==(equipped||count<SchriftBook.Goal),
                "Actual letter proof, effect and equip gate");
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("SchriftGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive inscription grid");
            var bounds=scroll.GetGlobalRect();Rect2? prior=null;int n=0;
            foreach(string suffix in new[]{"Anchor","Horizon","Tithe","Echo"})
            {
                var c=Find<PanelContainer>("SchriftCard"+suffix).GetGlobalRect();
                Need(c.Position.X>=bounds.Position.X-.5f&&c.End.X<=bounds.End.X+.5f,"Native card fits scroll width");
                if(prior is {} before)Need(columns==1||n%columns==0?c.Position.Y>=before.End.Y:c.Position.X>=before.End.X,"Native cards do not overlap");
                n++;prior=c;
                var task=Find<Label>("SchriftTask"+suffix);var button=Find<Button>("SchriftEquip"+suffix);
                Need(task.GetThemeFontSize("font_size")>=16&&task.GetGlobalRect().End.Y<=button.GetGlobalRect().Position.Y&&
                    button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8,
                    "Readable actual task and explicit equip gate");
            }
            GD.Print($"SCHRIFT LEDGER GRID {width}x{height} columns {columns}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://schrift-ledger-source.json");
            File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0}""");
            var next=Journey.Load(file);var school=next.Schools.Single(s=>s.Name=="Red Artery");
            Need(next.ReleaseUnlocked&&next.CanSurvey&&!next.SurveyActive&&next.Study(Array.IndexOf(next.Schools,school))&&
                next.CurrentSchrift==Schrift.Anchor&&next.SchriftCount(Schrift.Horizon)==0,"Legal returning Quincy and selected school");
            var look=Wardrobe.Starter(2);look.Name="Schrift ledger QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            int initialXp=j.Xp,initialCoins=j.Coins;string finale=j.TechniqueFor(12,false).Name;
            Need(finale==school.Finale.Name&&j.ReleaseStat==school.Stat,"Actual current selected school scaling");
            // Remove a core arrow via the actual existing F1 UI first.
            await Press(Key.F1);await Click(b=>b.Name=="SkillChoice1");await Click(b=>b.Name=="SkillContextAction");
            Need(j.KeyForArt(1)=="Equip via F1","Actual unbound required trial art");
            var bar=j.EquippedSkills();await Press(Key.F1);
            await Press(Key.M);Need(panel?.Name=="SchriftLedger","Actual M race mastery");
            Horizon(0,false);
            Need(Find<Label>("SchriftTaskHorizon").Text.StartsWith("Not on hotbar")&&
                Find<Label>("SchriftReleaseContext").Text.Contains(school.Title)&&
                Find<Label>("SchriftReleaseContext").Text.Contains(finale)&&
                Find<Label>("SchriftOriginPreviewHorizon").Text==j.ReleasePreview((int)Schrift.Horizon-1)&&
                Find<Label>("SchriftSurveyCount").Text.Contains("0/1")&&
                Find<Label>("SchriftSurveyCount").Text.Contains("Accept the survey first"),
                "Real missing key, origin-only preview versus selected school, actual accepted-form prerequisite");
            await Layout(1280,720,2);await Layout(820,620,1);
            Need(bar.SequenceEqual(j.EquippedSkills())&&j.CurrentSchrift==Schrift.Anchor&&!j.SurveyActive&&
                j.Xp==initialXp&&j.Coins==initialCoins,"Passive preview no changes");
            await Click(b=>b.Name=="SchriftBindHorizon");
            Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(1)&&bar.SequenceEqual(j.EquippedSkills()),
                "Direct actual F1 selects required art; no automatic assignment");
            await Press(Key.Key0);Need(j.KeyForArt(1)=="0"&&j.EquippedSkills()[9]==1,"Actual explicit key0 assignment");
            await Press(Key.F1);await Press(Key.M);
            Need(Find<Label>("SchriftTaskHorizon").Text.StartsWith("0   ·")&&
                !panel!.FindChildren("SchriftBindHorizon","",true,false).Any(),"Live actual key reflected in race trial");
            await Click(b=>b.Name=="SchriftSurveyButton");
            await Click(b=>b.Text=="Accept Iori’s survey");
            Need(j.SurveyActive&&j.SurveyCount==0&&j.SurveyLetters==0&&!j.FinalFormUnlocked,"Actual separate survey acceptance grants no marks or form");

            // Real rebound core arrow hits the same ordinary enemy three
            // times at 15 m. Only controlled elapsed cooldown/position/HP
            // are used; all proof and damage are through actual input.
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                ClearTownPath(origin,origin+v*15));
            Need(axis!=Vector3.Zero,"Actual clear 15m Star Arrow line");
            void Aim()
            {
                time+=3;recovery=dodge=0;guard=false;energy=100;cooldown[0]=0;
                world.Stream(origin,Vector3.Zero);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                target.A.Pos=origin+axis*15;target.Hp=target.Max=100000;target.Delay=100;target.Recover();ClearWarning(target);
                focus=target;yaw=Facing(axis);
            }
            for(int n=1;n<=3;n++)
            {
                Aim();int hp=target.Hp;
                await Press(Key.Key0);
                Need(target.Hp<hp&&j.SchriftCount(Schrift.Horizon)==n&&j.CurrentSchrift==Schrift.Anchor&&
                    Mathf.IsEqualApprox(energy,90),"Actual qualified long shot and no premature Horizon effect");
            }
            Need(j.SurveyLetters==1&&j.SurveyCount==0&&!j.SurveyReady,"Actual earned letter counts to survey but does not bypass required V shots/guardian");
            Safe();await Press(Key.M);Horizon(3,false);
            Need(Find<Label>("SchriftSurveyCount").Text.Contains("1/1")&&
                Find<Label>("SchriftSurveyCount").Text.Contains("Accepted"),"Actual survey's earned letter checkpoint reflected");
            await Click(b=>b.Name=="SchriftEquipHorizon");
            Need(panel==null&&j.CurrentSchrift==Schrift.Horizon&&j.ActiveSchool==school&&j.ReleaseStat==school.Stat&&
                j.TechniqueFor(12,false).Name==finale&&j.SurveyCount==0&&!j.FinalFormUnlocked,
                "Actual explicit learned inscription selection does not replace the school's release or grant Final Form");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.CurrentSchrift==Schrift.Horizon&&saved.SchriftCount(Schrift.Horizon)==3&&saved.SurveyActive&&
                saved.SurveyCount==0&&saved.SchoolIndex==j.SchoolIndex&&saved.KeyForArt(1)=="0",
                "Actual inscription, rebound key and independent survey archive");
            Aim();int raw=j.Stats.Damage(ArtPower(1),Discipline.Arts);
            int expected=raw+(raw*40+50)/100;int prior=target.Hp;
            await Press(Key.Key0);
            Need(prior-target.Hp==expected&&Mathf.IsEqualApprox(energy,100)&&j.SchriftCount(Schrift.Horizon)==3,
                "Actual Horizon at 15m +40% accepted damage and full 10 SP refund");
            Aim();await Press(Key.Key0);
            Need(release.Charge==100&&!Released&&j.SurveyCount==0,"Actual live hits fill gauge, no survey while unreleased");
            await Press(Key.V);
            Need(Released&&j.ReleaseStat==school.Stat&&j.TechniqueFor(12,false).Name==finale&&j.SurveyCount==0&&
                hud.SkillNames[Array.IndexOf(hud.SkillIds,12)]==finale,"Actual V still uses selected school's finale");
            GD.Print("SCHRIFT LEDGER PASS actual M→F1→0, three long hits, independent survey and explicit Horizon, real SP and damage and school V; native 1280/820 layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

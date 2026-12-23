using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BuildDamageCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/build-damage-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated build-damage-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBuildDamage();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBuildDamage()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>!b.IsQueuedForDeletion()&&b.IsVisibleInTree()&&!b.Disabled).ToArray();
        async Task Click(Func<Button,bool> match)
        {
            var b=Buttons().FirstOrDefault(match)??throw new InvalidOperationException("Missing actual build UI control");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>().Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion());
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new Vector2(width,height);await Frames(8);
            var grid=Find<GridContainer>("BuildDamageGrid");var scroll=Find<ScrollContainer>("BuildDamageScroll");
            var header=Find<CenterContainer>("BuildDamageHeader");var back=Find<Button>("BuildDamageBack");
            var legend=Find<GridContainer>("BuildDamageLegend");
            var backBounds=back.GetGlobalRect();var headerBounds=header.GetGlobalRect();var scrollBounds=scroll.GetGlobalRect();
            Need(grid.Columns==columns&&legend.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive native grid and concise legend");
            Need(Buttons().Count(b=>b.Name=="BuildDamageBack")==1&&headerBounds.HasPoint(backBounds.Position+backBounds.Size*.5f)&&
                backBounds.Position.Y>=headerBounds.Position.Y&&backBounds.End.Y<=headerBounds.End.Y+.5f&&
                scrollBounds.Position.Y>=headerBounds.End.Y,"One fixed native return above scrolling cards");
            Need(Find<Label>("BuildDamageReadOnly").Text.Contains("nothing equipped or saved")&&
                Find<Label>("BuildDamageStageLegend").Text.Contains("QUALIFIED PAIR"),"Original read-only and pair caveats visible");
            var bounds=grid.GetGlobalRect();Need(bounds.Size.X<=scroll.Size.X+1&&bounds.Size.X>200,"Grid fits viewport without horizontal scroll");
            var cards=grid.GetChildren().OfType<Control>().ToArray();Need(cards.Length>=3,"Real selected school card set");
            foreach(var card in cards)
            {
                var rect=card.GetGlobalRect();Need(rect.Position.X>=bounds.Position.X-.5f&&rect.End.X<=bounds.End.X+.5f,"Native card fits grid");
                foreach(var label in card.FindChildren("*","Label",true,false).OfType<Label>())
                    Need(label.GetThemeFontSize("font_size")>=13&&label.Size.X<=rect.Size.X+1,"Readable native text within card");
            }
            var tracks=grid.FindChildren("*","ProgressBar",true,false).OfType<ProgressBar>().ToArray();
            Need(tracks.Length>=6&&tracks.All(t=>Mathf.Abs(t.Size.X-tracks[0].Size.X)<=1),
                "Native absolute ruler tracks have equal actual widths");
            var first=cards[0].GetGlobalRect();var second=cards[1].GetGlobalRect();
            Need(columns==2?second.Position.X>=first.End.X:second.Position.Y>=first.End.Y,"Actual responsive no-overlap cards");
            if(columns==1)
            {
                Need(scroll.GetVScrollBar().MaxValue>scroll.GetVScrollBar().Page,"Narrow content remains scrollable");
                scroll.ScrollVertical=(int)scroll.GetVScrollBar().MaxValue;await Frames(3);
                Need(scroll.ScrollVertical>0&&back.GetGlobalRect().Position.IsEqualApprox(backBounds.Position)&&back.GetGlobalRect().Size.IsEqualApprox(backBounds.Size)&&back.IsVisibleInTree(),
                    "Native Back remains at same visible position when scrolled to bottom");
            }
            GD.Print($"BUILD DAMAGE LAYOUT {width}x{height} back {backBounds} header {headerBounds} scroll {scrollBounds}");
        }
        void Row(string key,int equipped,int draft,int sharedMax)
        {
            var p=Find<PanelContainer>("Damage"+key);var a=Find<ProgressBar>("EquippedBar"+key);var b=Find<ProgressBar>("DraftBar"+key);
            Need(p.GetMeta("equipped").AsInt32()==equipped&&p.GetMeta("draft").AsInt32()==draft&&
                Find<Label>("Equipped"+key).Text==$"Equipped  {equipped}"&&Find<Label>("Draft"+key).Text.StartsWith($"Draft  {draft}   ·"),"Exact actual displayed comparison");
            Need(a.MinValue==0&&b.MinValue==0&&a.MaxValue==sharedMax&&b.MaxValue==sharedMax&&a.Value==equipped&&b.Value==draft,
                "Actual all-card common absolute bar scale and values agree");
            Need(Find<Label>("BuildDamageScaleLegend").Text.Contains($"0–{sharedMax}"),"Actual shared scale legend matches rails");
            GD.Print($"BUILD DAMAGE {key} {equipped} → {draft}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://build-damage-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            var next=Journey.Load(file);var school=next.Schools.Single(s=>s.Name=="Winter Veil");
            Need(next.Study(Array.IndexOf(next.Schools,school))&&next.ReleaseUnlocked,"Actual legal Winter Veil school");
            var buildA=new Build(3,0,3,0);var buildB=new Build(3,0,0,3);
            var planA=new TrainingPlan(new(18,0,0,0));var planB=new TrainingPlan(new(0,0,0,17));
            Need(next.EquipPlans(buildA,buildB,false,planA,planB),"Actual legal A/B build");
            var look=Wardrobe.Starter(1);look.Name="Damage compare QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();
            body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();focus=null;time=20;UpdateHud();
            var equipped=j.Stats;var edited=planB with{Points=new Build(0,0,0,18)};
            var draft=equipped with{Points=buildB,Training=edited.Points};
            int xp=j.Xp,coins=j.Coins,level=j.Level;
            int Dmg(TrainingStats stats,int id,int bonus)
            {
                var art=id==11?school.Starter:school.Finale;
                int raw=bonus==0?art.Damage(j.Power):SchoolSequence.Damage(school,id,j.Power,new(0,0,false,false,1,1,100,stats),bonus);
                return stats.Damage(raw,Discipline.Arts);
            }
            async Task Edit()
            {
                await Press(Key.B);Need(panel is TrainingMenu,"Actual B TrainingMenu");
                await Click(b=>b.Text=="Build B");
                await Click(b=>b.Position.IsEqualApprox(new Vector2(932,501))); // actual Arts training +
                await Click(b=>b.Name=="BuildDamageButton");
                Need(!j.UsingB&&j.TrainingB==planB&&j.Stats==equipped,"Comparison only; draft not saved");
                int max=Dmg(draft,12,school.Bonus); // highest of this real selected kit/build comparison
                Row("Opener",Dmg(equipped,11,0),Dmg(draft,11,0),max);
                Row("Finale",Dmg(equipped,12,0),Dmg(draft,12,0),max);
                Row("Pair",Dmg(equipped,12,school.Bonus),Dmg(draft,12,school.Bonus),max);
                Need(Find<ProgressBar>("DraftBarOpener").Value<Find<ProgressBar>("DraftBarFinale").Value&&
                    Find<ProgressBar>("DraftBarFinale").Value<Find<ProgressBar>("DraftBarPair").Value,
                    "Shorter actual rays represent lower absolute hit damage");
                Need(Dmg(draft,12,school.Bonus)>Dmg(draft,12,0)&&Dmg(draft,12,0)>Dmg(equipped,12,0),"Actual meaningful build tradeoff");
            }
            await Edit();await Layout(1280,720,2);await Layout(1440,900,2);await Layout(820,620,1);
            // Use the actual visible persistent mouse action while the body
            // is scrolled, then reopen it: the draft is still not committed.
            await Click(b=>b.Name=="BuildDamageBack");Need(panel is TrainingMenu&&!j.UsingB&&j.TrainingB==planB,"Actual mouse Back only returns to draft");
            await Click(b=>b.Name=="BuildDamageButton");
            Row("Pair",Dmg(equipped,12,school.Bonus),Dmg(draft,12,school.Bonus),Dmg(draft,12,school.Bonus));
            await Press(Key.Enter);
            Need(!j.UsingB&&j.TrainingB==planB&&Find<ColorRect>("BuildDamageComparison")!=null,"No hidden Enter-to-equip in read-only compare");
            await Press(Key.Escape);Need(panel is TrainingMenu&&!j.UsingB,"Back to original draft, no save");
            await Press(Key.B);Need(panel==null&&j.TrainingB==planB,"Cancel discards uncommitted draft");
            await Edit();await Press(Key.Escape);
            await Click(b=>b.Text.StartsWith("Enter")&&b.Text.EndsWith("B"));
            Need(panel==null&&j.UsingB&&j.ActivePlan==edited&&j.Stats==draft&&j.TrainingA==planA&&j.Xp==xp&&j.Coins==coins&&j.Level==level,
                "Only explicit Equip commits exact A/B training and no progression changes");
            string save=ProjectSettings.GlobalizePath("user://build-damage-roundtrip.json");Need(j.Save(save),"Isolated roundtrip save");
            var copy=Journey.Load(save);Need(copy.UsingB&&copy.ActivePlan==edited&&copy.TrainingA==planA&&copy.Xp==xp,"Existing archive shape and build survives");
            // Actual live first V unpaired, one ordinary target, no situational
            // buffs or defense. Verify the displayed base damage matches the
            // unchanged authority rather than just testing another formula.
            ResetFlow();EndRegalia();release=new();ResetReiatsu();ward=recovery=dodge=0;guard=false;energy=100;life=MaxLife;
            Array.Clear(extraCooldowns);var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            body.Position=new Vector3(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(x=>ClearTownPath(body.Position,body.Position+x*3.7f));
            Need(axis!=Vector3.Zero,"Actual clear damage lane");target.A.Pos=body.Position+axis*3.7f;target.Hp=target.Max=100000;target.Delay=100;
            focus=target;release.Land(true,false,false,false);ActivateRelease();recovery=0;int before=target.Hp;
            Need(Released&&!release.Bankai&&!Friendly(target)&&!Shielded(target),"Actual first V ordinary live target");
            CastTechnique(12);Need(before-target.Hp==Dmg(draft,12,0),"Actual first V unpaired accepted damage equals saved draft preview");
            GD.Print("BUILD DAMAGE PASS real B draft/edit/cancel/equip and responsive native cards; actual first V damage equals displayed value; archive preserved");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

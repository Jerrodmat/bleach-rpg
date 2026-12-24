using Godot;
using System.IO;
namespace Adventure;
public partial class MasterReleaseGuideCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/master-release-guide-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Master Release Guide profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckMasterReleaseGuide();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckMasterReleaseGuide()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Master equipped release: "+why);}
        bool enabled=MasterReleaseGuide.Enabled,guardHeld=false;
        HashSet<Key> held=[];
        void Keys(Key k,bool pressed)
        {if(pressed?!held.Add(k):!held.Remove(k))return;Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=pressed});}
        void Stop(){foreach(var k in held.ToArray())Keys(k,false);}
        void Guard(bool yes)
        {if(guardHeld==yes)return;guardHeld=yes;Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=yes});}
        async Task Frames(int n=4){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key k){Keys(k,true);await Frames(1);Keys(k,false);await Frames();}
        async Task Until(Func<bool> cond,int limit,string why)
        {for(int k=0;k<limit&&!cond();k++)await Frames(1);Need(cond(),why);}
        T[] Nodes<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Where(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()).ToArray();
        T Find<T>(string name) where T:Control=>Nodes<T>(name).Single();
        async Task Click(string name)
        {
            var b=Find<Button>(name);Need(!b.Disabled,"actual enabled "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        async Task ByText(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&n.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        void Turn(Vector3 p){var d=Flat(p-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task ClearFocus(){if(focus!=null){await Tap(Key.Tab);Need(focus==null,"actual clear target");}}
        async Task Lock(Foe target)
        {
            if(focus==target&&allyFocus==null)return;
            await ClearFocus();Turn(target.A.Pos);await Tap(Key.Tab);
            Need(focus==target&&allyFocus==null,"actual Tab chooses intended live target "+target.WorldId+", got "+focus?.WorldId);
        }
        async Task Stage(Vector3 p,string why)
        {
            Need(!Released,"no navigation staging in active combat release");
            Stop();Guard(false);Close();ResetFlow();ResetTraversal();ResetReiatsu();
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Frames(12);Need(body.IsOnFloor(),"navigation-only staging "+why);
            GD.Print($"MASTER GUIDE native navigation-only {why} at {body.Position}");
        }
        async Task WalkTo(Vector3 p,float close=.8f,int limit=900)
        {
            for(int k=0;k<limit&&Flat(p-body.Position).Length()>close;k++)
            {Turn(p);Keys(Key.W,true);await Frames(1);}
            Keys(Key.W,false);await Frames(8);
            Need(Flat(p-body.Position).Length()<close+.7f&&body.IsOnFloor(),"actual W route "+p+" at "+body.Position);
        }
        int LifetimeXp()=>j.Xp+Enumerable.Range(1,j.Level-1).Sum(l=>60+(l-1)*20);
        async Task OpenJ(){await Tap(Key.J);Need(panel?.Name=="JourneyOverview","actual J journey ledger");}
        async Task Layout(int w,int h,bool bind)
        {
            panel!.Size=new(w,h);await Frames(8);
            var card=Find<PanelContainer>("MasterReleaseCard").GetGlobalRect();
            var scroll=Find<ScrollContainer>("LedgerScroll");
            var grid=Find<GridContainer>("LedgerColumns");
            Need(grid.Columns==(w>=1000?2:1)&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled&&
                card.Position.X>=scroll.GetGlobalRect().Position.X&&card.End.X<=scroll.GetGlobalRect().End.X+1,
                "native readable responsive ledger card within actual scroll area");
            var next=Find<Label>("MasterReleaseNext");var action=Find<Button>(bind?"MasterReleaseBind":"MasterReleaseReview");
            var r=action.GetGlobalRect();var n=next.GetGlobalRect();
            Need(next.GetThemeFontSize("font_size")>=16&&n.End.Y<=r.Position.Y&&
                r.Position.X>=card.Position.X&&r.End.X<=card.End.X&&r.End.Y<=card.End.Y+1&&
                action.GetThemeFont("font").GetStringSize(action.Text,fontSize:action.GetThemeFontSize("font_size")).X<=action.Size.X-8,
                "native readable next action and legible actual button inside card");
            GD.Print($"MASTER GUIDE J card layout {w}x{h}, columns={grid.Columns}, action={action.Text}");
        }
        async Task SkillLayout(int w,int h,int id)
        {
            panel!.Size=new(w,h);await Frames(8);
            var sheet=Find<Control>("SkillHotbarSheet");
            var title=Find<Label>("SelectedSkillTitle");
            Need(title.Text==j.TechniqueName(id)&&sheet.GetGlobalRect().End.X<=panel.GetGlobalRect().End.X+1&&
                title.GetGlobalRect().End.X<=sheet.GetGlobalRect().End.X+1,"actual F1 focused learned art and fit "+id);
        }
        async Task Unbind(int id)
        {
            await Tap(Key.F1);Need(panel is SkillBook,"actual F1");
            await Click("SkillChoice"+id);await Click("SkillContextAction");
            Need(j.KeyForArt(id)=="Equip via F1","actual explicit unbind "+id);await Tap(Key.F1);
        }
        async Task Rebind(int id,string key)
        {
            await OpenJ();Need(Find<Button>("MasterReleaseBind").Text.Contains(id==11?"opener":"finale"),
                "correct first missing art control");
            Need(Find<Label>("MasterReleaseNext").Text.Contains(id==11?"opener":"finale"),"actual next missing art");
            await Layout(1280,720,true);await Layout(820,620,true);
            var prior=j.EquippedSkills();await Click("MasterReleaseBind");
            Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.TechniqueName(id)&&
                prior.SequenceEqual(j.EquippedSkills()),"actual targeted F1, no silent assignment");
            await SkillLayout(1280,720,id);await SkillLayout(820,620,id);
            await Tap((Key)((int)Key.Key0+int.Parse(key)));
            Need(j.KeyForArt(id)==key,"actual explicit numeric rebind "+id);
            await Tap(Key.F1);Need(panel==null,"actual F1 closes");
        }
        async Task Charge()
        {
            var center=Center(District.Danger);
            await Stage(center+Vector3.Back*14.3f,"outside existing field danger");
            await WalkTo(center+Vector3.Back*4.5f,.7f);
            Need(InDanger(body.Position)&&!Released,"actual field zone");
            int contacts=0;
            for(int n=0;n<9&&release.Charge<100;n++)
            {
                Guard(false);await Frames(4);
                var living=foes.Where(f=>f.FieldGuard&&f.Hp>0&&f.A.Pos.DistanceTo(body.Position)<19&&ClearTownPath(body.Position,f.A.Pos))
                    .OrderByDescending(f=>f.Hp).ToArray();
                Need(living.Length>0&&InDanger(body.Position),"live field guard in reach");
                await ClearFocus();Turn(living[0].A.Pos);await Tap(Key.Tab);
                var f=focus??throw new InvalidOperationException("native field guard lock");
                Need(f.FieldGuard&&f.Hp>0,"native actual guard target");
                int prior=f.Hp,old=release.Charge;
                await Until(()=>cooldown[0]<=0&&recovery<=0&&dodge<=0&&f.CastUntil==0&&energy>=10,260,"actual natural core cooldown");
                await Tap(Key.Key1);await Until(()=>f.Hp<prior,45,"actual field core damage");
                Need(release.Charge>old,"actual release gain");contacts++;
                if(release.Charge<100)
                {Guard(true);await Until(()=>cooldown[0]<=0,190,"actual guarded cooldown");Guard(false);await Frames(4);}
            }
            Need(release.Charge==100&&!Released,"actual charge earned, not injected");
            GD.Print($"MASTER GUIDE actual gauge100 from {contacts} live contacts");
            await Stage(mentorPos+Vector3.Back*1.8f,"existing Nao safety");
            await Until(()=>life>=MaxLife-.05f&&energy>=99&&CanReadHere,900,"actual Nao recovery");
        }
        string stage="legacy";
        try
        {
            string source=ProjectSettings.GlobalizePath("user://master-release-legacy.json");
            // Legal returning Fullbringer with first release earned, pinned
            // aspiration but no selected school, no mastery receipt or new state.
            File.WriteAllText(source,"""{"Route":4,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true],"Coins":80,"Xp":15,"SchoolGoal":"Folded Page","ChronicleBits":192}""");
            var old=Journey.Load(source);int pick=Array.FindIndex(old.Schools,s=>s.Name=="Folded Page");
            Need(old.Route==4&&old.ReleaseUnlocked&&old.ActiveSchool==null&&old.PinIndex==pick&&
                !old.Proven(old.Schools[pick]),"old compatible release/pin/save");
            var look=Wardrobe.Starter(4);look.Name="Master release QA";
            string slot=characters.Create(old,look)??throw new InvalidOperationException("isolated save");
            CharacterArchive<Wardrobe>.Slot LoadSlot()=>ExistingCharacters().Single(s=>s.Path==slot);
            EnterJourney(slot,old,look);await Frames(12);Close();
            await Stage(mentorPos+Vector3.Back*1.8f,"original safe choice");
            int coins=j.Coins,xp=LifetimeXp();var originalBar=j.EquippedSkills();
            await OpenJ();
            Need(Nodes<PanelContainer>("MasterReleaseCard").Length==0&&Nodes<Button>("JourneyFirstSchool").Length==1,
                "no premature mastery guidance before actual equip");
            await Click("JourneyFirstSchool");Need(panel?.Name=="FirstSchoolChoice","actual first school menu");
            await Click("FirstSchoolEquip"+pick);Need(panel==null&&j.ActiveSchool?.Name=="Folded Page"&&j.PinnedSchool==null&&
                j.Coins==coins&&LifetimeXp()==xp&&originalBar.SequenceEqual(j.EquippedSkills()),"actual equip clears old pin, no reward or assignment");
            var school=j.ActiveSchool!;
            await OpenJ();
            if(!enabled)
            {
                Need(Nodes<PanelContainer>("MasterReleaseCard").Length==0,"default-off unchanged journey");
                GD.Print("WORLD46 MASTER EQUIPPED RELEASE OFF PASS");GetTree().Quit();return;
            }
            Need(Find<Label>("MasterReleaseTitle").Text==school.Title&&Find<Label>("MasterReleaseCondition").Text.Contains(school.Condition)&&
                Find<Label>("MasterReleaseNext").Text.Contains("charge V"),"persistent real next step after actual equip");
            await Layout(1280,720,false);await Layout(820,620,false);await Tap(Key.J);
            stage="manual removed skills, map pin and responsive targeted bind";
            string opener=j.KeyForArt(11),finale=j.KeyForArt(12);
            await Unbind(11);await Unbind(12);
            var before=j.EquippedSkills();Need(before.All(x=>x is not (11 or 12))&&!j.Proven(school),"actual both unbound");
            await Tap(Key.Z);Need(panel?.Name=="KarakuraMap","actual Z map");
            await ByText("Mark realm gate");
            var pin=townPin;Need(pin is {}&&pin.Value.Point==gatePos,"actual explicit existing map pin");
            var story=j.GuideStep();await Frames(8);
            Need(hud.Tracked is {} tracked&&tracked.Heading=="Map pin","actual current pin wins HUD");
            await Rebind(11,opener);
            Need(townPin==pin&&j.GuideStep()==story&&!j.Proven(school)&&j.Coins==coins&&LifetimeXp()==xp&&
                j.KeyForArt(12)=="Equip via F1","first manual targeted bind preserves pin, story and no receipt");
            await Rebind(12,finale);
            Need(townPin==pin&&j.GuideStep()==story&&originalBar.SequenceEqual(j.EquippedSkills())&&!j.Proven(school),
                "second manual targeted bind restores exact bar, no proof or map change");
            await Tap(Key.Z);await ByText("Clear pin");Need(townPin==null,"actual existing map clear");
            await Tap(Key.Z);
            SaveJourney();var saved=LoadSlot();Need(saved.Journey.ActiveSchool?.Name==school.Name&&!saved.Journey.Proven(school)&&
                saved.Journey.EquippedSkills().SequenceEqual(originalBar),"actual pre-proof archive leaves receipt unearned");
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Frames(12);Close();
            await Stage(mentorPos+Vector3.Back*1.8f,"original saved safe route");
            school=j.ActiveSchool!;await OpenJ();
            Need(Find<Label>("MasterReleaseNext").Text.Contains("charge V"),"actual reload persistent actionable first proof");await Tap(Key.J);
            stage="actual field charge";await Charge();
            await OpenJ();Need(Find<Label>("MasterReleaseNext").Text.StartsWith("V · Activate"),"actual earned gauge points to V");await Tap(Key.J);
            stage="actual unpaired finale (negative) and qualified same-target mastery";
            await Stage(westPost+Vector3.Left*8,"outside original west patrol");
            var target=foes.Single(f=>f.WorldId==6);
            Need(target.Hp==target.Max&&!Friendly(target),"actual living full-health hostile west patrol");
            await Lock(target);
            // Same genuine physical enemy throughout; approach to actual opener
            // reach and let its original committed cast resolve if necessary.
            for(int i=0;i<450&&target.A.Pos.DistanceTo(body.Position)>3.2f;i++)
            {Turn(target.A.Pos);Keys(Key.W,true);await Frames(1);}
            Keys(Key.W,false);await Frames(8);
            Need(target.A.Pos.DistanceTo(body.Position)<4f&&target.Hp==target.Max&&ClearTownPath(body.Position,target.A.Pos),
                "actual physical approach to full-health rival");
            Guard(true);await Until(()=>target.CastUntil==0&&recovery<=0&&dodge<=0&&energy>=65,260,"actual guarded hostile recovery");
            Guard(false);await Frames(3);await Lock(target);
            await Tap(Key.V);Need(Released&&release.Charge==0&&sequence.Left(time)==0,"actual V consumes earned gauge, no opener");
            int hp=target.Hp,negativeCoins=j.Coins,negativeXp=LifetimeXp();
            await Tap((Key)((int)Key.Key0+int.Parse(finale)));
            await Until(()=>target.Hp<hp,45,"actual unpaired damaging finale");
            Need(target.Hp>0&&!j.Proven(school)&&j.Coins==negativeCoins&&LifetimeXp()==negativeXp,
                "actual unpaired finale does damage but grants no mastery");
            GD.Print($"MASTER GUIDE actual unpaired finale HP {hp}->{target.Hp}, no proof");
            Guard(true);await Until(()=>extraCooldowns[12]<=0&&recovery<=0&&dodge<=0&&energy>=40,440,"natural finale cooldown");
            Guard(false);await Frames(3);Need(Released,"actual earned release still active");
            // Continue same rival after legitimate knockback; W, not placement.
            for(int i=0;i<130&&target.A.Pos.DistanceTo(body.Position)>3.2f;i++)
            {Turn(target.A.Pos);Keys(Key.W,true);await Frames(1);}
            Keys(Key.W,false);await Frames(4);
            await Lock(target);
            Need(target.Hp>0&&target.A.Pos.DistanceTo(body.Position)<4f&&Released,"real opener reach after native cooldown");
            hp=target.Hp;await Tap((Key)((int)Key.Key0+int.Parse(opener)));
            await Until(()=>target.Hp<hp,45,"actual positive same-target opener");
            Need(target.Hp>0&&sequence.Marked(target,time)&&!j.Proven(school),"actual mark, no premature mastery");
            await Until(()=>recovery<=0&&dodge<=0&&hud.SchoolLinkReady,90,"actual existing link cue ready");
            hp=target.Hp;coins=j.Coins;xp=LifetimeXp();int kills=j.Kills,goal=j.Goal;
            await Tap((Key)((int)Key.Key0+int.Parse(finale)));
            await Until(()=>target.Hp<hp,45,"actual qualified finale damage");
            int ordinary=target.Hp<=0&&kills<goal?1:0;
            Need(j.Proven(school)&&!sequence.Marked(target,time)&&j.Coins==coins+Journey.ProofCoins+ordinary*11&&
                LifetimeXp()==xp+Journey.ProofXp+ordinary*44,"actual qualified live pair grants exactly one mastery above ordinary reward");
            GD.Print($"MASTER GUIDE actual qualified same-target pair HP {hp}->{target.Hp}, proof +{Journey.ProofXp} XP/+{Journey.ProofCoins} coins");
            stage="earned archive and completed guidance";
            SaveJourney();saved=LoadSlot();
            Need(saved.Journey.Proven(saved.Journey.ActiveSchool!)&&saved.Journey.Coins==j.Coins&&
                saved.Journey.EquippedSkills().SequenceEqual(originalBar),"actual persistent mastery and unchanged bar");
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Frames(12);Close();
            await OpenJ();Need(Nodes<PanelContainer>("MasterReleaseCard").Length==0&&j.Proven(j.ActiveSchool!),
                "completed archived mastery no longer advertised");
            GD.Print("WORLD46 MASTER EQUIPPED RELEASE PASS actual J/G/F1 and real map pin, native 1280/820 layouts, actual live charge/unpaired + qualified pair, exact archive");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WORLD46 MASTER GUIDE FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Stop();Guard(false);}
    }
}

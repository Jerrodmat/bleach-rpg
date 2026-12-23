using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BattleSetCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/battle-set-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated battle set test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBattleSets();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBattleSets()
    {
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        string[] Labels()=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Where(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()).Select(l=>l.Text).ToArray();
        async Task Click(string text,bool name=false)
        {
            var b=Buttons().Single(x=>name?x.Name.ToString()==text:x.Text.Contains(text,StringComparison.Ordinal));
            Need(!b.Disabled,"Button unexpectedly disabled: "+text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Ledger()
        {
            await Press(Key.J);Need(panel?.Name=="JourneyOverview","Actual J");
            await Click("Battle sets");Need(panel?.Name=="BattleSets","Actual Soul ledger");
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        void Comparison(int slot,int count)
        {
            var badge=Find<Label>($"BattleSetMatch{slot}");
            Need(badge.GetMeta("changes").AsInt32()==count&&badge.Text==
                (count==0?"MATCHES CURRENT KIT":$"{count} {(count==1?"CHANGE":"CHANGES")} IF EQUIPPED"),
                "Actual saved kit semantic comparison");
            if(count>0)Need(Find<Label>($"BattleSetChanges{slot}").Text.Contains("Release school")&&
                Find<Label>($"BattleSetChanges{slot}").Text.Contains("Hotbar ("),"Actual changed categories");
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("LedgerColumns");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,
                "Actual responsive kit ledger");
            var a=Find<PanelContainer>("ActiveBattleSet").GetGlobalRect();var b=Find<PanelContainer>("BattleSetCard1").GetGlobalRect();
            var bounds=scroll.GetGlobalRect();
            Need(a.Position.X>=bounds.Position.X-.5f&&a.End.X<=bounds.End.X+.5f&&b.Position.X>=bounds.Position.X-.5f&&
                b.End.X<=bounds.End.X+.5f&&(columns==2?b.Position.X>=a.End.X:b.Position.Y>=a.End.Y),
                "Actual shared mastery and saved comparison cards fit");
            foreach(var name in new[]{"BattleSetMatch1","BattleSetMatch2","BattleSetSharedMastery","BattleSetChanges1"})
            {
                var label=Find<Label>(name);Need(label.GetThemeFontSize("font_size")>=14&&label.Size.X<=Mathf.Max(a.Size.X,b.Size.X),
                    "Actual visible comparison and mastery readability");
            }
            GD.Print($"BATTLE SET COMPARISON LAYOUT {width}x{height} columns {columns}");
        }
        void Kit(bool b,string school,string discipline,Talent talent,int trophy)
        {
            // Set up the two legal existing builds, using the same authorities
            // the normal B/F1/I menus use. The new actual UI records and equips.
            Need(j.EquipPlans(new Build(3,0,0,3),new Build(0,3,3,0),b,
                new TrainingPlan(new Build(15,0,0,12),TrainingSignature.Breaker),
                new TrainingPlan(new Build(0,9,18,0),TrainingSignature.Shelter)),"Legal training draft");
            Need(j.Study(Array.FindIndex(j.Schools,s=>s.Name==school))&&
                j.ChooseDiscipline(Array.FindIndex(j.Disciplines,d=>d.Name==discipline))&&
                j.EquipTalent(talent)&&j.EquipTrophy(trophy),"Legal kit selections");
            j.BindSkill(b?8:9,14);j.BindSkill(b?9:8,11);RefreshSkills();
        }
        void Safe()
        {
            Close();focus=allyFocus=null;flow=new();guard=false;recovery=dodge=dash=0;time+=20;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();life=Math.Min(life,MaxLife);UpdateHud();
            Need(BattleSetLock()==null,"Expected safe location");
        }
        void ActualKit(BattleSet set,bool b)
        {
            Need(j.UsingB==b&&j.ActiveBuild==set.Focus&&j.ActivePlan==set.Training&&
                j.ActiveSchool?.Name==set.SchoolKey&&j.ActiveDiscipline?.Name==set.TechniqueKey&&
                j.ActiveTalent==set.Talent&&j.Trophy.Id==set.Trophy&&
                j.EquippedSkills().SequenceEqual(set.Bar)&&hud.SkillIds.SequenceEqual(set.Bar),
                "Complete actual selected kit and HUD bar");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://battle-set-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":5,"Realm":0,"Cleared":3,"Examined":[true,true,true]}""");
            var next=Journey.Load(seed);
            Need(next.CanManageBattleSets,"Valid isolated completed origin");
            var look=Wardrobe.Starter(4);look.Name="Battle set QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);Safe();
            Kit(false,"Folded Page","Loose Thread",Talent.Resolve,1);
            var kitA=j.CurrentBattleSet();await Ledger();
            await Click("RecordBattleSet1",true);
            Need(Labels().Any(t=>t.Contains("Dog Ear")&&t.Contains("Loose Thread")),"Recorded actual set A preview");
            Comparison(1,0);
            Need(Find<Label>("BattleSetSharedMastery").Text.Contains(Journey.KeepsakeName(Keepsake.Bracelet)),
                "Actual currently carried mastery separate from recorded kit");
            await Click("BattleSetMasteryButton",true);
            await Click(Journey.KeepsakeName(Keepsake.Watch));
            Need(panel==null&&j.Treasure==Keepsake.Watch,"Actual M keepsake selection via direct shortcut");
            await Ledger();Comparison(1,0);
            Need(Find<Label>("BattleSetSharedMastery").Text.Contains(Journey.KeepsakeName(Keepsake.Watch)),
                "Mastery change alone does not falsely mark recorded kit different");
            await Press(Key.Escape);Need(panel==null,"Close ledger");

            Kit(true,"Flower Pins","Three Leaves",Talent.Mercy,2);
            var kitB=j.CurrentBattleSet();await Ledger();
            await Click("RecordBattleSet2",true);
            Need(Labels().Any(t=>t.Contains("Petal Screen")&&t.Contains("Three Leaves")),"Recorded actual set B preview");
            ActualKit(kitB,true);Comparison(1,7);Comparison(2,0);
            await Layout(1280,720,2);await Layout(820,620,1);
            // A non-empty slot asks before replacing; cancellation preserves set.
            await Click("RecordBattleSet1",true);
            await Click("Keep existing set");
            Need(j.SavedBattleSet(0)?.SchoolKey=="Folded Page","No accidental overwrite");
            // Live recovery gate must disable controls and also reject a delayed signal.
            var oldButton=Buttons().Single(x=>x.Name.ToString()=="EquipBattleSet1B");
            recovery=.3f;oldButton.EmitSignal(Godot.Button.SignalName.Pressed);
            ActualKit(kitB,true);
            await Press(Key.Escape);await Ledger();
            Need(Buttons().Where(b=>b.Name.ToString().StartsWith("EquipBattleSet")).All(b=>b.Disabled),
                "Recovery lock in actual menu");
            await Press(Key.Escape);recovery=0;Safe();

            // Equip in the opposite existing training slot explicitly; retain A.
            var originalA=(j.BuildA,j.TrainingA);
            float hp=life-50;life=hp;energy=61;extraCooldowns[14]=2.5f;cooldown[0]=1.75f;
            int charge=release.Charge;await Ledger();await Click("EquipBattleSet1B",true);
            Need(panel==null,"Equip A kit into B closes panel");
            ActualKit(kitA,true);
            Need(j.Treasure==Keepsake.Watch,"Swapping saved kit does not replace shared keepsake");
            await Ledger();Comparison(1,0);Comparison(2,7);await Press(Key.Escape);
            Need((j.BuildA,j.TrainingA)==originalA&&life<=hp&&energy==61&&
                extraCooldowns[14]==2.5f&&cooldown[0]==1.75f&&release.Charge==charge,
                "Other training slot, HP/SP/charge and cooldowns preserved");

            // Live actual damage from the restored offensive race technique.
            var foe=foes.Single(x=>x.WorldId==1);
            foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Right,Vector3.Left}.FirstOrDefault(v=>
                ClearTownPath(origin,origin+v*3)&&!InsideRaid(origin+v*3));
            Need(axis!=Vector3.Zero,"Real clear target lane");
            body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            foe.A.Pos=origin+axis*3;foe.Recover();foe.Max=24000;foe.Hp=10000;foe.Delay=12;
            focus=foe;yaw=Facing(axis);guard=false;recovery=dodge=0;energy=100;
            int before=foe.Hp;
            CastTechnique(14);Need(foe.Hp==before&&energy==100,"Shared cooldown cannot be bypassed");
            extraCooldowns[14]=0; // deterministic elapsed time for paused fixture
            CastTechnique(14);
            Need(foe.Hp<before&&energy==90&&extraCooldowns[14]==5&&foe.Stun>=.59f,
                "Actual offensive Loose Thread cost, damage and bind");
            float spent=extraCooldowns[14];
            Safe();
            var originalB=(j.BuildB,j.TrainingB);
            await Ledger();await Click("EquipBattleSet2A",true);
            ActualKit(kitB,false);
            Need((j.BuildB,j.TrainingB)==originalB&&extraCooldowns[14]==spent,
                "Restore other kit without resetting spent technique cooldown");
            energy=100;ward=0;CastTechnique(14);
            Need(energy==100&&ward==0,"Defensive kit cannot bypass shared cooldown either");
            extraCooldowns[14]=0;
            CastTechnique(14);
            Need(energy==84&&Mathf.Abs(ward-3.2f)<.001f&&extraCooldowns[14]==10,
                "Actual defensive Three Leaves ward and cost");
            recovery=0;Safe();SaveJourney();
            var saved=characters.List(()=>look).Single(s=>s.Path==slot);
            Need(saved.Journey.BattleSetAvailable(0)&&saved.Journey.BattleSetAvailable(1),"Archive retained both sets");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames(4);Safe();
            ActualKit(kitB,false);
            Need(j.Treasure==Keepsake.Watch,"Archive preserves shared mastery after both kit swaps");
            await Ledger();Comparison(1,7);Comparison(2,0);
            Need(Buttons().Any(b=>b.Name.ToString()=="EquipBattleSet1A"&&!b.Disabled)&&
                Buttons().Any(b=>b.Name.ToString()=="EquipBattleSet2B"&&!b.Disabled),
                "Actual reloaded ledger still offers both kits");
            GD.Print("BATTLE SET CHECK COMPLETE two complete saved kits, native J/record/equip/cancel/recovery, live bind vs ward, cooldown/resource and isolated archive");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

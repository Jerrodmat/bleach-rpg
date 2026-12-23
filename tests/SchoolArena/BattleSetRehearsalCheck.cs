using Godot;
using System.IO;

namespace Adventure;

public partial class BattleSetRehearsalCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/battle-set-rehearsal-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated battle-set rehearsal profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBattleSetRehearsal();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBattleSetRehearsal()
    {
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)
        {
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=false});
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(Func<Button,bool> pred)
        {
            var matches=Buttons().Where(b=>pred(b)&&!b.Disabled).ToArray();
            Need(matches.Length==1,"one actual enabled menu control");
            matches[0].EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task LeaveMenus()
        {
            for(int i=0;i<3&&panel!=null;i++){Tap(Key.Escape);await Frames();}
            Need(panel==null,"actual back to quiet field");
        }
        async Task Ledger()
        {
            Tap(Key.J);await Frames();
            Need(panel?.Name=="JourneyOverview","actual Journey");
            await Click(b=>b.Text.Contains("Battle sets"));
            Need(panel!=null&&Find<PanelContainer>("BattleSetCard1")!=null,"actual Battle Sets");
        }
        async Task Record(int index,bool gear)
        {
            await Click(b=>b.Name==(gear?"RecordBattleSetOrigin":"RecordBattleSet")+index);
            if(Buttons().Any(x=>x.Text=="Replace set"))await Click(b=>b.Text=="Replace set");
            Need(j.SavedBattleSet(index-1)!=null&&Find<PanelContainer>("BattleSetCard"+index)!=null,
                "actual recorded kit and ledger");
        }
        async Task Gear(Keepsake item)
        {
            Tap(Key.M);await Frames();
            await Click(b=>b.Text.StartsWith(Journey.KeepsakeName(item),StringComparison.Ordinal));
            Need(panel==null&&j.Treasure==item,"actual M equipment selection");
        }
        async Task School(string name,bool remove=false)
        {
            Tap(Key.G);await Frames();
            Need(panel is PathBook,"actual G PathBook");
            await Click(b=>b.Text.StartsWith("Explore ",StringComparison.Ordinal));
            var search=panel!.FindChildren("*","LineEdit",true,false).OfType<LineEdit>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion());
            search.Text=name;
            search.EmitSignal(LineEdit.SignalName.TextChanged,name);
            await Frames();
            await Click(b=>b.Text==(remove?"Return to origin path":"Equip"));
            Need(remove?j.ActiveSchool==null:j.ActiveSchool?.Name==name,"actual G earned school selection");
            await LeaveMenus();
        }
        async Task GroundAt(Vector3 point)
        {
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!Flying&&!AirWalking&&BattleSetLock()==null,"actual safe ground near Nao");
            UpdateHud();
        }
        async Task QuietChild(Expedition r)
        {
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in r.audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
        }
        async Task<Expedition> Rehearse(int slot,Keepsake expected)
        {
            var kit=j.SavedBattleSet(slot-1)!;
            await Click(b=>b.Name=="RehearseBattleSet"+slot);
            await Frames(8);
            var r=dojo??throw new InvalidOperationException("actual child missing");
            for(int i=0;i<60&&!r.body.IsOnFloor();i++)await Frames(1);
            Need(r.body.IsOnFloor()&&r.j.IsTestRun&&r.j.IsDraftRehearsal&&r.GetViewport() is SubViewport&&
                !ReferenceEquals(r.j,j)&&!ReferenceEquals(r.wardrobe,wardrobe),"actual isolated unsaveable rehearsal");
            Need(r.j.ActiveSchool?.Name==kit.SchoolKey&&r.j.ActiveDiscipline?.Name==kit.TechniqueKey&&
                r.j.ActiveTalent==kit.Talent&&r.j.Trophy.Id==kit.Trophy&&r.j.ActiveBuild==kit.Focus&&
                r.j.ActivePlan==kit.Training&&r.j.EquippedSkills().SequenceEqual(kit.Bar)&&
                r.hud.SkillIds.SequenceEqual(kit.Bar)&&r.j.Treasure==expected&&r.j.Level==j.Level&&
                r.j.UsingB==j.UsingB&&r.hud.Zone.Contains("Battle set "+slot.ToString("00")),
                "actual complete recorded selection, hotbar and origin equipment in child");
            r.SetPhysicsProcess(false);
            return r;
        }
        async Task<float> PulseReel(Expedition r)
        {
            var f=r.foes.Single();int hp=f.Hp,damage=r.dojoDamage;
            Need(r.focus==f&&r.body.Position.DistanceTo(f.A.Pos)<6&&
                int.TryParse(r.j.KeyForArt(2),out int _),"actual reflection in Pulse Reel range");
            int key=int.Parse(r.j.KeyForArt(2));
            Tap((Key)((int)Key.Key0+key));await Frames(2);
            Need(r.dojoDamage>damage&&f.Hp==hp&&r.cooldown[1]>0&&
                r.j.Attunement(r.j.Treasure)==j.Attunement(r.j.Treasure),"real accepted Pulse Reel, frozen earned attunement");
            GD.Print($"BATTLE SET REHEARSAL real Pulse Reel {r.j.Treasure} damage={r.dojoDamage-damage} ward={r.ward:0.00}");
            return r.ward;
        }
        void Advance(Expedition r,float target)
        {
            float dt=Mathf.Max(0,target-r.time);
            r.time+=dt;r.recovery=Mathf.Max(0,r.recovery-dt);
            for(int i=0;i<r.cooldown.Length;i++)r.cooldown[i]=Mathf.Max(0,r.cooldown[i]-dt);
        }
        float Punch(Expedition r,int step)
        {
            var f=r.foes.Single();int damage=r.dojoDamage;
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            Need(r.pending!=null&&r.pending.Target==f&&r.pending.Step==step&&
                !r.flow.Aerial&&!r.flow.Countering,"actual admitted grounded LMB "+step);
            Advance(r,r.pending!.At+.001f);
            float before=r.cooldown[1];
            r.Contact();
            Need(r.dojoDamage>damage&&r.flow.Confirmed,"actual confirmed reflected strike "+step);
            float rewind=before-r.cooldown[1];
            Advance(r,r.flow.Started+r.flow.Beat.Recovery+.005f);
            return rewind;
        }

        try
        {
            string source=ProjectSettings.GlobalizePath("user://battle-set-rehearsal-source.json");
            File.WriteAllText(source,"""{"Route":4,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"MemoriesOfHome":[0,0,0]}""");
            var state=Journey.Load(source);
            Need(state.CanManageBattleSets&&state.ActiveSchool==null&&state.Treasure==Keepsake.Bracelet,
                "legal earned returning Fullbringer, no fabricated school or mastery");
            var look=Wardrobe.Starter(4);look.Name="Battle set rehearsal QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("isolated slot");
            EnterJourney(slot,state,look);await Frames();await GroundAt(mentorPos+Vector3.Back*1.3f);

            stage="actual no-school record";
            await Ledger();await Record(3,false);
            var noSchool=Find<Button>("RehearseBattleSet3");
            Need(noSchool.Disabled&&noSchool.TooltipText.Contains("earned school"),"ordinary school-less kit cannot launch a false school preview");
            await LeaveMenus();

            stage="record actual Bracelet school kit";
            await School("Giant Cuff");
            await Ledger();await Record(1,true);
            Need(j.SavedBattleSet(0)?.OriginGear==new OriginEquipment(4,(int)Keepsake.Bracelet)&&
                j.SavedBattleSet(0)?.SchoolKey=="Giant Cuff","actual explicit Bracelet + earned school record");
            await LeaveMenus();

            stage="record actual Watch school and ordinary kits";
            await School("Brass Watch");await Gear(Keepsake.Watch);
            await Ledger();await Record(2,true);await Record(3,false);
            Need(j.SavedBattleSet(1)?.OriginGear==new OriginEquipment(4,(int)Keepsake.Watch)&&
                j.SavedBattleSet(1)?.SchoolKey=="Brass Watch"&&j.SavedBattleSet(2)?.OriginGear==null,
                "actual separate saved explicit/ordinary gear semantics");
            await LeaveMenus();

            stage="actual parent unequipped school and Wings";
            await School("Brass Watch",remove:true);await Gear(Keepsake.Wings);
            Need(j.ActiveSchool==null&&j.Treasure==Keepsake.Wings&&BattleSetLock()==null,
                "real parent without current school can test an earned saved school");
            var parent=j.CurrentBattleSet(true);var a=j.BuildA;var b=j.BuildB;var pa=j.TrainingA;var pb=j.TrainingB;
            bool side=j.UsingB;int xp=j.Xp,coins=j.Coins,level=j.Level,charge=release.Charge;
            float hp=life,sp=energy;var cds=cooldown.ToArray();var pos=body.Position;
            byte[] bytes=File.ReadAllBytes(slot);
            void ParentUnchanged()
            {
                Need(Journey.BattleSetChanges(j.CurrentBattleSet(true),parent).Length==0&&j.BuildA==a&&j.BuildB==b&&
                    j.TrainingA==pa&&j.TrainingB==pb&&j.UsingB==side&&j.Level==level&&j.Xp==xp&&j.Coins==coins&&
                    j.Attunement(Keepsake.Bracelet)==0&&j.Attunement(Keepsake.Watch)==0&&j.Attunement(Keepsake.Wings)==0&&
                    life==hp&&energy==sp&&release.Charge==charge&&body.Position==pos&&cooldown.SequenceEqual(cds)&&
                    File.ReadAllBytes(slot).SequenceEqual(bytes)&&!j.IsTestRun&&!j.IsDraftRehearsal,
                    "exact parent state, both drafts, gear, resources, position, progression and archive retained");
            }
            await Ledger();
            // Actual visible responsive controls, and even a stale signal
            // while a recovery lock is engaged cannot start a rehearsal.
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(820,620)})
            {
                panel!.Size=size;await Frames(8);
                var clip=Find<ScrollContainer>("LedgerScroll").GetGlobalRect();
                foreach(int i in new[]{1,2,3})
                {
                    var btn=Find<Button>("RehearseBattleSet"+i);var r=btn.GetGlobalRect();
                    Need(!btn.Disabled&&r.Position.X>=clip.Position.X-.5f&&r.End.X<=clip.End.X+.5f&&
                        btn.GetThemeFont("font").GetStringSize(btn.Text,fontSize:btn.GetThemeFontSize("font_size")).X<=btn.Size.X-8,
                        "native safe kit rehearsal button fits "+size);
                }
            }
            var stale=Find<Button>("RehearseBattleSet1");
            recovery=.3f;stale.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
            Need(dojo==null,"actual stale click cannot bypass recovery lock");
            recovery=0;ParentUnchanged();

            stage="actual Bracelet rehearsal";
            var r1=await Rehearse(1,Keepsake.Bracelet);
            float bracelet=await PulseReel(r1);
            Need(Mathf.Abs(bracelet-1)<.02f&&r1.j.Attunement(Keepsake.Bracelet)==0,
                "actual unmastered saved Bracelet grants native 1-second ward without growth");
            ParentUnchanged();
            Tap(Key.R);await Frames(4);
            Need(r1.dojoDamage==0&&r1.j.Treasure==Keepsake.Bracelet&&r1.j.ActiveSchool?.Name=="Giant Cuff",
                "actual R resets fight but retains selected kit");
            await QuietChild(r1);Tap(Key.Escape);await Frames();
            Need(dojo==null&&Find<PanelContainer>("BattleSetCard1")!=null,"actual Esc returns Battle Sets");
            ParentUnchanged();

            stage="actual Watch rehearsal";
            var r2=await Rehearse(2,Keepsake.Watch);
            float watch=await PulseReel(r2);
            Need(watch<=.01f&&bracelet>watch,"same actual Pulse Reel lacks Bracelet ward in saved Watch kit");
            Advance(r2,r2.time+r2.recovery+.02f);
            Need(Punch(r2,1)<.01f&&Punch(r2,2)<.01f,"ordinary first two hits do not rewind Watch");
            float rewind=Punch(r2,3);
            Need(Mathf.Abs(rewind-.8f)<.02f&&r2.j.Attunement(Keepsake.Watch)==0,
                "actual accepted three-hit saved Watch finisher rewinds cooldown .8 seconds, mastery frozen");
            GD.Print($"BATTLE SET REHEARSAL actual Watch finisher rewind={rewind:0.00}s");
            Need(r2.j.Xp==xp&&r2.j.Coins==coins&&r2.j.Level==level,"no rewards in copied live actions");
            await QuietChild(r2);Tap(Key.B);await Frames();
            Need(dojo==null&&Find<PanelContainer>("BattleSetCard2")!=null,"actual B returns Battle Sets");
            ParentUnchanged();

            stage="actual ordinary kit preserves current gear";
            var r3=await Rehearse(3,Keepsake.Wings);
            Need(await PulseReel(r3)<=.01f&&r3.j.Treasure==Keepsake.Wings,
                "ordinary kit uses current gear rather than silently restoring old Watch");
            await QuietChild(r3);Tap(Key.Escape);await Frames();ParentUnchanged();

            stage="explicit equip is sole commit";
            await Click(b=>b.Name=="EquipBattleSet1B");
            var selected=j.SavedBattleSet(0)!;
            Need(panel==null&&j.UsingB&&j.ActiveSchool?.Name=="Giant Cuff"&&j.Treasure==Keepsake.Bracelet&&
                j.EquippedSkills().SequenceEqual(selected.Bar)&&j.BuildA==a&&j.TrainingA==pa&&
                !File.ReadAllBytes(slot).SequenceEqual(bytes)&&j.Level==level&&j.Xp==xp&&j.Coins==coins,
                "only actual explicit equip writes real archived kit, no progress reward");
            var saved=ExistingCharacters().Single(x=>x.Path==slot).Journey;
            Need(saved.UsingB&&saved.ActiveSchool?.Name=="Giant Cuff"&&saved.Treasure==Keepsake.Bracelet&&
                !saved.IsTestRun&&!saved.IsDraftRehearsal,"actual persisted explicit choice");
            GD.Print("BATTLE SET REHEARSAL PASS actual J/M/G record, no-school and recovery lock, real Fullbring Bracelet Ward/Watch rewind, ordinary gear fallback, exact no-write/return and explicit equip");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("BATTLE SET REHEARSAL FAILED "+stage+": "+e);GetTree().Quit(1);}
    }
}

using Godot;
using System.IO;
namespace Adventure;

public partial class TrainingFolioCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/training-folio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Training Folio QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckTrainingFolios();}).CallDeferred();
    }
}
public partial class Expedition
{
    readonly record struct FolioHit(ReleaseHit Hit,Journey.ArtPerk Perk,float Time,float Spirit,float FirstCd,float Ready);
    readonly List<FolioHit> folioContacts=[],folioGrants=[];
    float FolioReady()=>(float)(typeof(PassiveTracker).GetField("ready",
        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.GetValue(passive)
        ??throw new InvalidOperationException("Shared passive timer not found."));
    partial void ObserveTrainingFolioContactForQa(ReleaseHit hit,Journey.ArtPerk perk,bool before)
    {
        if(!TrainingFolioBook.IsFolio(j.ActiveTalent))return;
        var sample=new FolioHit(hit,perk,time,energy,cooldown[0],FolioReady());
        if(before)folioContacts.Add(sample);else folioGrants.Add(sample);
    }
    protected async Task CheckTrainingFolios()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        bool enabled=TrainingFolioBook.Enabled,walking=false,holdingGuard=false;
        var args=OS.GetCmdlineUserArgs();
        Talent selected=args.Contains("--sky")?Talent.SkyCadence:args.Contains("--far")?Talent.FarRhythm:Talent.CounterBreath;
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        static void Mouse(MouseButton button,bool pressed)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=button,Pressed=pressed});
        void Lmb(){Mouse(MouseButton.Left,true);Mouse(MouseButton.Left,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Guard(bool yes){if(holdingGuard==yes)return;holdingGuard=yes;Mouse(MouseButton.Right,yes);}
        void Turn(Vector3 p){var d=Flat(p-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        Button ButtonBy(string label,bool name=false)=>Buttons().Single(b=>name?b.Name.ToString()==label:b.Text.StartsWith(label,StringComparison.Ordinal));
        async Task Click(string label,bool byName=false)
        {var b=ButtonBy(label,byName);Need(!b.Disabled,"Actual enabled button "+label);b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();}
        void Stage(Vector3 pos,string why)
        {
            Walk(false);Guard(false);if(panel!=null)Close();if(focus!=null)ToggleFocus();
            world.Stream(pos,Vector3.Zero);body.Position=pos+Vector3.Up*.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("FOLIO navigation-only "+why+" "+pos);
        }
        async Task WalkTo(Vector3 p,float close=.8f,int n=500)
        {
            for(int i=0;i<n&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(5);Need(Flat(body.Position-p).Length()<close+.7f,"Actual W reaches "+p+" at "+body.Position);
        }
        async Task Talk()
        {Need(Near(mentorPos)&&body.IsOnFloor(),"Actual grounded Nao E radius");Tap(Key.E);await Wait();Need(panel!=null,"Actual guide panel");}
        async Task OpenShop()
        {await Talk();await Click("Training folios · Learn a combat passive");Need(panel?.Name=="TrainingFolios","Actual physical folio shop");}
        async Task Buy(Talent perk)
        {await Click("TrainingFolioBuy"+(int)perk,true);Need(j.OwnsTrainingFolio(perk),"Actual paid ownership "+perk);}
        async Task EquipShop(Talent perk)
        {await Click("TrainingFolioEquip"+(int)perk,true);await Click("PassiveEquip",true);Need(j.ActiveTalent==perk,"Actual F1 single passive "+perk);Close();await Wait();}
        async Task Ledger()
        {Tap(Key.J);await Wait();Need(panel?.Name=="JourneyOverview","Actual J");await Click("Battle sets");Need(panel?.Name=="BattleSets","Actual preset ledger");}
        void Target(Foe f)
        {if(focus==f)return;if(focus!=null)ToggleFocus();Turn(f.A.Pos);ToggleFocus();Need(focus!=null&&reticle!=null,"Actual lock-on");if(focus!=f)focus=f;}
        async Task EnterDojo()
        {
            var point=Center(District.Danger);
            Stage(point+Vector3.Back*14.3f,"outside original Iron Bell circle");await Wait(12);
            Need(!InDanger(body.Position),"Actual outside danger");
            await WalkTo(point+Vector3.Back*4.5f,.6f);
            Need(InDanger(body.Position)&&body.IsOnFloor(),"Actual grounded entry into field");
        }
        async Task ApproachFoe(Foe f)
        {
            for(int i=0;i<180&&(recovery>0||Flat(f.A.Pos-body.Position).Length()>2.4f);i++)
            {if(Flat(f.A.Pos-body.Position).Length()>2.4f){Turn(f.A.Pos);Walk(true);}else Walk(false);await Wait(1);}
            Walk(false);Need(Flat(f.A.Pos-body.Position).Length()<=2.7f&&recovery<=0,"Actual living foe melee reach");
            Target(f);
        }
        async Task<Foe> Defense()
        {
            Foe? candidate=null;
            for(int i=0;i<360;i++)
            {
                candidate=foes.FirstOrDefault(f=>f.FieldGuard&&f.Hp>0&&f.Windup>0&&f.Windup<=.075f&&InsideAttack(f));
                if(candidate!=null)break;
                var closest=foes.Where(f=>f.FieldGuard&&f.Hp>0).OrderBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).First();
                if(Flat(closest.A.Pos-body.Position).Length()>2.35f){Turn(closest.A.Pos);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);Need(candidate!=null,"Actual live field guard committed attack");
            Guard(true);
            await Until(()=>precision=="Perfect parry"&&perfectUntil>time&&counterTarget is {FieldGuard:true,Hp:>0},20,"Real perfect parry");
            Guard(false);await Wait(2);var source=counterTarget!;Target(source);return source;
        }
        void DomainControls(Journey save)
        {
            var t=new PassiveTracker();var counter=new ReleaseHit(0,1,false,true,false,2,false);
            var far=new ReleaseHit(1,0,false,false,false,10,false);var air=new ReleaseHit(0,3,true,false,false,2,false);
            Need(save.EquipTalent(Talent.CounterBreath),"Owned counter domain fixture");
            Need(t.Trigger(save,0,counter,false)==default&&t.Trigger(save,float.NaN,counter,true)==default&&
                t.Trigger(save,0,counter with{Counter=false},true)==default&&
                t.Trigger(save,0,counter with{Slot=1},true)==default,"Counter denies practice, malformed time and wrong contact");
            Need(t.Trigger(save,0,counter,true)==new Journey.ArtPerk(Spirit:10),"True basic counter");
            Need(save.EquipTalent(Talent.FarRhythm)&&t.Trigger(save,4.99f,far,true)==default,
                "Shared cooldown survives different equipped talent");
            Need(t.Trigger(save,5,far with{Range=9.999f},true)==default&&t.Trigger(save,5,far with{Range=float.NaN},true)==default&&
                t.Trigger(save,5,far with{Range=float.PositiveInfinity},true)==default&&
                t.Trigger(save,5,far with{Slot=3},true)==default&&t.Trigger(save,5,far with{Slot=11},true)==default,
                "Far denies under-range, nonfinite range, ward and release art");
            Need(t.Trigger(save,5,far,true)==new Journey.ArtPerk(Spirit:10)&&t.Trigger(save,9,far,true)==default,
                "Exact range boundary and same shared cooldown");
            GD.Print("FOLIO DOMAIN invalid / wrong / nonlive / cross-slot shared cooldown PASS");
        }
        void CheckGrant(Journey.ArtPerk expected)
        {
            Need(folioGrants.Count==1,"One actual grant, got "+folioGrants.Count);
            var after=folioGrants.Single();var before=folioContacts.Single(x=>x.Perk!=default);
            Need(after.Perk==expected&&before.Perk==expected&&Mathf.Abs(after.Ready-(after.Time+PassiveTracker.Delay))<.002f,
                "Actual accepted contact and shared 5-second cooldown");
            Need(Mathf.Abs(after.Spirit-Mathf.Min(100,before.Spirit+expected.Spirit))<.002f&&
                Mathf.Abs(after.FirstCd-(expected.Slot==1?Mathf.Max(0,before.FirstCd-expected.Seconds):before.FirstCd))<.002f,
                "Actual GrantPerk delta/cap matches contact data");
            if(expected.Spirit>0)Need(after.Spirit>before.Spirit,"Actual usable SP recovery, not capped no-op");
            if(expected.Slot==1)Need(before.FirstCd>.1f&&after.FirstCd<before.FirstCd,"Actual running cooldown cut, not zero-CD no-op");
            GD.Print($"FOLIO ACTUAL {selected} hit={before.Hit} SP {before.Spirit:F3}->{after.Spirit:F3} core one {before.FirstCd:F3}->{after.FirstCd:F3} ICD={after.Ready-after.Time:F3}s contacts={folioContacts.Count}");
        }
        string stage="legacy";
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://training-folio-legacy.json");
            string old="""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":1,"Cleared":1,"Examined":[true,true,true],"Coins":120,"Xp":37,"MovementXp":100,"ChronicleBits":192,"ChosenTalent":2}""";
            File.WriteAllText(seed,selected==Talent.SkyCadence?old.Replace("\"Coins\":120","\"Coins\":65"):old);
            var legacy=Journey.Load(seed);int starting=selected==Talent.SkyCadence?65:120;
            Need(legacy.Route==1&&legacy.Realm==1&&legacy.CanManageBattleSets&&legacy.TrainingFolioCount==0&&
                legacy.ActiveTalent==Talent.Mercy&&legacy.Coins==starting&&legacy.Xp==37&&legacy.ChronicleStage(3)==3,
                "Actual legacy old save unchanged and existing Mercy choice");
            var appearance=Wardrobe.Starter(1);appearance.Name="Training folio QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("Create isolated char");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(12);Close();
            Stage(mentorPos+Vector3.Back*7,"outside Nao radius");await Wait(12);
            Need(!Near(mentorPos),"Outside actual Nao radius");
            string? remoteLock=TrainingFolioShopLock();Need(remoteLock!=null,"Actual remote shop guard");
            if(enabled)
            {
                Tap(Key.J);await Wait();await Click("Training folios");
                Need(townPin?.Point==mentorPos&&j.Coins==starting&&j.TrainingFolioCount==0,"J tracks Nao only, no remote debit");
                Close();await Wait();
            }
            await WalkTo(mentorPos+Vector3.Back*1.8f);await Talk();
            Need(Buttons().Any(b=>b.Text.StartsWith("Training folios ·"))==enabled,"Actual Guide respects optional flag");
            if(!enabled)
            {
                Need(!j.BuyTrainingFolio(Talent.CounterBreath)&&j.ActiveTalent==Talent.Mercy&&j.Coins==starting,"Off means no purchase or talent change");
                Close();OpenSkills(false,selectedPassive:Talent.WindThread);await Wait();
                Need(!Buttons().Any(b=>b.Name.ToString()=="PassiveOption13"),"No new folio option when disabled");
                GD.Print("WORLD43 TRAINING FOLIOS DEFAULT-OFF legacy/guide/F1 PASS");GetTree().Quit();return;
            }
            stage="actual physical purchases";
            await Click("Training folios · Learn a combat passive");
            // A delayed real shop signal from outside proximity must fail even if
            // the player somehow moved before the callback; no other state is changed.
            var stale=ButtonBy("TrainingFolioBuy"+(int)selected,true);
            body.Position=mentorPos+Vector3.Back*7;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            stale.EmitSignal(Godot.Button.SignalName.Pressed);Close();await Wait(10);
            Need(j.Coins==starting&&j.TrainingFolioCount==0,"Stale remote buy no debit");
            await WalkTo(mentorPos+Vector3.Back*1.8f);await OpenShop();
            if(selected==Talent.SkyCadence)
            {
                await Buy(selected);Need(j.Coins==10&&j.ActiveTalent==Talent.Mercy&&j.TrainingFolioCount==1,"One exact debit, no automatic equip");
                Need(ButtonBy("TrainingFolioBuy13",true).Disabled,"Actual unavailable 55 coin control");
                await EquipShop(selected);await Ledger();await Click("RecordBattleSet1",true);Close();
                var r=Reload();Need(r.Journey.OwnsTrainingFolio(selected)&&r.Journey.SavedBattleSet(0)?.Talent==selected,"Actual sky disk/preset");
                var tracker=new PassiveTracker();var h=new ReleaseHit(0,3,true,false,false,2,false);
                Need(tracker.Trigger(r.Journey,0,h,false)==default&&tracker.Trigger(r.Journey,0,h with{Step=2},true)==default&&
                    tracker.Trigger(r.Journey,0,h with{Air=false},true)==default&&tracker.Trigger(r.Journey,0,h with{Counter=true},true)==default&&
                    tracker.Trigger(r.Journey,0,h with{Slot=1},true)==default&&tracker.Trigger(r.Journey,0,h,true)==new Journey.ArtPerk(Slot:1,Seconds:2)&&
                    tracker.Trigger(r.Journey,4.99f,h,true)==default,"Sky domain rejects invalid, shared cooldown");
            }
            else
            {
                await Buy(Talent.CounterBreath);
                Need(j.Coins==65&&j.ActiveTalent==Talent.Mercy&&!j.BuyTrainingFolio(Talent.CounterBreath),"First debit, no auto-equip / duplicate");
                await EquipShop(Talent.CounterBreath);await Ledger();await Click("RecordBattleSet1",true);Close();await Wait();
                await OpenShop();await Buy(Talent.FarRhythm);
                Need(j.Coins==10&&j.ActiveTalent==Talent.CounterBreath&&j.TrainingFolioCount==2&&ButtonBy("TrainingFolioBuy15",true).Disabled&&
                    !j.BuyTrainingFolio(Talent.SkyCadence),"Second exact debit, real unaffordable control");
                await EquipShop(Talent.FarRhythm);await Ledger();await Click("RecordBattleSet2",true);Close();await Wait();
                var r=Reload();Need(r.Journey.Coins==10&&r.Journey.ActiveTalent==Talent.FarRhythm&&r.Journey.TrainingFolioCount==2&&
                    r.Journey.SavedBattleSet(0)?.Talent==Talent.CounterBreath&&r.Journey.SavedBattleSet(1)?.Talent==Talent.FarRhythm,
                    "Actual two purchases and presets disk roundtrip");
                DomainControls(r.Journey);
            }
            stage="malformed receipt, disabled-save compatibility";
            File.WriteAllText(seed,old.Replace("\"ChosenTalent\":2","\"ChosenTalent\":13,\"TrainingFolioMask\":999"));
            var malformed=Journey.Load(seed);Need(malformed.TrainingFolioCount==0&&!malformed.BuyTrainingFolio(Talent.CounterBreath)&&
                malformed.Coins==120&&malformed.ActiveTalent==Talent.None,"Malformed bitfield fails closed, no debit");
            File.WriteAllText(seed,old.Replace("\"Level\":8","\"Level\":3"));
            var low=Journey.Load(seed);Need(low.Level==3&&!low.BuyTrainingFolio(Talent.CounterBreath)&&low.Coins==120,"Awakened low level cannot consume coins");
            var before=Reload();var talent=before.Journey.ActiveTalent;int count=before.Journey.TrainingFolioCount;
            TrainingFolioBook.Enabled=false;var disabled=Reload();
            Need(disabled.Journey.TrainingFolioCount==count&&disabled.Journey.ActiveTalent==Talent.None&&
                disabled.Journey.SavedBattleSet(0)!=null&&!disabled.Journey.BattleSetAvailable(0)&&
                !disabled.Journey.EquipBattleSet(0,false)&&!disabled.Journey.BuyTrainingFolio(selected),
                "Disabled read preserves owned receipt / preset but cannot equip/use/buy");
            Need(characters.Write(slot,disabled.Journey,disabled.Wardrobe),"Actual disabled save rewrite");
            TrainingFolioBook.Enabled=true;var back=Reload();
            Need(back.Journey.ActiveTalent==talent&&back.Journey.TrainingFolioCount==count&&back.Journey.BattleSetAvailable(0)&&
                back.Journey.Cleared==1&&back.Journey.StoryChapter==2&&back.Journey.ChronicleStage(3)==3&&back.Journey.Coins==10,
                "Flag off disk rewrite and re-enable recover choices, exact old receipts");
            EnterJourney(slot,back.Journey,back.Wardrobe);await Wait(14);Close();
            if(selected==Talent.CounterBreath)
            {
                await Ledger();await Click("EquipBattleSet1A",true);Need(j.ActiveTalent==selected,"Actual restored set A");
            }
            Need(j.ActiveTalent==selected,"Actual saved passive equipped");
            GD.Print("FOLIO physical E/F1 purchase, one-slot, disk/disabled/preset and old story controls PASS");
            stage="real live accepted contacts";
            if(selected==Talent.FarRhythm)
            {
                var f=foes.Single(x=>x.WorldId==1);
                Stage(f.Home+Vector3.Right*14,"existing western road patrol at ranged reach");await Wait(12);
                Target(f);Need(f.A.Pos.DistanceTo(body.Position)>=10&&f.A.Pos.DistanceTo(body.Position)<=20,"Actual ranged attack distance "+f.A.Pos.DistanceTo(body.Position));
                int hp=f.Hp;Tap(Key.Key1);await Until(()=>f.Hp<hp,30,"Actual ranged core art damage");
                CheckGrant(new Journey.ArtPerk(Spirit:10));
                Need(folioContacts[0].Hit.Slot==1&&folioContacts[0].Hit.Range>=10,"Actual ranged primary contact threshold");
            }
            else
            {
                await EnterDojo();
                var f=foes.Where(x=>x.FieldGuard&&x.Hp==x.Max&&x.Hp>0)
                    .OrderBy(x=>x.A.Pos.DistanceSquaredTo(body.Position)).First();
                await ApproachFoe(f);
                if(selected==Talent.CounterBreath)
                {
                    // First land an ordinary real hit (no folio proc), then
                    // earn the genuine RMB precision lease on a native guard.
                    int hp=f.Hp;Lmb();await Until(()=>f.Hp<hp,60,"Actual ordinary sword hit");
                    Need(folioContacts.Count>0&&folioContacts[0].Perk==default&&!folioContacts[0].Hit.Counter&&folioGrants.Count==0,
                        "Ordinary hit does not grant Counter Breath");
                    var source=await Defense();
                    // Perfect() itself restores 22 SP before the riposte. A
                    // ward spent *before* the enemy windup may naturally refill.
                    // Use a legal ordinary ward inside the real 1.15s counter
                    // lease instead; no injected meter or timing/foe state.
                    float lease=flow.CounterUntil,spiritBeforeWard=energy;
                    Need(lease-time>.9f&&cooldown[2]<=0,"Actual earned counter lease and unused ward");
                    Tap(Key.Key3);await Wait(3);
                    Need(spiritBeforeWard-energy>20&&ward>0&&flow.CounterUntil==lease,
                        "Actual ward spends SP while preserving earned counter lease");
                    await Until(()=>recovery<=0,60,"Actual natural ward recovery");
                    Need(flow.CounterUntil==lease&&lease-time>.25f&&energy<90,
                        $"Real uncapped SP and live counter window before input: SP {energy:F3}, lease {lease-time:F3}s");
                    GD.Print($"FOLIO actual parry/ward setup: SP {spiritBeforeWard:F3} -> {energy:F3}, counter lease {lease-time:F3}s");
                    hp=source.Hp;Lmb();await Wait(1);
                    Need(flow.Countering&&pending?.Target==source,"Actual parry riposte action");
                    await Until(()=>source.Hp<hp,65,"Accepted actual counter damage");
                    CheckGrant(new Journey.ArtPerk(Spirit:10));
                    var counterBefore=folioContacts.Single(h=>h.Perk!=default);
                    Need(counterBefore.Spirit<=90.001f&&Mathf.Abs(folioGrants.Single().Spirit-counterBefore.Spirit-10)<.002f,
                        "Actual full 10 SP earned on the genuine riposte, not merely a capped grant");
                }
                else
                {
                    // Wind Cut's real 2 s cooldown precedes the real three-hit aerial string.
                    int oldHp=f.Hp;Tap(Key.Key1);await Until(()=>f.Hp<oldHp,30,"Actual core art before aerial chain");
                    Need(cooldown[0]>1.3f&&folioGrants.Count==0,"Actual running first-art cooldown");
                    await Until(()=>recovery<=0,50,"Natural core recovery");
                    Tap(Key.Space);await Wait(3);Need(InFlight,"Normal jump");
                    for(int step=1;step<=3;step++)
                    {
                        int hp=f.Hp;Lmb();await Wait(1);Need(flow.Aerial&&!flow.Countering&&flow.Step==step&&pending?.Target==f,
                            "Actual aerial combo step "+step);
                        await Until(()=>f.Hp<hp,65,"Accepted actual aerial damage "+step);
                        if(step<3)
                        {
                            Need(folioGrants.Count==0,"No proc on nonfinal aerial opening");
                            await Until(()=>recovery<=0,60,"Natural air link recovery");
                        }
                    }
                    CheckGrant(new Journey.ArtPerk(Slot:1,Seconds:2));
                }
            }
            Need(j.TrainingFolioCount==count&&j.Coins>=10&&j.ActiveTalent==selected,"Live fighting does not debit owned skill");
            GD.Print("WORLD43 TRAINING FOLIOS COMPLETE "+selected+" physical UI, persistence, exact shared native grant");GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WORLD43 TRAINING FOLIOS FAIL "+stage+": "+e);GetTree().Quit(1);}
        finally{TrainingFolioBook.Enabled=enabled;Walk(false);Guard(false);KeyState(Key.Shift,false);}
    }
}

using Godot;
using System.IO;
namespace Adventure;

public partial class CompanionBondCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/companion-bond-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Companion Bond QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckCompanionBond();}).CallDeferred();
    }
}
public partial class Expedition
{
    readonly record struct BondSample(ReleaseHit Hit,Journey.ArtPerk Perk,float Time,float Spirit,float Dash,float Ward,float Life,float Ready);
    readonly List<BondSample> bondContacts=[],bondGrants=[];
    float BondReady()=>(float)(typeof(PassiveTracker).GetField("ready",
        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.GetValue(passive)
        ??throw new InvalidOperationException("Shared passive timer not found."));
    partial void ObserveCompanionBondForQa(ReleaseHit hit,Journey.ArtPerk perk,bool before)
    {
        var snapshot=new BondSample(hit,perk,time,energy,dash,ward,life,BondReady());
        if(before)bondContacts.Add(snapshot);else bondGrants.Add(snapshot);
    }
    protected async Task CheckCompanionBond()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        bool enabled=CompanionBondBook.Enabled,walking=false,guarding=false;
        var args=OS.GetCmdlineUserArgs();
        int spiritId=args.Contains("--manta")?3:args.Contains("--butterfly")?2:1;
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Guard(bool yes){if(guarding==yes)return;guarding=yes;Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=yes});}
        void Turn(Vector3 p){var d=Flat(p-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        T Find<T>(string name) where T:Node=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(x=>!x.IsQueuedForDeletion());
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        Button ButtonBy(string label,bool name=false)=>Buttons().Single(b=>name?b.Name.ToString()==label:b.Text.StartsWith(label,StringComparison.Ordinal));
        async Task Click(string label,bool byName=false)
        {var b=ButtonBy(label,byName);Need(!b.Disabled,"Actual enabled button "+label);b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);}
        async Task Stage(Vector3 pos,string why)
        {
            Walk(false);Guard(false);if(panel!=null)Close();if(focus!=null)Tap(Key.Tab);
            world.Stream(pos,Vector3.Zero);body.Position=pos+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(14);Need(body.IsOnFloor(),"Actual grounded navigation-only staging "+why);
            GD.Print("BOND navigation-only "+why+" "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=1.1f,int n=600)
        {
            for(int i=0;i<n&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(5);
            Need(Flat(body.Position-p).Length()<close+.7f&&body.IsOnFloor(),"Actual W reaches "+p+" at "+body.Position);
        }
        void UseArt(int id)
        {
            string key=j.KeyForArt(id);Need(int.TryParse(key,out int k)&&k>=0&&k<=9,"Actual assigned art key "+id+": "+key);
            Tap((Key)((int)Key.Key0+k));
        }
        async Task Discover(int i)
        {
            var site=RoostSites[i];var start=site+Vector3.Back*5.5f;
            await Stage(start,"outside roost "+i);
            Need(!Near(site)&&!j.FoundRoost(i),"Outside actual undiscovered roost "+i);
            await WalkTo(site+Vector3.Back*2.3f,.55f);
            Need(Near(site)&&Prompt()=="E Learn "+j.TechniqueName(5+i),"Actual learn prompt "+i+": "+Prompt());
            Tap(Key.E);await Wait();
            Need(j.FoundRoost(i)&&j.Companion==spiritId&&panel==null,"Actual E discovery and original local follower "+i);
            GD.Print("BOND actual E learned "+j.TechniqueName(5+i)+" at "+body.Position);
        }
        async Task OpenBond()
        {
            Need(Prompt().StartsWith("E Companion bond · ",StringComparison.Ordinal),"Actual found roost prompt: "+Prompt());
            Tap(Key.E);await Wait(6);Need(panel?.Name=="CompanionBond","Actual E bond ledger");
        }
        async Task Layout(int w,int h)
        {
            panel!.Size=new(w,h);await Wait(8);
            var scroll=Find<ScrollContainer>("LedgerScroll");
            var card=Find<PanelContainer>("SpiritBondCard").GetGlobalRect();
            var b=Find<Button>("CompanionBondUse");var r=b.GetGlobalRect();
            Need(scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled&&
                card.Position.X>=scroll.GetGlobalRect().Position.X&&card.End.X<=scroll.GetGlobalRect().End.X+1&&
                r.Position.X>=card.Position.X&&r.End.X<=card.End.X&&r.End.Y<=card.End.Y+1&&
                b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                "Actual bond ledger readable at "+w+"x"+h);
            GD.Print($"BOND layout {w}x{h}: {b.Text}");
        }
        async Task Lock(Foe f)
        {
            if(focus==f&&allyFocus==null)return;
            if(focus!=null)Tap(Key.Tab);
            Turn(f.A.Pos);Tap(Key.Tab);await Wait(1);
            Need(focus==f&&allyFocus==null&&reticle!=null,
                "Actual Tab selects live hostile "+f.WorldId+", got "+focus?.WorldId);
        }
        string stage="legacy";
        try
        {
            int realm=spiritId-1,otherFlags=spiritId==1?12:3,otherSpirit=spiritId==1?2:1;
            string seed=ProjectSettings.GlobalizePath("user://companion-bond-legacy.json");
            File.WriteAllText(seed,$"{{\"Route\":1,\"Realm\":{realm},\"Cleared\":3,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"RoostFlags\":{otherFlags},\"SelectedSpirit\":{otherSpirit},\"ChosenTalent\":0}}");
            var legacy=Journey.Load(seed);
            Need(legacy.Route==1&&legacy.Realm==realm&&legacy.Cleared==3&&legacy.Level==8&&legacy.Xp==37&&
                legacy.Coins==80&&legacy.Companion==otherSpirit&&legacy.ActiveTalent==Talent.None&&
                !legacy.CompanionBondKnown(spiritId)&&legacy.SelectedCompanionBond==0,"Actual old save unchanged, classic by default");
            var appearance=Wardrobe.Starter(1);appearance.Name="Companion bond QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("Create isolated char");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(14);Close();
            stage="two real roosts";
            await Discover(2*realm);
            Need(j.CompanionRoosts(spiritId)==1&&CompanionBondRoost()<0&&!j.ChooseCompanionBond(spiritId,true),"First roost cannot bind");
            if(enabled)
            {
                Tap(Key.J);await Wait();Need(panel?.Name=="JourneyOverview","Actual J journey ledger");
                await Click("JourneyCompanionBond",true);
                Need(townPin?.Point==RoostSites[2*realm+1],"Actual J routes missing second local roost, no discovery");
                Close();await Wait();
            }
            await Discover(2*realm+1);
            Need(j.CompanionBondKnown(spiritId)&&j.CompanionRoosts(spiritId)==2&&j.Coins==80&&j.Xp==37&&
                j.ActiveTalent==Talent.None&&j.SelectedCompanionBond==0,"Actual both discoveries, no reward/automatic equipment");
            stage="bond E and F1";
            var tracker=passive;float initialReady=BondReady();
            if(enabled)
            {
                await OpenBond();await Layout(1280,720);await Layout(820,620);
                Need(!Find<Button>("CompanionBondUse").Disabled&&Find<Button>("CompanionBondClassic").Disabled,"Initially classic");
                await Click("CompanionBondUse",true);
                Need(j.SelectedCompanionBond==spiritId&&j.ActiveTalent==Talent.None&&j.Companion==spiritId&&
                    ReferenceEquals(passive,tracker)&&BondReady()==initialReady&&j.Coins==80&&j.Xp==37,"Explicit choice only, no stat/equip/reset");
                await Click("CompanionBondClassic",true);
                Need(j.SelectedCompanionBond==0&&ReferenceEquals(passive,tracker)&&BondReady()==initialReady,"Actual reversible E choice keeps tracker");
                await Click("CompanionBondUse",true);
                await Click("Inspect Familiar");
            }
            else
            {
                Need(CompanionBondRoost()<0&&!j.ChooseCompanionBond(spiritId,true),"Disabled no new roost interaction or change");
                Tap(Key.F1);await Wait();
                // A just-learned skill may be focused, but the existing
                // Schools/perks navigation remains the authoritative path.
                await Click("Schools & perks");await Click("SkillLibraryTab2",true);await Click("PassiveOption9",true);
            }
            Need(Find<Label>("PassiveEffect").Text==CompanionBondBook.Effect(enabled?spiritId:0),"Actual matching F1 Familiar effect");
            Need(j.ActiveTalent==Talent.None,"Viewing F1 does not equip");
            await Click("PassiveEquip",true);Need(j.ActiveTalent==Talent.Companion&&
                j.ActiveCompanionBond==(enabled?spiritId:0)&&ReferenceEquals(passive,tracker),"Actual single Familiar passive equipped without new slot");
            int preparedArt=enabled&&spiritId==3?10:7;
            if(j.KeyForArt(preparedArt)=="Equip via F1")
            {
                // This legacy build may have all ten slots occupied by the
                // previous discoveries and Toll Reversal; bind via actual F1.
                await Click("SkillChoice"+preparedArt,true);Tap(Key.Key0);await Wait();
                Need(j.KeyForArt(preparedArt)=="0","Actual F1 binding of learned roost art");
            }
            Close();await Wait();
            // Skill 5 already owned in each seed. It is a real self step, not
            // an accepted hostile attack, and cannot produce a bond.
            stage="real self skill negative";
            UseArt(5);await Wait(3);
            Need(extraCooldowns[5]>0&&bondGrants.Count==0&&bondContacts.Count==0,"Actual self art cast; no contact or bond proc");
            await Until(()=>recovery<=0&&dodge<=0,70,"Actual self-art natural recovery");
            stage="real hostile contact";
            Foe victim;int artId;
            if(enabled&&spiritId==3)
            {
                var point=Center(District.Danger);
                await Stage(point+Vector3.Back*14.3f,"outside original Maw Basin");
                Need(!InDanger(body.Position),"Actual outside dangerous field");
                await WalkTo(point+Vector3.Back*4.5f,.55f);Need(InDanger(body.Position),"Actual grounded field entry");
                Guard(true);
                for(int i=0;i<1200&&life>MaxLife-40;i++)await Wait(1);
                Need(life>0&&life<=MaxLife-40,"Natural injury from existing dangerous field and hostile attacks");
                float injured=life;bool wasGuarding=guard;
                Guard(false);
                // RMB release is an input edge, not an immediate change to
                // Expedition.guard; the real physics update samples it. If
                // the foe is already close enough the old approach loop did
                // zero ticks, so InputTechnique silently rejected the cast.
                await Wait(3);
                Need(!guard&&!Input.IsMouseButtonPressed(MouseButton.Right),"Actual sampled RMB release");
                GD.Print($"BOND Manta actual injury {MaxLife:F3}->{injured:F3}, guard {wasGuarding}->{guard}");
                victim=foes.Where(f=>f.FieldGuard&&f.Hp>0).OrderBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).First();
                for(int i=0;i<240&&(guard||dodge>0||recovery>0||body.Position.DistanceTo(victim.A.Pos)>3.0f);i++)
                {if(body.Position.DistanceTo(victim.A.Pos)>3){Turn(victim.A.Pos);Walk(true);}else Walk(false);await Wait(1);}
                Walk(false);Need(body.Position.DistanceTo(victim.A.Pos)<=3.2f&&InDanger(body.Position)&&!guard&&dodge<=0&&recovery<=0,
                    "Actual live Manta waveform range and input-ready physics state");
                artId=10;
                // Dune Maw is a wave, not an aimed shot. The exact existing
                // WaveTarget selector owns the nearest eligible primary,
                // which may have changed as the two native guards move.
                var primary=TechniqueTarget(artId,j.TechniqueFor(artId),null);
                Need(primary is {FieldGuard:true,Hp:>0}&&TechniqueTargetInReach(primary,j.TechniqueFor(artId))&&TechniqueTargetOpen(primary),
                    "Actual Dune Maw primary is a live open basin guard");
                victim=primary!;
                Need(life>0&&life<=MaxLife-40,"Actual injury still present at ready cast");
                GD.Print($"BOND Manta actual primary {victim.WorldId} HP={victim.Hp} range={body.Position.DistanceTo(victim.A.Pos):F3} playerHP={life:F3} SP={energy:F3} ward={ward:F3} recovery={recovery:F3} dodge={dodge:F3}");
            }
            else
            {
                victim=foes.Single(f=>f.WorldId==6&&f.Hp>0);
                await Stage(victim.Home+Vector3.Right*14,"original west patrol at ranged reach");
                await Until(()=>dash<=0&&dodge<=0&&recovery<=0,90,"Natural legal combat inputs");
                await Lock(victim);
                Need(body.Position.DistanceTo(victim.A.Pos)>=8&&body.Position.DistanceTo(victim.A.Pos)<=17&&
                    ClearTownPath(body.Position,victim.A.Pos),"Actual ranged hostile reached "+body.Position.DistanceTo(victim.A.Pos));
                if(enabled&&spiritId==1)
                {
                    // Real Shift starts the ordinary combat step. Its actual
                    // cooldown must still be positive after dodge recovery.
                    Tap(Key.Shift);
                    await Wait(1);Need(dodge>0&&dash>0,"Actual committed combat step");
                    await Until(()=>dodge<=0,60,"Real step recovery");
                    Need(dash>.06f&&body.Position.DistanceTo(victim.A.Pos)>=8&&body.Position.DistanceTo(victim.A.Pos)<=18,
                        "Actual usable step cooldown at real long range");
                }
                artId=7;
            }
            Need(!Friendly(victim)&&!Shielded(victim)&&victim.Hp>0&&ClearTownPath(body.Position,victim.A.Pos)&&energy>=j.TechniqueFor(artId).Cost,
                "Actual eligible hostile, open/affordable cast");
            int hp=victim.Hp;float priorCd=extraCooldowns[artId],priorSp=energy;
            string actualKey=j.KeyForArt(artId);
            Need(int.TryParse(actualKey,out int slotKey)&&hud.SkillIds[SkillBook.Index((Key)((int)Key.Key0+slotKey))]==artId&&priorCd<=0&&
                !guard&&recovery<=0&&dodge<=0,"Actual bound and available roost input");
            UseArt(artId);await Wait(2);
            GD.Print($"BOND actual cast key={actualKey} art={artId} guard={guard} CD {priorCd:F3}->{extraCooldowns[artId]:F3} SP {priorSp:F3}->{energy:F3} foe={victim.WorldId} HP {hp}->{victim.Hp} contacts={bondContacts.Count} grants={bondGrants.Count} note={hud.Message}");
            Need(extraCooldowns[artId]>0,"Actual hotbar input admitted by existing cast");
            await Until(()=>victim.Hp<hp,40,"Actual damaging roost art");
            Need(bondGrants.Count==1,"Exactly one actual grant, got "+bondGrants.Count);
            var before=bondContacts.Single(x=>x.Perk!=default);var after=bondGrants.Single();
            var expected=!enabled?new Journey.ArtPerk(Spirit:8):spiritId switch{
                1=>new Journey.ArtPerk(Step:true),2=>new Journey.ArtPerk(Ward:1),_=>new Journey.ArtPerk(Heal:(j.BaseHp*2+50)/100)};
            Need(before.Perk==expected&&after.Perk==expected&&before.Hit.Slot==artId&&
                Mathf.Abs(after.Ready-(after.Time+PassiveTracker.Delay))<.002f,"Actual accepted art and shared five-second cooldown");
            Need(Mathf.Abs(after.Spirit-Mathf.Min(100,before.Spirit+expected.Spirit))<.002f&&
                Mathf.Abs(after.Dash-(expected.Step?0:before.Dash))<.002f&&
                Mathf.Abs(after.Ward-Mathf.Max(before.Ward,expected.Ward))<.002f&&
                Mathf.Abs(after.Life-Mathf.Min(MaxLife,before.Life+expected.Heal))<.002f,"Exact actual perk deltas and caps");
            Need(!enabled?after.Spirit>before.Spirit:spiritId switch {
                1=>before.Dash>.06f&&after.Dash==0&&before.Hit.Range>=8,
                2=>before.Ward<1&&after.Ward==1,
                _=>after.Life>before.Life&&before.Life<=MaxLife-expected.Heal},
                "Actual meaningful recovery, not capped no-op");
            GD.Print($"BOND actual {(enabled?CompanionBondBook.Name(spiritId):"classic")} hit={before.Hit} foeHP {hp}->{victim.Hp} SP {before.Spirit:F3}->{after.Spirit:F3} step {before.Dash:F3}->{after.Dash:F3} ward {before.Ward:F3}->{after.Ward:F3} HP {before.Life:F3}->{after.Life:F3} ICD={after.Ready-after.Time:F3}s");
            stage="actual archive round trip";
            SaveJourney();var saved=Reload();
            Need(saved.Journey.CompanionBondKnown(spiritId)&&saved.Journey.ActiveTalent==Talent.Companion&&
                saved.Journey.ActiveCompanionBond==(enabled?spiritId:0)&&saved.Journey.Cleared==3&&saved.Journey.StoryChapter==4&&
                saved.Journey.Companion==spiritId,"Actual archive exact original story and explicit saved choice");
            if(enabled)
            {
                CompanionBondBook.Enabled=false;var old=Reload();
                Need(old.Journey.ActiveCompanionBond==0&&old.Journey.CompanionBondRemembered(spiritId)&&old.Journey.ActiveTalent==Talent.Companion&&
                    characters.Write(slot,old.Journey,old.Wardrobe),"Actual disabled archive rewrite preserves bond preference");
                CompanionBondBook.Enabled=true;var back=Reload();
                Need(back.Journey.ActiveCompanionBond==spiritId&&back.Journey.ActiveTalent==Talent.Companion&&
                    back.Journey.Cleared==saved.Journey.Cleared&&back.Journey.Xp==saved.Journey.Xp&&back.Journey.Coins==saved.Journey.Coins,
                    "Actual re-enabled archive preserves preference and original progress");
            }
            GD.Print($"WORLD48 COMPANION BOND {(enabled?CompanionBondBook.Name(spiritId):"DEFAULT-OFF CLASSIC")} PASS actual two roosts E/J/F1, real art effect, isolated archive");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr("WORLD48 "+stage+" "+ex);GetTree().Quit(1);}
        finally{Walk(false);Guard(false);}
    }
}

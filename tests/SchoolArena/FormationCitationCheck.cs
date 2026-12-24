using Godot;
using System.IO;
namespace Adventure;

public partial class FormationCitationCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/formation-citation-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Formation Citation profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckFormationCitation();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckFormationCitation()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Formation citation: "+why);}
        bool enabled=FormationCitationBook.Enabled,lantern=OS.GetCmdlineUserArgs().Contains("--lantern"),guardHeld=false;
        var side=lantern?Banner.Lantern:Banner.Home;int route=lantern?4:1;
        string school=lantern?"Folded Page":"Night Arc";
        HashSet<Key> held=[];
        void KeyState(Key key,bool pressed,bool ctrl=false)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed,CtrlPressed=ctrl});
        }
        void Stop(){foreach(var k in held.ToArray())KeyState(k,false);}
        void Guard(bool yes)
        {
            if(guardHeld==yes)return;guardHeld=yes;
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=yes});
        }
        async Task Frames(int n=4){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key k,bool ctrl=false){KeyState(k,true,ctrl);await Frames(1);KeyState(k,false,ctrl);await Frames();}
        async Task Lmb()
        {
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            await Frames(1);Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false});await Frames();
        }
        async Task Until(Func<bool> condition,int frames,string why)
        {
            for(int k=0;k<frames&&!condition();k++)await Frames(1);Need(condition(),why);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        async Task Click(string prefix,bool byName=false)
        {
            var b=Buttons().Single(x=>byName?x.Name.ToString()==prefix:x.Text.StartsWith(prefix,StringComparison.Ordinal));
            Need(!b.Disabled,"actual enabled control "+prefix);b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        void Turn(Vector3 p){var gap=Flat(p-body.Position);if(gap.LengthSquared()>.01f)yaw=Facing(gap);}
        async Task ClearFocus(){if(focus!=null){await Tap(Key.Tab);Need(focus==null,"actual lock clear");}}
        async Task LockHostile(Foe f)
        {
            if(focus==f&&allyFocus==null)return;
            await ClearFocus();Turn(f.A.Pos);await Tap(Key.Tab);
            Need(focus==f&&allyFocus==null,"actual intended hostile lock, got "+focus?.WorldId+" wanted "+f.WorldId);
        }
        async Task StageBeforeTrial(Vector3 p,string why)
        {
            Need(formationCitation==null,"no navigation staging within accepted trial");
            Stop();Guard(false);Close();ResetFlow();ResetTraversal();ResetReiatsu();
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Frames(12);Need(body.IsOnFloor(),"grounded native navigation staging: "+why);
            GD.Print("FORMATION navigation-only "+why+" at "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=.8f,int frames=900)
        {
            float start=Flat(p-body.Position).Length();
            for(int k=0;k<frames&&Flat(p-body.Position).Length()>close;k++)
            {Turn(p);KeyState(Key.W,true);await Frames(1);}
            KeyState(Key.W,false);await Frames(8);
            Need(Flat(p-body.Position).Length()<close+.7f&&body.IsOnFloor(),"actual W reaches "+p+" from "+start+"m at "+body.Position);
        }
        async Task OpenBoard()
        {
            await Tap(Key.T);Need(panel?.Name=="FactionChoice","actual T faction ledger");
            if(enabled){await Click("Formation citations");Need(panel?.Name=="FormationCitations","actual formation ledger");}
            else Need(!Buttons().Any(b=>b.Text.StartsWith("Formation citations")),"flag off hides formation ledger");
        }
        async Task AcceptAtWatch()
        {
            Need(Near(westPost)&&body.IsOnFloor()&&FormationCitationLock(true)==null,
                "actual physical safe own watch, lock="+FormationCitationLock(true));
            await OpenBoard();await Click("BeginFormationCitation",true);
            Need(formationCitation is {Stage:FormationStage.AwaitRally}&&formationCitation.Side==side&&formationCitation.School==school,
                "actual accepted trial / mastered selected school");
            Need(FormationStatus().Contains("Ctrl+Tab")&&hud.Objective.Contains("Formation"),"actual next-action HUD");
        }
        async Task ChargeGauge()
        {
            var center=Center(District.Danger);
            await StageBeforeTrial(center+Vector3.Back*14.3f,"outside original field danger");
            await WalkTo(center+Vector3.Back*4.5f,.7f);
            Need(InDanger(body.Position)&&!Released,"actual original field guard approach");
            int beforePatrol=j.PatrolCount,accepted=0;
            for(int n=0;n<9&&release.Charge<100;n++)
            {
                Guard(false);await Frames(4);
                var living=foes.Where(f=>f.FieldGuard&&f.Hp>0&&f.A.Pos.DistanceTo(body.Position)<19&&ClearTownPath(body.Position,f.A.Pos))
                    .OrderByDescending(f=>f.Hp).ToArray();
                Need(living.Length>0&&InDanger(body.Position),"actual live field guard remains within reach");
                // Prefer high remaining HP without forcing the target lock.
                await ClearFocus();Turn(living[0].A.Pos);await Tap(Key.Tab);
                var f=focus??throw new InvalidOperationException("native field guard lock");
                Need(f.FieldGuard&&f.Hp>0&&InDanger(body.Position),"actual real field guard selected");
                int prior=f.Hp,charge=release.Charge;
                await Until(()=>cooldown[0]<=0&&recovery<=0&&dodge<=0,190,"natural core cooldown/recovery");
                await Tap(Key.Key1);await Until(()=>f.Hp<prior,45,"actual field core damage");
                Need(release.Charge>charge||release.Charge==100,"actual contact credits release gauge");accepted++;
                if(release.Charge<100)
                {Guard(true);await Until(()=>cooldown[0]<=0,190,"actual guarded natural cooldown");Guard(false);await Frames(4);}
            }
            Need(release.Charge==100&&!Released&&j.Invasion==RiftPhase.Quiet&&j.FormationCitationCount==0,
                "actual gauge earned; no unrelated rift or early citation");
            GD.Print($"FORMATION actual native gauge {release.Charge}/100 from {accepted} live contacts; patrol {beforePatrol}->{j.PatrolCount}");
            // Only pre-acceptance long navigation is staged. Nao's actual
            // proximity heal restores life, rather than assigning variables.
            await StageBeforeTrial(mentorPos+Vector3.Back*1.8f,"existing Nao safety");
            await Until(()=>life>=MaxLife-.05f&&energy>=99&&CanReadHere,900,"actual recovery beside Nao");
        }
        async Task ApproachOwnWatch()
        {
            await StageBeforeTrial(westPost+Vector3.Left*8,"outside physical West watch");
            var sentry=foes.Single(f=>f.WorldId==6);
            if(!Friendly(sentry)&&sentry.Hp>0)
            {
                for(int n=0;n<8&&sentry.Hp>0;n++)
                {
                    if(sentry.A.Pos.DistanceTo(body.Position)>17)await WalkTo(sentry.A.Pos+Vector3.Left*8,1.2f);
                    await LockHostile(sentry);
                    // A locked awake field rival can commit its ordinary ranged
                    // cast here. Core 1 then starts the real contest instead of
                    // immediately damaging it. Let the existing cast resolve
                    // naturally under guard; never clear it or adjust its timer.
                    Guard(true);await Frames(3);
                    await Until(()=>cooldown[0]<=0&&recovery<=0&&dodge<=0&&energy>=10&&
                        sentry.CastUntil==0&&clash==null&&!Participating,260,"actual west art and native hostile cast recovery");
                    Guard(false);await Frames(3);
                    if(sentry.Hp<=0)break;
                    if(sentry.CastUntil!=0||focus!=sentry||sentry.A.Pos.DistanceTo(body.Position)>19||
                        !ClearTownPath(body.Position,sentry.A.Pos))
                    {
                        GD.Print($"FORMATION actual west shot deferred focus={focus?.WorldId} cast={sentry.CastUntil-time:F3}s distance={sentry.A.Pos.DistanceTo(body.Position):F2}");
                        continue;
                    }
                    int hp=sentry.Hp;
                    GD.Print($"FORMATION actual west core ready rival={sentry.WorldId} HP={hp} SP={energy:F2} distance={sentry.A.Pos.DistanceTo(body.Position):F2} cast={sentry.CastUntil}");
                    await Tap(Key.Key1);
                    for(int k=0;k<50&&sentry.Hp>=hp;k++)await Frames(1);
                    Need(sentry.Hp<hp,$"actual opposing watch patrol damage; HP={sentry.Hp}/{hp} focus={focus?.WorldId} cast={sentry.CastUntil-time:F3} clash={clash!=null} SP={energy:F2} CD={cooldown[0]:F2} hint={hud.Message}");
                }
                Need(sentry.Hp<=0&&j.Invasion==RiftPhase.Quiet,"actual original western rival defeated, no early rift");
            }
            await ClearFocus();await WalkTo(westPost+Vector3.Left*1.7f,.65f);
            await Until(()=>FormationCitationLock(true)==null,250,"actual safe watch after native combat: "+FormationCitationLock(true));
        }
        async Task<(Foe Ally,Foe Rival)> RallyNative()
        {
            // W follows roads from the actual watch. Read the existing rally
            // lock, then use real Ctrl+Tab / Ctrl+E without injecting targets.
            Vector3[] waypoints=lantern?[new(0,0,0),new(0,0,-9),new(0,0,-16)]:
                [new(0,0,0),new(10,0,0),new(16,0,0)];
            Foe? candidate=null,opponent=null;
            foreach(var p in waypoints)
            {
                for(int k=0;k<700;k++)
                {
                    foreach(var ally in foes.Where(f=>f.Hp>0&&Friendly(f)&&OnWatch(f)).OrderBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)))
                        if(PatrolRallyLock(ally,out var threat)==null&&threat!=null&&ally.A.Pos.DistanceTo(body.Position)<=30)
                        {candidate=ally;opponent=threat;break;}
                    if(candidate!=null||Flat(p-body.Position).Length()<=.8f)break;
                    Turn(p);KeyState(Key.W,true);await Frames(1);
                }
                KeyState(Key.W,false);await Frames(4);if(candidate!=null)break;
            }
            Need(candidate!=null&&opponent!=null&&formationCitation is {Stage:FormationStage.AwaitRally},
                "actual authored ally and engaged rival found on crossing");
            var a=candidate!;var f=opponent!;
            Need(PatrolRallyLock(a,out var nowThreat)==null&&nowThreat==f,"actual pre-input eligibility retained");
            await ClearFocus();Turn(a.A.Pos);await Tap(Key.Tab,true);
            Need(focus==a&&allyFocus==a,"actual Ctrl+Tab selects real ally");
            await Tap(Key.E,true);
            Need(formationCitation?.Ally==a&&formationCitation.Rival==f&&formationCitation.Stage==FormationStage.AwaitDefense&&a.Duty.Escort==1&&a.Assailant==f.WorldId,
                "actual accepted manual rally owns exact original ally and opposing patrol");
            GD.Print($"FORMATION actual rival {f.WorldId}, ally {a.WorldId}, initial gap {a.A.Pos.DistanceTo(body.Position):F2}m, duty {a.Duty.Until-time:F2}s");
            return(a,f);
        }
        async Task PerfectDefense(Foe ally,Foe rival)
        {
            Guard(false);bool arrived=false;
            for(int k=0;k<480;k++)
            {
                Need(formationCitation?.Rival==rival&&formationCitation.Ally==ally&&rival.Hp>0&&life>0,
                    "actual formation and same live opponents retained");
                bool cover=FormationAlly(ally,rival,true);
                if(cover&&!arrived)
                {arrived=true;GD.Print($"FORMATION actual protection position {ally.A.Pos.DistanceTo(body.Position):F3}m, duty {ally.Duty.Until-time:F3}s");}
                // Natural native warning/AI only; no synthetic attack.
                if(cover&&rival.Windup>0&&rival.Windup<=.075f&&InsideAttack(rival))
                {
                    Guard(true);
                    await Until(()=>formationCitation?.Stage==FormationStage.AwaitFinale,20,"actual same-rival timed RMB within real cover");
                    Guard(false);await Frames(2);
                    Need(precision=="Perfect parry"&&counterTarget==rival&&formationCitation?.Stage==FormationStage.AwaitFinale,
                        "actual native timed same-threat defense");
                    return;
                }
                await Frames(1);
            }
            throw new InvalidOperationException("No genuine cover + committed warning; do not force fixture state.");
        }
        string stage="legacy";
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://formation-legacy.json");
            string legacy="{\"Route\":"+route+",\"Realm\":2,\"Cleared\":2,\"Awakened\":true,\"Level\":6,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Examined\":[true,true,true],\"Coins\":80,\"Xp\":15,\"Oath\":"+(int)side+",\"HomeRenown\":4,\"LanternRenown\":4,\"Defenses\":4,\"WestPosts\":[0,0,"+(int)side+"],\"SelectedSchool\":\""+school+"\",\"ProvenSchools\":[\""+school+"\"],\"ChronicleBits\":192}";
            File.WriteAllText(seed,legacy);var j0=Journey.Load(seed);
            Need(j0.Route==route&&j0.Realm==2&&j0.Cleared==2&&j0.Awakened&&j0.WestOwner==side&&j0.Allegiance==side&&j0.Reputation(side)==4&&
                j0.FormationCitationCount==0&&j0.ActiveSchool?.Name==school&&j0.Proven(j0.ActiveSchool!),"actual backward-compatible faction/mastery save");
            var look=Wardrobe.Starter(route);look.Name="Formation citation QA";
            string slot=characters.Create(j0,look)??throw new InvalidOperationException("isolated character slot");
            CharacterArchive<Wardrobe>.Slot LoadSlot()=>ExistingCharacters().Single(c=>c.Path==slot);
            EnterJourney(slot,j0,look);await Frames(12);Close();
            if(!enabled)
            {
                await OpenBoard();Need(!j.CanStartFormationCitation(side)&&j.FormationCitationCount==0&&formationCitation==null,
                    "default-off leaves ordinary faction UI / gameplay unchanged");
                GD.Print("WORLD45 FORMATION DEFAULT OFF PASS");GetTree().Quit();return;
            }
            await OpenBoard();
            Need(!Buttons().Any(b=>b.Name.ToString()=="BeginFormationCitation"),"remote acceptance blocked");
            if(Buttons().Any(b=>b.Text.StartsWith("Track your West watch")))
            {await Click("Track your West watch");Need(townPin?.Point==westPost&&formationCitation==null,"actual watch pin");}
            Close();await Frames();
            if(lantern)
            {
                stage="actual 90-second expiry and incomplete disk reload";
                await ApproachOwnWatch();int coins=j.Coins,xp=j.Xp;await AcceptAtWatch();
                await Until(()=>formationCitation==null,5700,"actual natural 90-second trial expiry");
                Need(j.FormationCitationCount==0&&j.Coins==coins&&j.Xp==xp,"expiry earns no receipt or reward");
                await AcceptAtWatch();SaveJourney();
                var old=LoadSlot();Need(old.Journey.FormationCitationCount==0,"actual incomplete private save no receipt");
                EnterJourney(old.Path,old.Journey,old.Wardrobe);await Frames(12);Close();
                Need(formationCitation==null&&j.FormationCitationCount==0,"actual reload discards incomplete encounter");
                GD.Print("FORMATION actual expiry + incomplete archive reload PASS");
            }
            stage="charge real release";await ChargeGauge();
            stage="physical own watch and formation";await ApproachOwnWatch();
            Need(release.Charge==100&&!Released,"natural gauge retained approaching watch");
            await AcceptAtWatch();var (ally,rival)=await RallyNative();
            stage="genuine ally cover and precision";await PerfectDefense(ally,rival);
            Need(formationCitation?.Stage==FormationStage.AwaitFinale&&release.Charge==100&&!Released,"genuine defense prompts real V and mastered finale");
            await LockHostile(rival);
            // An admitted ordinary damaging core art is a real false case
            // after defense, and makes the low-HP native foe finishable.
            int hp=rival.Hp;
            await Until(()=>recovery<=0&&dodge<=0&&cooldown[3]<=0,120,"actual core recovery");
            await Tap(Key.Key4);await Until(()=>rival.Hp<hp,40,"actual ordinary rival contact");
            Need(rival.Hp>0&&formationCitation?.Stage==FormationStage.AwaitFinale,"wrong actual art cannot prove mastered finale");
            await Until(()=>recovery<=0&&dodge<=0,120,"natural recovery");
            int coinsBefore=j.Coins,rankBefore=j.Reputation(side),killsBefore=j.Kills,goal=j.Goal;
            var oldStory=(j.Cleared,j.StoryChapter,j.WestOwner,j.RiftWins);
            stage="actual V / mastered finale / real lethal";
            await Tap(Key.V);Need(Released&&release.Charge==0,"actual V consumes earned gauge");
            await LockHostile(rival);
            Need(int.TryParse(j.KeyForArt(12),out int binding),"actual finale hotbar key");
            hp=rival.Hp;await Tap((Key)((int)Key.Key0+binding));await Until(()=>rival.Hp<hp,45,"actual positive accepted primary release contact");
            Need(rival.Hp<=0||formationCitation is {Stage:FormationStage.AwaitDefeat},"actual finale proof requires positive same-target hit");
            if(rival.Hp>0)
            {
                for(int n=0;n<6&&rival.Hp>0;n++)
                {
                    Need(formationCitation?.Stage==FormationStage.AwaitDefeat,"actual protection witness retained");
                    await Until(()=>recovery<=0&&dodge<=0,90,"ordinary follow-up recovery");
                    await LockHostile(rival);int prior=rival.Hp;
                    if(cooldown[0]<=0)await Tap(Key.Key1);
                    else
                    {
                        if(Flat(rival.A.Pos-body.Position).Length()>2.2f)await WalkTo(rival.A.Pos,2.0f,90);
                        await Lmb();
                    }
                    await Until(()=>rival.Hp<prior,65,"actual follow-up accepted damage");
                }
            }
            Need(rival.Hp<=0&&formationCitation==null&&j.FormationCitation(side)?.Name==school&&j.FormationCitationCount==1&&
                j.Reputation(side)==Math.Min(6,rankBefore+1),"actual one-time formation, real lethal and capped renown");
            Need(j.Coins==coinsBefore+12+(killsBefore<goal?11:0)&&oldStory==(j.Cleared,j.StoryChapter,j.WestOwner,j.RiftWins)&&
                j.Proven(j.ActiveSchool!), "actual ordinary hunt reward plus exactly one citation, old story/watch/rift/mastery unchanged");
            GD.Print($"FORMATION actual {side}/{school} accepted finale and lethal; coins {coinsBefore}->{j.Coins}; renown {rankBefore}->{j.Reputation(side)}");
            stage="actual completed archive and no repeat";
            SaveJourney();var saved=LoadSlot();Need(saved.Journey.FormationCitation(side)?.Name==school&&saved.Journey.Coins==j.Coins,"actual durable earned receipt");
            FormationCitationBook.Enabled=false;var disabled=LoadSlot();
            Need(disabled.Journey.FormationCitation(side)?.Name==school&&!disabled.Journey.CanStartFormationCitation(side),"disabled receipt retained but unavailable");
            Need(characters.Write(disabled.Path,disabled.Journey,disabled.Wardrobe),"actual disabled disk roundtrip");
            FormationCitationBook.Enabled=true;var back=LoadSlot();
            EnterJourney(back.Path,back.Journey,back.Wardrobe);await Frames(12);Close();await OpenBoard();
            Need(formationCitation==null&&j.FormationCitationCount==1&&!Buttons().Any(b=>b.Name.ToString()=="BeginFormationCitation"),
                "actual reopened ledger retains receipt, no duplicate");
            Stop();Guard(false);
            GD.Print("WORLD45 FORMATION CITATION COMPLETE "+side+" / "+school+" actual physical ally/defense/released finale/lethal + archive");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("WORLD45 FORMATION FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Stop();Guard(false);FormationCitationBook.Enabled=enabled;}
    }
}

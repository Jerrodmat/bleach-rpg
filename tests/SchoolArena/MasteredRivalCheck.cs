using Godot;
using System.IO;
namespace Adventure;

public partial class MasteredRivalCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/mastered-rival-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated mastered-rival QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckMasteredRivals();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckMasteredRivals()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        bool enabled=MasteredRivalBook.Enabled,proven=!OS.GetCmdlineUserArgs().Contains("--unmastered");
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        static void Guard(bool pressed)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=pressed});
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        async Task Click(Func<Button,bool> match)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&match(b));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(5);
        }
        async Task EnterMirror()
        {
            Need(panel is PathBook,"Actual G path ledger");
            await Click(b=>b.Text.StartsWith("Explore ",StringComparison.Ordinal));
            await Click(b=>b.Text.Contains("Try at Mirror Lake",StringComparison.Ordinal));
            await Wait(12);Need(dojo!=null&&dojo.inDojo&&dojo.GetViewport() is SubViewport&&dojo.j.IsTestRun&&
                dojo.j.ActiveSchool?.Name=="Night Arc","Actual isolated original Mirror Lake");
            await Until(()=>dojo!.body.IsOnFloor(),80,"Actual child native floor");
        }
        void Warning(Foe f,MasteredRival role)
        {
            float radius=EnemyProgress.Radius((int)role);
            Need(f.WorldId==(int)role&&f.Windup>0&&f.Warning?.Mesh is PlaneMesh m&&
                Mathf.Abs(m.Size.X-2*radius)<.002f&&Mathf.Abs(m.Size.Y-2*radius)<.002f&&
                Mathf.Abs(f.Duration-EnemyProgress.Warning(f.WorldId,true))<.002f,
                "Actual original enemy warning diameter/timing "+role);
        }
        async Task RetireChild(Expedition r)
        {
            // Existing rehearsal audio is still owned by the disposable room.
            // Let already-playing cues finish before its ordinary G exit.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in r.audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await Wait(5);
        }
        string stage="old source";
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://mastered-rivals-legacy.json");
            File.WriteAllText(seed,"{\"Route\":1,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":2,\"Realm\":0,\"Cleared\":3,\"BellflowerRank\":3,\"BladeQuestStarted\":true,\"BladeProofs\":7,\"BladePact\":true,\"SelectedSchool\":\"Night Arc\",\"Coins\":80,\"Xp\":37,\"ProvenSchools\":["+(proven?"\"Night Arc\"":"")+"]}");
            var old=Journey.Load(seed);Need(old.Route==1&&old.ActiveSchool?.Name=="Night Arc"&&old.CanStudy(old.ActiveSchool)&&
                old.Proven(old.ActiveSchool)==proven&&old.Coins==80&&old.Xp==37&&!old.IsTestRun,"Actual real old archive mastery source");
            var look=Wardrobe.Starter(1);look.Name="Rival training QA";
            string slot=characters.Create(old,look)??throw new InvalidOperationException("Isolated archive");
            EnterJourney(slot,old,look);await Wait(14);Close();
            // Real world actor id1/2/3 and faction shortcut remain ordinary.
            Need(foes.Where(f=>f.WorldId is 1 or 2 or 3).Count()==3&&!dojoMasteredRival&&
                !foes.Any(MasteredSentry),"Actual field unchanged");
            Tap(Key.G);await Wait(4);Need(panel is PathBook,"Actual parent G path ledger");
            Vector3 parentPos=body.Position;float parentHp=life,parentSp=energy,parentTime=time;
            var parentSchool=j.ActiveSchool;var parentStats=j.Stats;var keys=j.EquippedSkills();var parentCooldowns=cooldown.ToArray();
            int charge=release.Charge;
            byte[] bytes=File.ReadAllBytes(slot);
            await EnterMirror();
            var r=dojo!;var f=r.foes.Single();
            Need(r.dojoMasteredRival==(enabled&&proven)&&r.dojoRival==MasteredRival.Hunter&&f.WorldId==1&&
                !r.dojoDuel&&!ReferenceEquals(j,r.j)&&r.j.Proven(r.j.ActiveSchool!)==false&&
                r.hud.FieldNotice.StartsWith("T Rival")==r.dojoMasteredRival,
                "Actual authorization from real mastered parent only, never synthetic demo");
            stage="actual flag/locked controls";
            if(!enabled||!proven)
            {
                Tap(Key.T);await Wait(6);
                Need(r.dojoRival==MasteredRival.Hunter&&f.WorldId==1&&!r.dojoDuel&&r.hud.FieldNotice.Length==0,
                    "Actual T no-op under off or unmastered legacy");
                Tap(Key.F);await Until(()=>f.Windup>0,180,"Actual original Hunter warning");Warning(f,MasteredRival.Hunter);
                Tap(Key.F);await Wait(3);Need(!r.dojoDuel&&f.Warning==null,"Actual unchanged F pause");
            }
            else
            {
                stage="actual live flanker";
                Tap(Key.T);await Wait(2);
                Need(r.dojoRival==MasteredRival.Flanker&&f.WorldId==2&&r.dojoDuel,"Actual T starts Flanker");
                var start=f.Home;
                await Until(()=>f.Windup>0,250,"Actual flanking approach to committed warning");
                Warning(f,MasteredRival.Flanker);
                Need(Mathf.Abs(f.A.Pos.X-start.X)>.35f&&r.InsideAttack(f),"Actual lateral flank, not mislabeled Hunter");
                float hp=r.life;float wind=f.Windup;
                Need(wind>.35f,"Real ordinary warning allows deliberate early guard");
                Guard(true);await Wait(3);Need(r.guard,"Actual held RMB");
                await Until(()=>f.Windup<=0,160,"Actual flanker strike resolution");
                Guard(false);await Wait(3);
                float block=hp-r.life,original=EnemyProgress.Strike(f.WorldId,r.j.Realm).Damage*.3f;
                Need(block>0&&Mathf.Abs(block-original)<.02f,"Actual ordinary early guard damage, unchanged existing formula");
                GD.Print($"RIVAL actual FLANK lateral={Mathf.Abs(f.A.Pos.X-start.X):F3} radius={EnemyProgress.Radius(f.WorldId):F2} tell={wind:F3} blocked HP {hp:F3}->{r.life:F3}");
                Tap(Key.F);await Wait(4);Need(!r.dojoDuel&&f.Warning==null&&r.dojoRival==MasteredRival.Flanker,"Actual F pause preserves role");
                float paused=r.life;await Wait(70);Need(r.life==paused&&f.Windup<=0,"Actual paused opponent");
                Tap(Key.F);await Wait(2);Need(r.dojoDuel,"Actual F resumes same role");
                stage="actual wide sentry miss";
                Tap(Key.T);await Wait(2);
                Need(r.dojoRival==MasteredRival.Sentry&&f.WorldId==3&&r.MasteredSentry(f)&&r.dojoDuel,
                    "Actual T starts existing wide sweep");
                Tap(Key.H);await Wait(3);
                Need(r.dojoTrial.Mode==DojoTrialMode.Counter&&r.dojoTrial.Step==0&&r.dojoRival==MasteredRival.Sentry&&f.WorldId==3,
                    "Actual H lesson retains current opponent and live practice");
                await Until(()=>f.Windup>0,250,"Actual Sentry wide warning");
                Warning(f,MasteredRival.Sentry);
                Need(r.InsideAttack(f)&&f.Windup>.4f,"Actual within committed sweep before step");
                hp=r.life;var feet=r.body.Position;float spend=r.energy;
                KeyState(Key.S,true);Tap(Key.Shift);await Wait(2);KeyState(Key.S,false);
                Need(r.dodge>0&&r.energy<spend,"Actual paid defensive combat step");
                await Until(()=>r.dodge<=0,60,"Actual step completes");
                float distance=Flat(r.body.Position-f.A.Pos).Length();
                Need(distance>EnemyProgress.Radius(f.WorldId)+.2f&&r.body.Position.DistanceTo(feet)>1,
                    "Actual whole capsule stepped outside the live warning radius");
                await Until(()=>f.Windup<=0,180,"Actual wide sweep misses");
                Need(r.life==hp&&f.SentryRest==SentryRecovery.Kneel&&f.Delay>1.4f,
                    "Actual physically missed sweep grants existing kneeling punish window");
                GD.Print($"RIVAL actual SENTRY miss step={r.body.Position.DistanceTo(feet):F3} gap={distance:F3} HP={hp:F3} recovery={f.Delay:F3}");
                stage="actual wide sentry hit and withdrawal";
                Tap(Key.R);await Wait(8);
                Need(r.dojoRival==MasteredRival.Sentry&&f.WorldId==3&&r.dojoTrial.Mode==DojoTrialMode.Counter&&
                    r.dojoTrial.Step==0&&f.SentryRest==SentryRecovery.None,"Actual R resets lesson and keeps selected rival");
                await Until(()=>f.Windup>0,250,"Actual second live sweep");Warning(f,MasteredRival.Sentry);
                hp=r.life;var struckPos=f.A.Pos;Need(r.InsideAttack(f)&&!r.guard&&r.dodge<=0,"Actual stay within second sweep");
                await Until(()=>f.Windup<=0,180,"Actual stay-hit sweep resolves");
                Need(Mathf.Abs(hp-r.life-9)<.02f&&f.SentryRest==SentryRecovery.Withdraw&&f.Delay>1.4f,
                    "Actual unchanged Karakura teaching sweep damage and withdraw cue");
                await Wait(14);Need(Flat(f.A.Pos-struckPos).Length()>.3f,"Actual live sentry retreats after hit");
                GD.Print($"RIVAL actual SENTRY hit HP {hp:F3}->{r.life:F3} real withdraw={Flat(f.A.Pos-struckPos).Length():F3}");
                Tap(Key.T);await Wait(3);
                Need(r.dojoRival==MasteredRival.Hunter&&f.WorldId==1&&r.dojoTrial.Mode==DojoTrialMode.Counter&&
                    f.SentryRest==SentryRecovery.None,"Actual T returns to original Hunter without stale state");
                await Until(()=>f.Windup>0,180,"Actual returning original Hunter tell");Warning(f,MasteredRival.Hunter);
                Tap(Key.F);await Wait(3);
                Need(!r.dojoDuel&&r.hud.FieldNotice.Contains("Hunter")&&r.hud.BuildHint.Contains("R Reset"),"Actual visible role and existing controls");
                foreach(var size in new[]{new Vector2I(1280,720),new Vector2I(820,620)})
                {
                    ((SubViewport)r.GetViewport()).Size=size;await Wait(4);
                    Need(r.GetViewport().GetVisibleRect().Size.IsEqualApprox(new Vector2(size.X,size.Y))&&
                        ThemeDB.FallbackFont.GetStringSize(r.hud.FieldNotice,fontSize:14).X<=296,
                        "Actual native rival caption fits existing location ribbon");
                }
            }
            stage="real G exit and original field T";
            if(r.dojoDuel){Tap(Key.F);await Wait(2);}
            await RetireChild(r);
            Tap(Key.G);await Wait(5);
            Need(dojo==null&&panel is PathBook&&File.ReadAllBytes(slot).SequenceEqual(bytes)&&
                body.Position.IsEqualApprox(parentPos)&&life==parentHp&&energy==parentSp&&time==parentTime&&
                j.ActiveSchool==parentSchool&&j.Stats==parentStats&&keys.SequenceEqual(j.EquippedSkills())&&
                parentCooldowns.SequenceEqual(cooldown)&&release.Charge==charge&&j.Coins==80&&j.Xp==37&&
                j.Proven(parentSchool!)==proven,"Actual G exit restores exact parent state/archive, no reward/mastery changes");
            if(enabled&&proven)
            {
                stage="actual earned school build draft rehearsal";
                // G returns the paused Arsenal page. Use its actual My
                // path -> Builds button to switch directly between modal
                // menus. Closing to the field before queuing B can allow a
                // real gameplay tick between rehearsals, which is unrelated
                // to either isolated room's exact resume contract.
                await Click(b=>b.Text=="My path");
                await Click(b=>b.Text=="Builds   /   B"||b.Text.StartsWith("B   ·   ",StringComparison.Ordinal));
                Need(panel is TrainingMenu,"Actual native Builds menu without unpausing the field");
                void ExactParent(string phase)
                {
                    bool archive=bytes.SequenceEqual(File.ReadAllBytes(slot));
                    GD.Print($"RIVAL {phase} parent archive={archive} pos={parentPos}->{body.Position} HP={parentHp:F6}->{life:F6} SP={parentSp:F6}->{energy:F6} time={parentTime:F6}->{time:F6} stats={j.Stats==parentStats} school={j.ActiveSchool==parentSchool} keys={keys.SequenceEqual(j.EquippedSkills())} cooldowns={parentCooldowns.SequenceEqual(cooldown)} charge={charge}->{release.Charge}");
                    Need(archive&&body.Position.IsEqualApprox(parentPos)&&life==parentHp&&energy==parentSp&&time==parentTime&&
                        j.Stats==parentStats&&j.ActiveSchool==parentSchool&&keys.SequenceEqual(j.EquippedSkills())&&
                        parentCooldowns.SequenceEqual(cooldown)&&release.Charge==charge&&j.Coins==80&&j.Xp==37&&
                        j.Proven(parentSchool!)==proven,phase+" exact original parent and byte archive");
                }
                ExactParent("B menu entry");
                await Click(b=>b.Name=="BuildRehearseButton");await Wait(12);
                Need(dojo!=null&&dojo.j.IsDraftRehearsal&&dojo.j.Stats==parentStats&&dojo.dojoMasteredRival&&
                    dojo.dojoRival==MasteredRival.Hunter,"Actual same gate for legitimate actual-build draft rehearsal");
                var draft=dojo!;Tap(Key.T);await Wait(3);
                Need(draft.dojoRival==MasteredRival.Flanker&&draft.foes[0].WorldId==2&&draft.dojoDuel,
                    "Actual draft training opponent choice");
                Tap(Key.F);await Wait(3);await RetireChild(draft);
                Tap(Key.B);await Wait(5);
                Need(dojo==null&&panel is TrainingMenu,"Actual B back returns original uncommitted training menu");
                ExactParent("B draft exit");
            }
            Close();Tap(Key.T);await Wait(4);
            Need(panel?.Name=="FactionChoice","Actual original field T still opens factions");
            GD.Print($"WORLD50 MASTERED RIVALS {(enabled&&proven?"MASTERED":enabled?"UNMASTERED":"DEFAULT-OFF")} PASS actual G/T/F/H/R, exact isolated parent and original field T");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("WORLD50 "+stage+" "+e);GetTree().Quit(1);}
        finally{Guard(false);KeyState(Key.S,false);}
    }
}

using Godot;
using System.IO;

namespace Adventure;

public partial class MirrorRelayCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/mirror-relay-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Isolated Mirror Relay QA only.");GetTree().Quit(1);return;
        }
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckMirrorRelay();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckMirrorRelay()
    {
        string stage="archive";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Wait(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int max,string why)
        {
            for(int i=0;i<max&&!done();i++)await Wait(1);
            Need(done(),why);
        }
        void Tap(Key key)
        {
            using var down=new InputEventKey{Keycode=key,Pressed=true};
            using var up=new InputEventKey{Keycode=key,Pressed=false};
            _UnhandledInput(down);_UnhandledInput(up);
        }
        static void Hold(Key key,bool pressed)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed};
            Input.ParseInputEvent(e);
        }
        static void Guard(bool pressed)
        {
            using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=pressed};
            Input.ParseInputEvent(e);
        }
        void Strike()
        {
            using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
            _UnhandledInput(e);
        }
        async Task Click(string fragment)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&b.Text.Contains(fragment));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(5);
        }
        try
        {
            var args=OS.GetCmdlineUserArgs();
            bool proven=!args.Contains("unproven");
            int casts=args.Contains("rank-one")?14:Journey.ArtMastered;
            bool active=args.Contains("mastered-rivals")&&args.Contains("mirror-relay")&&proven&&casts==15;
            string seed=ProjectSettings.GlobalizePath("user://relay-parent.json");
            File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Pages=2,Realm=0,Cleared=3,BellflowerRank=3,
                BladeQuestStarted=true,BladeProofs=7,BladePact=true,SelectedSchool="Night Arc",Coins=80,Xp=37,
                ProvenSchools=proven?new[]{"Night Arc"}:Array.Empty<string>(),Casts=new[]{casts,0,0,0}
            }));
            var state=Journey.Load(seed);
            Need(!state.IsTestRun&&state.ActiveSchool is {} school&&school.Name=="Night Arc"&&state.Proven(school)==proven&&
                state.ArtUses(1)==casts&&state.ArtRank(1)==(casts==15?2:1),"real parent school and stable skill ID");
            Need(state.BindSkill(5,1)||state.KeyForArt(1)=="6","non-default binding");
            var look=Wardrobe.Starter(1);look.Name="Relay QA";
            var slot=characters.Create(state,look)??throw new InvalidOperationException("QA archive");
            EnterJourney(slot,state,look);await Wait(8);Close();
            Tap(Key.G);await Wait();Need(panel is PathBook,"actual path menu");
            var bytes=File.ReadAllBytes(slot);var keys=j.EquippedSkills();var timers=cooldown.ToArray();
            var pos=body.Position;float hp=life,sp=energy,clock=time;int gauge=release.Charge;
            await Click("Explore ");await Click("Try at Mirror Lake");
            var room=dojo??throw new InvalidOperationException("child not mounted");
            var f=room.foes.Single();
            await Until(()=>room.body.IsOnFloor(),90,"native child floor");
            Need(room.GetViewport() is SubViewport&&room.j.IsTestRun&&!ReferenceEquals(j,room.j)&&
                room.j.ArtRank(1)==0&&room.j.KeyForArt(1)=="6"&&room.dojoTrial.Mode==DojoTrialMode.Free,
                "unsaved guest, parent binding and independent mastery");
            Tap(Key.J);await Wait();
            if(!active)
            {
                Need(room.mirrorRelay==null&&!room.dojoDuel&&f.WorldId==1,"no synthetic mastery or flag bypass");
                Tap(Key.T);await Wait();
                Need(room.dojoDuel==(MasteredRivalBook.Enabled&&proven),"stock T control unchanged");
                GD.Print($"COMBAT-08 LOCKED PASS proven={proven} uses={casts} stock={MasteredRivalBook.Enabled}");
            }
            else
            {
                var run=room.mirrorRelay??throw new InvalidOperationException("earned entry missing");
                int max=f.Hp;
                async Task Tell(MasteredRival role)
                {
                    await Until(()=>f.Windup>0&&room.InsideAttack(f),360,"actual incoming "+role);
                    Need(room.dojoDuel&&run.Active&&!run.Passed&&room.dojoRival==role&&f.WorldId==(int)role&&
                        f.Warning?.Mesh is PlaneMesh m&&Mathf.Abs(m.Size.X-2*EnemyProgress.Radius(f.WorldId))<.002f&&
                        Mathf.Abs(f.Duration-EnemyProgress.Warning(f.WorldId,true))<.002f,"unchanged footprint and timing");
                }
                async Task Parry()
                {
                    await Until(()=>f.Windup>0&&f.Windup<=.11f&&room.InsideAttack(f),120,"parry timing");
                    float before=room.life;
                    Guard(true);await Until(()=>f.Windup<=0,25,"parry impact");Guard(false);await Wait(2);
                    Need(room.life==before&&room.counterTarget==f&&room.precision=="Perfect parry"&&
                        room.flow.CounterUntil>room.time,"actual same-rival guard");
                }
                async Task Step(Key direction)
                {
                    Hold(direction,true);await Wait(1);
                    float before=room.energy;Tap(Key.Shift);Hold(direction,false);
                    Need(room.dodge>0&&room.energy<before,"native paid step");
                    await Until(()=>room.dodge<=0,30,"step ended");
                }
                stage="premature and pause controls";
                await Tell(MasteredRival.Hunter);
                Tap(Key.J);Need(room.dojoRival==MasteredRival.Hunter&&f.Windup>0,"J cannot skip a warning");
                float beforeBlock=room.life;
                Guard(true);await Until(()=>f.Windup<=0,120,"early block");Guard(false);await Wait(2);
                float expected=.3f*EnemyProgress.Strike(1,room.j.Realm).Damage;
                Need(Mathf.Abs(beforeBlock-room.life-expected)<.03f&&run.Until==0,"real early block is not a parry");
                Strike();await Until(()=>room.dojoDamage>0,60,"accepted ordinary basic");
                Need(!run.Passed&&f.Hp==max,"no timing proof from early strike");
                Tap(Key.R);await Wait();await Tell(MasteredRival.Hunter);await Parry();
                Need(run.Until>room.time,"proof armed");Tap(Key.F);await Wait();
                Need(run.Until==0&&!room.dojoDuel,"pause clears proof");
                Tap(Key.F);Tap(Key.R);await Wait();

                for(int set=1;set<=2;set++)
                {
                    stage="Hunter "+set;
                    await Tell(MasteredRival.Hunter);await Parry();
                    int damage=room.dojoDamage;Strike();
                    await Until(()=>run.Passed,60,"accepted counter");
                    Need(room.flow.Countering&&room.dojoDamage>damage&&!room.dojoDuel&&run.Clears==set-1&&
                        room.hud.Tracked is {Done:1,Total:3},"actual Hunter leg");
                    Tap(Key.J);await Wait();

                    stage="Flanker "+set;
                    await Tell(MasteredRival.Flanker);
                    await Until(()=>f.Windup>0&&f.Windup<=.14f&&room.InsideAttack(f),120,"late evade");
                    Tap(Key.Shift);
                    Need(room.dodge>0&&room.precision=="Perfect dodge"&&room.counterTarget==f&&run.Until>room.time,
                        "preexisting late evasion");
                    await Until(()=>room.dodge<=0&&f.Windup<=0,40,"evasion resolves");
                    damage=room.dojoDamage;
                    float spiritBefore=room.energy;
                    Tap(Key.Key6);
                    Need(run.Passed&&room.dojoDamage>damage&&room.cooldown[0]>0&&room.energy<spiritBefore&&
                        f.Hp==max&&!room.dojoDuel,"mastered stable ID routed through real rebound hotkey");
                    Tap(Key.J);await Wait();

                    stage="Sentry "+set;
                    await Tell(MasteredRival.Sentry);
                    if(set==1)
                    {
                        await Parry();
                        Need(f.SentryRest==SentryRecovery.Kneel&&run.Until==0,"parry kneel is not a physical miss");
                        Tap(Key.R);await Wait();await Tell(MasteredRival.Sentry);
                    }
                    float prior=room.life;
                    await Step(Key.S);
                    Need(Flat(room.body.Position-f.A.Pos).Length()>EnemyProgress.Radius(3),"clear actual radius");
                    await Until(()=>f.Windup<=0,150,"sweep misses");
                    Need(room.life==prior&&run.Until==f.SentryUntil&&run.Until>room.time&&
                        f.SentryRest==SentryRecovery.Kneel,"real existing punish lease");
                    await Until(()=>room.dash<=0,60,"normal cooldown");
                    await Step(Key.W);await Until(()=>room.body.IsOnFloor(),8,"grounded after step");
                    Need(room.time<run.Until&&room.body.Position.DistanceTo(f.A.Pos)<3.5f,"native re-entry");
                    damage=room.dojoDamage;
                    Strike();await Until(()=>run.Passed,50,"grounded punish");
                    Need(room.dojoDamage>damage&&f.Hp==max&&run.Clears==set&&
                        room.hud.Tracked is {Done:3,Total:3}&&room.hud.Bearing.Contains("No saves"),
                        "one full set recorded");
                    await Wait(36);Strike();await Wait(28);
                    Need(run.Clears==set&&!room.dojoDuel,"no repeat credit in intermission");
                    GD.Print($"COMBAT-08 PASS fullSets={set} parentSkill={j.ArtUses(1)} guestSkill={room.j.ArtUses(1)}");
                    if(set==1){Tap(Key.J);await Wait();}
                }
                stage="control restoration";
                Tap(Key.R);await Wait();
                Need(room.dojoRival==MasteredRival.Hunter&&!run.Passed&&run.Clears==2,"R cannot farm Sentry");
                Tap(Key.H);await Wait();
                Need(!run.Active&&room.dojoTrial.Mode==DojoTrialMode.Counter,"H enters existing lessons");
                Tap(Key.J);await Wait();Need(!run.Active,"no lesson override");
                Tap(Key.H);Tap(Key.H);Tap(Key.J);await Wait();Tap(Key.T);await Wait();
                Need(!run.Active&&room.dojoRival==MasteredRival.Flanker&&run.Clears==2,"T restores the original cycle");
            }
            stage="exit and archive";
            if(room.dojoDuel)Tap(Key.F);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in room.audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await Wait(6);Tap(Key.G);await Wait(6);
            Need(dojo==null&&panel is PathBook&&mirrorRelay==null&&bytes.SequenceEqual(File.ReadAllBytes(slot))&&
                body.Position.IsEqualApprox(pos)&&life==hp&&energy==sp&&time==clock&&release.Charge==gauge&&
                keys.SequenceEqual(j.EquippedSkills())&&timers.SequenceEqual(cooldown)&&j.Coins==80&&j.Xp==37&&
                j.ArtUses(1)==casts&&j.Proven(j.ActiveSchool!)==proven,"byte-identical parent and no farm");
            GD.Print("COMBAT-08 COMPLETE");GetTree().Quit();
        }
        catch(Exception ex)
        {
            Guard(false);Hold(Key.S,false);Hold(Key.W,false);GD.PushError(stage+" "+ex);GetTree().Quit(1);
        }
    }
}

using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class GuardianMeleeClashCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-melee-clash-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated guardian melee clash test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckGuardianMeleeClash();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckGuardianMeleeClash()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            float normal=0;
            for(int sample=0;sample<8;sample++)
            {
                bool stand=sample==0,loss=sample is 1 or 5 or 6,win=sample==2,tie=sample==3,
                    instantLost=sample==4,instantWon=sample==7;
                int realm=sample==5?0:sample==6?2:1;
                int level=instantLost?6:instantWon?20:realm==2?12:8;
                int style=instantLost||realm==0?1:realm==2?2:0;
                stage=stand?"Iai standing":win?"Iai timed win":tie?"Iai tie":
                    instantLost?"Iai partial loss":instantWon?"Iai partial win":realm==0?"Reishi burst timed loss":
                    realm==2?"Rending jaws timed loss":"Iai timed loss";
                string seed=ProjectSettings.GlobalizePath("user://guardian-melee-"+sample+".json");
                // Staged isolated guardian-ready checkpoints; every boss starts
                // at full actual authored HP. No injected attack, result, hit,
                // stagger, unlock or post-commit position change.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=level,Training=3,OriginStep=3,
                    Realm=realm,Cleared=realm,Examined=new[]{true,realm>=1,realm>=2},Progress=new[]{realm==0?4:0,realm==1?4:0,realm==2?4:0}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==realm,"actual ready guardian profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(style);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual guardian missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(realm,true,true),"native full HP boss");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                body.Position=boss.Home+Vector3.Back*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,boss.A.Pos),"clear grounded actual melee");
                async Task Tick()
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(Vector3.Zero,dt);v.Y=FlightSpeed(dt);
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" pos="+body.Position+" boss="+boss.A.Pos+" hp="+life+" warning="+boss.Windup);
                }
                await Until(()=>boss.Windup>0,90,"actual first melee commitment");
                var move=realm==0?GuardianMove.Repulse:realm==2?GuardianMove.Bite:GuardianMove.DrawCut;
                var authored=GuardianAttack.For(move);
                Need(boss.Mind.Turns==1&&boss.AttackPlan.Move==move&&boss.AttackPlan.Melee&&
                    boss.Warning!=null&&InsideAttack(boss)&&boss.Windup>authored.Tell-.06f&&
                    !boss.A.InAir&&!boss.A.Flying,"actual full locked ordinary melee");
                float hp=life;int bhp=boss.Hp;
                float originalIncoming=FieldAtPlayer().Incoming;
                if(stand)
                {
                    await Until(()=>boss.Windup<=0,120,"real standing Iai impact");
                    normal=hp-life;
                    Need(Mathf.Abs(normal-authored.Damage*originalIncoming)<.08f&&exchange?.Enemy==boss,
                        "standing hit exact original raw and ordinary hostile launcher");
                    GD.Print($"GUARDIAN MELEE {stage} raw={authored.Damage} loss={normal:F2}");
                    continue;
                }

                var contest=ContestAgainst(boss,0);
                Need(instantLost?!contest.Close&&!contest.FirstWins:instantWon?!contest.Close&&contest.FirstWins:contest.Close,
                    $"actual clash matchup {contest.FirstPower}/{contest.SecondPower} mode={stage}");
                Need(FindClash().Target==boss&&!FindClash().Beam,"existing actual weapon X available");
                var warning=boss.Warning;float began=time;var locked=boss.A.Pos;
                using var key=new InputEventKey{Keycode=Key.X,Pressed=true};
                Need(ClashInput(key),"real X input");
                int raw=baseline?26+4*realm:authored.Damage;
                float rest=baseline?1.2f:authored.Recovery;
                Need(clashDamage==raw&&boss.Warning==null&&boss.Windup==0,
                    "actual committed warning cancellation and stored budget");
                if(instantLost||instantWon)
                {
                    Need(clash==null&&Mathf.Abs(boss.Delay-rest)<.01f,"existing instantaneous contest outcome");
                    if(instantLost)
                        Need(Mathf.Abs(hp-life-raw*contest.Remaining*originalIncoming)<.08f&&boss.Hp==bhp,
                            "actual partial loss uses selected raw and existing remaining fraction");
                    else Need(life==hp&&boss.Hp<bhp,"actual overpower applies existing immediate damage");
                    Need(GuardianTacticsHint(boss)?.Contains("Clash recoil")!=true,
                        "instant result does not earn timed win recoil");
                }
                else
                {
                    Need(clash!=null&&!clash.Match.Ranged&&boss.Hp==bhp&&life==hp,"actual timed weapon session starts");
                    var match=clash!.Match;
                    for(int i=0;i<230&&clash!=null;i++)
                    {
                        bool tap=win&&match.Beats.Contains(match.Tick)||
                            tie&&(match.Tick==match.Beats[0]+6||match.Tick==match.Beats[2]+6);
                        if(tap)Need(ClashInput(key),"real timed X tap");
                        TickClash();
                    }
                    var result=win?ClashWinner.FighterA:tie?ClashWinner.DrawNeutralReset:ClashWinner.FighterB;
                    Need(clash==null&&match.Result==result&&Mathf.Abs(boss.Delay-rest)<.01f&&time==began,
                        "actual original clock, match outcome, recovery "+match.Result);
                    if(loss)
                    {
                        Need(Mathf.Abs(hp-life-raw*originalIncoming)<.08f&&boss.Hp==bhp&&
                            (realm!=1||Mathf.Abs((hp-life)-normal-(raw-authored.Damage)*originalIncoming)<.08f),
                            "actual loss uses exact selected raw versus standing impact");
                    }
                    else if(tie)Need(life==hp&&boss.Hp==bhp,"actual neutral tie unchanged, no damage");
                    else
                    {
                        Need(life==hp&&pending?.Target==boss&&flow.Countering&&
                            boss.OpenUntil<=time&&boss.ParriedUntil<=time,
                            "existing timed win riposte starts, no exposure/launch bonus");
                        Need((GuardianTacticsHint(boss)?.Contains("Clash recoil")==true)==!baseline,
                            "actual ordinary recovery cue only in candidate timed win");
                        await Until(()=>boss.Hp<bhp,45,"existing winning riposte makes real contact");
                        int dealt=bhp-boss.Hp;
                        for(int i=0;i<26;i++)await Tick();
                        float drift=Flat(boss.A.Pos-locked).Length();
                        Need(baseline?drift>.15f:drift<.01f,
                            "actual old drift vs newly planted existing ordinary recovery; drift="+drift);
                        Need(life==hp&&boss.OpenUntil<=time&&boss.ParriedUntil<=time&&
                            boss.NextPunish<=time&&boss.Hp==bhp-dealt,"no extra damage, bonus, or launch award");
                        if(!baseline)
                        {
                            await Until(()=>time>=began+authored.Recovery+.08f,100,"exact original recovery expires");
                            Need(GuardianTacticsHint(boss)?.Contains("Clash recoil")!=true&&
                                (boss.Windup>0||Flat(boss.A.Pos-locked).Length()>.025f),
                                "ordinary live guardian resumes when original recovery ends");
                        }
                        GD.Print($"GUARDIAN MELEE {stage} actual riposte={dealt} drift={drift:F3}");
                    }
                    if(!win)Need(GuardianTacticsHint(boss)?.Contains("Clash recoil")!=true,
                        "loss and tie do not earn planted recoil");
                }
                Need(j.Cleared==realm&&clashReady>began&&energy==100,
                    "no guardian reward bypass or extra SP cost/reward");
                GD.Print($"GUARDIAN MELEE {stage} {(baseline?"baseline":"candidate")} stored={raw} rest={rest:F2} loss={hp-life:F2} hp={boss.Hp} ratio={contest.FirstPower}/{contest.SecondPower}");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("GUARDIAN MELEE CLASH COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class BannerEchoClashCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/banner-echo-clash-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated banner echo clash test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBannerEchoClash();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBannerEchoClash()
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
            float normalFirst=0,normalSecond=0;
            for(int sample=0;sample<7;sample++)
            {
                bool stand=sample==0,loseSide=sample==1,loseStand=sample==2,win=sample==3,
                    secondClash=sample==4,instant=sample==5,heavy=sample==6;
                stage=stand?"original standing beats":loseSide?"lost first then sidestep":loseStand?"lost first then stand":
                    win?"actual timed first win":secondClash?"actual second clash":instant?"instant outmatched first":"old heavy banner cut";
                int level=instant?60:100;
                string seed=ProjectSettings.GlobalizePath("user://banner-echo-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=level,Training=3,OriginStep=3,Realm=2,Cleared=3
                }));
                j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(sample==0)SetupNetwork();await Frames(4);
                // Same actual authored t100 champion wave as existing
                // BannerClashBudgetCheck, full HP, real attack commits.
                LoadContractWave(100,1,true);await Frames(4);EquipStyle(0);
                var foe=foes.Single(f=>f.ContractKind==7);
                Need(foe.ContractGuardian&&foe.ContractTier==100&&foe.Hp==foe.Max&&foe.ContractStats.Name=="The Empty Standard",
                    "actual full authored champion");
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                body.Position=foe.Home+Vector3.Back*3.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(foe.A.Pos-body.Position);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=foe;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(foe)&&ClearTownPath(body.Position,foe.A.Pos),"actual grounded lane");
                async Task Tick(Vector3 planar=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var motion=Approach(planar,dt);motion.Y=FlightSpeed(dt);
                    MoveExchange(dt,ref motion);body.Velocity=motion;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();if(foe.Hp>0&&exchange?.Enemy!=foe)TickFoe(foe,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int k=0;k<max&&!done();k++)await Tick();
                    Need(done(),why+" windup="+foe.Windup+" pos="+body.Position+" hp="+life);
                }
                async Task Sidestep()
                {
                    var side=Vector3.Forward.Rotated(Vector3.Up,foe.ContractHeading).Cross(Vector3.Up);
                    var dest=body.Position+side*2.65f;
                    if(!ClearTownPath(body.Position,dest))dest=body.Position-side*2.65f;
                    for(int k=0;k<80&&Flat(dest-body.Position).Length()>.08f;k++)
                        await Tick(Flat(dest-body.Position).Normalized()*6.4f);
                    Need(body.IsOnFloor()&&!ContractThreat(foe,body.Position)&&foe.Windup>0,
                        "actual walk out of committed warning");
                }
                await Until(()=>foe.Windup>0,90,"actual initial banner thrust");
                Need(!foe.SecondBeat&&!foe.Broken&&foe.Warning!=null&&InsideAttack(foe)&&
                    foe.Windup>1.24f,"actual first Lancer tell");
                int total=foe.ContractStats.Damage,rawFirst=ContractAttack.Damage(7,total,false),
                    rawSecond=ContractAttack.Damage(7,total,true);
                Need(rawFirst+rawSecond==total,"original split budget");
                float hp=life;var oldWarning=foe.Warning;
                using var key=new InputEventKey{Keycode=Key.X,Pressed=true};
                if(stand)
                {
                    await Until(()=>foe.SecondBeat,120,"normal actual first hit schedules echo");
                    normalFirst=hp-life;hp=life;
                    Need(normalFirst>0&&foe.Warning!=null&&foe.Windup>.9f,"standing first damage and .92 follow");
                    await Until(()=>foe.Windup<=0,100,"normal actual second hit");
                    normalSecond=hp-life;
                    Need(normalSecond>0&&foe.Warning==null,"standing second real damage");
                    GD.Print($"BANNER ECHO normal first={normalFirst:F2} second={normalSecond:F2}");
                    continue;
                }
                if(heavy)
                {
                    int bhp=foe.Hp;Attack(2);
                    Need(foe.Hp<bhp&&foe.Windup>0&&foe.Broken,"actual heavy core cuts original banner");
                    await Sidestep();
                    await Until(()=>foe.Windup<=0,120,"actual cut banner first strike resolves");
                    Need(!foe.SecondBeat&&life==hp&&foe.Exposed,"old heavy banner answer preserved");
                    GD.Print("BANNER ECHO original heavy interrupt preserved");
                    continue;
                }
                if(secondClash)
                {
                    await Sidestep();
                    await Until(()=>foe.SecondBeat,120,"actual normal follow-up after first miss");
                    Need(life==hp&&foe.Windup>.9f&&InsideAttack(foe),"actual fresh re-aimed second warning");
                }
                var contest=ContestAgainst(foe,0);
                Need(instant?!contest.Close&&!contest.FirstWins:contest.Close,
                    $"actual contest rating {contest.FirstPower}/{contest.SecondPower}");
                Need(FindClash().Target==foe&&!FindClash().Beam,"actual weapon X available on this committed lane");
                OfferClash();
                if(!secondClash&&!instant)Need(hud.CombatHint.Contains("Win to stop echo")==!baseline,"actual first-clash consequence cue");
                float began=time;int bhpBefore=foe.Hp;hp=life;
                Need(ClashInput(key),"actual X input");
                if(instant)
                {
                    Need(clash==null&&life<hp&&clashDamage==rawFirst,"actual instant outmatched first partial loss");
                    Need(Mathf.Abs(hp-life-rawFirst*contest.Remaining*FieldAtPlayer().Incoming)<.08f,
                        "original immediate reduced first share");
                }
                else
                {
                    Need(clash!=null&&!clash.Match.Ranged&&clashDamage==(secondClash?rawSecond:rawFirst),
                        "actual timing session and exact current damage share");
                    var match=clash!.Match;
                    for(int k=0;k<600&&clash!=null;k++)
                    {
                        if(win&&match.Beats.Contains(match.Tick))Need(ClashInput(key),"real timed X press");
                        TickClash();
                    }
                    Need(clash==null&&match.Result==(win?ClashWinner.FighterA:ClashWinner.FighterB),
                        "actual existing match result "+match.Result);
                    Need(win?life==hp:Mathf.Abs(hp-life-(secondClash?normalSecond:normalFirst))<.08f,
                        "actual clash loss equals old single committed hit, win no loss");
                }
                Need(clashReady>time&&Mathf.Abs(time-began)<.01f,"existing world pause and anti-spam cooldown");
                if(win||secondClash)
                {
                    Need(foe.Windup<=0&&foe.Warning==null&&
                        (win?foe.Broken==!baseline:foe.SecondBeat),
                        "real win interrupts copy; lost second never produces third warning");
                    if(win)
                    {
                        Need(pending?.Target==foe&&flow.Countering,"actual existing winning riposte input");
                        await Until(()=>foe.Hp<bhpBefore,60,"actual winning riposte contact");
                    }
                }
                else if(baseline)
                {
                    Need(foe.Windup<=0&&foe.Warning==null&&!foe.SecondBeat,
                        "legacy lost first incorrectly erases intact copy");
                }
                else
                {
                    Need(foe.SecondBeat&&foe.Warning!=null&&foe.Warning!=oldWarning&&
                        Mathf.Abs(foe.Windup-.92f)<.002f&&InsideAttack(foe)&&!foe.Broken,
                        "actual failed first commits fresh original .92 echo at real player position");
                    hp=life;
                    if(!loseStand)await Sidestep();
                    await Until(()=>foe.Windup<=0,120,"actual follow-up resolves once");
                    Need(foe.Warning==null&&foe.SecondBeat&&
                        (loseStand?Mathf.Abs(hp-life-normalSecond)<.08f:life==hp),
                        "actual echo standing second share or real sidestep safe, no extra beat");
                }
                GD.Print($"BANNER ECHO {stage} mode={(baseline?"legacy":"candidate")} first={rawFirst} second={rawSecond} " +
                    $"actualLife={life:F2} liveBoss={foe.Hp}");
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("BANNER ECHO CLASH COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

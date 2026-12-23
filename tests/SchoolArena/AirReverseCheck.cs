using Godot;
using System.IO;

namespace Adventure;

public partial class AirReverseCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/air-reverse-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated airborne reversal test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckAirReverse();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckAirReverse()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<3;sample++)
            {
                bool early=sample==0,escape=sample==1;
                stage=early?"early guard chip":escape?"existing Shift escape":"timed parry reversal";
                string seed=ProjectSettings.GlobalizePath("user://air-reverse-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=1,Cleared=1,
                    Examined=new[]{true,true,false},Progress=new[]{0,4,0}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==1&&j.Cleared==1,"actual staged Warden checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual Warden missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(1,true,true),"actual full HP guardian");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                // One initial placement. Existing movement and native
                // exchange paths resolve every later vertical contact.
                body.Position=boss.Home+Vector3.Back*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,boss.A.Pos),"actual grounded clear launcher lane");
                async Task Tick()
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=holding&&energy>0&&dodge<=0&&(!Participating||!exchange!.PlayerAttacks);
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    var motion=Approach(Vector3.Zero,dt);motion.Y=FlightSpeed(dt);
                    // Native game movement follows the authored launch path,
                    // including MoveAndSlide and all collision checks.
                    MoveExchange(dt,ref motion);body.Velocity=motion;body.MoveAndSlide();
                    ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();
                    if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" pos="+body.Position+" boss="+boss.A.Pos+" life="+life+" wnd="+boss.Windup);
                }
                await Until(()=>boss.Windup>0,60,"actual guardian tell");
                Need(boss.AttackPlan.Move==GuardianMove.DrawCut&&GuardianThreat(boss,body.Position)&&boss.Warning!=null,
                    "actual ordinary Iai commits launcher");
                float beforeLaunch=life;
                await Until(()=>exchange!=null,150,"actual hostile launcher hit starts exchange");
                var hostile=exchange!;
                Need(hostile.Enemy==boss&&!hostile.PlayerAttacks&&life<beforeLaunch&&boss.LaunchReady>time&&
                    boss.NextPunish<=time&&boss.ParriedUntil<=time,"actual hostile launch from damage, original cooldown");
                float launchedLife=life;
                float start=hostile.Start,enemyCooldown=boss.LaunchReady;
                if(escape)
                {
                    await Until(()=>time-start>=.20f,40,"actual regular escape window");
                    Need(exchange==hostile&&body.Position.Y>2&&LaunchProgress.CanEscape(time-start),"actual airborne escape state");
                    Dodge();
                    Need(exchange==null&&dodge>0&&life==launchedLife&&boss.ParriedUntil<=time&&boss.NextPunish<=time,
                        "actual Shift escape unchanged, no reverse grant");
                    GD.Print("AIR REVERSE Shift original escape pass");continue;
                }
                await Until(()=>time-start>=(early?.20f:LaunchProgress.First-.066f),50,"actual airborne guard input time");
                Need(exchange==hostile&&body.Position.Y>2&&hostile.Contacts==0,"actual first contact not yet resolved");
                if(!baseline)Need(LaunchHint(boss)?.Contains("Time RMB")==true,"actual precision opportunity shown");
                GuardCancel();holding=true;
                await Until(()=>exchange==null,50,"actual first incoming beat resolves");
                holding=false;guard=false;
                Need(hostile.Contacts==1&&boss.LaunchReady==enemyCooldown,"one native incoming contact and unchanged hostile launch cooldown");
                if(early)
                {
                    Need(life<launchedLife&&boss.ParriedUntil<=time&&counterTarget!=boss,
                        "early held guard takes original chip and ends, no reversal");
                    GD.Print($"AIR REVERSE early guard original chip={launchedLife-life:F2}");continue;
                }
                Need(life==launchedLife&&precision=="Perfect parry"&&counterTarget==boss&&
                    perfectUntil>time&&flow.CounterUntil>time&&boss.OpenUntil<=time&&body.Position.Y>2,
                    "actual exact same-source aerial parry and existing counter, no damage multiplier");
                float deadline=perfectUntil;
                Need(baseline?!Staggered(boss):
                    Staggered(boss)&&boss.ParriedUntil==deadline,"real precision produces exactly existing stagger eligibility");
                if(!baseline)Need(LaunchHint(boss)?.Contains("Launch combo")==true,
                    "actual ready airborne counter-launch prompt");
                int bhp=boss.Hp;
                InputStrike(0);
                Need(pending?.Target==boss&&flow.Countering&&flow.Step==3,"actual aerial same-source counter input");
                await Until(()=>boss.Hp<bhp,45,"actual counter contact");
                await Until(()=>flow.CanLink(time),10,"actual confirmed counter link window");
                Need(time<deadline&&lastHit==boss&&boss.Hp>SignatureProgress.Gate(boss.Max)&&boss.OpenUntil<=time,
                    "actual counter before exact existing expiry and HP gate");
                int afterCounter=boss.Hp;
                Jump();
                if(baseline)
                {
                    Need(exchange==null&&boss.NextPunish<=time,"legacy grounded-only stagger cannot launch this earned counter");
                    GD.Print("AIR REVERSE BASELINE actual parry/counter no launch");continue;
                }
                Need(exchange is {} reversed&&reversed.Enemy==boss&&reversed.PlayerAttacks&&
                    Mathf.Abs(boss.NextPunish-time-5)<.02f&&boss.LaunchReady==enemyCooldown,
                    "actual LMB→Space starts existing reverse launch, original player cooldown and no enemy reset");
                var outgoing=exchange!;
                for(int i=0;i<210&&exchange!=null;i++)await Tick();
                Need(exchange==null&&outgoing.Contacts==3&&boss.Hp<afterCounter&&boss.Hp>SignatureProgress.Gate(boss.Max)&&
                    boss.ParriedUntil<=time&&boss.OpenUntil<=time&&boss.NextPunish>time&&j.Cleared==1,
                    "actual existing outgoing three beats land; no exposure bonus, reward bypass or cooldown reset");
                GD.Print($"AIR REVERSE PASS native same-source parry then three-hit launch; launchDamage={afterCounter-boss.Hp} " +
                    $"enemyCooldown={enemyCooldown:F2} ownCooldown={boss.NextPunish:F2} finalHP={boss.Hp}");
            }
            // This isolated fixture stops immediately after a real attack.
            // Let the existing contact tweens finish, then retire Dummy
            // playback references before freeing the owning audio node.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>())
            {voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"actual isolated audio owner retired");
            GD.Print("AIR REVERSE COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

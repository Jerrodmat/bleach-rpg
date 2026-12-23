using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class ContractChampionActingCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/contract-champion-acting-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated contract champion acting test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckContractChampionActing();}).CallDeferred();
    }
}

public partial class Expedition
{
    readonly record struct ChampionJointSample(Vector3 Torso,Quaternion Right,Quaternion Left,Vector2 Elbows)
    {
        internal float Arms(ChampionJointSample other)=>Right.AngleTo(other.Right)+Left.AngleTo(other.Left);
        internal float Change(ChampionJointSample other)=>Arms(other)+(Torso-other.Torso).Length()+
            (Elbows-other.Elbows).Length();
    }

    protected async Task CheckContractChampionActing()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool enabled=!baseline&&OS.GetCmdlineUserArgs().Contains("contract-champion-acting");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        static ChampionJointSample Sample(Actor a)=>new(a.Rig.UpperBodyPivot.Rotation,
            a.Rig.RightArmPivot.Quaternion,a.Rig.LeftArmPivot.Quaternion,
            new(a.RimeElbow(1).Rotation.X,a.RimeElbow(0).Rotation.X));
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<8;sample++)
            {
                bool bait=sample==3,broken=sample==4,cancel=sample==5,party=sample==6,reduced=sample==7;
                int kind=sample is 0 or 3 or 7?3:sample is 1 or 5 or 6?7:11;
                int step=kind==3?0:kind==7?1:2;
                stage=kind switch{3=>bait?"Conductor bait":reduced?"Conductor reduced motion":"Conductor both beats",
                    7=>cancel?"Standard real clash cancel":party?"Standard roster":"Standard both beats",
                    _=>broken?"Crown actual fractured wedge":"Crown ordinary"};
                bool acts=enabled&&!party&&!reduced;
                string seed=ProjectSettings.GlobalizePath("user://champion-acting-"+sample+".json");
                File.WriteAllText(seed,
                    """
                    {"Route":1,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,
                    "Realm":2,"Cleared":3}
                    """);
                j=Journey.Load(seed);Need(j.Realm==2&&j.Cleared==3&&j.Level==100,"authored late-campaign rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                // Explicitly staged individual real champion wave. No
                // claim of prior 46 paid contracts or previous champion wins.
                LoadContractWave(100,step,true);await Frames(4);EquipStyle(0);cinematic=!reduced;
                var foe=foes.Single(f=>f.ContractKind==kind);
                Need(foe.ContractGuardian&&foe.ContractTier==100&&foe.Hp==foe.Max&&
                    foe.ContractStats==Contracts.Enemy(100,kind),"actual full authored champion");
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                var origin=foe.A.Pos;
                var along=Flat(foe.Signal-origin).Normalized();
                Vector3 axis;
                if(kind==3)axis=bait?along:-along;
                else axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3.1f)&&!InsideRaid(origin+a*3.1f));
                float gap=bait?5.8f:3.1f;
                Need(axis!=Vector3.Zero&&ClearTownPath(origin,origin+axis*gap)&&
                    (kind!=3||ClearTownPath(origin,origin+axis*11)),"actual clear champion lane");
                // Initial controlled placement only. Later bait exit,
                // committed strikes, close clash and counter are real.
                body.Position=origin+axis*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=foe;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(foe)&&ClearTownPath(body.Position,foe.A.Pos),"actual grounded champion");
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged offline roster exclusion");
                }
                async Task Tick(Vector3 dir=default)
                {
                    await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(dir.LimitLength(6.4f),dt);v.Y=FlightSpeed(dt);
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();if(foe.Hp>0&&exchange?.Enemy!=foe)TickFoe(foe,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" windup="+foe.Windup+" body="+body.Position+" enemy="+foe.A.Pos);
                }
                await Until(()=>foe.Windup>0,90,"actual first champion committed tell");
                Need(foe.Warning!=null&&!foe.SecondBeat&&!foe.Broken&&
                    Mathf.Abs(foe.Duration-foe.ContractStats.Warning)<.001f&&InsideAttack(foe),
                    "exact existing first locked warning");
                var startPose=Sample(foe.A);
                var firstMark=foe.ContractCenter;float heading=foe.ContractHeading,firstStart=time;
                float rawFirst=ContractAttack.Damage(kind,foe.ContractStats.Damage,false)*FieldAtPlayer().Incoming;
                float hp=life;
                if(kind==3)Need(ContractThreat(foe,foe.Signal)==bait,"actual committed signal alignment");
                if(broken)
                {
                    int prior=foe.Hp;
                    using var key=new InputEventKey{Keycode=Key.Key4,Pressed=true};
                    _UnhandledInput(key);
                    Need(foe.Hp<prior&&foe.Broken&&foe.Windup>0&&!ContractThreat(foe,body.Position)&&
                        foe.ContractCenter==firstMark,"real paid heavy breaks Crown into actual safe wedge");
                    heading=foe.ContractHeading;
                }
                if(bait)
                {
                    var side=axis.Cross(Vector3.Up);var dest=body.Position+side*2.65f;
                    if(!ClearTownPath(body.Position,dest))dest=body.Position-side*2.65f;
                    for(int i=0;i<80&&Flat(body.Position-dest).Length()>.08f;i++)
                        await Tick(Flat(dest-body.Position).Normalized()*6.4f);
                    Need(Flat(body.Position-dest).Length()<.17f&&!ContractThreat(foe,body.Position)&&
                        foe.Windup>0,"actual legal lateral exit from committed train");
                }
                await Until(()=>foe.Windup<=foe.Duration*.36f,120,"first native draw near 64 percent");
                var draw=Sample(foe.A);
                Need(foe.Warning!=null&&!foe.SecondBeat&&foe.Windup>0&&life==hp&&
                    foe.ContractCenter==firstMark&&foe.ContractHeading==heading,
                    "no early hit or changed aim during actual pose");
                float drawDelta=draw.Arms(startPose);
                Need(acts?drawDelta>.72f:drawDelta<.30f,
                    "actual shoulder silhouette pre-hit, idle legacy vs committed acting: "+drawDelta);
                if(acts)
                {
                    if(kind==3)Need(draw.Torso.Y>.13f,"Conductor lead shoulder draw, yaw="+draw.Torso.Y);
                    if(kind==7)Need(draw.Torso.Y<-.28f,"Standard opposite banner windup, yaw="+draw.Torso.Y);
                    if(kind==11)Need(draw.Torso.X-startPose.Torso.X>.10f&&draw.Elbows.X-startPose.Elbows.X>.33f,
                        "Crown raised arms and bowed mask");
                }
                if(cancel)
                {
                    var before=Sample(foe.A);
                    using var key=new InputEventKey{Keycode=Key.X,Pressed=true};
                    Need(FindClash().Target==foe&&ClashInput(key)&&clash!=null&&
                        foe.Warning==null&&foe.Windup==0,"actual committed weapon contest interrupts warning");
                    Need(Sample(foe.A).Change(before)<.001f,
                        "cancel discards queued acting without inventing terminal strike");
                    var match=clash!.Match;int prior=foe.Hp;float began=time;
                    for(int i=0;i<600&&clash!=null;i++)
                    {
                        if(match.Beats.Contains(match.Tick))Need(ClashInput(key),"actual timely X");
                        TickClash();
                    }
                    Need(clash==null&&match.Result==ClashWinner.FighterA&&life==hp&&time==began&&
                        foe.Warning==null&&foe.Windup==0&&foe.Broken&&!foe.SecondBeat,
                        "real old clash win silences echo, no timing/health change");
                    await Until(()=>foe.Hp<prior,60,"actual original winning riposte contact");
                    for(int i=0;i<32;i++)await Tick();
                    Need(foe.Warning==null&&foe.Windup==0&&!foe.SecondBeat&&life==hp,
                        "cancel never leaves a delayed terminal or echo hit");
                    GD.Print($"CHAMPION ACTING {stage} draw={drawDelta:F3} real counter={prior-foe.Hp}");
                    continue;
                }
                for(int i=0;i<135&&foe.Windup>0&&!foe.SecondBeat;i++)
                {
                    Need(foe.ContractCenter==firstMark&&foe.ContractHeading==heading,"first committed geometry fixed");
                    await Tick();
                }
                bool follow=(kind is 3 or 7)&&!bait;
                Need(Mathf.Abs(time-firstStart-foe.ContractStats.Warning)<=dt+.005f&&
                    (follow?foe.SecondBeat&&foe.Warning!=null&&Mathf.Abs(foe.Windup-.92f)<.002f:
                        foe.Windup<=0&&foe.Warning==null),"original actual first duration and next-beat state");
                Need(bait||broken?life==hp:Mathf.Abs(hp-life-rawFirst)<.09f,
                    "original first actual raw/safe damage, lost="+(hp-life));
                var terminal=Sample(foe.A);float terminalDelta=terminal.Change(draw);
                Need(acts?terminalDelta>.64f&&foe.A.Swing==0:
                    foe.A.Swing>=.339f||exchange?.Enemy==foe&&foe.A.Swing==0,
                    "actual terminal frame before contact, not delayed generic swipe; delta="+terminalDelta);
                if(bait)Need(foe.Exposed&&foe.A.Pos.IsEqualApprox(foe.Signal)&&
                    Mathf.Abs(foe.Delay-3)<.02f,"actual old signal grounding and three-second exposure");
                if(kind==11)Need(Mathf.Abs(foe.Delay-foe.Pattern.Recovery)<.02f&&
                    !foe.Exposed&&(broken?foe.CrownRestUntil>time:foe.CrownRestUntil<=time),
                    "actual unchanged Crown recovery, no new vulnerability");
                GD.Print($"CHAMPION ACTING {stage} {(acts?"on":"off")} first draw={drawDelta:F3} terminal={terminalDelta:F3} "+
                    $"torso={draw.Torso} loss={hp-life:F2} travel={foe.A.Pos.DistanceTo(origin):F2}");
                if(follow)
                {
                    var mark=foe.ContractCenter;var secondHeading=foe.ContractHeading;
                    float secondStart=time;hp=life;
                    float rawSecond=ContractAttack.Damage(kind,foe.ContractStats.Damage,true)*FieldAtPlayer().Incoming;
                    Need(ContractThreat(foe,body.Position)&&ClearTownPath(foe.A.Pos,body.Position),
                        "actual second locked lane still threatens standing player");
                    await Until(()=>foe.Windup<=.92f*.36f,70,"actual second draw");
                    var echoDraw=Sample(foe.A);
                    if(acts)Need(kind==3?echoDraw.Torso.Y<-.13f:echoDraw.Torso.Y>.28f,
                        "actual distinct reversed echo silhouette; yaw="+echoDraw.Torso.Y);
                    for(int i=0;i<70&&foe.Windup>0;i++)
                    {
                        Need(foe.ContractCenter==mark&&foe.ContractHeading==secondHeading,"second fixed geometry");
                        await Tick();
                    }
                    Need(foe.Warning==null&&foe.SecondBeat&&Mathf.Abs(time-secondStart-.92f)<=dt+.005f&&
                        Mathf.Abs(hp-life-rawSecond)<.09f&&Mathf.Abs(foe.Delay-foe.Pattern.Recovery)<.02f,
                        "original second raw and recovery, no extra phase");
                    var echoTerminal=Sample(foe.A);
                    Need(acts?echoTerminal.Change(echoDraw)>.64f&&foe.A.Swing==0:
                        foe.A.Swing>=.339f||exchange?.Enemy==foe&&foe.A.Swing==0,
                        "actual second contact pose on existing resolve frame");
                    GD.Print($"CHAMPION ACTING {stage} {(acts?"on":"off")} echoYaw={echoDraw.Torso.Y:F3} "+
                        $"terminal={echoTerminal.Change(echoDraw):F3} secondLoss={hp-life:F2}");
                }
                if(party)companions.Clear();
                Need(j.Cleared==3&&foe.Hp>0,"no actual encounter/reward bypass");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("CONTRACT CHAMPION ACTING COMPLETE 8");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

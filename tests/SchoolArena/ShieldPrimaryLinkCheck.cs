using Godot;
using System.IO;

namespace Adventure;

public partial class ShieldPrimaryLinkCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/shield-primary-link-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated shield primary link test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckShieldPrimaryLink();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckShieldPrimaryLink()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Lmb(){using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};_UnhandledInput(e);}
        void KeyPress(Key key){using var e=new InputEventKey{Keycode=key,Pressed=true};_UnhandledInput(e);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<3;sample++)
            {
                bool raidTest=sample==1,collateral=sample==2;
                int realm=raidTest?0:1,route=collateral?2:1,level=raidTest?43:100;
                stage=raidTest?"actual Bell Eater shield":collateral?"actual released Quincy piercing collateral":
                    "actual Warden primary and previous ordinary contact";
                string seed=ProjectSettings.GlobalizePath("user://shield-link-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=route,Level=level,Awakened=true,Training=3,OriginStep=3,Realm=realm,
                    Cleared=raidTest?3:1,Examined=new[]{true,realm>=1,false},
                    Progress=new[]{0,raidTest?0:4,0}
                }));
                j=Journey.Load(seed);Need(j.Realm==realm&&j.Route==route&&j.Level==level&&
                    (raidTest?j.Cleared==3:j.BossReady),"actual legal rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(route);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                time=10+60*sample;
                Foe boss,patrol=null!;
                if(raidTest)
                {
                    StartRaid(false);Need(RaidActive&&!raid.Dread,"actual called Bell Eater");
                    boss=raidBoss!;Need(boss.Hp==boss.Max&&boss.Max==RaidProgress.Health(0),"full authored raid boss");
                    world.Stream(RaidSite,Vector3.Zero);await Frames(4);
                }
                else
                {
                    boss=Guardian??throw new InvalidOperationException("actual Warden missing");
                    Need(boss.Hp==boss.Max&&boss.Max==860,"full authored guardian");
                    patrol=foes.Where(f=>f!=boss&&!f.Boss&&!f.FieldGuard&&f.Hp>0)
                        .OrderBy(f=>f.A.Pos.DistanceSquaredTo(boss.A.Pos)).First();
                    Need(patrol!=boss&&patrol.Hp==patrol.Max,"existing real ordinary north-road foe");
                }
                foreach(var f in foes.Where(f=>f!=boss&&(raidTest||f!=patrol))){f.Hp=0;f.A.Root.Hide();}
                var center=boss.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+(a+a.Cross(Vector3.Up))*2.2f)&&
                    ClearTownPath(center,center+a*3.1f)&&
                    ClearTownPath(center+a*3.1f,center+(a+a.Cross(Vector3.Up))*2.2f));
                Need(axis!=Vector3.Zero,"real open diagonal / cardinal samples");
                var diagonal=center+(axis+axis.Cross(Vector3.Up))*2.2f;
                Vector3 initial;
                if(raidTest)initial=RaidSite+Vector3.Back*2.6f;
                else if(collateral)
                {
                    var toward=Flat(patrol.A.Pos-center).Normalized();
                    initial=center-toward*5.4f;
                    Need(Flat(patrol.A.Pos-initial).Length()<17.9f&&
                        ClearTownPath(initial,center)&&ClearTownPath(initial,patrol.A.Pos),
                        "actual existing aligned patrol lies beyond real shield");
                }
                else
                {
                    var toward=Flat(center-patrol.A.Pos).Normalized();
                    initial=patrol.A.Pos+toward*2.2f;
                    Need(ClearTownPath(initial,patrol.A.Pos)&&ClearTownPath(initial,diagonal),"actual north-road prior hit and walking route");
                }
                body.Position=initial;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=raidTest||collateral?boss:patrol;
                yaw=Facing(Flat(focus.A.Pos-body.Position));await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,focus.A.Pos),"actual close grounded native contact");
                Foe active=raidTest||collateral?boss:patrol;
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    TickRelease(dt);
                    for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(motion.LimitLength(6.4f),dt);v.Y=FlightSpeed(dt);
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    Contact();FollowUp();
                    if(raidTest)TickRaid(dt);
                    else if(active.Hp>0&&exchange?.Enemy!=active)TickFoe(active,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" body="+body.Position+" hp="+boss.Hp+" recover="+recovery);
                }
                async Task Walk(Vector3 destination,float close=.10f)
                {
                    for(int i=0;i<250&&Flat(destination-body.Position).Length()>close;i++)
                        await Tick(Flat(destination-body.Position).Normalized()*6.4f);
                    Need(Flat(destination-body.Position).Length()<close+.12f&&body.IsOnFloor(),"actual physical route "+destination);
                }
                async Task<(float Start,AttackBeat Beat)> BasicContact(Foe expected)
                {
                    focus=expected;yaw=Facing(Flat(expected.A.Pos-body.Position));
                    float start=time;
                    Lmb();var p=pending;var beat=flow.Beat;
                    Need(p!=null&&p.Target==expected&&p.At==start+beat.Contact,"actual basic windup");
                    await Until(()=>pending==null,60,"real authored basic contact");
                    Need(time-start>=beat.Contact-AttackBeat.KeyTolerance-.002f&&
                        time-start<=beat.Contact+dt+.002f,"exact native accepted/rejected contact clock");
                    return(start,beat);
                }
                if(raidTest)
                {
                    await Tick();
                    Need(raid.Phase==RaidPhase.Seals&&!RaidVulnerable(body.Position)&&InRaid(body.Position),
                        "actual live Bell Eater protected seals");
                }
                else if(collateral)
                {
                    Need(j.ReleaseUnlocked,"legal completed release trial profile");
                    // Explicit isolated precondition: begin with the normal
                    // earned charge. Actual V, gate entry, bow contact and
                    // collateral damage below still use real gameplay.
                    release.Land(true,false,false,false);KeyPress(Key.V);Need(Released,"actual released Quincy");
                    KeyPress(Key.Key4);
                    Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&patrol.Hp==patrol.Max,
                        "real paid burst enters gate without hitting distant patrol");
                    await Until(()=>recovery<=0,40,"actual post-burst recovery");
                }
                else
                {
                    int prior=patrol.Hp;
                    var ordinary=await BasicContact(patrol);
                    Need(patrol.Hp<prior&&flow.Confirmed&&lastHit==patrol,"ordinary accepted basic confirms actual first target");
                    await Until(()=>time+AttackBeat.KeyTolerance>=ordinary.Start+ordinary.Beat.Contact+.033f&&recovery>0,
                        20,"actual ordinary confirm window");
                    Need(flow.CanLink(time),"ordinary legitimate early link unchanged");
                    await Until(()=>recovery<=0,40,"ordinary natural full recovery");
                    focus=boss;
                    // The prior real patrol is defeated. Enter the isolated
                    // guardian encounter at its actual original home, then
                    // commit the native gate art before its first AI tick.
                    await Walk(diagonal);
                    active=boss;KeyPress(Key.Key1);
                    Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&lastHit==patrol,
                        "real full guardian gate preserves previously accepted basic target");
                    await Until(()=>recovery<=0,40,"actual paid gate art recovery");
                }

                int protectedHp=boss.Hp;
                Foe? previous=lastHit;
                int collateralHp=collateral?patrol.Hp:0;
                var strike=await BasicContact(boss);
                Need(raidTest?!RaidVulnerable(body.Position):boss.SignatureLocked,
                    "actual primary is protected at the native contact");
                Need(boss.Hp==protectedHp&&flow.Confirmed==baseline&&lastHit==(baseline?boss:previous),
                    "shield has no damage and no new primary confirm in candidate");
                if(collateral)
                {
                    Need(patrol.Hp<collateralHp&&Released&&boss.SignatureLocked,
                        "actual released piercing bow retains legitimate secondary damage despite primary reject");
                    GD.Print($"SHIELD PRIMARY COLLATERAL {(baseline?"old":"new")} secondary={collateralHp-patrol.Hp} "+
                        $"primary={protectedHp-boss.Hp} confirmed={flow.Confirmed}");
                    continue;
                }
                await Until(()=>time+AttackBeat.KeyTolerance>=strike.Start+strike.Beat.Contact+.033f&&recovery>0,20,
                    "actual early basic-to-core timing before ordinary recovery");
                Need(flow.CanLink(time)==baseline&&cooldown[1]==0,
                    "old phantom confirm qualifies early link; candidate does not");
                float inputAt=time,sp=energy;KeyPress(Key.Key2);
                if(baseline)
                {
                    Need(cooldown[1]>4.99f&&Mathf.Abs(sp-energy-20)<.02f,
                        "real old early key2 consumes 20 SP into actual shield");
                }
                else
                {
                    Need(cooldown[1]==0&&energy==sp&&flow.BufferedSlot==2&&recovery>0,
                        "real candidate early key2 keeps exact original normal buffer and spends nothing yet");
                    await Until(()=>cooldown[1]>0,25,"ordinary queued core art dispatch at full recovery");
                    Need(time+AttackBeat.KeyTolerance>=strike.Start+strike.Beat.Recovery&&
                        time-strike.Start<=strike.Beat.Recovery+dt+.003f&&flow.BufferedSlot<0,
                        "actual existing buffer dispatch on full recovery, not early");
                }
                Need(boss.Hp==protectedHp,"same genuine shield authority on attempted art");
                GD.Print($"SHIELD PRIMARY {(baseline?"old":"new")} {stage} prior={(previous==null?"none":previous.A.Root.Name)} "+
                    $"attemptAt={inputAt-strike.Start:F3} paidAt={time-strike.Start:F3} originalRecovery={strike.Beat.Recovery:F3}");
                await Until(()=>recovery<=0,45,"actual art recovery");
                if(raidTest)
                {
                    int first=body.Position.DistanceSquaredTo(SealSite(0))<body.Position.DistanceSquaredTo(SealSite(1))?0:1;
                    await Walk(SealSite(first),.65f);
                    Need(raid.Phase==RaidPhase.Seals&&raid.Lights==(1<<first),"actual first seal");
                    await Walk(SealSite(1-first),.65f);
                    Need(raid.Phase==RaidPhase.Retreat&&raid.Lights==3,"actual second seal commits original wave");
                    await Walk(RaidSite+Vector3.Back*6.4f,.22f);
                    await Until(()=>raid.Phase==RaidPhase.Exposed,160,"actual first raid wave safely resolves");
                    await Walk(RaidSite+Vector3.Back*2.6f);
                    Need(RaidVulnerable(body.Position),"actual exposed raid is now vulnerable");
                }
                else
                {
                    Need(boss.SignatureLocked&&boss.SignatureBeat==0,"first actual guardian shield beat still live");
                    // Keep the first diagonal escape, then physically walk
                    // to the real cardinal refuge for the second lattice.
                    for(int i=0;i<50&&Flat(body.Position-diagonal).Length()>.10f;i++)
                        await Tick(Flat(diagonal-body.Position).Normalized()*6.4f);
                    Need(!SignatureThreat(body.Position,center,0),"actual first diagonal refuge");
                    await Until(()=>boss.SignatureBeat==1,140,"actual first lattice impact");
                    await Walk(center+axis*3.1f);
                    Need(!SignatureThreat(body.Position,center,1),"actual second cardinal refuge");
                    await Until(()=>boss.SignatureUntil<0,140,"actual final lattice becomes stagger");
                }
                int openHp=boss.Hp;
                var open=await BasicContact(boss);
                Need(boss.Hp<openHp&&flow.Confirmed&&lastHit==boss,"real newly vulnerable primary confirms in both versions");
                await Until(()=>time+AttackBeat.KeyTolerance>=open.Start+open.Beat.Contact+.033f&&recovery>0,20,
                    "actual accepted follow-up link time");
                Need(flow.CanLink(time)&&cooldown[0]==0,"actual exposed primary restores original immediate link");
                float openSp=energy;KeyPress(Key.Key1);
                Need(cooldown[0]>1.99f&&Mathf.Abs(openSp-energy-10)<.02f,
                    "actual ordinary immediate key1 link remains available");
                GD.Print($"SHIELD PRIMARY OPEN {(baseline?"old":"new")} {stage} realDamage={openHp-boss.Hp} link=accepted");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int count=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
            while(count<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio retired");
            GD.Print("SHIELD PRIMARY LINK COMPLETE 3");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

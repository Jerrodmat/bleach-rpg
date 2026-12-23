using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class ChoirCeroClashCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/choir-cero-clash-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Choir Cero clash test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckChoirCeroClash();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckChoirCeroClash()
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
            for(int sample=0;sample<7;sample++)
            {
                bool stand=sample==0,x=sample==1,first=sample==2,burst=sample==3,
                    side=sample==4,low=sample==5,cooling=sample==6;
                stage=stand?"standing damage":x?"X loss":first?"actual art1 win":burst?"actual Cero4 win":
                    side?"outside lane":low?"low spirit boundary":"actual earlier paid cooldown";
                int route=burst?5:2,level=burst?22:60;
                string seed=ProjectSettings.GlobalizePath("user://choir-cero-"+sample+".json");
                // Isolated authored full-HP guardian-ready checkpoint;
                // the existing release-ready setup matches prior native
                // Cero test. No assigned AttackPlan, HP or clash result.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=route,Awakened=true,Level=level,Training=3,OriginStep=3,
                    Realm=2,Cleared=2,Examined=new[]{true,true,true},Progress=new[]{4,4,4}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.ReleaseUnlocked&&j.Route==route,"actual staged release-ready guardian");
                j.StartTestRun();wardrobe=Wardrobe.Starter(route);Build();
                if(sample==0)SetupNetwork();await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("missing real Bone Choir");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(2,true,true),"actual full authored boss");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                body.Position=boss.Home+Vector3.Back*(cooling?10:7.4f);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);
                time=10+50*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                release=new();boss.Delay=cooling?.62f:.25f;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,boss.A.Pos),"actual grounded lane");
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    if(body.IsOnFloor())flow.Land();
                    Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                if(cooling)
                {
                    int hp=boss.Hp;
                    Attack(1);
                    Need(boss.Hp<hp&&boss.Hp>SignatureProgress.Gate(boss.Max)&&
                        cooldown[0]>1.9f&&energy==90,"actual earlier paid art on live boss");
                }
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&(!burst||!GranRey),"native ordinary release activation");
                for(int i=0;i<100&&boss.Windup<=0;i++)await Tick();
                Need(boss.Mind.Turns==1&&boss.Windup>1.42f&&boss.Warning!=null&&
                    boss.AttackPlan.Move==GuardianMove.Cero&&GuardianThreat(boss,body.Position)&&
                    boss.A.Pos.DistanceTo(body.Position) is >=4 and <=18,"actual committed first 1.48s Cero");
                Need(boss.AttackPlan.Damage==39&&Mathf.Abs(boss.AttackPlan.Recovery-1.8f)<.001f,
                    "original committed damage and recovery");
                var mark=boss.Warning;var axis=boss.StrikeAxis;var locked=boss.Mark;
                float before=life;
                int initialHp=boss.Hp;
                using var key=new InputEventKey{Keycode=Key.X,Pressed=true};
                async Task CompleteNormal()
                {
                    for(int i=0;i<120&&boss.Windup>0;i++)
                    {
                        Need(boss.Mark==locked&&boss.StrikeAxis==axis,"no Cero aim retarget");
                        await Tick();
                    }
                    Need(boss.Windup<=0&&boss.Warning==null,"actual normal Cero resolves once");
                }
                if(stand)
                {
                    await CompleteNormal();normal=before-life;
                    Need(normal>0&&boss.OpenUntil<=time,"actual ordinary standing hit");
                }
                else if(side)
                {
                    var dest=body.Position+axis.Cross(Vector3.Up)*3.1f;
                    for(int i=0;i<80&&Flat(dest-body.Position).Length()>.08f;i++)
                        await Tick(Flat(dest-body.Position).Normalized()*6.4f);
                    Need(body.IsOnFloor()&&!GuardianThreat(boss,body.Position)&&boss.Warning==mark,
                        "actual physical sidestep outside fixed lane");
                    yaw=Facing(boss.A.Pos-body.Position);
                    Need(FindClash().Target==null,"outside committed lane cannot challenge");
                    float sp=energy;
                    Need(ClashInput(key)&&clash==null&&Mathf.Abs(energy-sp)<.001f&&boss.Warning==mark,
                        "outside lane X rejected with no spend or cancellation");
                    Attack(1);
                    Need(clash==null&&boss.Hp<initialHp&&boss.Warning==mark,
                        "legal ordinary offensive cast outside lane does not intercept");
                    await CompleteNormal();
                    Need(Mathf.Abs(life-before)<.04f&&boss.OpenUntil>time,"ordinary sidestep and exposure unchanged");
                }
                else if(low||cooling)
                {
                    // Low-resource boundary is explicitly staged for this
                    // one isolated attempt after release resets energy.
                    // Cooldown case instead used a real previous paid cast.
                    if(low)energy=14;
                    Need(low||cooldown[0]>0,"actual previous cast still cooling");
                    float sp=energy,cd=cooldown[0];
                    Need(FindClash().Target==null&&ClashInput(key)&&clash==null&&energy==sp&&
                        cooldown[0]==cd&&boss.Warning==mark,"insufficient spirit/current cooldown rejects X before spend");
                    if(cooling)
                    {
                        Attack(1);
                        Need(clash==null&&energy==sp&&cooldown[0]==cd&&boss.Warning==mark,
                            "actual cooling core key rejected with no spend or cancellation");
                    }
                    await CompleteNormal();Need(life<before,"ordinary Cero still lands when challenge unavailable");
                }
                else
                {
                    int slot=burst?4:1;
                    var contest=ContestAgainst(boss,slot);
                    Need(contest.Close,$"actual near-even rating {contest.FirstPower}/{contest.SecondPower}");
                    float sp=energy;
                    if(x)
                    {
                        var found=FindClash();
                        Need((found.Target==boss&&found.Beam)==!baseline,"actual X offer on committed Cero vs legacy");
                        OfferClash();
                        if(!baseline)Need(hud.CombatHint.Contains("X Beam struggle")&&hud.CombatHint.Contains("15 SP"),
                            "actual live ready X and price cue");
                        Need(ClashInput(key),"actual X input");
                    }
                    else
                    {
                        OfferClash();
                        if(!baseline)Need(hud.CombatHint.Contains(j.KeyForArt(slot)+" intercept"),"actual hotbar intercept cue");
                        Attack(slot);
                    }
                    if(baseline)
                    {
                        Need(clash==null&&boss.Warning==mark&&boss.Windup>0&&
                            (x?energy==sp&&boss.Hp==initialHp:energy==sp-slot*10&&boss.Hp<initialHp),
                            "legacy X rejected or normal paid attack cannot intercept live Cero");
                        await CompleteNormal();Need(life<before,"legacy Cero resolves normally");
                    }
                    else
                    {
                        Need(clash!=null&&clash.Match.Ranged&&boss.Warning==null&&boss.Windup==0&&
                            boss.Hp==initialHp&&clashDamage==39&&Mathf.Abs(energy-(sp-(x?15:slot*10)))<.02f&&
                            Mathf.Abs(cooldown[slot-1]-(burst?16:2))<.01f,
                            "actual accepted contest cancels only committed warning, exactly one paid cast and original raw39");
                        var match=clash!.Match;
                        for(int i=0;i<600&&clash!=null;i++)
                        {
                            // Real input-timed beam match, no forged result.
                            // X-only attempt deliberately makes no presses.
                            if(!x&&match.Beats.Contains(match.Tick))Need(ClashInput(key),"real timed X pulse");
                            TickClash();
                        }
                        Need(clash==null&&match.Result==(x?ClashWinner.FighterB:ClashWinner.FighterA),
                            "actual contest resolved through old timing engine: "+match.Result);
                        Need(Mathf.Abs(boss.Delay-1.8f)<.02f&&boss.Warning==null&&boss.OpenUntil<=time,
                            "original Cero recovery without new exposure bonus");
                        if(x)Need(Mathf.Abs((before-life)-normal)<.04f&&boss.Hp==initialHp,
                            "actual lost clash equals existing standing hit, not generic Gran Rey budget");
                        else Need(boss.Hp<initialHp&&life==before,"actual won counter damages real boss, no doubled impact");
                        GD.Print($"CHOIR CLASH mode={stage} power={contest.FirstPower}/{contest.SecondPower} result={match.Result} raw={clashDamage} delay={boss.Delay:F2}");
                    }
                }
                Need(j.Cleared==2,"no guardian gate or reward bypass");
                GD.Print($"CHOIR CERO CLASH {stage} {(baseline?"baseline":"candidate")} lifeLost={before-life:F2} bossHp={boss.Hp}");
                await Frames(3);
            }
            GD.Print("CHOIR CERO CLASH COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

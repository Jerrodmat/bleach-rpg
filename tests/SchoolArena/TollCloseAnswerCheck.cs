using Godot;
using System.IO;

namespace Adventure;

public partial class TollCloseAnswerCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/toll-close-answer-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Toll close-answer test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckTollCloseAnswer();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckTollCloseAnswer()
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
            for(int sample=0;sample<5;sample++)
            {
                bool stand=sample==0,side=sample==1,early=sample==2,shift=sample==3,pressure=sample==4;
                stage=stand?"late Repulse parry then stand":side?"late Repulse parry then lateral response":
                    early?"early held block":shift?"true Shift dodge":"real held guard priority";
                string seed=ProjectSettings.GlobalizePath("user://toll-close-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0,
                    Examined=new[]{true,false,false},Progress=new[]{4,0,0}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==0,"actual Tollkeeper-ready fixture");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();EquipStyle(1);
                await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual Tollkeeper missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(0,true,true),"actual full authored boss");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(d=>
                    ClearTownPath(boss.Home,boss.Home+d*2.4f)&&
                    ClearTownPath(boss.Home+d*2.4f,boss.Home+d*2.4f+d.Cross(Vector3.Up)*3.6f));
                Need(axis!=Vector3.Zero,"actual open close bow lane");
                // One initial placement. Later approach, defense and
                // lateral movement use the real CharacterBody motion.
                body.Position=boss.Home+axis*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+50*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                bool holding=false;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(boss.A.Pos,body.Position),"actual close floor/LOS");
                async Task Tick(Vector3 input=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=holding&&energy>0&&dodge<=0&&(!Participating||!exchange!.PlayerAttacks);
                    energy=Mathf.Min(100,energy+dt*(guard?2:11)*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=dodge>0?StepVelocity(dt,MovementInput()):input.LimitLength(guard?3f:6.4f);
                    v=Approach(v,dt);v.Y=FlightSpeed(dt);
                    if(dodge>0)v=PursuitVelocity(dt,v);
                    var before=body.Position;
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0&&exchange?.Enemy!=boss)TickFoe(boss,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" body="+body.Position+" boss="+boss.A.Pos+" wnd="+boss.Windup);
                }
                async Task NextClose(int priorTurns)
                {
                    for(int i=0;i<250&&boss.Windup<=0;i++)
                    {
                        var delta=Flat(boss.A.Pos-body.Position);
                        // Legit active pursuit keeps the original close band,
                        // rather than assigning the player's or bow's position.
                        await Tick(delta.Length()>2.25f?delta.Normalized()*6.4f:Vector3.Zero);
                    }
                    Need(boss.Windup>0&&boss.Mind.Turns==priorTurns+1&&
                        body.Position.DistanceTo(boss.A.Pos)<3.5f&&InsideAttack(boss),
                        "actual next close commitment at real gap "+body.Position.DistanceTo(boss.A.Pos));
                }
                await Until(()=>boss.Windup>0,80,"actual first guardian tell");
                var first=GuardianAttack.For(GuardianMove.Repulse);
                Need(boss.Mind.Turns==1&&boss.AttackPlan==first&&boss.Warning!=null&&InsideAttack(boss),
                    "actual initial Reishi burst");
                if(!early)await Until(()=>boss.Windup<=.065f,120,"actual late precision clock");
                float hp=life;float sp=energy;float priorPerfect=perfectUntil;
                if(shift)Dodge();
                else {GuardCancel();holding=true;guard=true;}
                await Until(()=>boss.Windup<=0,130,"actual original burst resolves");
                float impact=time;
                if(!pressure)holding=guard=false;
                if(early)
                    Need(life<hp&&perfectUntil==priorPerfect&&counterTarget!=boss&&boss.OpenUntil<=time,
                        "actual early guard chip, no timing reward");
                else
                {
                    Need(life==hp&&counterTarget==boss&&perfectUntil>priorPerfect&&
                        precision==(shift?"Perfect dodge":"Perfect parry")&&
                        Mathf.Abs(boss.OpenUntil-(time+first.Recovery))<.02f,
                        "actual same-source precision and full original exposed window");
                    if(!shift)Need(Mathf.Abs(boss.ParriedUntil-boss.OpenUntil)<.02f,
                        "original parry stagger lease preserved");
                }
                await NextClose(1);
                var expected=pressure?GuardianMove.Rain:!baseline&&(stand||side)?GuardianMove.Arrow:GuardianMove.Repulse;
                var next=boss.AttackPlan;
                Need(next==GuardianAttack.For(expected)&&boss.Warning!=null&&
                    time-impact>=first.Recovery+(early?0:.6f)-dt-.005f,
                    "exact next authored move and original recovery: "+next.Move);
                Need((GuardianTacticsHint(boss)?.Contains("Close answer")==true)==(!baseline&&(stand||side)),
                    "actual one-time answer cue only after genuine parry without overriding pressure");
                GD.Print($"TOLL CLOSE {stage} {(baseline?"baseline":"candidate")} next={next.Move} gap={body.Position.DistanceTo(boss.A.Pos):F2} opening={time-impact:F2}s sp={sp:F1}->{energy:F1}");
                if(early||shift)continue;
                holding=guard=false;
                hp=life;float incoming=FieldAtPlayer().Incoming;
                var mark=boss.Mark;var committedAxis=boss.StrikeAxis;
                if(side||pressure)
                {
                    float distance=pressure?3.45f:2.05f;
                    var destination=body.Position+committedAxis.Cross(Vector3.Up)*distance;
                    Need(ClearTownPath(body.Position,destination),"real physical sidestep route");
                    for(int i=0;i<80&&Flat(body.Position-destination).Length()>.07f&&boss.Windup>0;i++)
                    {
                        Need(boss.Mark==mark&&boss.StrikeAxis==committedAxis,"actual aim stays committed");
                        await Tick(Flat(destination-body.Position).Normalized()*6.4f);
                    }
                    Need(Flat(body.Position-destination).Length()<.15f&&boss.Windup>0,
                        "real physical movement finishes during existing tell");
                    Need(GuardianThreat(boss,body.Position)==(baseline&&side),
                        "same lateral motion clears arrow/Rain but not old close disc");
                }
                int steps=0;
                while(boss.Windup>0&&steps++<120)
                {
                    Need(boss.Mark==mark&&boss.StrikeAxis==committedAxis,"no mid-tell aim retarget");
                    await Tick();
                }
                Need(boss.Warning==null&&boss.Windup<=0,"actual next committed impact resolves once");
                if(pressure||side&&!baseline)
                    Need(life==hp&&Mathf.Abs(boss.OpenUntil-time-next.Recovery)<.02f,
                        "real unaided geometry avoidance earns same ordinary opening");
                else Need(Mathf.Abs(hp-life-next.Damage*incoming)<.08f&&boss.OpenUntil<=time,
                    "actual ordinary standing/inside-disc damage retains authored raw");
                if(pressure)
                {
                    await NextClose(2);
                    // The third authored turn has existing Skyfall priority
                    // (Mind.Turns % 3 == 2 before committing). The learned
                    // close answer must not replace that normal move.
                    Need(boss.AttackPlan==GuardianAttack.For(GuardianMove.Skyfall)&&
                        GuardianTacticsHint(boss)?.Contains("Close answer")!=true,
                        "guard-pressure priority consumed observation; actual third move="+boss.AttackPlan.Move+
                        " cue="+GuardianTacticsHint(boss));
                    GD.Print("TOLL CLOSE guard priority then original "+boss.AttackPlan.Move);
                }
                Need(j.Cleared==0&&boss.Hp==boss.Max,"no damage/reward/stat injected by response");
                GD.Print($"TOLL CLOSE resolution {stage} lifeLost={hp-life:F2} raw={next.Damage} tell={next.Tell:F2}");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("TOLL CLOSE ANSWER COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

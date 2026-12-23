using Godot;
using System;
using System.IO;
using System.Linq;

namespace Adventure;

public partial class WardenCrossAnswerCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/warden-cross-answer-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Warden cross-answer profile");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckWardenCrossAnswer();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckWardenCrossAnswer()
    {
        const float dt=1f/60f;
        bool old=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<4;sample++)
            {
                bool late=sample!=3, diagonal=sample==1, blocked=sample==2;
                stage=late?(blocked?"late held guard":diagonal?"late diagonal":"late lateral"):"early lateral";
                string file=ProjectSettings.GlobalizePath("user://warden-"+sample+".json");
                File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":1,"Cleared":1,"Examined":[true,true,false],"Progress":[4,4,0]}""");
                j=Journey.Load(file);Need(j.Realm==1&&j.Route==2&&j.BossReady&&j.BossName=="Warden Shino","real guardian ready");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var f=Guardian??throw new InvalidOperationException("real Warden missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                f.A.Pos=f.Home;f.Delay=0;
                var origin=f.A.Pos;
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*12.5f)&&ClearTownPath(origin,origin+a*8+a.Cross(Vector3.Up)*3.6f)&&
                    ClearTownPath(origin,origin-a*4));
                Need(dir!=Vector3.Zero,"actual clear Warden approach");
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(origin+dir*8);focus=f;time=10+sample*60;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;Array.Clear(cooldown);evadeUntil=perfectUntil=0;
                async Task Tick(Vector3 move=default)
                {
                    await Frames();time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    dodge-=dt;dash-=dt;ward-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    var v=move.LimitLength(guard?3:6.4f);v.Y=FlightSpeed(dt);
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();TickFoe(f,dt);
                }
                if(late)
                {
                    // As in WardenLatticeCheck: controlled one-HP-above-gate
                    // fixture, then real accepted hit and BOTH actual shield
                    // beats/stagger. No mind, signature or move flag injected.
                    f.Hp=SignatureProgress.Gate(f.Max)+1;
                    Attack(1);
                    Need(f.Hp==SignatureProgress.Gate(f.Max)&&f.SignatureLocked&&f.SignatureBeat==0&&f.Sigil!=null,"actual accepted damage starts Prison Lattice");
                    Place(origin+dir*12.5f);int n=0;bool beat2=false,stagger=false;float hp=life;
                    while(f.SignatureUntil!=0&&n++<500)
                    {
                        Need(f.Hp==SignatureProgress.Gate(f.Max)&&life==hp,"actual safe shield phrase");
                        if(f.SignatureLocked)
                        {
                            Need(!SignatureThreat(body.Position,f.A.Pos,f.SignatureBeat),"outside actual lattice danger");
                            beat2|=f.SignatureBeat==1;
                        }
                        stagger|=f.SignatureUntil<0;await Tick();
                    }
                    Need(n<500&&beat2&&stagger&&f.SignatureUntil==0&&f.Sigil==null&&life==hp,"actual complete Prison Lattice phase");
                }
                // Stage only original approach, then actual physical movement
                // maintains range through a real AI decision/recovery.
                Place(f.A.Pos+dir*4.7f);await Frames(2);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"actual grounded midrange");
                async Task AwaitMidrange(int previous)
                {
                    for(int n=0;n<300&&f.Windup<=0;n++)
                    {
                        var d=Flat(body.Position-f.A.Pos);
                        var v=d.Length()>.01f?d.Normalized()*Mathf.Clamp((4.7f-d.Length())*7,-6.4f,6.4f):dir*6.4f;
                        await Tick(v);
                    }
                    Need(f.Windup>0&&f.Mind.Turns==previous+1&&f.Warning!=null&&
                        body.IsOnFloor()&&GuardianThreat(f,body.Position)&&
                        body.Position.DistanceTo(f.Takeoff)>=3.6f&&body.Position.DistanceTo(f.Takeoff)<6f,
                        "actual next grounded midrange commitment gap="+body.Position.DistanceTo(f.Takeoff)+" move="+f.AttackPlan.Move);
                }
                async Task WalkTo(Vector3 destination)
                {
                    Need(ClearTownPath(body.Position,destination),"actual clear geometry escape route");
                    for(int n=0;n<90&&Flat(destination-body.Position).Length()>.085f&&f.Windup>0;n++)
                    {
                        var d=Flat(destination-body.Position);
                        await Tick(d.Normalized()*Mathf.Min(6.4f,d.Length()/dt));
                    }
                    Need(Flat(destination-body.Position).Length()<.12f&&f.Windup>0&&body.IsOnFloor(),
                        "real CharacterBody displacement completes inside authored tell: "+body.Position+" target="+destination);
                }
                async Task Resolve(Vector3 mark,Vector3 axis)
                {
                    int n=0;
                    while(f.Windup>0&&n++<180)
                    {
                        Need(f.Mark==mark&&f.StrikeAxis==axis,"actual fixed attack footprint never retargets");await Tick();
                    }
                    Need(n<180&&f.Windup<=0&&f.Warning==null,"actual authored impact retires");
                }
                await AwaitMidrange(0);
                var first=GuardianAttack.For(GuardianMove.FlashCut);
                Need(f.AttackPlan==first,"actual first authored Shunpo cut");
                var axis=f.StrikeAxis;var mark=f.Mark;
                float before=life;var start=body.Position;
                if(blocked)
                {
                    GuardCancel();guard=true; // held early, not a successful timing parry
                }
                else
                {
                    await WalkTo(start+axis.Cross(Vector3.Up)*2.4f);
                    Need(!GuardianThreat(f,body.Position)&&Mathf.Abs((body.Position-mark).Dot(axis))<=first.Depth&&
                        ClearTownPath(f.Takeoff,body.Position)&&dodge<=0&&time>=evadeUntil&&
                        (!guard),"actual purely lateral grounded line escape");
                }
                await Resolve(mark,axis);
                float impact=time;
                if(blocked)
                    Need(life<before&&f.OpenUntil<=time,"held guard chip, no geometric proof");
                else
                    Need(life==before&&Mathf.Abs(f.OpenUntil-time-first.Recovery)<.02f&&
                        Mathf.Abs(f.Delay-first.Recovery-.6f)<.02f,"actual first miss original opening");
                guard=false;
                await AwaitMidrange(1);
                var wanted=!old&&late&&!blocked?GuardianMove.CrossCut:GuardianMove.FlashCut;
                var next=f.AttackPlan;
                Need(next==GuardianAttack.For(wanted)&&time-impact>=first.Recovery+(blocked?0:.6f)-dt-.01f,
                    "actual exact authored second response and full prior recovery: "+next.Move+" expected="+wanted);
                if(wanted==GuardianMove.CrossCut)
                {
                    Need(f.Warning!.Mesh is PlaneMesh cross&&cross.Size==Vector2.One*12&&
                        ((ShaderMaterial)f.Warning.MaterialOverride).GetShaderParameter("shape").AsInt32()==(int)GuardianShape.Cross&&
                        GuardianTacticsHint(f)!.Contains("Step diagonally")&&
                        GuardianThreat(f,f.Mark+f.StrikeAxis.Cross(Vector3.Up)*2.4f)&&
                        !GuardianThreat(f,f.Mark+(f.StrikeAxis.Cross(Vector3.Up)+f.StrikeAxis)*2.4f),
                        "actual painted CrossCut with truthful native one-axis/diagonal geometry");
                }
                GD.Print($"WARDEN CROSS {stage} next={next.Move} tell={next.Tell:R} rawDamage={next.Damage} priorRest={time-impact:R}");
                if(blocked||!late)
                {
                    // Exact negative-control decision is the measured
                    // outcome; no extra attack is needed to manufacture it.
                    continue;
                }
                mark=f.Mark;axis=f.StrikeAxis;before=life;float incoming=FieldAtPlayer().Incoming;
                var side=axis.Cross(Vector3.Up)*2.4f;
                var destination=body.Position+side+(diagonal?axis*2.4f:Vector3.Zero);
                await WalkTo(destination);
                bool caught=wanted==GuardianMove.CrossCut&&!diagonal;
                Need(GuardianThreat(f,body.Position)==caught,"same one-axis movement punished only by adaptive cross; diagonal safe");
                await Resolve(mark,axis);
                Need(caught?Mathf.Abs(before-life-next.Damage*incoming)<.05f&&f.OpenUntil<=time:
                    life==before&&Mathf.Abs(f.OpenUntil-time-next.Recovery)<.02f,
                    "actual cross response damage versus earned ordinary punish");
                GD.Print($"WARDEN CROSS resolve {stage} damage={before-life:R} opening={Mathf.Max(0,f.OpenUntil-time):R} diagonal={diagonal}");
                // Do not overwrite the third authored aerial priority. One
                // genuine midrange response is enough, and no free delay.
                await AwaitMidrange(2);
                Need(f.AttackPlan.Move==GuardianMove.Skyfall,"real third priority stays Skyfall, saw "+f.AttackPlan.Move);
                GD.Print("WARDEN CROSS original third Skyfall preserved");
            }
            GD.Print($"WARDEN CROSS {(old?"BASELINE":"CANDIDATE")} COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

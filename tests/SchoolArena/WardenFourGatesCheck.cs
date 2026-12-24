using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
namespace Adventure;

public partial class WardenFourGatesCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/warden-four-gates-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Warden four-gates profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckWardenFourGates();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckWardenFourGates()
    {
        const float dt=1f/60f;
        bool enabled=OS.GetCmdlineUserArgs().Contains("--warden-four-gates");
        string stage="setup";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Shared baseline fixture: optional fields absent on pristine v123.
        // Only read actual candidate fields; never set the sequence or Mind.
        object? Get(Foe f,string name)=>f.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(f);
        string Phase(Foe f)=>Get(f,"FourGates")?.ToString()??"None";
        bool Used(Foe f)=>Get(f,"FourGatesUsed") is true;
        Node3D? Glyph(Foe f)=>Get(f,"FourGatesMark") as Node3D;
        void State(Foe f,string expected)
        {
            Need(Phase(f)==(enabled?expected:"None"),"actual phase "+Phase(f)+" expected "+expected);
            if(enabled&&expected!="None")
                Need(Glyph(f) is {} ring&&ring.GetParent()==f.A.Root&&ring.GetChildren().OfType<MeshInstance3D>().Count()==4&&
                    ring.FindChildren("*","CollisionObject3D",true,false).Count==0,
                    "actual four ordered presentation glyphs, no collision/target");
            else Need(Glyph(f)==null,"no active phase glyph outside owner");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string[] cases=["mid escape","mid stand","close parry","accepted opening hit","one-axis cross","early fight","live cover","actual flight"];
            for(int sample=0;sample<cases.Length;sample++)
            {
                stage=cases[sample];
                bool late=sample!=5;
                string file=ProjectSettings.GlobalizePath("user://warden-four-"+sample+".json");
                File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Realm":1,"Cleared":1,"Examined":[true,true,false],"Progress":[4,4,0]}""");
                j=Journey.Load(file);Need(j.Realm==1&&j.Route==2&&j.BossReady&&j.BossName=="Warden Shino","actual Warden journey");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var f=Guardian??throw new InvalidOperationException("Warden missing");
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
                int coins=j.Coins,xp=j.Xp,cleared=j.Cleared;
                async Task Tick(Vector3 move=default)
                {
                    await Frames();time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    dodge-=dt;dash-=dt;ward-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    var v=move.LimitLength(guard?3:6.4f);v.Y=FlightSpeed(dt);
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    Contact();if(f.Hp>0)TickFoe(f,dt);
                }
                void NoPrize()=>Need(j.Coins==coins&&j.Xp==xp&&j.Cleared==cleared,"no farming, no premature guardian credit");
                if(late)
                {
                    // Original fixture controlled one HP above 55%; actual
                    // accepted attack and both real Lattice beats/stagger.
                    f.Hp=SignatureProgress.Gate(f.Max)+1;
                    Attack(1);
                    Need(f.Hp==SignatureProgress.Gate(f.Max)&&f.SignatureLocked&&f.SignatureBeat==0&&f.Sigil!=null,
                        "actual accepted damage starts Prison Lattice");
                    Place(origin+dir*12.5f);int n=0;bool beat2=false,stagger=false;float latticeHp=life;
                    while(f.SignatureUntil!=0&&n++<500)
                    {
                        Need(f.Hp==SignatureProgress.Gate(f.Max)&&life==latticeHp,"actual safe Lattice");
                        if(f.SignatureLocked)
                        {
                            Need(!SignatureThreat(body.Position,f.A.Pos,f.SignatureBeat),"outside native Lattice danger");
                            beat2|=f.SignatureBeat==1;
                        }
                        stagger|=f.SignatureUntil<0;await Tick();
                    }
                    Need(n<500&&beat2&&stagger&&f.SignatureUntil==0&&f.Sigil==null,"both original Lattice beats and recovery");
                }
                Place(f.A.Pos+dir*4.7f);await Frames(2);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"actual grounded midrange");
                async Task AwaitRange(int prior,float distance)
                {
                    for(int n=0;n<360&&f.Windup<=0;n++)
                    {
                        var d=Flat(body.Position-f.A.Pos);
                        var v=d.Length()>.01f?d.Normalized()*Mathf.Clamp((distance-d.Length())*7,-6.4f,6.4f):dir*6.4f;
                        await Tick(v);
                    }
                    Need(f.Windup>0&&f.Mind.Turns==prior+1&&f.Warning!=null&&body.IsOnFloor()&&GuardianThreat(f,body.Position),
                        "actual next grounded attack at target "+distance+" gap="+body.Position.DistanceTo(f.Takeoff)+" move="+f.AttackPlan.Move);
                    Need(Mathf.Abs(Flat(body.Position-f.Takeoff).Length()-distance)<1.0f,"actual requested approach band");
                }
                async Task WalkTo(Vector3 destination)
                {
                    Need(ClearTownPath(body.Position,destination),"actual clear escape route");
                    for(int n=0;n<100&&Flat(destination-body.Position).Length()>.085f&&f.Windup>0;n++)
                    {
                        var d=Flat(destination-body.Position);
                        await Tick(d.Normalized()*Mathf.Min(6.4f,d.Length()/dt));
                    }
                    Need(Flat(destination-body.Position).Length()<.12f&&f.Windup>0&&body.IsOnFloor(),
                        "actual CharacterBody physical escape inside authored tell: "+body.Position+" target="+destination);
                }
                void Shape(GuardianMove expected,int phase)
                {
                    var attack=GuardianAttack.For(expected);Need(f.AttackPlan==attack,"exact authored attack "+f.AttackPlan.Move+" expected "+expected);
                    Need(f.Warning is {MaterialOverride:ShaderMaterial paint}&&f.Warning.Mesh is PlaneMesh&&
                        paint.GetShaderParameter("shape").AsInt32()==(int)attack.Shape&&
                        Mathf.Abs(paint.GetShaderParameter("width").AsSingle()-attack.Width)<.001f&&
                        Mathf.Abs(paint.GetShaderParameter("depth").AsSingle()-attack.Depth)<.001f,
                        "real warning matches native authority");
                    if(enabled&&phase>0)
                        Need(GuardianTacticsHint(f)!.Contains("Four gates "+phase+"/4")&&
                            GuardianTacticsHint(f)!.Contains(attack.Name),"actual current beat and useful native tell");
                    else Need(!GuardianTacticsHint(f)!.Contains("Four gates"),"no false phase on old/other paths");
                }
                async Task Resolve(GuardianAttack attack,float begun,Vector3 mark,Vector3 axis)
                {
                    int n=0;
                    while(f.Windup>0&&n++<180)
                    {Need(f.Mark==mark&&f.StrikeAxis==axis,"actual fixed committed footprint");await Tick();}
                    Need(n<180&&f.Windup<=0&&f.Warning==null&&
                        Mathf.Abs((time-begun)-attack.Tell)<=dt+.012f,"actual exact original warning clock "+(time-begun));
                }
                void Opening(GuardianAttack attack,float before)
                {
                    Need(life==before&&Mathf.Abs(f.OpenUntil-time-attack.Recovery)<.02f&&
                        Mathf.Abs(f.Delay-attack.Recovery-.6f)<.02f,
                        "actual zero loss/full existing +20% opening and .6s delay");
                    NoPrize();
                }
                await AwaitRange(0,4.7f);State(f,late?"Lane":"None");
                Shape(GuardianMove.FlashCut,late?1:0);
                var first=f.AttackPlan;var mark=f.Mark;var axis=f.StrikeAxis;
                float start=time,hp=life;
                await WalkTo(body.Position+axis.Cross(Vector3.Up)*2.4f);
                Need(!GuardianThreat(f,body.Position)&&Mathf.Abs((body.Position-mark).Dot(axis))<=first.Depth&&
                    ClearTownPath(f.Takeoff,body.Position)&&dodge<=0&&time>=evadeUntil&&!guard,
                    "real unprotected lateral exit");
                await Resolve(first,start,mark,axis);Opening(first,hp);
                State(f,late?"AfterLane":"None");
                float impact=time;
                if(sample==3)
                {
                    int before=f.Hp;float previous=f.OpenUntil;
                    Attack(1);
                    Need(f.Hp<before&&f.Hp>0&&f.OpenUntil==previous,"accepted real art uses original opening");
                    State(f,"None");Need(!enabled||Used(f),"one phase spent, not banked");NoPrize();
                    GD.Print($"FOUR GATES accepted attack interrupts bossHP {before}->{f.Hp} opening={previous-time:R}");
                    continue;
                }
                if(sample==6)
                {
                    // Real static LOS obstruction AFTER original opening.
                    var delta=Flat(body.Position-f.A.Pos);
                    var barrier=new StaticBody3D{Position=(body.Position+f.A.Pos)*.5f+Vector3.Up*1.5f,
                        Rotation=Vector3.Up*Facing(delta),CollisionLayer=1};
                    barrier.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2.9f,3,.16f)}});
                    worldActors.AddChild(barrier);await Frames(3);
                    Need(!ClearTownPath(f.A.Pos,body.Position),"actual live cover obstructs route");
                    await Tick();State(f,"None");NoPrize();barrier.QueueFree();await Frames(3);
                    Need(!enabled||Used(f),"cover abort cannot bank the sequence");
                    GD.Print("FOUR GATES actual cover interrupts, no reward");
                    continue;
                }
                if(sample==7)
                {
                    // Real flight admission, not a fabricated air/phase flag.
                    ToggleFlight();Need(Flying,"actual F traversal launch admitted");
                    await Tick();State(f,"None");Need(!enabled||Used(f),"flight cannot bank optional phase");NoPrize();
                    EndFlight();GD.Print("FOUR GATES actual flight interrupts, no reward");continue;
                }
                await AwaitRange(1,4.7f);
                var secondExpected=late?GuardianMove.CrossCut:GuardianMove.FlashCut;
                Shape(secondExpected,late?2:0);State(f,late?"Cross":"None");
                Need(time-impact>=first.Recovery+.6f-dt-.01f,"first full prior rest");
                var second=f.AttackPlan;mark=f.Mark;axis=f.StrikeAxis;start=time;hp=life;
                float incoming=FieldAtPlayer().Incoming;
                bool oneAxis=sample==4;
                await WalkTo(body.Position+axis.Cross(Vector3.Up)*2.4f+
                    (late&&!oneAxis?axis*2.4f:Vector3.Zero));
                Need(GuardianThreat(f,body.Position)==oneAxis,"actual cross geometry distinguishes diagonal vs only side");
                await Resolve(second,start,mark,axis);
                if(oneAxis)
                {
                    Need(Mathf.Abs(hp-life-second.Damage*incoming)<.05f&&f.OpenUntil<=time,"real inside cross takes exact authored damage");
                    State(f,"None");NoPrize();await AwaitRange(2,4.7f);
                    Shape(GuardianMove.Skyfall,0);GD.Print($"FOUR GATES one-axis inside damage={hp-life:R}, third priority preserved");
                    continue;
                }
                Opening(second,hp);State(f,late?"AfterCross":"None");impact=time;
                await AwaitRange(2,4.7f);Shape(GuardianMove.Skyfall,late?3:0);State(f,late?"Fall":"None");
                Need(time-impact>=second.Recovery+.6f-dt-.01f,"second full prior rest, old third aerial priority");
                var third=f.AttackPlan;mark=f.Mark;axis=f.StrikeAxis;start=time;hp=life;
                await WalkTo(mark+axis.Cross(Vector3.Up)*3.7f);
                Need(!GuardianThreat(f,body.Position)&&ClearTownPath(f.Takeoff,body.Position),"actual grounded Skyfall disc exit");
                await Resolve(third,start,mark,axis);Opening(third,hp);
                State(f,late?"AfterFall":"None");impact=time;
                if(!late)
                {Need(!enabled||!Used(f),"no pre-Lattice phase ever");GD.Print("FOUR GATES early baseline priority exact");continue;}
                bool close=sample==2;
                await AwaitRange(3,close?2.6f:4.7f);
                var finalExpected=close?GuardianMove.DrawCut:enabled?GuardianMove.Binding:GuardianMove.FlashCut;
                Shape(finalExpected,4);State(f,"Final");
                Need(time-impact>=third.Recovery+.6f-dt-.01f,"third full prior rest");
                var final=f.AttackPlan;mark=f.Mark;axis=f.StrikeAxis;start=time;hp=life;incoming=FieldAtPlayer().Incoming;
                if(close)
                {
                    while(f.Windup>.065f)await Tick();
                    float prior=perfectUntil;GuardCancel();guard=true;
                    await Resolve(final,start,mark,axis);
                    Need(life==hp&&counterTarget==f&&precision=="Perfect parry"&&perfectUntil>prior&&
                        Mathf.Abs(f.ParriedUntil-f.OpenUntil)<.02f,"actual real same-source late parry and original stagger lease");
                    guard=false;Opening(final,hp);State(f,"Opened");
                }
                else if(sample==1)
                {
                    await Resolve(final,start,mark,axis);
                    Need(Mathf.Abs(hp-life-final.Damage*incoming)<.05f&&f.OpenUntil<=time,"standing takes exact standard raw authored final attack");
                    State(f,"None");NoPrize();GD.Print($"FOUR GATES final stand move={final.Move} damage={hp-life:R}");
                    continue;
                }
                else
                {
                    await WalkTo(body.Position+axis.Cross(Vector3.Up)*(enabled?3.6f:2.4f));
                    Need(!GuardianThreat(f,body.Position),"actual final seal/lane geometry escape");
                    await Resolve(final,start,mark,axis);Opening(final,hp);State(f,"Opened");
                }
                // The successful phrase retains exact normal attack-open lease.
                // Only the remaining already authored .6s delay stays stationary.
                var stopped=f.A.Pos;float finished=time,deadline=f.OpenUntil;
                int openFrames=0,tailFrames=0;float motion=0;
                while(f.Windup<=0&&time-finished<final.Recovery+.7f)
                {
                    var priorPos=f.A.Pos;await Tick();
                    if(f.Windup>0)break;
                    motion+=f.A.Pos.DistanceTo(priorPos);
                    if(time<deadline)openFrames++;else tailFrames++;
                    if(enabled)Need(f.A.Pos.DistanceTo(stopped)<.003f,"final normal opening/tail genuinely stationary");
                    Need(Mathf.Abs(f.OpenUntil-deadline)<.02f,"no artificial extension of +20% lease");
                }
                Need(f.Windup>0&&time-finished>=final.Recovery+.6f-dt-.015f&&
                    time-finished<=final.Recovery+.6f+dt+.015f,"exact original total next delay");
                State(f,"None");NoPrize();
                GD.Print($"FOUR GATES {stage} final={final.Move} raw={final.Damage} open={deadline-finished:R} next={time-finished:R} stationaryMotion={motion:R} openFrames={openFrames} tailFrames={tailFrames}, no reward");
            }
            GD.Print($"WARDEN FOUR GATES {(enabled?"CANDIDATE":"BASELINE")} COMPLETE {cases.Length} actual native scenarios");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

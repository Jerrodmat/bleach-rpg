using Godot;
using System.IO;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
namespace Adventure;

public partial class MagistrateWritRouteCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/magistrate-writ-route-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Magistrate writ route test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckMagistrateWritRoute();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckMagistrateWritRoute()
    {
        const float dt=1f/60f;const int tier=22;
        bool enabled=OS.GetCmdlineUserArgs().Contains("--magistrate-writ-route");
        string stage="setup";
        static void Need(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        object? Read(Foe f,string name)=>f.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(f);
        string Phase(Foe f)=>Read(f,"WritRoute")?.ToString()??"None";
        bool Used(Foe f)=>Read(f,"WritRouteUsed") is true;
        Node3D? Memory(Foe f)=>Read(f,"WritMemory") as Node3D;
        void State(Foe f,string expected)
        {
            Need(Phase(f)==(enabled?expected:"None"),"actual stage "+Phase(f)+" expected "+expected);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string[] cases=["three actual paid origins","standing damage","invalid resource/no cast","same origin cancel",
                "discontinuous placement","real grounded finisher","actual flight"];
            for(int sample=0;sample<cases.Length;sample++)
            {
                stage=cases[sample];
                var receipts=new int[Contracts.Count];for(int t=8;t<tier;t+=2)receipts[(t-8)/2]=3;
                receipts[(tier-8)/2]=2; // isolated already-earned final solitary encounter
                string path=ProjectSettings.GlobalizePath("user://magistrate-route-"+sample+".json");
                File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=tier,Training=3,OriginStep=3,Realm=1,Cleared=3,ContractReceipts=receipts}));
                j=Journey.Load(path);Need(j.CanPlayContract(tier)&&j.ContractStep(tier)==2,"legal actual isolated last checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);LoadContractWave(tier,2,true);await Frames(4);EquipStyle(sample==5?1:0); // Real fast one-handed string fits the authored 1.1 s seal window.
                var pack=foes.Where(f=>f.ContractKind>=0&&f.Hp>0).ToArray();
                Need(pack.Length==1&&pack[0].ContractKind==6&&pack[0].Hp==pack[0].Max&&
                    pack[0].ContractStats==Contracts.Enemy(tier,6),"actual solitary original Seal Magistrate");
                var f=pack[0];foreach(var other in foes.Where(v=>v!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=f.A.Pos;
                bool close=sample==5;
                Vector3 dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(d=>
                    ClearTownPath(origin,origin+d*9)&&ClearTownPath(origin+d*4.5f,origin+d*4.5f+d.Cross(Vector3.Up)*4.1f)&&
                    ClearTownPath(origin,origin+d*4.5f+d.Cross(Vector3.Up)*4.1f));
                Need(dir!=Vector3.Zero,"actual open contract floor/LOS routes");
                Vector3 first=origin+dir*(close?2.3f:4.5f),second=first+dir.Cross(Vector3.Up)*4.1f;
                body.Position=first;body.Velocity=Vector3.Zero;world.Stream(first,Vector3.Zero);body.ResetPhysicsInterpolation();
                time=10+sample*60;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=f;yaw=Facing(f.A.Pos-body.Position);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(body.Position,f.A.Pos),"actual initial ground");
                first=body.Position;second=first+dir.Cross(Vector3.Up)*4.1f;
                int coins=j.Coins,xp=j.Xp,receipt=j.ContractStep(tier),tokens=j.ContractTokens(1);
                void NoPrize()=>Need(j.Coins==coins&&j.Xp==xp&&j.ContractStep(tier)==receipt&&j.ContractTokens(1)==tokens,
                    "no new reward, checkpoint or farm credit");
                async Task Tick(Vector3 input=default)
                {
                    await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var desired=input.LimitLength(guard?3f:6.4f);
                    var v=Flat(body.Velocity).MoveToward(desired,dt*(input==Vector3.Zero?65:50));
                    if(guard||recovery>0)v=v.LimitLength(guard?3f:6.4f);
                    v=Approach(v,dt);v.Y=FlightSpeed(dt);
                    var before=body.Position;
                    if(!Participating)v=MoveAdventure(v,input.Normalized(),dt);
                    MoveExchange(dt,ref v);body.Velocity=v;body.MoveAndSlide();ResolveExchange();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();FollowUp();if(f.Hp>0&&exchange?.Enemy!=f)TickFoe(f,dt);
                }
                async Task Until(Func<bool> done,int max,string reason)
                {
                    for(int n=0;n<max&&!done();n++)await Tick();
                    Need(done(),reason+" pos="+body.Position+" enemy="+f.A.Pos+" stage="+Phase(f)+" warning="+f.Windup);
                }
                async Task Walk(Vector3 target,bool duringTell)
                {
                    Need(ClearTownPath(body.Position,target),"actual clear physical path");
                    for(int n=0;n<120&&Flat(target-body.Position).Length()>.07f&&(!duringTell||f.Windup>0);n++)
                    {
                        var d=Flat(target-body.Position);
                        // Brake on the return before the same-origin control spends its second art.
                        float approach=duringTell?d.Length()/dt:d.Length()*10f;
                        await Tick(d.Normalized()*Mathf.Min(6.4f,approach));
                    }
                    Need(Flat(target-body.Position).Length()<.12f&&body.IsOnFloor()&&(!duringTell||f.Windup>0),
                        "actual continuous movement to target before impact if necessary");
                }
                Vector3 Paid()
                {
                    var cast=body.Position;int before=f.Hp;float sp=energy;
                    Need(cooldown[0]<=0&&recovery<=0&&sp>=10,"actual ready paid core art");
                    Attack(1);
                    Need(f.Hp<before&&f.Hp>0&&Mathf.Abs(sp-energy-10)<.005f&&cooldown[0]>1.99f,
                        "actual accepted paid core cast, no fabricated origin");
                    Need(f.LastCaster.DistanceTo(cast)<.002f&&Mathf.Abs(f.LastCastAt-time)<.002f,"original exact last cast record");
                    GD.Print($"MAGISTRATE paid origin={cast} hp={before}->{f.Hp} sp={sp:R}->{energy:R}");
                    return cast;
                }
                async Task Commit(Vector3 cast,int beat)
                {
                    await Until(()=>f.Windup>0,180,"actual original seal commitment");
                    Need(Mathf.Abs(f.Duration-f.ContractStats.Warning)<.002f&&f.Pattern==ContractAttack.For(6)&&
                        f.Warning!=null&&Flat(f.ContractCenter-cast).Length()<.025f&&ContractThreat(f,body.Position),
                        "actual original seal at accepted paid cast origin");
                    State(f,beat==1?"First":beat==2?"Second":"Third");
                    if(enabled)
                        Need(ContractThreatHint()!.Contains("Writ "+beat+"/3"),"actual readable route beat");
                }
                async Task Resolve(float begun,Vector3 mark)
                {
                    while(f.Windup>0)
                    {Need(f.ContractCenter==mark,"actual committed seal never retargets");await Tick();}
                    Need(Mathf.Abs(time-begun-f.ContractStats.Warning)<=dt+.012f&&f.Warning==null,
                        "actual original tell duration and impact retirement");
                }
                void Recovery(float before)
                {
                    Need(life==before&&!f.Exposed&&Mathf.Abs(f.Delay-f.Pattern.Recovery)<.02f,
                        "zero loss, original 1.5s recovery, no extra vulnerability");
                    NoPrize();
                }
                if(sample==2)
                {
                    float sp=energy;int bhp=f.Hp;
                    energy=0;Attack(1);
                    Need(f.Hp==bhp&&energy==0&&cooldown[0]==0&&f.LastCastAt==0,"actual unaffordable cast cannot mark");
                    State(f,"None");energy=sp;
                    // Let the normal no-cast seal commit without a fabricated paid event.
                    await Until(()=>f.Windup>0,120,"ordinary default seal");
                    Need(f.Warning!=null&&f.LastCastAt==0&&ContractThreat(f,body.Position)&&
                        !ContractThreatHint()!.Contains("Writ 1/3"),"original no-cast warning and no optional phase");
                    State(f,"None");NoPrize();GD.Print("MAGISTRATE actual unaffordable/default off path");continue;
                }

                var paid1=Paid();State(f,"PaidFirst");await Commit(paid1,1);
                float started=time,hp=life,incoming=FieldAtPlayer().Incoming;var locked=f.ContractCenter;
                if(sample==1)
                {
                    await Resolve(started,locked);
                    Need(Mathf.Abs(hp-life-f.ContractStats.Damage*incoming)<.05f&&!f.Exposed,"actual standing raw damage");
                    State(f,"None");Need(!enabled||Used(f),"spent phase cannot bank");NoPrize();
                    GD.Print($"MAGISTRATE standing damage={hp-life:R}");continue;
                }
                if(sample==4)
                {
                    // Deliberate discontinuous placement is only a negative
                    // control. Every successful route uses MoveAndSlide.
                    body.Position=second;body.ResetPhysicsInterpolation();await Tick();
                    State(f,"None");Need(!enabled||Used(f),"discontinuity cancels only optional route");
                    await Resolve(started,locked);Recovery(hp);GD.Print("MAGISTRATE discontinuity rejected, old miss remains safe");continue;
                }
                if(sample==5)
                {
                    // Three real authored LMB inputs, their contacts and
                    // recovery; no direct ContractHit/flow injection.
                    for(int hit=1;hit<=3;hit++)
                    {
                        await Until(()=>recovery<=0&&pending==null,60,"actual basic ready");
                        int before=f.Hp;Attack(0);
                        Need(flow.Step==hit&&pending?.Target==f,"actual chain step "+hit);
                        await Until(()=>f.Hp<before,60,"actual accepted basic contact "+hit);
                        if(hit<3)Need(f.Windup>0,"first two normal lights do not dispel");
                    }
                    Need(f.Windup<=0&&f.Warning==null&&f.Exposed&&
                        Mathf.Abs(f.ExposedUntil-time-1.5f)<.03f&&life==hp,"real finisher uses existing 1.5s dispel authority");
                    State(f,"None");NoPrize();GD.Print("MAGISTRATE real 3-hit dispel, unchanged exposure");continue;
                }
                if(sample==6)
                {
                    await Until(()=>recovery<=0,12,"paid art recovered before flight");
                    Need(f.Windup>0,"flight during active seal");
                    ToggleFlight();Need(Flying,"actual flight admission");await Tick();
                    State(f,"None");Need(!enabled||Used(f),"flight cancels only optional route");EndFlight();NoPrize();
                    GD.Print("MAGISTRATE actual flight cancels");continue;
                }
                await Walk(second,true);
                Need(!ContractThreat(f,body.Position),"actual first seal exit");
                await Resolve(started,locked);Recovery(hp);State(f,"AfterFirst");
                if(enabled)
                    Need(Memory(f) is {} memory&&memory.Visible&&memory.TopLevel&&
                        memory.GlobalPosition.DistanceTo(locked+Vector3.Up*.08f)<.01f&&
                        !memory.FindChildren("*","CollisionObject3D",true,false).Any(),"actual spent imprint anchored, no collision");

                if(sample==3)
                {
                    await Walk(first,false);
                    await Until(()=>cooldown[0]<=0&&recovery<=0,90,"actual second art ready while old recovery");
                    Need(f.Windup<=0,"second cast before next commitment");
                    var same=Paid();Need(Flat(same-paid1).Length()<.15f,"same origin control");
                    State(f,"None");Need(!enabled||Used(f),"wrong origin not banked");
                    await Until(()=>f.Windup>0,180,"old next seal");
                    Need(Flat(f.ContractCenter-same).Length()<.025f,"old latest-cast origin remains");
                    State(f,"None");NoPrize();GD.Print("MAGISTRATE same paid origin cancels only optional lesson");continue;
                }

                await Until(()=>cooldown[0]<=0&&recovery<=0,90,"actual second paid art ready");
                Need(f.Windup<=0&&Flat(body.Position-paid1).Length()>=3.65f,"second cast genuinely changed physical origin");
                var paid2=Paid();State(f,"PaidSecond");await Commit(paid2,2);
                started=time;hp=life;locked=f.ContractCenter;
                await Walk(first,true);
                Need(!ContractThreat(f,body.Position)&&Flat(body.Position-paid1).Length()<.65f,"return to first spent imprint clear of second seal");
                await Resolve(started,locked);Recovery(hp);State(f,"AfterSecond");
                await Until(()=>cooldown[0]<=0&&recovery<=0,90,"actual third paid art ready");
                Need(f.Windup<=0,"third cast before real next commitment");
                var paid3=Paid();Need(Flat(paid3-paid1).Length()<.65f&&Flat(paid3-paid2).Length()>3.05f,"actual third paid origin at first");
                State(f,"PaidThird");await Commit(paid3,3);
                if(enabled)Need(Memory(f)==null,"no spent marker competing with live final seal");
                started=time;hp=life;locked=f.ContractCenter;
                await Walk(first+dir*4.1f,true);
                Need(!ContractThreat(f,body.Position),"actual third seal physical exit");
                await Resolve(started,locked);Recovery(hp);State(f,"Rest");
                var stopped=f.A.Pos;float finish=time,motion=0;
                while(f.Windup<=0&&time-finish<1.7f)
                {
                    var prior=f.A.Pos;await Tick();
                    if(f.Windup>0)break;
                    motion+=f.A.Pos.DistanceTo(prior);
                    if(enabled)Need(f.A.Pos.DistanceTo(stopped)<.003f&&!f.Exposed,"existing final recovery genuinely stationary, no bonus");
                }
                Need(f.Windup>0&&time-finish>=f.Pattern.Recovery-dt-.015f&&
                    time-finish<=f.Pattern.Recovery+dt+.02f,"exact original next warning clock");
                State(f,"None");NoPrize();
                GD.Print($"MAGISTRATE three paid origins native complete, last recovery={time-finish:R} stationaryMotion={motion:R} coins={j.Coins} xp={j.Xp}");
            }
            GD.Print($"MAGISTRATE WRIT ROUTE {(enabled?"CANDIDATE":"BASELINE")} COMPLETE {cases.Length} actual native cases");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

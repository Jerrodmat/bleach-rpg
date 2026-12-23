using Godot;
using System.IO;
namespace Adventure;

public partial class BurrowerCounterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/burrower-counter-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Burrower counter test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBurrowerCounter();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckBurrowerCounter()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            float standingLoss=0;int standingPunish=0;
            for(int sample=0;sample<5;sample++)
            {
                bool standing=sample==0, held=sample==1, walk=sample==2,jump=sample==3,parry=sample==4;
                bool escaped=walk||jump||parry;
                string action=standing?"stand":held?"early guard":walk?"ground exit":jump?"jump":"precise parry";
                bool expose=baseline||escaped;
                string file=ProjectSettings.GlobalizePath("user://burrower-"+sample+".json");
                // Explicitly staged disposable encounter only, not a claim
                // of earning this contract through the complete ladder.
                File.WriteAllText(file,
                    """
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                     "Realm":2,"Cleared":3,"SurveyRank":2,"Remembered":7}
                    """);
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(sample==0)SetupNetwork();
                await Frames(4);
                LoadContractWave(16,2,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==10);
                Need(f.ContractElite&&!f.ContractGuardian&&f.ContractStats.Name=="Glass Burrower"&&
                    f.ContractStats==Contracts.Enemy(16,10)&&!Online,"real authored solo final tier16 elite");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=f.Home;f.A.Pos=origin;f.Delay=0;
                Vector3[] dirs=[Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right];
                var aim=dirs.FirstOrDefault(d=>{
                    var mark=origin+d*4.5f;var side=d.Cross(Vector3.Up);
                    return ClearTownPath(origin,mark)&&ClearTownPath(mark,mark+side*5.3f)&&
                        ClearTownPath(mark,mark-side*3.1f)&&!InsideRaid(mark)&&!InsideRaid(mark+side*5.3f);
                });
                Need(aim!=Vector3.Zero,"real clear starting and ground escape lane");
                Vector3 across=aim.Cross(Vector3.Up);
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(origin+aim*4.5f);
                time=10+40*sample;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=f;
                async Task Floor()
                {
                    await Frames(1);
                    body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                    Need(body.IsOnFloor(),"real clear ground collider");
                }
                await Floor();
                Need(Engaged(f)&&!InsideRaid(body.Position)&&FieldAtPlayer().Incoming==1,
                    "actual contract engaged in neutral field");
                void Tick()
                {
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    for(int q=0;q<cooldown.Length;q++)cooldown[q]=Mathf.Max(0,cooldown[q]-dt);
                    TickFoe(f,dt);
                }
                Tick();
                Need(f.Warning!=null&&Mathf.Abs(f.Windup-1.25f)<.001f&&f.Pattern.Width==3.6f&&
                    f.Pattern.Recovery==2.2f&&ContractThreat(f,body.Position),
                    "existing exact breach radius, warning, recovery and current threat");
                var warning=f.Warning!;var paint=(ShaderMaterial)warning.MaterialOverride;
                var mark=f.ContractCenter;float heading=f.ContractHeading;
                Need(warning.Mesh is PlaneMesh mesh&&mesh.Size.DistanceTo(new Vector2(7.2f,7.2f))<.001f&&
                    ContractThreat(f,mark+across*3.59f)&&!ContractThreat(f,mark+across*3.61f)&&
                    ContractThreat(f,mark+Vector3.Up*.79f)&&!ContractThreat(f,mark+Vector3.Up*.81f),
                    "native painted disc and authoritative radius/height agree");
                if(!baseline)Need(paint.GetShaderParameter("burrow").AsBool()&&
                    ContractThreatHint()!.Contains("LEAVE / JUMP / PARRY"),"actual twin-ridge shader and response cue");
                if(held){guard=true;GuardCancel();Need(flow.GuardUntil>time,"real early guard window armed");}
                bool jumped=false,parryArmed=false;int ticks=0;float hp=life;
                while(f.Windup>0&&ticks++<100)
                {
                    Need(f.ContractCenter==mark&&f.ContractHeading==heading,"committed breach never retargets");
                    await Frames(1);
                    if(walk&&Flat(body.Position-mark).Length()<4.55f)
                    {
                        body.Velocity=across*6.4f+Vector3.Down*2;body.MoveAndSlide();
                    }
                    if(jump&&f.Windup<=.25f)
                    {
                        if(!jumped){Need(body.IsOnFloor(),"grounded before ordinary jump");Jump();jumped=true;
                            Need(body.Velocity.Y>6.9f,"actual ordinary jump velocity");}
                        body.Velocity=Vector3.Up*FlightSpeed(dt);body.MoveAndSlide();
                    }
                    if(parry&&!parryArmed&&f.Windup<=.055f)
                    {guard=true;GuardCancel();parryArmed=true;Need(flow.GuardUntil>time,"actual late guard window armed");}
                    if(f.Windup<=dt+.00001f)
                    {
                        if(walk)Need(body.IsOnFloor()&&Flat(body.Position-mark).Length()>3.6f&&!ContractThreat(f,body.Position),
                            "real ground movement clears original circle");
                        if(jump)Need(jumped&&body.Position.Y-mark.Y>.8f&&!ContractThreat(f,body.Position)&&dodge<=0,
                            "real vertical jump clears original hit height, no iframe");
                        if(standing||held||parry)Need(ContractThreat(f,body.Position),"real standing inside breach");
                        if(held)Need(flow.GuardUntil<time,"ordinary early hold is not perfect parry");
                    }
                    Tick();
                    if(f.Windup>0&&!baseline)
                        Need(paint.GetShaderParameter("progress").AsSingle()>0,
                            "moving convergence uses actual authoritative tell progress");
                }
                Need(ticks<100&&f.Warning==null&&f.A.Pos.DistanceTo(mark)<.06f,
                    "actual original impact relocates to committed breach, removes the one warning");
                float lost=hp-life;
                if(standing){standingLoss=lost;Need(Mathf.Abs(lost-f.ContractStats.Damage)<.06f,"actual unchanged standing damage");}
                if(held)Need(Mathf.Abs(lost-standingLoss*.3f)<.06f,"ordinary guard retains original 70% reduction");
                if(walk||jump||parry)Need(Mathf.Abs(lost)<.001f,"actual successful response avoids all damage");
                if(parry)Need(parryArmed&&precision=="Perfect parry"&&counterTarget==f&&perfectUntil>time,
                    "real same-source parry, not a manually granted precision flag");
                Need(f.Exposed==expose&&Mathf.Abs(f.Delay-2.2f)<.02f&&
                    ContractDamage(f,100,body.Position)==(expose?125:100),
                    $"actual {action} exposure {f.Exposed}, expected {expose}; original 2.2s opening");
                if(!baseline)
                {
                    var cue=ContractThreatHint();
                    Need(cue?.Contains(expose?"Exposed flank":"Recovering")==true,
                        $"actual {action} response cue: {cue}");
                }
                await Frames(2);
                Need(!IsInstanceValid(warning),"one committed convergence warning retired");
                // Isolate AI movement and real punish after resolved impact.
                // No source HP, damage, cooldown or vulnerability injected.
                float impact=f.LastImpact;guard=false;
                Place(mark-across*3.1f);await Floor();
                var post=f.A.Pos;
                for(int k=0;k<12;k++)Tick();
                Need(f.A.Pos.DistanceTo(post)<.025f&&f.Windup<=0&&f.Exposed==expose,
                    "both success and failure retain original immobile recovery");
                focus=f;int before=f.Hp;
                Attack(1);
                int dealt=before-f.Hp;
                Need(dealt>0&&f.Hp>0,"actual legal damaging punish");
                if(sample==0)standingPunish=dealt;
                else
                {
                    int expected=baseline||!expose?standingPunish:Mathf.RoundToInt(standingPunish*1.25f);
                    Need(Math.Abs(dealt-expected)<=1,$"actual punish damage {dealt} expected {expected}");
                }
                ticks=0;
                while(f.Windup<=0&&ticks++<190){await Frames(1);Tick();}
                Need(ticks<190&&f.Warning!=null&&f.Windup>0&&!f.Exposed&&
                    time-impact>=2.2f-dt-.007f&&time-impact<2.75f,
                    "next real tell resumes original recovery without stale vulnerability");
                if(!baseline)Need(((ShaderMaterial)f.Warning!.MaterialOverride).GetShaderParameter("burrow").AsBool(),
                    "fresh actual convergence on next cycle");
                GD.Print($"BURROW {(baseline?"BASELINE":"PASS")} action={action} loss={lost:F2} expose={expose} punish={dealt} next={time-impact:F3}s");
                await Frames(2);
            }
            GD.Print(baseline?"BURROWER COUNTER BASELINE COMPLETE 5":"BURROWER COUNTER COMPLETE 5");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

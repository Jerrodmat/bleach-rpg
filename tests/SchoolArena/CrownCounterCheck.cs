using Godot;
using System.IO;
namespace Adventure;

public partial class CrownCounterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/crown-counter-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Crown counter test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckCrownCounter();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckCrownCounter()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<4;sample++)
            {
                bool intentional=sample is 0 or 3,breakSpire=sample!=2;
                bool standWrong=sample==1,jump=sample==2;
                bool stationary=intentional&&!baseline;
                int tier=sample==3?100:30;
                string file=ProjectSettings.GlobalizePath("user://crown-"+sample+".json");
                File.WriteAllText(file,
                    """
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                     "Realm":2,"Cleared":3,"SurveyRank":2,"Remembered":7}
                    """);
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(sample==0)SetupNetwork();
                await Frames(4);
                // Isolate the real final authored wave; no claim of clearing the previous two.
                LoadContractWave(tier,2,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==11);
                Need(f.ContractTier==tier&&f.ContractGuardian&&f.ContractStats.Name=="The Salt Crown"&&!Online,
                    "actual authored solo final wave");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=f.Home;f.A.Pos=origin;f.Delay=0;
                if(tier==100)f.Hp=f.Max/2; // controlled actual champion late-phase timing
                Vector3[] dirs=[Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right];
                var aim=dirs.FirstOrDefault(a=>new[]{a,a.Cross(Vector3.Up),-a.Cross(Vector3.Up)}.All(v=>
                    ClearTownPath(origin,origin+v*3.1f)&&!InsideRaid(origin+v*3.1f))&&
                    ClearTownPath(origin,origin+a*9.6f)&&!InsideRaid(origin+a*9.6f));
                Need(aim!=Vector3.Zero,"actual open attack and recovery lane");
                var breaker=aim.Cross(Vector3.Up);
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(origin+aim*3.1f);
                time=10+40*sample;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=f;
                Need(Engaged(f),"real encounter engaged");
                void Tick(){time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    for(int q=0;q<cooldown.Length;q++)cooldown[q]=Mathf.Max(0,cooldown[q]-dt);
                    TickFoe(f,dt);}
                Tick();
                Need(f.Warning!=null&&f.Windup>1.39f&&f.Pattern.Width==8&&
                    f.Pattern.Recovery==1.85f&&ContractThreat(f,body.Position),"actual existing Crown tell");
                if(!baseline)Need(ContractThreatHint()!.Contains("BREAK SPIRE OR JUMP"),"both actual options advertised");
                var mark=f.ContractCenter;
                var originalHeading=f.ContractHeading;
                if(breakSpire)
                {
                    Place(origin+breaker*3.1f);
                    int before=f.Hp;
                    Attack(4);
                    Need(f.Hp<before&&f.Broken&&f.Windup>0&&f.ContractCenter==mark&&
                        Mathf.Abs(Mathf.AngleDifference(originalHeading,f.ContractHeading))>1.5f,
                        "actual heavy cast redirects existing wedge");
                    Need(!ContractThreat(f,body.Position)&&ContractThreat(f,origin-breaker*3.1f)&&
                        ((ShaderMaterial)f.Warning!.MaterialOverride).GetShaderParameter("gap").AsBool(),
                        "real safe geometry and shader agree");
                    if(!baseline)Need(ContractThreatHint()!.Contains("Stay low for an opening"),"actual safe gap cue");
                    if(standWrong)Place(origin-breaker*3.1f);
                }
                var heading=f.ContractHeading;
                float hp=life;int n=0;bool jumped=false;
                while(f.Windup>0&&n++<120)
                {
                    Need(f.ContractCenter==mark&&f.ContractHeading==heading,"no midtell retarget");
                    if(jump&&f.Windup<=.25f)
                    {
                        await Frames(1);
                        if(!jumped)
                        {
                            body.Velocity=Vector3.Down*2f;body.MoveAndSlide();
                            Need(body.IsOnFloor(),"real floor contact before jump");
                            Jump();Need(body.Velocity.Y>6.9f,"actual normal jump");
                            jumped=true;
                        }
                        body.Velocity=Vector3.Up*FlightSpeed(dt);body.MoveAndSlide();
                    }
                    if(jump&&f.Windup<=dt+.00001f)
                        Need(jumped&&body.Position.Y-mark.Y>.8f&&!ContractThreat(f,body.Position),
                            "real ordinary jump geometry outside committed wave, no iframes");
                    Tick();
                }
                Need(n<120&&f.Warning==null&&(standWrong?life<hp:life==hp),"actual wave damage vs counter/jump");
                float delay=tier==100?1.85f*.7f:1.85f;
                Need(Mathf.Abs(f.Delay-delay)<.02f&&!f.Exposed&&
                    ContractDamage(f,100,body.Position)==100,"original timer and damage multiplier");
                float actualLost=hp-life;
                float impact=time;
                var cue=ContractThreatHint();
                Need((cue?.Contains("Attack now")==true)==stationary,"only successful intentional solo counter has punish HUD");

                // A real AI movement probe in a safe open lane after the wave.
                // Normal jump/miss still permits pursuit; deliberate counter is
                // stationary, not invulnerability or bonus damage.
                Place(origin+aim*9.5f);
                var post=f.A.Pos;
                Need(Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"actual movement probe remains engaged");
                for(int k=0;k<18;k++)Tick();
                float move=Flat(f.A.Pos-post).Length();
                Need(stationary?move<.02f&&f.A.Tag.Text.Contains("FRACTURED"):move>.3f,
                    $"post-wave movement actual={move:F2}, stationary={stationary}");
                Need(f.Windup==0&&time<impact+delay&&!f.Exposed,"original recovery preserved throughout probe");

                Place(f.A.Pos+breaker*3.1f);focus=f;
                int beforePunish=f.Hp;
                Attack(1);
                Need(f.Hp<beforePunish&&f.Hp>0&&!f.Exposed,"actual punish at unchanged damage authority");
                int punish=beforePunish-f.Hp;
                n=0;
                while(f.Windup<=0&&n++<180)
                {
                    Place(f.A.Pos+breaker*3.1f);
                    Tick();
                }
                Need(n<180&&f.Windup>0&&f.Warning!=null&&!f.Broken&&time-impact>=delay-dt-.005f,
                    "actual next tell, no prolonged recovery or stale fracture");
                if(stationary)Need(time-impact<=delay+dt*2+.015f,"stationary opening did not add cadence");
                GD.Print($"CROWN {(baseline?"BASELINE":"PASS")} tier={tier} break={breakSpire} intentional={intentional} jump={jumped} "+
                    $"loss={actualLost:F2} movement={move:F2} punish={punish} recovery={delay:F3} next={time-impact:F3}");
                await Frames(2);
            }
            GD.Print(baseline?"CROWN COUNTER BASELINE COMPLETE 4":"CROWN COUNTER COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

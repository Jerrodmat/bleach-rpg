using Godot;
using System.IO;
namespace Adventure;

public partial class ChoirGroundAnswerCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/choir-ground-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Choir ground-answer profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckChoirGroundAnswer();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckChoirGroundAnswer()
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
            for(int sample=0;sample<2;sample++)
            {
                bool stay=sample==1;
                string file=ProjectSettings.GlobalizePath("user://choir-"+sample+".json");
                File.WriteAllText(file,
                    """
                    {"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,
                    "Realm":2,"Cleared":2,"Examined":[true,true,true],"Progress":[4,4,4]}
                    """);
                j=Journey.Load(file);
                Need(j.Realm==2&&j.Route==2&&j.BossReady&&j.BossName.Contains("Choir"),"real Choir ready");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(sample==0)SetupNetwork();
                await Frames(4);
                var f=Guardian??throw new InvalidOperationException("Choir missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                f.A.Pos=f.Home;f.Delay=0;
                var origin=f.A.Pos;
                Vector3[] dirs=[Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right];
                var dir=dirs.FirstOrDefault(a=>ClearTownPath(origin,origin+a*12.5f)&&
                    ClearTownPath(origin,origin+a*7+a.Cross(Vector3.Up)*4.2f));
                Need(dir!=Vector3.Zero,"actual open guardian approach");
                void Place(Vector3 point)
                {
                    body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                }
                Place(origin+dir*7);
                time=10+60*sample;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=f;
                void Tick()
                {
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    TickFoe(f,dt);
                }

                // Controlled gate HP like WardenLatticeCheck. The actual attack,
                // both Silent Chorus waves and normal stagger are real.
                f.Hp=SignatureProgress.Gate(f.Max)+1;
                Attack(1);
                Need(f.Hp==SignatureProgress.Gate(f.Max)&&f.SignatureLocked&&f.Sigil!=null,"actual Choir gate");
                Place(origin+dir*12.5f);
                float hp=life;int n=0;bool second=false,stagger=false;
                while(f.SignatureUntil!=0&&n++<600)
                {
                    if(f.SignatureLocked)
                    {
                        Need(!SignatureThreat(body.Position,f.A.Pos,f.SignatureBeat),"safe outside actual chorus");
                        second|=f.SignatureBeat==1;
                    }
                    stagger|=f.SignatureUntil<0;
                    Tick();
                }
                Need(n<600&&second&&stagger&&f.SignatureUntil==0&&f.Sigil==null&&life==hp,"actual full Silent Chorus");
                n=0;
                while(f.Windup<=0&&n++<240)
                {
                    Place(f.A.Pos+dir*7);
                    Tick();
                }
                Need(n<240&&f.AttackPlan.Move==GuardianMove.Pounce&&f.Mind.Turns==1&&
                    f.Warning!=null&&GuardianThreat(f,body.Position),"actual first leap after chorus");
                var first=f.AttackPlan;
                var mark=f.Mark;var axis=f.StrikeAxis;
                Place(mark+axis.Cross(Vector3.Up)*4.2f);
                Need(!GuardianThreat(f,body.Position)&&ClearTownPath(f.A.Pos,body.Position),"clean geometry escape post-leap");
                hp=life;n=0;
                while(f.Windup>0&&n++<180)
                {
                    Need(f.Mark==mark&&f.StrikeAxis==axis,"leap cannot retarget");
                    Tick();
                }
                Need(n<180&&life==hp&&f.Warning==null&&
                    Mathf.Abs(f.OpenUntil-time-first.Recovery)<.02f,"actual leap miss grants complete existing opening");
                float impact=time;
                // Stay close after the earned opening; if the normal choir
                // notes interleave, step across the boss between them. No
                // NextArt/Notes/Delay/attack plan is injected or suppressed.
                n=0;
                while(f.Windup<=0&&n++<600)
                {
                    var options=dirs.Select(d=>f.A.Pos+d*2.4f).Where(p=>ClearTownPath(f.A.Pos,p));
                    if(f.Echo!=null)options=options.Where(p=>Flat(p-f.Echo.Position).Length()>f.EchoRadius+.18f);
                    var near=options.FirstOrDefault();
                    Need(near!=Vector3.Zero,"actual near safe sample in the note sequence");
                    Place(near);
                    Tick();
                }
                var expected=baseline?GuardianMove.Bite:GuardianMove.Tremor;
                var attack=f.AttackPlan;
                Need(n<600&&f.Mind.Turns==2&&attack==GuardianAttack.For(expected)&&
                    f.Warning!=null&&time-impact>=first.Recovery+.6f-dt-.005f,
                    "one actual next close tell after ordinary recovery: "+attack.Move);
                Need(GuardianThreat(f,body.Position),"native new tell initially threatens close player");
                if(!baseline)
                {
                    Need(f.Mark==f.Takeoff&&f.Warning.Mesh is PlaneMesh square&&square.Size==new Vector2(10,10)&&
                        ((ShaderMaterial)f.Warning.MaterialOverride).GetShaderParameter("width").AsSingle()==5f&&
                        GuardianTacticsHint(f)!.Contains("Ground answer")&&GuardianTacticsHint(f)!.Contains("Jump the shock"),
                        "committed body-centered paint and truthful jump cue");
                    Need(GuardianThreat(f,f.Mark+Vector3.Right*4.99f)&&!GuardianThreat(f,f.Mark+Vector3.Right*5.01f)&&
                        GuardianThreat(f,f.Mark+Vector3.Up*.69f)&&!GuardianThreat(f,f.Mark+Vector3.Up*.71f),
                        "actual danger agrees with painted outer boundary and jump height");
                }
                mark=f.Mark;axis=f.StrikeAxis;n=0;hp=life;
                if(!stay&&baseline)
                {
                    Place(mark+axis.Cross(Vector3.Up)*5.1f);
                    Need(!GuardianThreat(f,body.Position),"baseline ordinary dodge geometry");
                }
                bool jumped=false;
                // A real normal Space jump, gravity and CharacterBody3D sweep
                // during the last .23s. No invulnerability or guard.
                while(f.Windup>0&&n++<180)
                {
                    Need(mark==f.Mark&&axis==f.StrikeAxis,"answer cannot retarget");
                    if(!baseline&&!stay&&f.Windup<=.23f)
                    {
                        await Frames(1);
                        if(!jumped)
                        {
                            body.Velocity=Vector3.Down*2f;body.MoveAndSlide();
                            Need(body.IsOnFloor(),"actual ground before normal jump");
                            Jump();Need(body.Velocity.Y>6.9f,"actual Space jump impulse");
                            jumped=true;
                        }
                        body.Velocity=Vector3.Up*FlightSpeed(dt);
                        body.MoveAndSlide();
                    }
                    if(f.Windup<=dt+.00001f&&!baseline&&!stay)
                        Need(jumped&&body.Position.Y-mark.Y>.7f&&!GuardianThreat(f,body.Position),
                            "actual jumping body outside final threat, no i-frames");
                    Tick();
                }
                Need(n<180&&f.Warning==null&&Mathf.Abs(n*dt-attack.Tell)<=dt+.002f,"unchanged authored tell");
                Need(stay?life<hp&&f.OpenUntil<=time:
                    life==hp&&Mathf.Abs(f.OpenUntil-time-attack.Recovery)<.02f,
                    "standing damage versus safe earned opening");
                GD.Print($"CHOIR {(baseline?"BASELINE":"PASS")} stand={stay} first={first.Move} next={attack.Move} jump={jumped} "+
                    $"damage={hp-life:F2} tell={attack.Tell:F2} recovery={attack.Recovery:F2} notes={f.Notes}");
                if(!stay)
                {
                    Place(f.A.Pos+dir*2.4f);
                    int before=f.Hp;float deadline=f.OpenUntil;
                    Attack(1);
                    Need(f.Hp<before&&f.OpenUntil==deadline&&f.Echo==null,"real damaging punish during opening");
                }
                await Frames(2);
            }
            GD.Print(baseline?"CHOIR BASELINE COMPLETE 2":"CHOIR GROUND ANSWER COMPLETE 2");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

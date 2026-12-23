using Godot;
using System.IO;
namespace Adventure;

public partial class WardenLatticeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/warden-lattice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Warden lattice profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckWardenLattice(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWardenLattice()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int count){for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int test=0;test<3;test++)
            {
                bool late=test>0,stay=test==2;
                string file=ProjectSettings.GlobalizePath("user://warden-"+test+".json");
                File.WriteAllText(file,
                    """
                    {"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,
                    "Realm":1,"Cleared":1,"Examined":[true,true,false],"Progress":[4,4,0]}
                    """);
                j=Journey.Load(file);Need(j.Realm==1&&j.Route==2&&j.BossReady&&j.BossName=="Warden Shino","real guardian ready");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(test==0)SetupNetwork();
                await Frames(4);
                var f=Guardian??throw new InvalidOperationException("Warden Shino missing");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                f.A.Pos=f.Home;f.Delay=0;
                var origin=f.A.Pos;
                var dirs=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right};
                var dir=dirs.FirstOrDefault(a=>ClearTownPath(origin,origin+a*12.5f)&&
                    ClearTownPath(origin,origin+a*8+a.Cross(Vector3.Up)*3.6f)&&
                    ClearTownPath(origin,origin-a*4));
                Need(dir!=Vector3.Zero,"actual clear north-road sample");
                body.Position=origin+dir*8;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=f;time=10+20*test;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;Array.Clear(cooldown);
                void Tick()
                {
                    time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    TickFoe(f,dt);
                }
                if(late)
                {
                    // Set the fixture one HP above the existing health gate,
                    // then cross it with the actual accepted basic art hit.
                    // Neither signature fields nor mind history is injected.
                    f.Hp=SignatureProgress.Gate(f.Max)+1;
                    Attack(1);
                    Need(f.Hp==SignatureProgress.Gate(f.Max)&&f.SignatureLocked&&f.SignatureBeat==0&&f.Sigil!=null,
                        "live damage enters 55% Prison Lattice gate");
                    float playerHp=life;
                    body.Position=origin+dir*12.5f;body.ResetPhysicsInterpolation();
                    int ticks=0;bool second=false,stagger=false;
                    while(f.SignatureUntil!=0&&ticks++<500)
                    {
                        Need(f.Hp==SignatureProgress.Gate(f.Max)&&life==playerHp,"no damage inside protected phrase");
                        if(f.SignatureLocked)
                        {
                            Need(!SignatureThreat(body.Position,f.A.Pos,f.SignatureBeat),"actual safe outside lattice");
                            second|=f.SignatureBeat==1;
                        }
                        stagger|=f.SignatureUntil<0;
                        Tick();
                    }
                    Need(ticks<500&&second&&stagger&&life==playerHp&&f.SignatureUntil==0&&f.Sigil==null,
                        "both real lattice beats, then normal stagger completed");
                    // Once the phrase is gone, first regular tell follows
                    // naturally from the existing delay, without forced plan.
                    body.Position=f.A.Pos+dir*8;body.ResetPhysicsInterpolation();
                }
                Need((f.Hp<=SignatureProgress.Gate(f.Max))==late&&Engaged(f),"correct phase and stand-off gap");
                int wait=0;
                while(f.Windup<=0&&wait++<180)
                {
                    body.Position=f.A.Pos+dir*8;
                    Need(ClearTownPath(f.A.Pos,body.Position),"clear stand-off sample");
                    Tick();
                }
                Need(wait<180&&f.AttackPlan.Move==GuardianMove.FlashCut&&f.Mind.Turns==1&&
                    f.Warning!=null&&GuardianThreat(f,body.Position),"actual first 8m FlashCut in either phase");
                var first=f.AttackPlan;
                var axis=f.StrikeAxis;
                var mark=f.Mark;
                body.Position+=axis.Cross(Vector3.Up)*2.1f;
                Need(!GuardianThreat(f,body.Position)&&ClearTownPath(f.A.Pos,body.Position),"unaided first lane sidestep");
                float hp=life;
                int frames=0;
                while(f.Windup>0&&frames++<180)
                {
                    Need(f.Mark==mark&&f.StrikeAxis==axis,"first tell keeps committed mark");
                    Tick();
                }
                Need(f.Windup<=0&&f.Warning==null&&life==hp&&
                    Mathf.Abs(f.OpenUntil-time-first.Recovery)<.02f&&
                    Mathf.Abs(f.Delay-first.Recovery-.6f)<.02f,"actual untouched first recovery");
                float impactTime=time;
                // Reposition in prior open approach, outside close range.
                // Controlled sampling maintains the same gap for both builds.
                dir=-axis;
                wait=0;
                while(f.Windup<=0&&wait++<180)
                {
                    body.Position=f.A.Pos+dir*8;
                    Need(ClearTownPath(f.A.Pos,body.Position),"clear next stand-off sample");
                    Tick();
                }
                Need(wait<180&&f.Warning!=null&&f.Mind.Turns==2&&
                    time-impactTime>=first.Recovery+.6f-dt-.005f,"existing interattack recovery before next tell");
                var secondAttack=f.AttackPlan;
                var expected=late&&!baseline?GuardianMove.Binding:GuardianMove.FlashCut;
                Need(secondAttack.Move==expected&&secondAttack==GuardianAttack.For(expected),
                    "exact existing authored second attack (not a new damage/timing)");
                Need(GuardianThreat(f,body.Position),"actual second tell initially threatens player");
                if(expected==GuardianMove.Binding)
                    Need(GuardianTacticsHint(f)!.Contains("Leave the seal"),"existing clear disc escape cue");
                mark=f.Mark;axis=f.StrikeAxis;
                if(!stay)
                {
                    // 3.6m exits both the old line and the new 3m seal.
                    body.Position+=axis.Cross(Vector3.Up)*3.6f;
                    Need(!GuardianThreat(f,body.Position)&&ClearTownPath(f.A.Pos,body.Position),"actual second safe exit");
                }
                hp=life;frames=0;
                while(f.Windup>0&&frames++<180)
                {
                    Need(f.Mark==mark&&f.StrikeAxis==axis,"second tell never retargets");
                    Tick();
                }
                Need(f.Windup<=0&&f.Warning==null&&Mathf.Abs(frames*dt-secondAttack.Tell)<=dt+.002f,
                    "original warning duration");
                Need(stay?life<hp&&f.OpenUntil<=time:
                    life==hp&&Mathf.Abs(f.OpenUntil-time-secondAttack.Recovery)<.02f,
                    "standing damage versus earned safe opening");
                GD.Print($"WARDEN {(baseline?"BASELINE":"PASS")} late={late} stand={stay} first={first.Move} second={secondAttack.Move} "+
                    $"damage={hp-life:F3} tell={secondAttack.Tell:F2} recovery={secondAttack.Recovery:F2} ticks={frames}");
            }
            GD.Print(baseline?"WARDEN BASELINE COMPLETE 3":"WARDEN LATTICE COMPLETE 3");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

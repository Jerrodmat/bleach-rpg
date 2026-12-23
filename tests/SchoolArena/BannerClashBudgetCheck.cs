using Godot;
using System.IO;
using BleachRpg.Core.Combat;
namespace Adventure;

public partial class BannerClashBudgetCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/banner-clash-budget-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated banner clash fixture.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _=CheckBannerClashBudget(); }).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBannerClashBudget()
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
            string file=ProjectSettings.GlobalizePath("user://banner-clash.json");
            File.WriteAllText(file,
                """
                {"Route":1,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,"Realm":2,"Cleared":3}
                """);
            j=Journey.Load(file);Need(j.Route==1&&j.Level==100&&j.Cleared==3,"actual champion-ready synthetic profile");
            j.StartTestRun();wardrobe=Wardrobe.Starter(1);swordStyle=0;Build();SetupNetwork();
            await Frames(4);
            float[] normal=new float[2],losses=new float[2];
            int total=Contracts.Enemy(100,7).Damage;
            for(int test=0;test<4;test++)
            {
                bool echo=test>=2,challenge=test%2==1;
                // Actual tier100 champion wave two (Empty Standard). No
                // synthetic Foe or private damage/attack plan assignment.
                LoadContractWave(100,1,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==7);
                Need(f.ContractTier==100&&f.ContractGuardian&&f.ContractStats.Name=="The Empty Standard",
                    "actual highest-difficulty banner champion");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                f.A.Pos=f.Home;f.Delay=0;focus=f;time=10+15*test;
                life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                flow=new();release=new();clashReady=0;evadeUntil=0;Array.Clear(cooldown);
                async Task PlaceGround(Vector3 p)
                {
                    body.Position=p;body.ResetPhysicsInterpolation();
                    for(int i=0;i<6;i++)
                    {
                        await Frames(1);
                        body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                        if(body.IsOnFloor())break;
                    }
                    body.Velocity=Vector3.Zero;
                    Need(body.IsOnFloor(),"actual grounded clash input eligibility");
                }
                await PlaceGround(f.Home+Vector3.Back*3.1f);
                Need(Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"actual champion lane");
                void Tick(){time+=dt;TickFoe(f,dt);}
                Tick();
                Need(f.Warning!=null&&f.Windup>1.29f&&!f.SecondBeat&&InsideAttack(f),
                    "real first banner thrust");
                if(echo)
                {
                    var forward=Vector3.Forward.Rotated(Vector3.Up,f.ContractHeading);
                    var side=forward.Cross(Vector3.Up);
                    var p=body.Position+side*2.7f;
                    if(!ClearTownPath(f.A.Pos,p))p=body.Position-side*2.7f;
                    await PlaceGround(p);
                    Need(!InsideAttack(f)&&ClearTownPath(f.A.Pos,body.Position),"first actual sidestep");
                    float hp=life;int ticks=0;
                    while(!f.SecondBeat&&f.Windup>0&&ticks++<120)Tick();
                    Need(f.SecondBeat&&f.Warning!=null&&f.Windup>.90f&&InsideAttack(f)&&life==hp,
                        "real first miss and fresh .92s echo, no injected attack");
                }
                int beat=echo?1:0;
                int raw=ContractAttack.Damage(f.ContractKind,total,echo);
                float before=life;
                if(!challenge)
                {
                    int ticks=0;
                    // A fresh first beat commits the follow-up before its
                    // hit; stop at that actual transition, not both attacks.
                    if(!echo)
                        while(!f.SecondBeat&&f.Windup>0&&ticks++<120)Tick();
                    else
                        while(f.Windup>0&&ticks++<120)Tick();
                    Need(life<before,"real standing hit");
                    normal[beat]=before-life;
                    GD.Print($"BANNER NORMAL beat={beat} raw={raw} damage={normal[beat]:F3}");
                    continue;
                }
                Need(ContestAgainst(f,0).Close,"real near-even champion power so X enters timing session");
                var found=FindClash();
                Need(found.Target==f&&!found.Beam,"actual X offer for this committed thrust");
                using var key=new InputEventKey{Keycode=Key.X,Pressed=true};
                Need(ClashInput(key)&&clash!=null&&!clash.Match.Ranged&&f.Windup==0&&f.Warning==null,
                    "actual X input cancels exactly its current tell and opens timing session");
                Need(clashDamage==(baseline?total:raw),"snapshot retains correct per-beat loss budget");
                var match=clash!.Match;
                int frames=0;
                // Real no-input loss, normal enemy timing beats. Do not
                // invoke FinishClash with a forged result.
                while(clash!=null&&frames++<600)TickClash();
                Need(clash==null&&match.Result==ClashWinner.FighterB&&life<before,"actual lost clash result");
                losses[beat]=before-life;
                if(baseline)
                    Need(losses[beat]>normal[beat]*1.95f&&losses[beat]<normal[beat]*2.05f,
                        "baseline failed clash charged the entire two-beat budget");
                else
                    Need(Mathf.Abs(losses[beat]-normal[beat])<.03f,
                        "failed clash now equals actual standing damage of same authored beat");
                GD.Print($"BANNER CLASH {(baseline?"BASELINE":"PASS")} beat={beat} stored={clashDamage} "+
                    $"normal={normal[beat]:F3} loss={losses[beat]:F3} ticks={match.Tick}");
                await Frames(3);
            }
            Need(ContractAttack.Damage(7,total,false)+ContractAttack.Damage(7,total,true)==total&&
                normal.All(v=>v>0)&&losses.All(v=>v>0),"both original split beats covered");
            GD.Print(baseline?"BANNER CLASH BASELINE COMPLETE 4":"BANNER CLASH BUDGET COMPLETE 4");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

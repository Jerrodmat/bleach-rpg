using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class AnchorGuardianCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/anchor-guardian-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Anchor guardian profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckAnchorGuardian();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckAnchorGuardian()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int count)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://anchor-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Realm":2,"Cleared":3,"SurveyRank":2}""");
            j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();
            await Frames(4);
            Need(Form==2&&j.CurrentSchrift==Schrift.Anchor&&!Online&&!Released,"Valid solo unreleased Anchor");

            // The authored Tier 30 wave 1 and wave 3 use a normal Salt
            // Jackal and the Salt Crown. Isolate the actual targets, not a
            // synthetic enemy or a mocked pin. This fixture checks the
            // confirmed contact path, not the input scheduling or a full clear.
            foreach(bool guardian in new[]{false,true})
            {
                LoadContractWave(30,guardian?2:0,true);await Frames(4);
                var f=foes.Single(x=>x.ContractKind==(guardian?11:8));
                Need(!f.Boss&&f.Heavyweight==guardian&&f.ContractGuardian==guardian&&
                    !f.ContractElite,"Expected actual contract classification");
                foreach(var other in foes.Where(x=>x!=f)){other.Hp=0;other.A.Root.Hide();}
                var origin=f.Home;f.A.Pos=origin;
                var aim=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3.1f)&&!InsideRaid(origin+a*3.1f));
                Need(aim!=Vector3.Zero,"Real clear attack lane");
                body.Position=origin+aim*3.1f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=f;life=MaxLife;energy=100;guard=false;dodge=dash=recovery=0;
                ResetReiatsu();
                await Frames(2);
                Need(Engaged(f)&&ClearTownPath(body.Position,f.A.Pos),"Actual contract enemy in live lane");

                int firstDamage=0;
                for(int i=0;i<3;i++)
                {
                    // Re-arm the authored attack tell for two repeat contacts
                    // to verify the existing per-target three-second limit.
                    // Fixture-only resets isolate each event from animation.
                    time=(guardian?30:10)+new[]{0f,1f,3.05f}[i];
                    ClearWarning(f);f.Stun=f.Brace=f.Vertical=0;f.Shove=Vector3.Zero;
                    ward=0;f.Delay=0;
                    StartContractAttack(f,body.Position,false);
                    var warning=f.Warning;float windup=f.Windup;
                    Need(warning!=null&&windup>0,"Actual contract attack tell");
                    flow=new();
                    var beat=flow.Strike(time,2,false,swordStyle);
                    Need(flow.Step==1&&!flow.Countering&&!flow.Aerial,"Actual ground combo opener");
                    int raw=Balance.Basic(j.Power,2,flow,beat.PowerPercent);
                    int expected=j.Stats.Damage(raw,Discipline.Zanjutsu);
                    int hp=f.Hp;
                    ApplyDamage(0,f,raw,flow.Beat.Range);
                    int damage=hp-f.Hp;
                    Need(damage==expected&&damage>0&&f.Hp>0,
                        $"Anchor must not change opener damage or kill test foe: {expected}/{damage}");
                    if(i==0)firstDamage=damage;
                    bool triggers=i!=1;
                    bool expectPin=triggers&&(!guardian||baseline);
                    bool expectWard=triggers&&guardian&&!baseline;
                    if(expectPin)
                        Need(f.Warning==null&&f.Windup==0&&Mathf.Abs(f.Stun-1.2f)<.001f&&
                            Mathf.Abs(f.Brace-1.2f)<.001f&&ward==0,"Actual ordinary pin / baseline wrong boss pin");
                    else
                        Need(f.Warning==warning&&f.Windup==windup&&f.Stun==0,
                            "Anchor must not interrupt this authored attack");
                    Need(Mathf.Abs(ward-(expectWard?1.2f:0))<.001f,"Actual ward branch mismatch");
                }
                GD.Print($"ANCHOR GUARDIAN {(baseline?"BASELINE":"PASS")} {f.ContractStats.Name} guardian={guardian} "+
                    $"firstDamage={firstDamage} finalWard={ward:F1} finalWindup={f.Windup:F2} finalStun={f.Stun:F1}");
            }

            GD.Print($"ANCHOR GUARDIAN {(baseline?"BASELINE":"CHECK")} COMPLETE ordinary pin preserved; Salt Crown ward instead of interrupt; exact damage and cooldown");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

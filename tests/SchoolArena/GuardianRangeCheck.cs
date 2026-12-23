using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class GuardianRangeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/guardian-range-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated guardian range test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckGuardianRange).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckGuardianRange()
    {
        const float dt=1f/60f;
        static void Check(bool pass,string label)
        {
            if(!pass)throw new InvalidOperationException(label);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int realm=0;realm<3;realm++)
            {
                string path=ProjectSettings.GlobalizePath("user://guardian-range-"+realm+".json");
                var progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray();
                var clues=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray();
                File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=8,Training=3,OriginStep=3,
                    Realm=realm,Cleared=realm,Examined=clues,Progress=progress
                }));
                j=Journey.Load(path);
                Check(j.Route==2&&j.Realm==realm&&j.BossReady,"fixture valid "+realm);
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(realm==0)SetupNetwork();
                await Frames(4);
                var foe=Guardian??throw new InvalidOperationException("Guardian missing");
                foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
                foe.A.Pos=foe.Home;
                body.Position=foe.Home+Vector3.Back*18f;
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=foe;guard=false;ward=dodge=dash=recovery=0;energy=100;life=MaxLife;time=10;
                Array.Clear(cooldown);
                await Frames(2);
                Check(ClearTownPath(foe.A.Pos,body.Position),"clear north road 18m "+realm);
                Check(!Engaged(foe),"fresh guardian not aggro at 18m "+realm);
                int hp=foe.Hp;
                Attack(1); // real Star Arrow and damage path
                Check(foe.Hp<hp && foe.Hp>SignatureProgress.Gate(foe.Max) && Engaged(foe),
                    "real ranged hit initiated combat "+realm);
                // Tollkeeper's real first-hit echo exists. Let it resolve
                // without damage before sampling ordinary bow AI.
                if(foe.Echo!=null)
                {
                    float playerHp=life;
                    body.Position=foe.Home+Vector3.Back*22f;
                    time=foe.EchoEnd+.02f;
                    TickGuardian(foe);
                    Check(foe.Echo==null && life==playerHp,"safely exit existing echo");
                    body.Position=foe.Home+Vector3.Back*18f;
                }
                recovery=0;foe.Delay=0;
                void Tick(){time+=dt;TickFoe(foe,dt);}
                var start=foe.A.Pos;
                Check(Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"injured guardian ready "+realm);
                Tick();
                if(realm!=0)
                {
                    Check(foe.Windup<=0 && foe.Mind.Turns==0 &&
                        foe.A.Pos.DistanceTo(body.Position)<start.DistanceTo(body.Position),
                        "melee guardian must close, not receive bow range "+realm);
                    GD.Print($"GUARDIAN RANGE {realm}: moved inward, no 18m tell");
                    continue;
                }
                Check(foe.Mind.Turns==1 && foe.AttackPlan.Move==GuardianMove.Arrow &&
                    foe.Warning!=null && foe.Windup>=.90f && GuardianThreat(foe,body.Position),
                    "Quincy commits actual full Arrow lane at 18m");
                var committedMark=foe.Mark;
                var axis=foe.StrikeAxis;
                float before=life;
                // Move 2m sideways, not dodge, invulnerability or parry.
                body.Position+=axis.Cross(Vector3.Up)*2f;
                Check(!GuardianThreat(foe,body.Position),"truthful sidestep exit");
                int frames=0;
                while(foe.Windup>0 && frames++<160)
                {
                    Check(foe.Mark==committedMark && foe.StrikeAxis==axis,"no midtell retarget");
                    Tick();
                }
                Check(foe.Windup<=0 && foe.Warning==null && life==before && foe.OpenUntil>time,
                    "full warning, real miss and punish window");
                GD.Print("GUARDIAN RANGE 0: actual 18m Arrow, fixed aim, sidestep, punish window");

                // Beyond actual lane range remains safe from a new commit.
                body.Position=foe.A.Pos+Vector3.Back*20.2f;
                int turns=foe.Mind.Turns;
                float deadline=foe.OpenUntil;
                frames=0;
                while(time<deadline && frames++<160)Tick();
                // Controlled idle sampling, not injected move state.
                body.Position=foe.A.Pos+Vector3.Back*20.2f;
                foe.Delay=0;
                Tick();
                Check(foe.Mind.Turns==turns && foe.Windup<=0,"beyond 19.5m no ranged tell");
                GD.Print("GUARDIAN RANGE 0: >19.5m stays safe");
            }
            GD.Print("GUARDIAN RANGE COMPLETE 3/3");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

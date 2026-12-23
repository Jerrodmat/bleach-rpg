// Test-only extension of Expedition. See README.md for sandbox setup.
using Godot;
using System.IO;
namespace Adventure;

public partial class SchoolArena : Expedition
{
    public override void _Ready()
    {
        string sandbox = ProjectSettings.GlobalizePath("res://.godot/ability-test");
        if (DisplayServer.GetName() != "headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use the headless playtest sandbox. See tests/SchoolArena.");
            SetPhysicsProcess(false);
            GetTree().Quit(1);
            return;
        }
        ArenaStart();
    }
    public override void _PhysicsProcess(double delta)
    {
        if(arenaRace<=5)ArenaStep();
        else
        {
            try
            {
                if(Encounter())base._PhysicsProcess(delta);
            }
            catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);SetPhysicsProcess(false);}
        }
    }
}
public partial class Expedition
{
    protected int arenaRace=1;
    int arenaCase=-1;
    int duelCase=0,beatNumber=0;
    readonly (int route,string name,float gap,int second,int payoff)[] duels=
    [
        (1,"Hornet Moon",3,-1,26),
        (2,"Great Voice",3.75f,-1,19),
        (2,"Sky Runner",3.5f,20,34),
        (3,"Deep Angler",8,21,37),
        (4,"Storm Boots",3.5f,-1,19),
        (4,"Pocket Room",3.5f,33,95),
        (5,"Blue Prowler",4,20,34)
    ];
    internal bool Encounter()
    {
        if(duelCase>=duels.Length){GD.Print("ENCOUNTERS COMPLETE");GetTree().Quit();SetPhysicsProcess(false);return false;}
        var test=duels[duelCase];
        var target=foes[2];
        if(beatNumber==0)
        {
            arenaRace=test.route;ArenaPlayer();arenaRace=6;
            j.Study(Array.FindIndex(j.Schools,s=>s.Name==test.name));
            ResetFlow();release=new();Refit();
            body.Position=new(0,0,-10);
            body.Velocity=Vector3.Zero;
            foreach(var f in foes.Take(6))
            {
                f.Recover();ClearWarning(f);f.Delay=1;f.Hp=f.Max=10000;
                f.A.Pos=new Vector3(21,0,-24+f.WorldId);
            }
            target.A.Pos=body.Position+Vector3.Forward*test.gap;
            yaw=0;
            ward=dodge=dash=recovery=0;life=MaxLife;
            Array.Clear(cooldown);Array.Clear(extraCooldowns);
            release.Land(true,false,false,false);ActivateRelease();
        }
        int tick=beatNumber-4;
        if(tick==0)CastTechnique(11);
        if(tick>=0 && tick==test.second)CastTechnique(11);
        if(test.name=="Pocket Room" && tick==84)foes[3].A.Pos=body.Position+Vector3.Forward*1.7f;
        if(tick==test.payoff)
        {
            int hp=target.Hp;
            float separation=target.A.Pos.DistanceTo(body.Position);
            CastTechnique(12);
            GD.Print($"LIVE {test.name}, range {separation:0.00}, air {InFlight}, opener {10000-hp}, finale {hp-target.Hp}, {hud.TrainingHint}, {hud.Message}");
        }
        if(++beatNumber>=145){duelCase++;beatNumber=0;}
        return true;
    }
    readonly List<string> results=new(){"race,school,opener_targets,opener_damage,move_m,recast,initial_gap,finale_targets,finale_damage,sp_left"};
    void ArenaPlayer()
    {
        string path=ProjectSettings.GlobalizePath("user://arena.json");
        File.WriteAllText(path,$$"""
            {"Route":{{arenaRace}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7}
            """);
        j=Journey.Load(path);
        // This fixture owns no character slot. Exercise combat without writing
        // live mastery rewards. PathCheck covers the actual field payout.
        j.StartTestRun();
    }
    internal void ArenaStart()
    {
        ArenaPlayer();
        AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        hud.PlayerName="Arena";hud.Cooldowns=cooldown;
        Build();SetupNetwork();
    }
    internal void ArenaStep()
    {
        try
        {
            if(++arenaCase>=j.Schools.Length)
            {
                GD.Print($"RACE {arenaRace} COMPLETE {arenaCase}");
                if(++arenaRace>5)
                {
                    File.WriteAllLines(ProjectSettings.GlobalizePath("res://.godot/ability-test/arena.csv"),results);
                    GD.Print($"ARENA COMPLETE {results.Count-1}");
                    return;
                }
                ArenaPlayer();Refit();arenaCase=0;
            }
            var s=j.Schools[arenaCase];
            if(!j.Study(arenaCase))throw new Exception("Failed to equip "+s.Name);
            ResetFlow();release=new();release.Land(true,false,false,false);ActivateRelease();
            if(s.Name=="Black Antlers")ActivateRelease(); // Finale requires Segunda Etapa.
            Array.Clear(extraCooldowns);
            ward=dodge=dash=recovery=0;time+=15;life=MaxLife*.7f;
            var start=new Vector3(0,0,-10);
            body.Position=start;body.Velocity=Vector3.Zero;
            var f=foes[2];
            var pack=foes.Take(6).ToArray();
            float initial=s.Pattern==Pattern.Barrage ? Math.Min(9,s.Starter.Range):
                s.Pattern==Pattern.Ambush && s.Finale.Range<7?Math.Min(s.Starter.Range,8):3;
            foreach(var x in pack){x.Recover();x.Max=24000;x.Hp=10000;x.Delay=12;}
            Vector3[] place=[new(.5f,0,-1.5f),new(1.2f,0,-2.7f),new(0,0,-initial),new(-1,0,-3.2f),new(0,0,-5),new(1,0,2)];
            for(int i=0;i<6;i++)pack[i].A.Pos=start+place[i];
            // Primary stays on the aim axis. A caster-centered move chooses its nearest foe.
            focus=f;
            CastTechnique(11);
            int n=pack.Count(x=>x.Hp<10000), first=pack.Sum(x=>10000-x.Hp);
            if(n==0 || extraCooldowns[11]==0)throw new Exception("opener "+s.Name+" "+hud.Message);
            void Step(int frames)
            {
                const float dt=1f/60;
                for(int i=0;i<frames;i++)
                {
                    time+=dt;recovery-=dt;ward-=dt;extraCooldowns[11]-=dt;energy=Mathf.Min(100,energy+11*dt);
                    var v=new Vector3(0,body.Velocity.Y-21*dt,0);
                    ApplySchoolMotion(ref v,dt);body.Velocity=v;body.MoveAndSlide();
                    foreach(var x in pack)TickReaction(x,dt);
                }
            }
            Step(20);
            float moved=body.Position.DistanceTo(start);
            string recast="passive";
            if(s.Play.Recast)
            {
                CastTechnique(11);
                if(!playSpent)throw new Exception("recast "+s.Name);
                recast="ok";
                Step(14);
            }
            float gap=body.Position.DistanceTo(f.A.Pos);
            // Re-form the target group in reach. This second measurement isolates the
            // footprint from player aim, pursuit and the movement choices above.
            body.Position=start;body.Velocity=Vector3.Zero;
            for(int i=0;i<6;i++){pack[i].A.Pos=start+place[i];pack[i].Hp=10000;}
            f.A.Pos=start+Vector3.Forward*(s.Pattern==Pattern.Barrage?8:s.Pattern==Pattern.Siege?6:2.8f);
            CastTechnique(12);
            int after=pack.Count(x=>x.Hp<10000), total=pack.Sum(x=>10000-x.Hp);
            if(after==0 || extraCooldowns[12]==0)throw new Exception("finale "+s.Name+" "+hud.Message);
            results.Add(FormattableString.Invariant($"{arenaRace},{s.Name},{n},{first},{moved:F2},{recast},{gap:F2},{after},{total},{energy:F1}"));
        }
        catch(Exception ex){GD.PrintErr(ex);SetPhysicsProcess(false);GetTree().Quit(1);}
    }
}

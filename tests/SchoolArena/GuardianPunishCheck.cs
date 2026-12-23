using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class GuardianPunishCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/guardian-punish-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use an isolated guardian punish-test profile.");
            GetTree().Quit(1);
            SetPhysicsProcess(false);
            return;
        }
        // Deliberately drive only the tested actor on deterministic physics
        // frames, with actual engine colliders and native combat methods.
        SetPhysicsProcess(false);
        Callable.From(CheckGuardianPunishWindows).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckGuardianPunishWindows()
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
            // Setup equivalent to SchoolArena, without opening a player slot.
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            GuardianMove[] expected=[GuardianMove.Repulse,GuardianMove.DrawCut,GuardianMove.Bite];
            for(int realm=0;realm<3;realm++)
            {
                string path=ProjectSettings.GlobalizePath("user://guardian-punish-"+realm+".json");
                // Valid unlocked synthetic realm, boss legitimately ready.
                // Fixture state is not used to synthesize parry/open timers.
                var progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray();
                var clues=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray();
                File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,
                    Realm=realm,Cleared=realm,Examined=clues,Progress=progress
                }));
                j=Journey.Load(path);
                Check(j.Route==1 && j.Realm==realm && j.BossReady,"fixture profile "+realm);
                j.StartTestRun();
                wardrobe=Wardrobe.Starter(1);
                Build();
                if(realm==0)SetupNetwork();
                await Frames(4); // engine world colliders present
                var foe=Guardian ?? throw new InvalidOperationException("Guardian spawn "+realm);
                // Isolate the boss from ordinary patrols; no kill credit or save.
                foreach(var other in foes.Where(x=>x!=foe))
                {
                    other.Hp=0;other.A.Root.Hide();
                }
                fReset();
                void fReset()
                {
                    body.Position=foe.Home+Vector3.Back*2.4f;
                    body.Velocity=Vector3.Zero;
                    body.ResetPhysicsInterpolation();
                    foe.A.Pos=foe.Home;
                    focus=foe;
                    time=10f;life=MaxLife;energy=100;
                    guard=false;dodge=dash=ward=recovery=0;
                    foe.Delay=0;
                    Array.Clear(cooldown);
                }
                await Frames(2);
                Check(Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"clear close encounter lane "+realm);
                void Tick()
                {
                    time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);
                    for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
                    TickFoe(foe,dt);
                }
                Tick();
                Check(foe.AttackPlan.Move==expected[realm] && foe.Windup>0 &&
                    foe.Warning!=null && GuardianThreat(foe,body.Position),"actual close launcher tell "+realm);
                // Keep the player inside threat and parry in the final 66 ms.
                int frames=0;
                while(foe.Windup>.066f && frames++<160)Tick();
                Check(foe.Windup>0 && foe.Windup<=.066f,"parry timing "+realm);
                GuardCancel(); // same flow window/player pose as RMB handler
                guard=true;    // matches ordinary physics input polling
                float hp=life;
                frames=0;
                while(foe.Windup>0 && frames++<160)Tick();
                guard=false;
                Check(life==hp && foe.OpenUntil>time && foe.ParriedUntil>time &&
                    counterTarget==foe && exchange==null && foe.Warning==null &&
                    foe.A.Tag.Text=="STAGGERED","actual perfect defense and punish window "+realm);
                Check(foe.NextArt<=time,"special art was ready "+realm);
                float nextArt=foe.NextArt;
                int before=foe.Hp;
                Attack(1); // real unlocked Wind Cut -> ApplyDamage -> OnGuardianHit
                Check(foe.Hp<before && foe.Hp>SignatureProgress.Gate(foe.Max),
                    "live punish hit above signature threshold "+realm);
                Check(foe.OpenUntil>time && foe.NextArt==nextArt && foe.SealedSlot==0 &&
                    foe.Echo==null && foe.Notes==0,
                    "earned punish window spawned a fresh reactive special "+realm);
                GD.Print($"GUARDIAN PUNISH {realm}: {expected[realm]}, damage={before-foe.Hp}, remaining={foe.OpenUntil-time:F2}");
                if(realm==1)
                {
                    // No cooldown/queue consumed by protected hit. Let actual
                    // tactical timer expire while the boss retains remaining
                    // post-parry recovery (original +.6 sec).
                    float deadline=foe.OpenUntil;
                    frames=0;
                    while(time<=deadline && frames++<160)Tick();
                    Check(time>=deadline && foe.Windup<=0 && foe.NextArt<=time,
                        "regular recovery boundary");
                    before=foe.Hp;
                    Attack(2); // unlocked Bell Sweep, real other-core hit
                    Check(foe.Hp<before && foe.SealedSlot==2 &&
                        Mathf.Abs(foe.SealUntil-time-7f)<.02f &&
                        Mathf.Abs(foe.NextArt-time-10f)<.02f,
                        "Shino seal did not resume normally after exposure");
                    GD.Print("SHINO SEAL RESUMED 7s / 10s");
                }
                await Frames(2);
            }
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("GUARDIAN PUNISH COMPLETE 3/3");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

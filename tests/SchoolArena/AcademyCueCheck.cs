using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class AcademyCueCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/academy-cue-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated academy cue test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckAcademyCue).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckAcademyCue()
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
            bool post=OS.GetCmdlineUserArgs().Contains("--expect-academy-cues");
            const string old="Bellflower’s shadow   ·   Match the form shown above";
            GD.Print(post?"ACADEMY CUE POST MODE":"ACADEMY CUE BASELINE MODE");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=Journey.Begin(1);j.StartTestRun();
            Check(j.AcceptOpening() && j.FinishOpeningFight().Length>0 &&
                j.ReadStory(0,false).Length>0 && j.FinishOpeningFight().Length>0,
                "actual opening checkpoint progression");
            // These simulate already-completed two forms at the valid
            // checkpoint. Final proof is obtained via actual combat below.
            Check(j.OriginHit(0,1,false,false,1).Length>0 &&
                j.OriginHit(1,1,false,false,2).Length>0 && j.AcademySpar &&
                j.OriginStep==2 && !j.ShikaiUnlocked,"valid two-of-three blade trial");
            wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var f=bladeShadow??throw new InvalidOperationException("real Academy reflection missing");
            Check(j.OpeningActive && f.Hp==f.Max && j.OpeningGoal.Length>0,"authored opening shadow");
            // The actual courtyard aisle; step into melee range.
            body.Position=f.A.Pos+Vector3.Back*1.8f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(2);
            guard=false;energy=100;life=MaxLife;
            time=10;f.Delay=0;focus=null;
            Check(Engaged(f)&&ClearTownPath(f.A.Pos,body.Position),"clear exam range");
            // Idle presentation alone; does not inject the subsequent combat cues.
            hud.CombatHint="";OpeningHud();
            Check(post?hud.CombatHint.Contains("Tab")&&hud.TrainingHint.Contains("2/3")&&
                    hud.Objective.Contains("RMB")&&hud.Objective.Contains("LMB"):
                hud.CombatHint==old,"idle next-step presentation");
            GD.Print("ACADEMY idle: "+hud.CombatHint+" ; "+hud.Objective);
            focus=f;hud.CombatHint="";OpeningHud();
            Check(post?hud.CombatHint.Contains("Three-hit"):hud.CombatHint==old,"locked idle next form");
            void Tick(){time+=dt;TickFoe(f,dt);}
            Tick();
            Check(f.Windup>0&&f.Warning!=null&&InsideAttack(f),"actual shadow telegraph");
            UpdateHud();
            Check(post?hud.CombatHint=="Dodge or parry":hud.CombatHint==old,
                "active dangerous warning survives AcademyHud");
            GD.Print("ACADEMY windup: "+hud.CombatHint);
            int frames=0;
            while(f.Windup>.07f && frames++<120)Tick();
            Check(f.Windup>0&&f.Windup<=.07f,"guard within actual timed tell");
            float hp=life;
            GuardCancel();guard=true;
            frames=0;
            while(f.Windup>0&&frames++<15)Tick();
            Check(f.Windup<=0 && life==hp && counterTarget==f &&
                perfectUntil>time && flow.CounterUntil>time,
                "native timed parry, no life loss and counter available");
            UpdateHud();
            Check(post?hud.CombatHint.Contains("Perfect parry")&&hud.CombatHint.Contains("LMB")&&
                    hud.CombatHint.Contains("Counter"):
                hud.CombatHint==old,"native perfect-counter cue preserved");
            GD.Print("ACADEMY counter: "+hud.CombatHint);
            guard=false;
            Attack(0);
            Check(pending!=null&&flow.Countering,"normal counter action committed");
            // Let the actual pending contact reach its scheduled time.
            time=pending!.At+.002f;
            Contact();
            Check(j.OriginStep==3&&j.AcademyLesson&&!j.ShikaiUnlocked&&bladeShadow==null,
                "actual final proof achieved, next exam untouched");
            UpdateHud();
            Check(hud.Objective.Contains("Nao")&&hud.Objective.Contains("Shikai exam"),
                "next true story goal promoted");
            GD.Print($"ACADEMY CUE {(post?"POST":"BASELINE")} COMPLETE ; final goal: {hud.Objective}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

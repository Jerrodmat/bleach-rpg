using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class CompactFieldHudCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/compact-field-hud-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated compact-field-hud-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCompactFieldHud();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class AdventureHud
{
    internal bool MeasuredAt(string line,float width,int size,bool heading=false)=>Width(heading?_heading:_body,line,size)<=width+.01f;
}

public partial class Expedition
{
    protected async Task CheckCompactFieldHud()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        static string Match(string text)=>string.Concat(text.Where(c=>!char.IsWhiteSpace(c)));
        static bool Fits(Rect2 rect,Vector2 size)=>rect.Position.X>=0&&rect.Position.Y>=0&&rect.End.X<=size.X&&rect.End.Y<=size.Y;
        Vector2 shortSize=new(1280,720),desktop=new(1440,900);
        void CheckLayout(string state)
        {
            Need(hud.CompactAt(shortSize)&&!hud.CompactAt(desktop)&&!hud.CompactAt(new(820,620)),state+" compact breakpoint");
            var plan=hud.BuildCompactField(shortSize);
            Need(plan.Scale==1&&plan.Width==1280&&plan.Height==720,state+" native unscaled 720p");
            Need(Fits(plan.PlayerDetail,shortSize)&&Fits(plan.Quest,shortSize)&&
                plan.PlayerDetail.End.X<shortSize.X/2-175&&plan.Quest.Position.X>shortSize.X/2+175,
                state+" both panels clear target/zone center");
            Need(plan.PlayerRows.Zip(plan.PlayerRows.Skip(1),(a,b)=>b.Baseline-a.Baseline>=18).All(x=>x),state+" no overlapping status baselines");
            Need(Match(string.Join(" ",plan.PlayerRows.Select(x=>x.Text)))==
                Match(hud.IdentityLine+hud.PressureHint+hud.TrainingHint+hud.BuildHint),state+" all live status content preserved");
            Need(Match(string.Join(" ",plan.Instructions))==Match(hud.Objective)&&
                Match(string.Join(" ",plan.Context))==Match(hud.Fighting?"":hud.Stakes)&&
                Match(string.Join(" ",plan.Rewards))==Match(hud.Stakes.Length>0?hud.Reward:""),state+" actual complete objective / stakes / reward text");
            Need(plan.Instructions.All(s=>hud.MeasuredAt(s,306,15))&&
                plan.Context.All(s=>hud.MeasuredAt(s,306,14))&&plan.Rewards.All(s=>hud.MeasuredAt(s,306,14,true))&&
                plan.PlayerRows.All(s=>hud.MeasuredAt(s.Text,298,14,true)),state+" actual Godot font measured text fits");
            Need(plan.SkillCenter==640&&plan.SkillCenter-33>shortSize.Y-115&&plan.SkillCenter+63+5<=shortSize.Y,
                state+" icons and both label lines stay below combat cue and above edge");
            float pitch=plan.SkillPitch;
            for(int i=0;i<hud.SkillNames.Length;i++)
            {
                float x=shortSize.X/2+(i-(hud.SkillNames.Length-1)/2f)*pitch;
                Need(x-pitch/2>=178&&x+pitch/2<=shortSize.X-166,state+" key cells clear side controls");
                if(hud.SkillIds[i]==0)continue;
                string title=hud.SkillNames[i].Replace("Locked · ","");
                var caption=hud.CompactSkillCaption(title,pitch-2);
                Need(caption.Size>=13&&caption.XScale>=.75f&&caption.XScale<=1&&caption.Lines.Length<=2&&
                    caption.Lines.All(s=>hud.MeasuredAt(s,(pitch-2)/caption.XScale,caption.Size)),state+" no caption overlap");
                if(title.StartsWith("Black Getsuga",StringComparison.Ordinal))
                    Need(!caption.Lines.Any(s=>s.Contains('…'))&&string.Join(" ",caption.Lines)==title,
                        state+" actual Black Getsuga name retains complete words, not ellipsized");
            }
            GD.Print($"COMPACT HUD {state} left {plan.PlayerDetail.Size}, right {plan.Quest.Size}, skill pitch {pitch}, font 13–15");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://compact-hud-synthetic.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            j=Journey.Load(file);j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&j.Study(index)&&j.BankaiUnlocked&&!j.OpeningActive,"actual Night Arc / Bankai gates");
            wardrobe=Wardrobe.Starter(1);Build();await Frames();
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            focus=null;time=20;guard=false;recovery=0;UpdateHud();await Frames();
            Need(hud.Tracked!=null&&!hud.Fighting&&!hud.GuardianEncounter,"actual field objective outside combat");
            CheckLayout("exploration");
            var preIds=hud.SkillIds.ToArray();Need(preIds.Contains(11)&&preIds.Contains(12),"actual school moves on bar");
            release.Land(true,false,false,false);ActivateRelease();ActivateRelease();UpdateHud();await Frames();
            Need(Released&&release.Bankai&&hud.ReleaseSeconds>0&&hud.SkillNames.Any(s=>s.StartsWith("Black Getsuga")),"actual accepted V/Bankai and signature names");
            var target=foes.First(f=>f.Hp>0&&!f.Heavyweight);focus=target;UpdateHud();await Frames();
            Need(hud.Fighting&&hud.TargetName.Length>0&&hud.TargetHp==target.Hp,"actual focus/target HP");
            CheckLayout("release + focus");
            var combat=hud.BuildCompactField(shortSize);
            Need(combat.ReleaseY>0&&hud.ReleaseLabel.Length>0&&hud.ReleaseFraction>0&&
                preIds.SequenceEqual(hud.SkillIds)&&hud.Controls.Any(x=>x.StartsWith("RMB"))&&hud.Controls.Any(x=>x.StartsWith("LMB")),
                "actual V timer, key IDs, attack/guard affordances retained");
            // Sensing, direct guardian, opening, dojo, narrow and taller screens keep the previous full policy.
            hud.Sensing=true;Need(!hud.CompactAt(shortSize),"sense overlay preserved");hud.Sensing=false;
            hud.GuardianEncounter=true;hud.GuardianHint="Guardian danger";Need(!hud.CompactAt(shortSize),"direct guardian preserved");
            hud.GuardianEncounter=false;hud.GuardianHint="";
            hud.OpeningScene=true;Need(!hud.CompactAt(shortSize),"opening preserved");hud.OpeningScene=false;
            hud.Rehearsing=true;Need(!hud.CompactAt(shortSize),"rehearsal preserved");hud.Rehearsing=false;
            GD.Print("COMPACT FIELD HUD PASS: real exploration, Bankai and focus data; two-line measured captions, no input/progression changes; no rendered pixels asserted");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

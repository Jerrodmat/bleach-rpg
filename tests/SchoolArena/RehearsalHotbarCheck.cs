using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class RehearsalHotbarCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rehearsal-hotbar-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated rehearsal-hotbar-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);Callable.From(()=>{_=CheckRehearsalHotbar();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class AdventureHud
{
    internal bool RehearsalCaptionFits(string text,float width,int size)=>Width(_body,text,size)<=width+.01f;
}

public partial class Expedition
{
    protected async Task CheckRehearsalHotbar()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        void Art(int id)
        {
            Need(int.TryParse(dojo!.j.KeyForArt(id),out int key),"Actual bound rehearsal skill missing");
            Tap((Key)((int)Key.Key0+key));
        }
        try
        {
            string file=ProjectSettings.GlobalizePath("user://rehearsal-hotbar.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            var character=Journey.Load(file);character.StartTestRun();
            int index=Array.FindIndex(character.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&character.Study(index)&&character.BankaiUnlocked,"Actual Night Arc parent profile");
            var look=Wardrobe.Starter(1);look.Name="Rehearsal caption QA";
            EnterJourney("",character,look);await Frames();
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            time=20;focus=null;recovery=dodge=0;UpdateHud();
            // Actual existing G path + equipped school, then native button.
            Tap(Key.G);await Frames();Need(panel is PathBook,"Actual G path book");
            var explore=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>
                b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith("Explore ",StringComparison.Ordinal));
            explore.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>
                b.IsVisibleInTree()&&!b.Disabled&&b.Text.Contains("Try at Mirror Lake",StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(10);
            Need(dojo!=null&&dojo.inDojo&&dojo.GetViewport() is SubViewport&&dojo.hud.Rehearsing&&dojo.j.ActiveSchool?.Name=="Night Arc",
                "Actual separately simulated Mirror Lake rehearsal");
            var rehearsal=dojo!;var room=(SubViewport)rehearsal.GetViewport();var hudLive=rehearsal.hud;
            Tap(Key.V);await Frames();Tap(Key.V);await Frames(6);
            Need(rehearsal.Released&&rehearsal.release.Bankai&&hudLive.ReleaseSeconds>0&&
                hudLive.SkillNames.Contains("Black Getsuga Tensho")&&hudLive.SkillNames.Contains("Black Getsuga: Surge"),
                "Actual accepted Bankai skill names, not fabricated captions");
            var ids=hudLive.SkillIds.ToArray();Need(ids.Length==Journey.BarSize&&ids.Contains(11)&&ids.Contains(12),"Actual ten-key rehearsal kit");
            async Task Verify(Vector2I size)
            {
                room.Size=size;await Frames(4);
                var viewport=room.GetVisibleRect().Size;
                Need(viewport.IsEqualApprox(new(size.X,size.Y)),"Actual native SubViewport size");
                var bar=hudLive.BuildSkillBar(viewport);
                Need(!hudLive.CompactAt(viewport)&&bar.Wrapped&&bar.Scale==1&&bar.CenterY==size.Y-78,
                    "Full rehearsal HUD retains its status; only bar wraps at actual size");
                Need(hudLive.Zone.Contains("Mirror lake")&&hudLive.BuildHint.Contains("Reset")&&
                    hudLive.TrainingHint.Contains("Pairs")&&hudLive.Bearing.Contains("No saves")&&hudLive.ReleaseSeconds>0,
                    "Real rehearsal guidance, counters and release retained");
                // Actual center, 35 px ready ring + stroke, bottom notice end,
                // both text baselines + descent/outline and side key columns.
                Need(bar.CenterY-36>bar.Height-115&&bar.CenterY+63+8<bar.Height,"Clear vertical notice/ring and bottom text");
                for(int i=0;i<ids.Length;i++)
                {
                    float x=bar.Center(i,ids.Length).X;
                    Need(x-bar.Pitch/2>=178&&x+bar.Pitch/2<=bar.Width-166&&bar.Pitch>72,
                        "Actual icon/caption cells clear side keys and neighbors");
                    if(ids[i]==0)continue;
                    string title=hudLive.SkillNames[i].Replace("Locked · ","");
                    var caption=hudLive.CompactSkillCaption(title,bar.Pitch-2);
                    Need(caption.Size>=13&&caption.XScale>=.75f&&caption.XScale<=1&&caption.Lines.Length<=2&&
                        caption.Lines.All(s=>hudLive.RehearsalCaptionFits(s,(bar.Pitch-2)/caption.XScale,caption.Size)),
                        "Native measured captions fit without tiny font or overlap");
                    if(ids[i] is 11 or 12)
                    {
                        Need(caption.Lines.Length==2&&!caption.Lines.Any(s=>s.Contains('…'))&&
                            string.Join(" ",caption.Lines)==title,"Both actual special-move titles retain intact words, not mid-word splits");
                        GD.Print($"MIRROR CAPTION {title} → {string.Join(" | ",caption.Lines)} / {caption.Size}px x{caption.XScale:F3}");
                    }
                }
                // Unavoidable long single-word fallback remains measured and
                // lossless across the same actual pitch. Ordinary multiword
                // Black Getsuga above cannot use this escape hatch.
                const string compound="Supercalifragilistic";
                var longWord=hudLive.CompactSkillCaption(compound,bar.Pitch-2);
                Need(longWord.Lines.Length==2&&string.Concat(longWord.Lines)==compound&&longWord.Size>=13&&
                    longWord.XScale>=.75f&&longWord.Lines.All(s=>hudLive.RehearsalCaptionFits(s,(bar.Pitch-2)/longWord.XScale,longWord.Size)),
                    "Unbroken long word fallback stays lossless and inside cell");
                Need(ids.SequenceEqual(hudLive.SkillIds),"No layout-based key rebinding");
                GD.Print($"MIRROR HOTBAR {size.X}x{size.Y} center {bar.CenterY} pitch {bar.Pitch} actual keys {rehearsal.j.KeyForArt(11)}/{rehearsal.j.KeyForArt(12)}");
            }
            await Verify(new(1280,720));
            // Actual native rehearsal combat, not a mocked skill array: the
            // opener and core art prepare the real Night Arc Weave, then the
            // existing finale consumes it. No physics or timing overrides.
            // Mirror Lake deliberately accumulates real accepted damage in
            // dojoDamage instead of subtracting Reflection HP (ApplyDamage).
            var foe=rehearsal.foes[0];int hp=foe.Hp,damageBefore=rehearsal.dojoDamage;
            Art(11);await Frames(29);
            int afterOpener=rehearsal.dojoDamage;
            GD.Print($"MIRROR OPENER damage {damageBefore}->{afterOpener} reflectionHP {hp}->{foe.Hp} cooldown {rehearsal.extraCooldowns[11]:F2} mark {rehearsal.sequence.Left(rehearsal.time):F2} ready {hudLive.SchoolLinkReady}");
            Need(afterOpener>damageBefore&&foe.Hp==hp,"Actual opener increases rehearsal damage without reducing Reflection HP");
            Need(rehearsal.extraCooldowns[11]>0&&rehearsal.sequence.Marked(foe,rehearsal.time)&&!hudLive.SchoolLinkReady,
                "Actual opener cooldown and unready sequence");
            Art(1);await Frames(16);
            int afterCore=rehearsal.dojoDamage;
            GD.Print($"MIRROR CORE damage {afterOpener}->{afterCore} reflectionHP {foe.Hp} cooldown {rehearsal.cooldown[0]:F2} ready {hudLive.SchoolLinkReady}");
            Need(afterCore>afterOpener&&foe.Hp==hp&&rehearsal.cooldown[0]>0,"Actual damaging core art and unchanged Reflection HP");
            Need(hudLive.SchoolLinkReady&&rehearsal.sequence.Marked(foe,rehearsal.time),"Actual core hit makes finale ready");
            await Verify(new(1440,900));
            Need(hudLive.SchoolLinkReady,"Actual ready ring status retained at desktop");
            Art(12);await Frames(2);
            GD.Print($"MIRROR FINALE damage {afterCore}->{rehearsal.dojoDamage} reflectionHP {foe.Hp} pairs {rehearsal.dojoCombos} cooldown {rehearsal.extraCooldowns[12]:F2} ready {hudLive.SchoolLinkReady}");
            Need(rehearsal.dojoDamage>afterCore&&foe.Hp==hp,"Actual finale damage and unchanged Reflection HP");
            Need(rehearsal.dojoCombos==1&&rehearsal.extraCooldowns[12]>0&&!hudLive.SchoolLinkReady&&!rehearsal.sequence.Marked(foe,rehearsal.time),
                "Actual paired finale and existing cooldown/confirmation state");
            await Verify(new(1280,720));
            Need(!hudLive.BuildSkillBar(new(820,620)).Wrapped,"Narrow viewport retains old one-line fallback");
            // Closing through the real game key restores the parent path menu.
            Tap(Key.G);await Frames();Need(dojo==null&&panel is PathBook,"Actual exit restored arsenal");
            GD.Print("REHEARSAL HOTBAR PASS actual 720p/desktop SubViewport, both exact names and live Bankai link; no pixels claimed");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

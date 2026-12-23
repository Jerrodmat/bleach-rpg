using Godot;
using System.IO;
namespace Adventure;

public partial class GraphicsQualityMenuCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/graphics-quality-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless graphics-quality-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckGraphicsQuality();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    readonly record struct QualityCombat(int Damage,float Energy,float Recovery,float Cooldown,float Extra11,
        float Extra12,int Pairs,int ReflectionHp,float Life,float ReleaseTime);
    readonly record struct QualityWarning(int Steps,float Duration,float Windup,bool Ring,Aabb Bounds,Vector3 Position,Vector3 Scale);
    protected async Task CheckGraphicsQuality()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Graphics quality: "+why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        Godot.Button[] Buttons()=>panel?.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&!b.IsQueuedForDeletion()).ToArray()??[];
        async Task Click(string prefix)
        {
            var b=Buttons().Single(x=>x.Text.StartsWith(prefix,StringComparison.Ordinal));
            Need(b.CustomMinimumSize.Y>=42&&b.FocusMode!=Control.FocusModeEnum.None,"actual focusable, sized native row "+prefix);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        bool IsGraphics()=>panel?.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l=>l.Text=="Graphics quality  /  Preview")==true;
        async Task Open()
        {
            if(panel!=null)Tap(Key.Escape);
            Tap(Key.Escape);await Frames();
            await Click("Graphics quality");
            Need(IsGraphics()&&Buttons().Length==4,"actual Esc submenu contains exactly three tiers and Back");
        }
        static (Viewport.Msaa,Viewport.ScreenSpaceAAEnum,bool,bool,Rect2) Unchanged(Viewport v)
            =>(v.Msaa2D,v.ScreenSpaceAA,v.UseTaa,v.UseHdr2D,v.GetVisibleRect());
        async Task<QualityCombat[]> Combat(Expedition r)
        {
            async Task Steps(int n)
            {
                for(int i=0;i<n;i++)
                {
                    await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                    r._PhysicsProcess(1.0/60);
                }
            }
            void Art(int id)
            {
                Need(int.TryParse(r.j.KeyForArt(id),out int key),"actual bound art missing");
                Tap((Key)((int)Key.Key0+key));
            }
            var f=r.foes.Single();int hp=f.Hp;
            r.SetPhysicsProcess(false);Tap(Key.R);if(r.focus==null)Tap(Key.Tab);r.time=20;
            Need(!r.Released&&r.energy==100&&r.dojoDamage==0&&r.focus==f,"real original rehearsal reset");
            QualityCombat Read()=>new(r.dojoDamage,r.energy,r.recovery,r.cooldown[0],r.extraCooldowns[11],
                r.extraCooldowns[12],r.dojoCombos,f.Hp,r.life,r.release.Remaining);
            Tap(Key.V);await Steps(4);Tap(Key.V);await Steps(6);
            Need(r.Released&&r.release.Bankai,"actual accepted V/V Bankai, not injected release flags");
            var trace=new List<QualityCombat>{Read()};
            Art(11);trace.Add(Read());await Steps(29);trace.Add(Read());
            Need(r.dojoDamage>0&&r.extraCooldowns[11]>0&&r.sequence.Marked(f,r.time)&&f.Hp==hp,"actual accepted opener and mark");
            int opener=r.dojoDamage;Art(1);trace.Add(Read());await Steps(16);trace.Add(Read());
            Need(r.dojoDamage>opener&&r.cooldown[0]>0&&r.sequence.Marked(f,r.time)&&f.Hp==hp,"actual core art damage");
            int core=r.dojoDamage;Art(12);trace.Add(Read());await Steps(2);trace.Add(Read());
            Need(r.dojoDamage>core&&r.dojoCombos==1&&r.extraCooldowns[12]>0&&!r.sequence.Marked(f,r.time)&&f.Hp==hp,
                "actual school finale triggers pair and original cooldown");
            Need(trace.Any(t=>t.Energy<100&&t.Recovery>0),"actual paid recovery trace exists");
            return trace.ToArray();
        }
        async Task<QualityWarning> Warning(Expedition r)
        {
            // After the linked pair, exercise the real R/F controls and wait
            // for the ordinary reflection AI to create its actual windup mesh.
            Tap(Key.R);r.time=40;Tap(Key.F);
            Need(r.dojoDuel,"actual spar control");
            var f=r.foes.Single();
            for(int i=1;i<=180;i++)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                r._PhysicsProcess(1.0/60);
                if(f.Windup>0&&f.Warning is {} cue)
                {
                    Need(cue.IsInsideTree()&&cue.IsVisibleInTree()&&cue.Mesh!=null&&f.Duration>0,"actual visible native attack tell");
                    return new(i,f.Duration,f.Windup,f.Ring,cue.Mesh.GetAabb(),cue.Position,cue.Scale);
                }
            }
            throw new InvalidOperationException("No actual reflection warning during spar control.");
        }
        try
        {
            const string flag=GameGraphicsQuality.Switch;
            Need(GameGraphicsQuality.Requested([flag])&&GameGraphicsQuality.Requested([flag,QaCapture.Switch,QaRenderMetricsTape.Switch])&&
                !GameGraphicsQuality.Requested([])&&!GameGraphicsQuality.Requested([flag,flag])&&
                !GameGraphicsQuality.Requested([flag,flag+"=bad"])&&!GameGraphicsQuality.Requested([flag+"=bad"])&&
                !GameGraphicsQuality.Requested([flag,QaDojoMsaa.LegacySwitch])&&!GameGraphicsQuality.Requested([flag,QaDojoMsaa.MatchSwitch])&&
                !GameGraphicsQuality.Requested([flag,QaReleaseWarmup.WaveSwitch])&&!GameGraphicsQuality.Requested([flag,QaReleaseWarmup.CoverSwitch])&&
                !GameGraphicsQuality.Requested([flag,"--qa-release-warmup=invalid"]),
                "exact opt-in, separate PIPE01 and PIPE02, PIPE03 observation still eligible");
            var lower=new GameGraphicsQuality.State(.5f,Viewport.Scaling3DModeEnum.Bilinear,Viewport.Msaa.Disabled,0);
            Need(GameGraphicsQuality.Profile(lower,GameGraphicsQuality.Tier.Balanced)==lower&&
                GameGraphicsQuality.Profile(lower,GameGraphicsQuality.Tier.Low)==lower,"do not increase an existing lower scale/AA/shadow atlas");

            bool enabled=GameGraphicsQuality.Requested(OS.GetCmdlineUserArgs());
            var root=GetTree().Root;
            var original=GameGraphicsQuality.State.Read(root);
            var rootOther=Unchanged(root);
            var window=(root.Size,root.ContentScaleSize,root.ContentScaleFactor,root.ContentScaleMode,root.ContentScaleAspect);
            string[] keys=["rendering/scaling_3d/scale","rendering/scaling_3d/mode","rendering/anti_aliasing/quality/msaa_3d",
                "rendering/anti_aliasing/quality/msaa_2d","rendering/lights_and_shadows/positional_shadow/atlas_size",
                "physics/common/physics_ticks_per_second","physics/common/physics_interpolation"];
            string[] globals=keys.Select(k=>ProjectSettings.GetSetting(k).ToString()).ToArray();
            Need(original.Msaa==Viewport.Msaa.Msaa4X&&Engine.PhysicsTicksPerSecond==60,"exact existing project quality and 60Hz physics");
            void RootOther()
            {
                Need(Unchanged(root)==rootOther&&window==(root.Size,root.ContentScaleSize,root.ContentScaleFactor,root.ContentScaleMode,root.ContentScaleAspect)&&
                    globals.SequenceEqual(keys.Select(k=>ProjectSettings.GetSetting(k).ToString()))&&Engine.PhysicsTicksPerSecond==60,
                    "root full 2D / window / project / combat clock must remain unchanged");
            }
            var prefPath=ProjectSettings.GlobalizePath("user://combat-v1.cfg");
            var prefs=File.Exists(prefPath)?File.ReadAllBytes(prefPath):null;
            void Preferences()=>Need(prefs==null?!File.Exists(prefPath):File.Exists(prefPath)&&prefs.SequenceEqual(File.ReadAllBytes(prefPath)),
                "existing preferences file not written");

            // Actual opening branch previously returned before the lower menu
            // entries. Verify the new entry remains accessible there as well.
            var fresh=Journey.Begin(1);fresh.StartTestRun();EnterJourney("",fresh,Wardrobe.Starter(1));await Frames();
            Need(j.OpeningActive,"actual opening profile");
            Tap(Key.Escape);await Frames();
            Need(Buttons().Any(b=>b.Text.StartsWith("Graphics quality",StringComparison.Ordinal))==enabled,
                "actual opening pause menu visibility matches literal flag");
            if(enabled)
            {
                await Click("Graphics quality");Need(IsGraphics(),"actual opening graphics submenu");
                await Click("Balanced");
                Need(GameGraphicsQuality.State.Read(root)==GameGraphicsQuality.Profile(original,GameGraphicsQuality.Tier.Balanced),
                    "actual selected opening viewport settings");
                RootOther();Preferences();
            }
            else
            {
                Need(GameGraphicsQuality.State.Read(root)==original&&graphicsQuality==null,"ordinary flag-off launch no new settings owner");
                OpenGraphicsQuality();
                Need(!IsGraphics()&&graphicsQuality==null,"ordinary unavailable selection cannot create a graphics session");
            }

            string file=ProjectSettings.GlobalizePath("user://graphics-quality-seed.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            var disk=File.ReadAllBytes(file);
            var character=Journey.Load(file);character.StartTestRun();
            int index=Array.FindIndex(character.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&character.Study(index)&&character.BankaiUnlocked,"actual isolated legal Night Arc");
            EnterJourney("",character,Wardrobe.Starter(1));await Frames(6);
            if(enabled)Need(graphicsQuality?.Selection==GameGraphicsQuality.Tier.Balanced&&
                GameGraphicsQuality.State.Read(root)==GameGraphicsQuality.Profile(original,GameGraphicsQuality.Tier.Balanced),
                "explicit session survives ordinary journey rebuild");
            else Need(graphicsQuality==null&&GameGraphicsQuality.State.Read(root)==original,"ordinary journey no change");
            object Parent()=>new {j.Level,j.Route,j.SchoolIndex,j.BankaiUnlocked,j.Realm,life,energy,time,body.Position,body.Velocity,saveAt};
            var parent=Parent();var parentCooldowns=cooldown.ToArray();
            var cameraFov=camera.Fov;
            var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
            var sunState=(sun.ShadowEnabled,sun.DirectionalShadowMaxDistance,sun.ShadowBlur);
            var portraits=hud.FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(v=>!v.IsQueuedForDeletion()).ToArray();
            Need(portraits.Length>0&&portraits.All(v=>v.Msaa3D==Viewport.Msaa.Msaa4X),"actual preserved portrait render owner");
            var portraitSettings=portraits.Select(v=>(v,GameGraphicsQuality.State.Read(v),Unchanged(v),v.Size)).ToArray();
            void ParentOther()
            {
                RootOther();Preferences();
                Need(parent.Equals(Parent())&&parentCooldowns.SequenceEqual(cooldown)&&camera.Fov==cameraFov&&
                    sunState==(sun.ShadowEnabled,sun.DirectionalShadowMaxDistance,sun.ShadowBlur)&&File.ReadAllBytes(file).SequenceEqual(disk),
                    "parent movement/health/energy/quest/camera/directional shadows and save exact");
                Need(portraitSettings.All(p=>GodotObject.IsInstanceValid(p.v)&&GameGraphicsQuality.State.Read(p.v)==p.Item2&&
                    Unchanged(p.v)==p.Item3&&p.v.Size==p.Item4),"live HUD portrait unchanged");
            }
            QualityCombat[]? control=null;QualityWarning? controlWarning=null;GameGraphicsQuality.State? baseRoom=null;
            (Viewport.Msaa,Viewport.ScreenSpaceAAEnum,bool,bool,Rect2)? roomOther=null;
            ulong lastRoom=0;
            var tiers=enabled?new[]{GameGraphicsQuality.Tier.Quality,GameGraphicsQuality.Tier.Balanced,GameGraphicsQuality.Tier.Low,GameGraphicsQuality.Tier.Quality}:
                new[]{GameGraphicsQuality.Tier.Quality};
            foreach(var tier in tiers)
            {
                if(enabled)
                {
                    await Open();await Click(tier.ToString());
                    Need(IsGraphics()&&Buttons().Single(x=>x.Text.StartsWith(tier.ToString(),StringComparison.Ordinal)).Text.Contains("Selected")&&
                        GameGraphicsQuality.State.Read(root)==GameGraphicsQuality.Profile(original,tier),
                        "actual tier button, selected label and requested root properties "+tier);
                    await Click("Back");Need(Buttons().Any(b=>b.Text.StartsWith("Graphics quality",StringComparison.Ordinal)&&b.Text.EndsWith(tier.ToString())),
                        "actual parent menu displays selected tier");
                    await Click("Resume");Need(panel==null,"actual Resume restores field");
                }
                else if(panel!=null)Tap(Key.Escape);
                ParentOther();
                TrySchool(index);await Frames(6);
                Need(dojo!=null&&dojo.inDojo&&dojo.j.ActiveSchool?.Name=="Night Arc"&&dojo.GetViewport() is SubViewport,
                    "actual native Mirror Lake room");
                var r=dojo!;var room=(SubViewport)r.GetViewport();
                Need(room.GetInstanceId()!=lastRoom&&room.OwnWorld3D&&room.RenderTargetUpdateMode==SubViewport.UpdateMode.Always&&
                    room.Size.X>1&&room.Size.Y>1&&QaMirrorLakeViewport()==room,
                    "new actual room ownership, same GUI display size");
                lastRoom=room.GetInstanceId();
                if(baseRoom==null){baseRoom=GameGraphicsQuality.State.Read(room);roomOther=Unchanged(room);}
                Need(baseRoom.Value.Msaa==Viewport.Msaa.Disabled&&GameGraphicsQuality.State.Read(room)==GameGraphicsQuality.Profile(baseRoom.Value,tier)&&
                    roomOther!.Value==Unchanged(room)&&r.hud.GetViewport()==room,
                    "selected actual room 3D state and unchanged full resolution 2D/hud");
                var result=await Combat(r);
                var warning=await Warning(r);
                if(control==null){control=result;controlWarning=warning;}
                else Need(control.SequenceEqual(result)&&controlWarning!.Value==warning,
                    "actual exact accepted damage, paid SP, recovery, cooldown, release stage and attack-warning geometry/timing across tiers");
                GD.Print($"GRAPHICS QUALITY {tier} root={GameGraphicsQuality.Description(GameGraphicsQuality.State.Read(root))} room={GameGraphicsQuality.Description(GameGraphicsQuality.State.Read(room))} viewport={room.Size} pair damage={result[^1].Damage} SP={result[^1].Energy:F3} recovery={result[^1].Recovery:F3} warning={warning.Duration:F3}s after {warning.Steps} ticks");
                ParentOther();
                Tap(Key.Escape);await Frames(6);
                Need(dojo==null&&!GodotObject.IsInstanceValid(room)&&panel is PathBook,"actual room retires through Escape");
                ParentOther();
            }
            if(enabled)
            {
                Need(graphicsQuality?.Selection==GameGraphicsQuality.Tier.Quality&&GameGraphicsQuality.State.Read(root)==original,
                    "actual Quality restores exact original root state after all settings");
                // Explicit session owner shutdown restore, not a save write.
                await Open();await Click("Low");graphicsQuality!.Restore();
                Need(GameGraphicsQuality.State.Read(root)==original&&graphicsQuality.Selection==GameGraphicsQuality.Tier.Quality,
                    "actual owner restore from Low returns original settings");
            }
            ParentOther();
            GD.Print($"PASS PIPE06 actual flag={(enabled?"on":"off")}, native UI/menu/viewport settings, real combat warning and paired technique authority, full HUD/2D/portraits and original save untouched. GPU/FPS not measured.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}

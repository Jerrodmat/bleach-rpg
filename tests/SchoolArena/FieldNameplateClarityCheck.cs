using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FieldNameplateClarityCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/field-nameplate-test"));
        bool headless=DisplayServer.GetName()=="headless" &&
            Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
        bool gpu=QaCapture.Allowed(OS.GetCmdlineUserArgs(),DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),OS.GetUserDataDir());
        if((!headless&&!gpu)||GetViewport() is not SubViewport)
        {GD.PrintErr("Use isolated nameplate-test profile or actual separate QA viewport preview.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFieldNameplateClarity(gpu);}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFieldNameplateClarity(bool gpu)
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Capture(string filename)
        {
            if(!gpu)return;
            await Frames(8);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var image=GetViewport().GetTexture().GetImage();
            Need(image!=null&&!image.IsEmpty(),filename+" real viewport readback");
            Need(image!.SavePng(ProjectSettings.GlobalizePath("user://"+filename+".png"))==Error.Ok,filename+" screenshot");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://field-nameplate-test-source.json");
            File.WriteAllText(file,"""{"Route":3,"Awakened":true,"Level":3,"Training":3,"OriginStep":3,"Pages":1,"Cleared":0}""");
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(3);Build();
            await Frames();
            Need(!j.OpeningActive&&!inDojo&&!duel&&hud.Visible,"actual ordinary Karakura scene");
            var hunter=foes.First(f=>EnemyProgress.Role(f.WorldId)==EnemyRole.Hunter);
            var sentry=foes.First(f=>EnemyProgress.Role(f.WorldId)==EnemyRole.Sentry);
            foreach(var f in foes.Where(f=>f!=hunter&&f!=sentry)){f.Hp=0;f.A.Root.Hide();}
            body.Position=new Vector3(0,0,-10);body.ResetPhysicsInterpolation();body.Velocity=Vector3.Zero;
            camera.Current=true;camera.GlobalPosition=body.Position+new Vector3(0,3.4f,8);
            camera.LookAt(body.Position+new Vector3(0,1.1f,-3));
            yaw=0;time=20;recovery=dodge=0;
            foreach(var f in new[]{hunter,sentry}){f.A.Tag.Text=FoeName(f);f.Delay=100;f.A.Root.Show();f.A.Tag.Show();}
            // Select with the real controller before creating the matched
            // diagnostic scene; do not manufacture its lock/ring.
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                ClearTownPath(body.Position,body.Position+a*5));
            Need(axis!=Vector3.Zero,"open native selection lane");
            hunter.A.Pos=body.Position+Vector3.Right*80;
            sentry.A.Pos=body.Position+axis*5;
            yaw=Facing(axis);focus=null;ToggleFocus();Track(1f/60);
            Need(focus==sentry&&hunter.A.Tag.Text=="Bell Thief · Hunter"&&sentry.A.Tag.Text=="Bell Thief · Sentry",
                "native scene actual enemy roles/identity");
            var room=(SubViewport)GetViewport();
            void Place(Foe f,Vector2 screen,float depth)
            {
                var delta=camera.ProjectPosition(screen,depth)-f.A.Tag.GlobalPosition;
                f.A.Root.GlobalPosition+=delta;f.A.Root.ResetPhysicsInterpolation();
                Need(camera.UnprojectPosition(f.A.Tag.GlobalPosition).DistanceTo(screen)<.12f,"actual placed native projection");
            }
            Vector2 BoundsSize(Foe f,float pixelSize)
            {
                var tag=f.A.Tag;var font=tag.Font??ThemeDB.FallbackFont;
                var ext=new Vector2(font.GetStringSize(tag.Text,fontSize:tag.FontSize).X+2*tag.OutlineSize+2,
                    font.GetHeight(tag.FontSize)+2*tag.OutlineSize+2);
                var scale=tag.GlobalTransform.Basis.Scale;
                float world=pixelSize*Mathf.Max(Mathf.Abs(scale.X),Mathf.Abs(scale.Y));
                var center=camera.UnprojectPosition(tag.GlobalPosition);
                float x=camera.UnprojectPosition(tag.GlobalPosition+camera.GlobalTransform.Basis.X.Normalized()*world).DistanceTo(center);
                float y=camera.UnprojectPosition(tag.GlobalPosition+camera.GlobalTransform.Basis.Y.Normalized()*world).DistanceTo(center);
                return ext*Mathf.Max(x,y)/AdventureHud.HudScale(camera.GetViewport().GetVisibleRect().Size);
            }
            float GlyphSize(Foe f,Vector2 bounds)
            {
                var tag=f.A.Tag;var font=tag.Font??ThemeDB.FallbackFont;
                return bounds.Y*tag.FontSize/(font.GetHeight(tag.FontSize)+2*tag.OutlineSize+2);
            }
            foreach(var size in new[]{new Vector2I(1280,720),new Vector2I(1440,900),new Vector2I(1920,1080)})
            {
                room.Size=size;await Frames();
                var view=camera.GetViewport().GetVisibleRect().Size;
                Need(view.IsEqualApprox(new Vector2(size.X,size.Y)),"native exact viewport size");
                RestoreIdleNameplate(hunter);RestoreIdleNameplate(sentry);
                // Test reproduces the observed overlapping idle Hunter and distant
                // selected Sentry, not an identical replay of the owner's AI frame.
                UpdateHud();
                float protectedX=(hud.FieldNameplateBounds(view).Objective.Position.X+8)*AdventureHud.HudScale(view);
                Place(hunter,new Vector2(protectedX,view.Y*.13f),4.5f);
                Place(sentry,new Vector2(view.X*.50f,view.Y*.40f),21f);
                reticle!.Position=sentry.A.Pos+Vector3.Up*.065f;UpdateHud();await Frames();
                Need(hud.Tracked!=null&&hud.TargetName.Contains("Sentry")&&hud.TargetDistance>0,
                    "actual target rail and story guide");
                float oldPixel=hunter.A.Tag.PixelSize,farPixel=sentry.A.Tag.PixelSize;
                var oldFill=hunter.A.Tag.Modulate;var oldOutline=hunter.A.Tag.OutlineModulate;
                var oldBounds=BoundsSize(hunter,oldPixel);
                Need(oldBounds.X>100&&oldBounds.Y>24,"old native nameplate oversized");
                Rect2 oldRect=new(camera.UnprojectPosition(hunter.A.Tag.GlobalPosition)/AdventureHud.HudScale(view)-oldBounds*.5f,oldBounds);
                var zones=hud.FieldNameplateBounds(view);
                Need(zones.Opacity(oldRect)==0,"old native name actually crosses protected HUD");
                var oldState=(life,energy,hunter.Hp,sentry.Hp,hunter.Windup,sentry.Windup,focus,hud.TargetName,hud.TargetDistance,hud.Objective,hud.Tracked,reticle?.Visible);
                UpdateFieldNameplates();
                Need(hunter.IdleNameplateLease==FieldNameplatesEnabled,
                    "actual runtime flag dispatch admits only opt-in");
                RestoreIdleNameplate(hunter);RestoreIdleNameplate(sentry);
                Need(hunter.A.Tag.PixelSize==oldPixel&&hunter.A.Tag.Modulate==oldFill&&
                    hunter.A.Tag.OutlineModulate==oldOutline,"flag A/B restore original native properties");
                await Capture($"nameplate-{size.X}x{size.Y}-A-original");
                ApplyFieldNameplates();
                var newBounds=BoundsSize(hunter,hunter.A.Tag.PixelSize);
                Need(hunter.IdleNameplateLease&&hunter.A.Tag.PixelSize<oldPixel&&newBounds.Y<=26.05f&&GlyphSize(hunter,newBounds)>=12,
                    "candidate actual font/actor/camera projected cap");
                Need(hunter.A.Tag.Modulate.A==0&&hunter.A.Tag.OutlineModulate.A==0&&hunter.A.Tag.Visible,
                    "both native fill and outline masked; visibility authority preserved");
                Need(sentry.A.Tag.Visible&&sentry.A.Tag.Modulate.A>0&&sentry.A.Tag.PixelSize<=farPixel,
                    "focused far name kept, never enlarged");
                Need(oldState==(life,energy,hunter.Hp,sentry.Hp,hunter.Windup,sentry.Windup,focus,hud.TargetName,hud.TargetDistance,hud.Objective,hud.Tracked,reticle?.Visible),
                    "no changes to actual target rail/focus/objective, HP, energy, warning clocks");
                await Capture($"nameplate-{size.X}x{size.Y}-B-candidate");
                Place(hunter,new Vector2(view.X*.72f,view.Y*.42f),4.5f);
                ApplyFieldNameplates();
                Need(hunter.A.Tag.Modulate.A==oldFill.A&&hunter.A.Tag.OutlineModulate.A==oldOutline.A&&
                    BoundsSize(hunter,hunter.A.Tag.PixelSize).Y<=26.05f,
                    "same close Hunter's capped idle name returns outside HUD");
                focus=hunter;ApplyFieldNameplates();
                Need(BoundsSize(hunter,hunter.A.Tag.PixelSize).Y<=30.05f&&GlyphSize(hunter,BoundsSize(hunter,hunter.A.Tag.PixelSize))>=14&&
                    BoundsSize(hunter,hunter.A.Tag.PixelSize).Y>newBounds.Y,
                    "focused version has greater hierarchy, no change to focus selection");
                Place(hunter,new Vector2(protectedX,view.Y*.13f),4.5f);
                ApplyFieldNameplates();
                Need(hunter.A.Tag.Modulate.A==0,"selected duplicate name does not invade top HUD either");
                // Existing warning/attack path owns the real cue. The lease
                // must release *before* presentation, leaving exact original size.
                Warn(hunter);TickFoe(hunter,.01f);
                Need(hunter.Windup>0&&hunter.Warning is {Visible:true}&&hunter.A.Tag.Text!=FoeName(hunter),
                    "real native warning/status cue admitted");
                string cue=hunter.A.Tag.Text;float wind=hunter.Windup;var warning=hunter.Warning;
                ApplyFieldNameplates();
                Need(!hunter.IdleNameplateLease&&hunter.A.Tag.PixelSize==oldPixel&&hunter.A.Tag.Modulate==oldFill&&
                    hunter.A.Tag.OutlineModulate==oldOutline&&hunter.A.Tag.Text==cue&&hunter.Windup==wind&&hunter.Warning==warning&&warning is {Visible:true},
                    "native actual warning text, size, color, warning node and clock restored exactly");
                ClearWarning(hunter);hunter.A.Tag.Text=FoeName(hunter);
                focus=sentry;
                ApplyFieldNameplates();
                // Sensing excludes the change; prior alpha/pixel size restored.
                hud.Sensing=true;ApplyFieldNameplates();
                Need(!hunter.IdleNameplateLease&&hunter.A.Tag.PixelSize==oldPixel&&hunter.A.Tag.Modulate==oldFill,
                    "excluded sensing context restores original");
                hud.Sensing=false;
                GD.Print($"FIELD NAMEPLATE {size}: old {oldBounds.X:F1}x{oldBounds.Y:F1}; cap {newBounds.X:F1}x{newBounds.Y:F1}, glyph {GlyphSize(hunter,newBounds):F1}px; runtime flag {FieldNameplatesEnabled}; native cue {cue}; exact target/HP/SP/clock invariant");
            }
            // Heavy guardian and non-foe actor labels are not presentation leases.
            Spawn(body.Position+Vector3.Right*40,true);var heavy=foes.Last();
            var heavyBefore=(heavy.A.Tag.PixelSize,heavy.A.Tag.Modulate,heavy.A.Tag.OutlineModulate,heavy.A.Tag.Visible);
            var mentorBefore=(mentor.Tag.PixelSize,mentor.Tag.Modulate,mentor.Tag.OutlineModulate,mentor.Tag.Visible);
            ApplyFieldNameplates();
            Need(!heavy.IdleNameplateLease&&heavyBefore==(heavy.A.Tag.PixelSize,heavy.A.Tag.Modulate,heavy.A.Tag.OutlineModulate,heavy.A.Tag.Visible)&&
                mentorBefore==(mentor.Tag.PixelSize,mentor.Tag.Modulate,mentor.Tag.OutlineModulate,mentor.Tag.Visible),"heavy guardian/non-foe mentor exclusions unchanged");
            GD.Print("FIELD NAMEPLATE PASS actual 3 viewport sizes, idle name HUD exclusion/cap, focused/far, original live warning and exact target state; GPU readback "+gpu);
            GetTree().Quit();
        }
        catch(Exception exc){GD.PushError(exc.ToString());GetTree().Quit(1);}
    }
}

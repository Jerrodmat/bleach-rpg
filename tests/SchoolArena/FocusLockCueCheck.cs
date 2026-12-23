using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FocusLockCueCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/focus-lock-cue-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated focus-lock-cue-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFocusLockCue();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFocusLockCue()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        void CheckProjection(Foe target,string state)
        {
            float before=energy;int hp=target.Hp;Foe? locked=focus;
            UpdateHud();
            var marker=hud.LockMark;var viewport=camera.GetViewport().GetVisibleRect().Size;
            var screen=camera.UnprojectPosition(FocusVisualAnchor(target));
            Need(marker.Visible&&!marker.Ally&&marker.Center==(screen/AdventureHud.HudScale(viewport)).Round(),state+" actual projected selected foe anchor");
            Need(marker.Radius==12&&marker.Bounds.Size==new Vector2(30,30)&&
                marker.Bounds.Position.X>=340&&marker.Bounds.Position.Y>=145,state+" actual small non-obscuring central geometry");
            Need(focus==locked&&target.Hp==hp&&energy==before&&reticle is {Visible:true},state+" read-only cue and original world lock retained");
            GD.Print($"LOCK MARK {state} actual {marker.Center} in {viewport} targetY {target.A.Pos.Y:F2}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://focus-lock-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3}""");
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames();
            var target=foes[2];foreach(var f in foes.Where(f=>f!=target)){f.Hp=0;f.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
            var axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*5)&&ClearTownPath(origin-a*13,origin+a*5));
            Need(axis!=Vector3.Zero,"Actual open lane/camera geometry");
            target.A.Pos=origin+axis*5;target.Hp=target.Max=100000;target.Delay=100;target.A.Root.Show();
            yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;camera.Current=true;
            camera.GlobalPosition=origin-axis*13+Vector3.Up*3;camera.LookAt(FocusVisualAnchor(target));
            time=20;recovery=dodge=0;focus=null;UpdateHud();
            Need(!hud.LockMark.Visible&&hud.TargetName.Length>0,"Nearby implicit target must not receive explicit lock mark");
            Tap(Key.Tab);Need(focus==target&&reticle is {Visible:true},"Actual bound Tab lock existing ground ring");
            Track(1f/60);CheckProjection(target,"ground explicit Tab");
            var ground=hud.LockMark.Center;
            // Native real offensive key still selects the same foe and deals
            // damage through the existing authority; a visual read is inert.
            Need(int.TryParse(j.KeyForArt(1),out int key),"Actual first action bound");
            int hp=target.Hp;Tap((Key)((int)Key.Key0+key));
            Need(target.Hp<hp&&focus==target,"Actual offensive key still hits selected foe");
            // Exercise the existing actual ordinary launch reaction. Freeze
            // general AI/camera to compare same projection before and after;
            // no target position injection, TickReaction owns vertical motion.
            target.Shove=Vector3.Zero;Lift(target,8.4f);
            for(int k=0;k<15;k++){await Frames(1);time+=1f/60;TickReaction(target,1f/60);Track(1f/60);}
            Need(target.A.InAir&&target.A.Pos.Y>.8f&&focus==target,"Actual launch reaction raises locked foe");
            CheckProjection(target,"airborne launch");Need(hud.LockMark.Center.Y<ground.Y-10,"Actual marker follows raised world anchor");
            // Obstruct camera ray behind the player without blocking the
            // player's authoritative combat path. No cue through geometry;
            // the existing focus and world ring remain untouched.
            var wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0};
            worldActors.AddChild(wall);wall.GlobalPosition=camera.GlobalPosition.Lerp(FocusVisualAnchor(target),.22f);
            wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2.5f,2.5f,2.5f)}});
            await Frames();Need(ClearTownPath(body.Position,target.A.Pos),"Camera occluder must not change actual player-to-foe combat path");
            Track(1f/60);UpdateHud();Need(focus==target&&!hud.LockMark.Visible&&reticle is {Visible:true},"Camera-only occlusion hides bracket but not real lock");
            wall.QueueFree();await Frames(6);CheckProjection(target,"camera path cleared");
            target.A.Rig.VisualRoot.Hide();UpdateHud();Need(!hud.LockMark.Visible&&focus==target,"Hidden orbit visual not revealed by HUD");
            target.A.Rig.VisualRoot.Show();CheckProjection(target,"visible model restored");
            camera.LookAt(camera.GlobalPosition-axis*10);UpdateHud();Need(!hud.LockMark.Visible&&focus==target,"Behind camera never gets an edge arrow");
            camera.LookAt(FocusVisualAnchor(target));CheckProjection(target,"front restored");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(1440,900)})
            {
                var center=AdventureHud.ProjectLockMark(size*.5f,size,true,true);
                var off=AdventureHud.ProjectLockMark(new Vector2(2,size.Y/2),size,false,false);
                Need(center.Visible&&center.Ally&&center.Radius==16&&center.Bounds.Size==new Vector2(38,38)&&!off.Visible,
                    "Actual layout helper preserves distinct ally/heavy marker and hides edge at desktop sizes");
            }
            Tap(Key.Tab);UpdateHud();Need(focus==null&&!hud.LockMark.Visible&&reticle is {Visible:false},"Actual Tab cancel clears both lock presentations");
            GD.Print("FOCUS LOCK CUE PASS actual explicit lock, offensive key, launch, native camera occluder, hidden model, offscreen and cancel; no rendered pixels asserted");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

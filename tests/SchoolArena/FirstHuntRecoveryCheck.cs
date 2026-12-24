using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FirstHuntRecoveryCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/first-hunt-recovery-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated first-hunt-recovery-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFirstHuntRecovery();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFirstHuntRecovery()
    {
        var args=OS.GetCmdlineUserArgs();
        bool enabled=!args.Contains("--legacy-first-hunt-cues");
        bool cameraAccessible=!args.Contains("--legacy-opening-camera-menu");
        int route=args.Contains("--quincy-origin")?2:args.Contains("--hollow-origin")?3:
            args.Contains("--fullbringer-origin")?4:args.Contains("--arrancar-origin")?5:1;
        string stage="setup";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task KeyTap(Key k)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=false});await Frames(2);
        }
        async Task StrikeTap()
        {
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=false});await Frames(2);
        }
        void Place(Vector3 p)
        {
            world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
        }
        void Prepare()
        {
            time+=3;ResetFlow();energy=100;guard=false;recovery=0;dodge=0;Array.Clear(cooldown);
            hud.Message="";
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var start=Journey.Begin(route);var look=Wardrobe.Starter(route);look.Name="First hunt QA";
            string path=characters.Create(start,look)??throw new InvalidOperationException("isolated slot");
            EnterJourney(path,start,look);await Frames();
            stage="opening reduced-camera accessibility";
            byte[] beforeCamera=File.ReadAllBytes(path);
            Need(cinematic,"same Cinematic default on a fresh profile");
            await KeyTap(Key.Escape);
            Button? CameraButton()=>panel?.FindChildren("*","Button",true,false).OfType<Button>()
                .SingleOrDefault(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&b.Text.StartsWith("Camera movement"));
            Need((CameraButton()!=null)==cameraAccessible,"actual opening pause option or explicit legacy rollback");
            if(cameraAccessible)
            {
                var option=CameraButton()!;
                Need(option.Text.Contains("Cinematic"),"unchanged default label");
                option.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
                Need(!cinematic&&CameraButton()!.Text.Contains("Reduced"),"actual native existing reduced preference toggle");
                var stored=new ConfigFile();
                Need(stored.Load(PreferencesPath)==Error.Ok&&!stored.GetValue("combat","cinematic",true).AsBool(),
                    "same persisted combat preference schema");
                cinematic=true;ReadPreferences();
                Need(!cinematic&&beforeCamera.SequenceEqual(File.ReadAllBytes(path)),"read preference again with unchanged character archive");
                CameraButton()!.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
                Need(cinematic&&CameraButton()!.Text.Contains("Cinematic"),"actual existing camera toggle reverses");
            }
            await KeyTap(Key.Escape);Need(panel==null,"native Escape resumes opening");
            GD.Print($"OPENING CAMERA PASS route={route} accessible={cameraAccessible}");
            if(route!=3)
            {
                stage="first real briefing";
                Place(OpeningTarget+Vector3.Back*1.5f);await KeyTap(Key.E);
                var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                    .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&b.Text==(route==1?"Protect the class":"Go after the Hollow"));
                button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
            }
            Need(j.Opening==OpeningStep.Hunt&&foes.Count==1,"real authored first hunt");
            var f=foes.Single();int initial=f.Hp,xp=j.Xp,coins=j.Coins,originStep=j.OriginStep;
            Need(initial==f.Max&&initial>0,"original full-health foe");
            var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left,
                  new Vector3(1,0,1).Normalized(),new Vector3(-1,0,1).Normalized()}
                .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*8,f.A.Pos)&&ClearTownPath(f.A.Pos+v*2,f.A.Pos));
            Need(dir!=Vector3.Zero,"clear original first hunt lane");

            stage="actual Tab and out-of-range LMB";
            Place(f.A.Pos+dir*8);Prepare();yaw=Facing(-dir);await Frames();
            await KeyTap(Key.Tab);Need(focus==f,"actual input selected the live original foe");
            await StrikeTap();
            Need(f.Hp==initial&&j.Opening==OpeningStep.Hunt&&j.Xp==xp&&j.Coins==coins&&j.OriginStep==originStep&&
                pending==null&&recovery>0&&flow.Attacking,
                "the rejected LMB still swings; no hit, redirect, progress or reward");
            Need(enabled?hud.Message.Contains("Out of reach")&&hud.Message.Contains("8.0 m")&&hud.Message.EndsWith("LMB"):
                !hud.Message.Contains("Out of reach"),"actual authoritative range explanation or unchanged default");
            GD.Print("FIRST HUNT RANGE "+hud.Message+" hp="+f.Hp+" recovery="+recovery);

            stage="actual obstruction after lock, same original core rejection";
            Place(f.A.Pos+dir*2);Prepare();yaw=Facing(-dir);await Frames();
            await KeyTap(Key.Tab);Need(focus==f,"actual clear lock before fixture obstacle");
            var wall=new StaticBody3D{CollisionLayer=1,Position=f.A.Pos+dir};
            wall.AddChild(new CollisionShape3D{Position=Vector3.Up,Shape=new BoxShape3D{Size=new(.6f,2.4f,.6f)}});
            AddChild(wall);await Frames(5);
            Need(!ClearTownPath(body.Position,f.A.Pos),"native temporary collision blocks actual chest ray");
            await KeyTap(Key.Key1);
            Need(f.Hp==initial&&energy==100&&cooldown[0]==0&&j.Xp==xp&&j.Coins==coins&&pending==null&&
                j.OriginStep==originStep,"original rejected core art still spends nothing");
            Need(enabled?hud.Message.Contains("Path blocked")&&hud.Message.EndsWith("1"):hud.Message=="Aim at an enemy in range",
                "obstruction explanation or exact old feedback");
            GD.Print("FIRST HUNT OBSTRUCTION "+hud.Message+" hp="+f.Hp+" SP="+energy);

            stage="actual in-range full-health foe combat, then next step";
            RemoveChild(wall);wall.QueueFree();await Frames(5);
            Need(ClearTownPath(body.Position,f.A.Pos),"normal field restored");
            for(int attempt=0;attempt<8&&j.Opening==OpeningStep.Hunt;attempt++)
            {
                Prepare();Place(f.A.Pos+dir*2);yaw=Facing(-dir);await Frames();
                await KeyTap(Key.Tab);Need(focus==f,"live target locked again");
                int hp=f.Hp;await KeyTap(Key.Key1);
                Need(f.Hp<hp,"real original art damaged the untouched live foe");
                Need(!hud.Message.Contains("Out of reach")&&!hud.Message.Contains("Path blocked"),
                    "no false recovery on accepted input");
            }
            Need(j.Opening==OpeningStep.Echo&&j.Coins==coins+5,"original first hunt reward and real next Echo step");
            var saved=ExistingCharacters().Single(s=>s.Path==path).Journey;
            Need(saved.Opening==OpeningStep.Echo&&saved.Coins==j.Coins&&saved.OriginStep==j.OriginStep,
                "normal save transition retained");
            GD.Print($"FIRST HUNT RECOVERY PASS enabled={enabled} route={route} hp={initial}->{f.Hp} next={j.Opening} coins={coins}->{j.Coins}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("First hunt recovery ["+stage+"] "+ex);GetTree().Quit(1);}
    }
}

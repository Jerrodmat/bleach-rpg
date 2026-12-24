using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BorrowedSecondCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/borrowed-second-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated borrowed-second-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBorrowedSecond();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBorrowedSecond()
    {
        bool enabled=OS.GetCmdlineUserArgs().Contains("borrowed-second");
        bool unmastered=OS.GetCmdlineUserArgs().Contains("--unmastered");
        string stage="old legal Fullbringer";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames(2);
        }
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&pred(x));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        bool HasButton(Func<Button,bool> pred)=>panel!=null&&panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&pred(x));
        void Advance(float dt)
        {
            time+=dt;recovery=Mathf.Max(0,recovery-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
        }
        async Task LandAt(Vector3 p)
        {
            world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(3);
            for(int i=0;i<12&&(i==0||!body.IsOnFloor());i++){await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor(),"actual native floor at "+p);
        }
        async Task MeetJun()
        {
            Close();Advance(5.1f);ResetFlow();guard=false;release=new();
            var jun=walkers[0];Need(jun.Person.Name=="Jun","actual Soul Society resident");
            var dir=new[]{Vector3.Right,Vector3.Left,Vector3.Back,Vector3.Forward}
                .FirstOrDefault(d=>ClearTownPath(jun.Model.Pos+d*1.5f,jun.Model.Pos));
            Need(dir!=Vector3.Zero,"actual Jun access");
            await LandAt(jun.Model.Pos+dir*1.5f);
            Need(NearbyResident()==0&&CanReadHere,"actual safe moving resident within E range");
            await Tap(Key.E);
            Need(HasButton(b=>b.Text.Contains("Listen to Jun")||b.Text=="Hear the story again"),"original street conversation remains");
        }
        async Task SetupFight(int id)
        {
            Close();Advance(6.1f);ResetFlow();guard=false;release=new();energy=100;
            var f=foes.Single(x=>x.WorldId==id);
            Need(f.Hp==f.Max&&f.Hp>0&&!Friendly(f),"actual fresh original hostile");
            world.Stream(f.A.Pos,Vector3.Zero);await Frames();
            var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}
                .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2,f.A.Pos));
            Need(dir!=Vector3.Zero,"ordinary native combat lane");
            await LandAt(f.A.Pos+dir*2);yaw=Facing(-dir);player.Root.Rotation=Vector3.Up*yaw;
            await Tap(Key.Tab);Need(focus==f,"actual live first target selection");
        }
        async Task Art(Key key,int index)
        {
            float before=energy;await Tap(key);
            Need(cooldown[index]>0&&energy<before,"actual core input paid SP and started ordinary cooldown");
            Advance(.19f);
        }
        async Task Finisher()
        {
            for(int step=1;step<=3;step++)
            {
                Need(recovery==0&&focus is {Hp:>0},"actual recovery and live target before hit "+step);
                // Native input handler used by the existing precision fixture.
                _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
                Need(pending is {Step:var n,Counter:false}&&n==step&&!flow.Aerial,"real grounded pending strike "+step);
                var hit=pending!;int hp=hit.Target.Hp;
                float toContact=Mathf.Max(0,hit.At-time)+.002f;Advance(toContact);
                var before=(float[])cooldown.Clone();Contact();
                Need(hit.Target.Hp<hp&&flow.Confirmed,"actual accepted damage, no synthetic proof "+step);
                if(step==3)
                    GD.Print($"BORROWED SECOND REWIND {before[0]:0.000},{before[1]:0.000} -> {cooldown[0]:0.000},{cooldown[1]:0.000} HP {hp}->{hit.Target.Hp}");
                Advance(recovery+.002f);await Frames(1);
            }
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://borrowed-second-old.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":3,\"Training\":3,\"OriginStep\":3,\"Pages\":2,\"Realm\":1,\"Cleared\":1,\"Coins\":80,\"Xp\":17,\"Carried\":1,\"MemoriesOfHome\":[0,"+(unmastered?4:5)+",0]}");
            var old=Journey.Load(file);
            Need(old.BorrowedSecondEligible&&old.BorrowedSecond==BorrowedSecondStage.Offered&&old.Treasure==Keepsake.Watch&&
                old.BorrowedSecondWatchReady!=unmastered,"old archive opens with actual learned keepsake and no receipt");
            var look=Wardrobe.Starter(4);look.Name="Borrowed Second QA";
            string path=characters.Create(old,look)??throw new InvalidOperationException("isolated slot");
            EnterJourney(path,old,look);await Frames();Close();

            stage="Jun invitation and prior qualifications";await MeetJun();
            bool HasMentor()=>HasButton(b=>b.Text.Contains(BorrowedSecondTitle));
            Need(HasMentor()==enabled,"actual opt-in E invitation");
            if(enabled)
            {
                await Click(b=>b.Text.Contains(BorrowedSecondTitle));
                Need(HasButton(b=>b.Text=="Accept Jun’s field commission")==!unmastered,"mastered carried Watch required");
                if(unmastered)
                {
                    Need(j.BorrowedSecond==BorrowedSecondStage.Offered&&HasButton(b=>b.Text=="Station Watch · M"),"real M handoff without false acceptance");
                    GD.Print("BORROWED SECOND UNMASTERED PASS");GetTree().Quit();return;
                }
                await Click(b=>b.Text=="Accept Jun’s field commission");
                Need(j.BorrowedSecond==BorrowedSecondStage.Accepted&&j.Coins==80&&j.Xp==17,"real acceptance no prize");
            }
            Close();
            stage="one cooling art negative";await SetupFight(1);
            await Art(Key.Key2,1);await Finisher();
            Need(j.BorrowedSecond==(enabled?BorrowedSecondStage.Accepted:BorrowedSecondStage.Offered),
                "one actual shortened cooldown does not qualify");
            stage="two cooling arts on actual new enemy";await SetupFight(2);
            await Art(Key.Key2,1);await Art(Key.Key1,0);await Finisher();
            Need(j.BorrowedSecond==(enabled?BorrowedSecondStage.Proven:BorrowedSecondStage.Offered),"only enabled actual ground finisher with two spent arts qualifies");
            if(!enabled)
            {
                GD.Print("BORROWED SECOND DEFAULT OFF PASS");GetTree().Quit();return;
            }
            int xp=j.Xp,coins=j.Coins,clear=j.Cleared,att=j.Attunement(Keepsake.Watch);
            var bar=j.EquippedSkills();
            stage="actual J receipt and recognition";Close();await Tap(Key.J);
            Need(HasButton(b=>b.Text.Contains(BorrowedSecondTitle)&&b.Text.Contains("Proven")),"real journal next handoff");
            await MeetJun();await Click(b=>b.Text.Contains(BorrowedSecondTitle));
            await Click(b=>b.Text=="Record the borrowed second");
            Need(j.BorrowedSecond==BorrowedSecondStage.Recognized&&
                walkers[0].Model.Rig.UpperBodyPivot.GetNodeOrNull<Node3D>("BorrowedSecondSeal") is { } mark&&mark.GetChildCount()==3,
                "actual visible watch emblem on Jun");
            Need(j.Xp==xp&&j.Coins==coins&&j.Cleared==clear&&j.Attunement(Keepsake.Watch)==att&&j.EquippedSkills().SequenceEqual(bar),
                "honorary claim changes no advancement or resources");
            var saved=ExistingCharacters().Single(s=>s.Path==path);
            Need(saved.Journey.BorrowedSecond==BorrowedSecondStage.Recognized&&saved.Journey.Xp==xp&&saved.Journey.Coins==coins,
                "old archive receives sole optional durable recognition");
            EnterJourney(path,saved.Journey,saved.Wardrobe);await Frames();Close();await MeetJun();
            Need(HasButton(b=>b.Text=="Remember · "+BorrowedSecondTitle)&&
                walkers[0].Model.Rig.UpperBodyPivot.GetNodeOrNull<Node3D>("BorrowedSecondSeal")!=null,
                "actual reload rebuilt visible badge and recognition dialogue");
            await Click(b=>b.Text=="Remember · "+BorrowedSecondTitle);
            Need(!HasButton(b=>b.Text=="Record the borrowed second")&&j.Coins==coins&&j.Xp==xp,
                "recognition cannot refresh rewards or duplicate receipt");
            GD.Print($"BORROWED SECOND PASS receipt={j.BorrowedSecond} coins={coins} xp={xp} clears={clear} mastery={att}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("Borrowed Second ["+stage+"] "+ex);GetTree().Quit(1);}
    }
}

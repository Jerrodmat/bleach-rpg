using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class PrecisionBountyCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/precision-bounty-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated precision-bounty-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckPrecisionBounty();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckPrecisionBounty()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        bool Has(string value)=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&b.Text==value);
        async Task Click(string value)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&n.Text==value);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task GroundAt(Vector3 point)
        {
            Close();ResetFlow();ResetReiatsu();time+=5;guard=false;ward=recovery=dodge=dash=evadeUntil=0;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;life=MaxLife;energy=100;
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();ClearWarning(f);}
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual safe native ground");
        }
        async Task Board()
        {
            await GroundAt(boardPos+Vector3.Back*1.3f);
            Need(Prompt()=="E Read the job board","Actual job board E prompt");
            await Press(Key.E);Need(panel!=null&&Has("Leave"),"Actual board menu");
        }
        async Task<Foe> Aim(int id)
        {
            await GroundAt(new(0,0,-10));
            var p=body.Position;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .First(v=>ClearTownPath(p,p+v*1.8f));
            var f=foes.Single(x=>x.WorldId==id);
            f.Recover();f.Hp=f.Max=100000;f.A.Root.Show();f.A.Pos=p+axis*1.8f;f.Delay=100;
            yaw=Facing(axis);focus=f;Array.Clear(cooldown);
            Need(Engaged(f)&&!Friendly(f)&&PrecisionPatrolAllowed(f),"Actual eligible hostile patrol "+id);
            return f;
        }
        void Advance(float dt)
        {
            time+=dt;dodge=Mathf.Max(0,dodge-dt);dash=Mathf.Max(0,dash-dt);recovery=Mathf.Max(0,recovery-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
        }
        async Task Witness(Foe f,bool perfect,bool miss=false)
        {
            Warn(f);Need(f.Windup>0&&InsideAttack(f),"Actual hostile attack telegraph covers player");
            if(perfect)f.Windup=.08f; // advance to the final real authored warning window
            else Need(f.Windup>Footwork.Duration,"Actual early warning outside precision window");
            await Press(Key.Shift);
            Need(dodge>0&&(perfect?counterTarget==f&&precisionBountyWitness==f&&flow.CounterUntil>time:
                counterTarget==null&&precisionBountyWitness==null),"Actual Shift precision outcome");
            if(perfect)
            {
                // The real hostile resolve sees the actual dodge still active.
                float hp=life;time+=.1f;TickFoe(f,.1f);
                Need(life==hp,"Actual real warning avoided");
            }
            else ClearWarning(f);
            Advance(dodge+.005f);
            guard=false;
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            Need(pending!=null&&pending.Target==f&&pending.Counter==perfect&&flow.Countering==perfect,"Actual native LMB accepted input");
            int before=f.Hp;
            var original=f.A.Pos;
            if(miss)f.A.Pos=body.Position+(original-body.Position).Normalized()*(pending!.Reach+2);
            Advance(pending!.At-time+.001f);Contact();
            if(miss)f.A.Pos=original;
            Need(miss?f.Hp==before:f.Hp<before&&flow.Confirmed,"Actual contact or miss from real pending strike");
            GD.Print($"PRECISION BOUNTY patrol {f.WorldId} perfect={perfect} miss={miss} HP {before}->{f.Hp} progress={j.Jobs[j.Realm]}");
        }
        async Task Kill(Foe f)
        {
            f.Hp=1;energy=100;recovery=0;cooldown[0]=0;
            Need(int.TryParse(j.KeyForArt(1),out int k),"Actual bound attack art");
            await Press((Key)((int)Key.Key0+k));Need(f.Hp<=0,"Actual terminal core hit");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://precision-bounty-source.json");
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0}""");
            var next=Journey.Load(file);var look=Wardrobe.Starter(4);look.Name="Precision patrol QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated profile");
            EnterJourney(slot,next,look);await Frames();
            await Board();Need(Has("Accept bounty")&&Has("Accept precision patrol")&&j.Jobs[0]==-1,"Actual choice between exclusive assignments");
            await Click("Accept precision patrol");Need(j.PrecisionBounty(0)&&j.Jobs[0]==0,"Actual opt-in alternative");
            await Board();Need(Has("Abandon precision patrol")&&!Has("Accept bounty"),"Actual one active assignment and explicit abandon");
            await Click("Abandon precision patrol");Need(j.Jobs[0]==-1&&!j.PrecisionBounty(0),"Actual abandon clears without reward");
            await Board();await Click("Accept precision patrol");
            var foe=await Aim(1);await Witness(foe,false);Need(j.Jobs[0]==0,"Early dodge and ordinary hit do not prove");
            foe=await Aim(1);await Witness(foe,true,true);Need(j.Jobs[0]==0,"Real precision but missed counter does not prove");
            foe=await Aim(1);await Witness(foe,true);Need(j.Jobs[0]==1&&j.PrecisionPatrolProved(1),"First real same-source accepted counter proves");
            foe=await Aim(1);await Witness(foe,true);Need(j.Jobs[0]==1,"Same patrol cannot count twice");
            foe=await Aim(4);await Kill(foe);Need(j.Jobs[0]==1&&j.Kills==1,"Ordinary real kill gives ordinary hunt progress, never alternative proof");
            var saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.PrecisionBounty(0)&&saved.Journey.Jobs[0]==1&&saved.Journey.PrecisionPatrolProved(1),"Actual alternative archive");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames();
            foe=await Aim(2);await Witness(foe,true);Need(j.Jobs[0]==2&&j.PrecisionPatrolProved(2),"Second distinct live patrol after reload");
            foe=await Aim(3);await Witness(foe,true);Need(j.Jobs[0]==3&&j.PrecisionPatrolProved(3),"Third distinct actual accepted counter completes");
            int xp=j.Xp,coins=j.Coins;
            await Board();Need(Has("Collect reward")&&!Has("Accept bounty")&&!Has("Abandon precision patrol"),"Actual complete receipt offers one collection");
            await Click("Collect reward");Need(j.Xp==xp+36&&j.Coins==coins+18&&j.Jobs[0]==-1&&!j.PrecisionBounty(0),"Exactly original 36 XP/18 coins once");
            await Board();Need(!Has("Collect reward")&&Has("Accept bounty")&&Has("Accept precision patrol"),"Actual completed reward cannot be collected again");
            await Click("Accept bounty");Need(!j.PrecisionBounty(0)&&j.Jobs[0]==0,"Actual original ordinary bounty accepted");
            // Ordinary bounty has its native kill-based authority. Do not
            // call the alternative eligibility helper while preparing it.
            await GroundAt(new(0,0,-10));var p=body.Position;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.First(v=>ClearTownPath(p,p+2*v));
            foe=foes.Single(f=>f.WorldId==2);foe.Recover();foe.Hp=foe.Max=100000;foe.A.Root.Show();foe.A.Pos=p+axis*2;focus=foe;yaw=Facing(axis);
            await Kill(foe);Need(j.Jobs[0]==1&&!j.PrecisionBounty(0),"Original real terminal hit credits normal posting");
            var final=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(!final.PrecisionBounty(0)&&final.Jobs[0]==1,"Actual original normal posting persists");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("PRECISION BOUNTY PASS actual E exclusive/abandon, real timed defense and LMB miss/early/distinct/duplicate, real ordinary kill, reload, exact single normal reward and ordinary posting preserved");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}

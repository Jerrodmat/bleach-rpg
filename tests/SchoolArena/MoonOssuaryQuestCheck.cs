using Godot;
using System.IO;
namespace Adventure;

public partial class MoonOssuaryQuestCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/moon-ossuary-quest-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Moon Ossuary quest profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckMoonOssuaryQuest();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckMoonOssuaryQuest()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Moon Ossuary quest: "+why);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        }
        void StopKeys(){foreach(var key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames();}
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(8);
        }
        async Task WalkTo(Vector3 point)
        {
            float initial=Flat(body.Position-point).Length();
            Need(initial>3.6f&&panel==null,"actual physical approach begins outside E radius");
            for(int k=0;k<1800&&Flat(body.Position-point).Length()>1.2f;k++)
            {yaw=Facing(Flat(point-body.Position));KeyState(Key.W,true);await Frames(1);}
            KeyState(Key.W,false);await Frames(8);
            Need(body.IsOnFloor()&&Near(point),"actual grounded approach to "+point+" from "+initial+"m");
            GD.Print($"MOON OSSUARY actual grounded walk {initial:F1}m -> {point} reached {body.Position}");
        }
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://moon-ossuary-quest-source.json");
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":20,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,true]}""");
            var next=Journey.Load(seed);
            Need(next.ChronicleOpen&&next.Realm==2&&next.ChronicleTotal==0,"existing legal awakened Hueco frontier");
            var look=Wardrobe.Starter(1);look.Name="Moon Ossuary QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,next,look);await Frames(12);Close();
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}
            ResetFlow();ResetReiatsu();focus=null;guard=false;recovery=dodge=ward=dash=0;
            var site=SpiritChronicle.All[8];var anchor=ChroniclePoint(site,0);
            // Only the long journey to this distant cell is staged; every
            // actual story route uses input and existing physics thereafter.
            var start=anchor+Vector3.Back*8;world.Stream(start,Vector3.Zero);body.Position=start+Vector3.Up*.22f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Frames(12);
            Need(body.IsOnFloor()&&ChronicleReady&&ChronicleQuiet&&j.ChronicleStage(8)==0,"actual isolated initial road and unearned trace");
            var mesh=world.GetNode<StaticBody3D>("Block_0_3").GetNode<MeshInstance3D>("ChronicleVista_MoonOssuary");
            using(var data=mesh.Mesh!.SurfaceGetArrays(0))
                Need(data[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length==(MoonOssuaryArchArt.Enabled?10956:5496),"actual optional authored vista in live game");
            int coins=j.Coins,xp=j.Xp,kills=j.Kills,clear=j.Cleared,level=j.Level;
            await WalkTo(anchor);
            Need(NearChronicle()?.Id==8&&ChroniclePrompt().StartsWith("E Investigate"),"actual original E discovery");
            await Tap(Key.E);await Click("Follow the trace");
            Need(j.ChronicleStage(8)==1&&!j.ChroniclePathOpen(8)&&townPin?.Point==ChroniclePoint(site,1),"actual original first pin");
            await WalkTo(ChroniclePoint(site,1));KeyState(Key.Q,true);await Frames(10);KeyState(Key.Q,false);await Frames(8);
            Need(j.ChronicleStage(8)==1&&chronicleScan==-1,"actual interrupted held Q cannot claim progress");
            KeyState(Key.Q,true);
            for(int i=0;i<100&&j.ChronicleStage(8)!=2;i++)await Frames(1);
            KeyState(Key.Q,false);await Frames();
            Need(j.ChronicleStage(8)==2&&townPin?.Point==ChroniclePoint(site,2)&&!j.ChroniclePathOpen(8),"actual sustained Q and correct final marker");
            await WalkTo(ChroniclePoint(site,2));await Tap(Key.E);await Click(site.Choices[(site.Correct+1)%3]);
            Need(j.ChronicleStage(8)==2&&j.Coins==coins&&j.Xp==xp&&!j.ChroniclePathOpen(8),"actual incorrect bowl answer rejected");
            await Click(site.Choices[site.Correct]);
            Need(j.ChronicleStage(8)==3&&j.ChroniclePathOpen(8)&&j.ChronicleCount(2)==1&&j.Coins==coins+8&&j.Xp==xp+18&&
                j.Level==level&&j.Kills==kills&&j.Cleared==clear&&townPin==null,"actual unchanged one-time original refuge reward only");
            await Click("Return to field");
            Need(ChronicleRefuge(body.Position)&&FieldAtPlayer().Healing==8&&FieldAtPlayer().Regen==2,"actual native restored refuge");
            await Tap(Key.E);await Click("Return to field");
            Need(j.Coins==coins+8&&j.Xp==xp+18&&ExistingCharacters().Single(s=>s.Path==slot).Journey.ChronicleStage(8)==3&&
                ExistingCharacters().Single(s=>s.Path==slot).Journey.Coins==coins+8,"actual durable memory and no duplicate reward");
            StopKeys();SetPhysicsProcess(false);
            GD.Print("MOON OSSUARY QUEST PASS: actual physical discovery/trace/refuge route, E, interrupted/complete held Q, wrong/right bowl memory, +8 coins/+18 XP exactly once, real healing/refuge and archive.");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
            audio.QueueFree();await Frames(6);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{StopKeys();}
    }
}

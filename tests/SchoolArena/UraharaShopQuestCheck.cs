using Godot;
using System.IO;
namespace Adventure;

public partial class UraharaShopQuestCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/urahara-shop-quest-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Urahara Shop quest profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckUraharaShopQuest();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}
public partial class Expedition
{
    protected async Task CheckUraharaShopQuest()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Urahara Shop quest: "+why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        async Task Click(string value)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&b.Text==value);
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://urahara-shop-quest-source.json");
            File.WriteAllText(seed,"""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":1,"Cleared":2,"Realm":0}""");
            var next=Journey.Load(seed);
            Need(next.Route==2&&next.Awakened&&!next.OpeningActive&&next.ChimeStep==0,"legal isolated existing story state");
            var look=Wardrobe.Starter(2);look.Name="Urahara Shop QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.A.Root.Hide();}
            Need(ShopCounter==UraharaShopFrontArtCheck.Counter&&j.ChimeStep==0&&panel==null&&
                (world.GetNode<StaticBody3D>("Architecture").GetNodeOrNull<MeshInstance3D>("UraharaShopCraftedFront")!=null)==UraharaShopFrontArt.Enabled,
                "actual owner, exact original quest coordinate and literal optional facade mode");
            var start=UraharaShopFrontArtCheck.Road;
            world.Stream(start,Vector3.Zero);body.Position=start;body.ResetPhysicsInterpolation();
            for(int k=0;k<6;k++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
            Need(body.IsOnFloor()&&NearbyChime()==-1,"standing on west road outside real counter interaction");
            int coins=j.Coins,xp=j.Xp;
            for(int k=0;k<360&&body.Position.Z<ShopCounter.Z;k++)
            {
                await Frames(1);body.Velocity=new(0,-3,6);body.MoveAndSlide();
                Need(body.IsOnFloor()&&j.ChimeStep==0,"actual grounded walk, no artificial quest progress");
            }
            body.Velocity=Vector3.Zero;UpdateHud();
            Need(body.Position.DistanceTo(ShopCounter)<.19f&&NearbyChime()==0&&Prompt()=="E Ring the counter bell",
                "actual physical door-to-counter journey and original E prompt");
            await Press(Key.E);await Click("Take the paper strip");
            Need(j.ChimeStep==1&&j.Coins==coins&&j.Xp==xp&&townPin is {} pin&&pin.Point==SchoolChime&&
                ExistingCharacters().Single(s=>s.Path==slot).Journey.ChimeStep==1,"actual unchanged first story reward/pin/save");
            await Press(Key.E);
            Need(panel!=null&&!panel.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>b.IsVisibleInTree()&&b.Text=="Take the paper strip"),
                "actual story cannot repeat first interaction");
            await Click("Leave");Need(j.ChimeStep==1&&j.Coins==coins&&j.Xp==xp,"no duplicate quest rewards");
            GD.Print("URAHARA SHOP QUEST PASS: actual grounded player path from west road through green curtains, E counter bell, original paper strip, next school pin, persist step exactly once and no changed reward.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{audio.Free();}
    }
}

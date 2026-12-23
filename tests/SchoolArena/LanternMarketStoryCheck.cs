using Godot;
using System.IO;
namespace Adventure;

public partial class LanternMarketStoryCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/lantern-market-story-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated lantern market story profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckLanternMarketStory();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckLanternMarketStory()
    {
        static void Need(bool ok,string why){if(!ok)throw new Exception("Lantern market story: "+why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Click(string label)
        {
            Need(panel!=null,"actual menu "+label);
            var buttons=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text==label).ToArray();
            Need(buttons.Length==1,"actual unique menu choice "+label);
            buttons[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task Place(Vector3 p)
        {
            // Navigation-only staging; physical approach paths are verified
            // separately with the native capsule in LanternMarketYaguraCheck.
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(p,Vector3.Zero);await Frames();
        }
        async Task SilenceWorld()
        {
            if(world==null)return;
            foreach(var p in world.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {p.Stop();p.Stream=null;}
            foreach(var p in world.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {p.Stop();p.Stream=null;}
            ulong began=Time.GetTicksMsec();int n=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
            while(n<4||Time.GetTicksMsec()-began<250);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;int tested=0;
            foreach(bool pack in new[]{false,true})
            {
                j=new Journey();j.Choose(3);j.StartTestRun();wardrobe=Wardrobe.Starter(3);Build();
                if(tested==0)SetupNetwork();
                await Frames(6);
                foreach(var foe in foes){foe.Hp=0;foe.A.Root.Hide();}
                var primary=(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter);
                Need(j.PersonalEcho==OriginEcho.Supper&&j.EchoProgress==0&&j.EchoResult==null&&j.TownVisits==0,
                    "actual original Hollow optional trail, no premature stamp");
                for(int i=0;i<3;i++)
                {
                    Vector3 expected=new(-36,0,-77-8*i);
                    Need(EchoSite==expected&&originEchoProp!.Position==expected,"actual authored north avenue story anchor");
                    await Place(expected);
                    Need(NearOriginEcho&&CanReadHere,"actual native optional story prompt at physical destination");
                    Interact();await Frames();
                    Click(new[]{"Taste the salt","Pick up the rice","Lift the plum stone"}[i]);await Frames();
                    Need(j.EchoProgress==i+1&&j.EchoResult==null,"actual accepted stage-specific clue");
                    if(i<2){Click("Follow the trail");await Frames();}
                }
                var choice=pack?OriginEcho.Supper.Second:OriginEcho.Supper.First;
                Click(choice.Action+"   /   "+choice.Sign);await Frames();
                Need(j.EchoResult?.Mark==(pack?EchoMark.Pack:EchoMark.Bowl)&&
                    originEchoProp!.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is CylinderMesh)==(pack?6:1),
                    "actual original single/six bowls visual and permanent received choice");
                Click("Leave");await Frames();
                await Place(StampSites[1].Point);
                var stage=world.GetNode<StaticBody3D>("Block_0_-1");
                Need(StampSites[1].Point==new Vector3(-36,0,-101)&&NearbyStamp()==1&&
                    (stage.GetNodeOrNull<Node3D>("LanternMarketYagura")!=null)==LanternMarketYaguraArt.Enabled,
                    "actual original stamp beside old or optional sculpted stage");
                Interact();await Frames();Click("Answer the taiko");await Frames();
                Need(j.TownVisits==1&&j.VisitedTownSite(1)&&primary==(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter),
                    "actual one old stamp with no early economy/main reward");
                Interact();await Frames();Click("Replay   ·   Answer the taiko");await Frames();
                Need(j.TownVisits==1&&primary==(j.Coins,j.Xp,j.Kills,j.Cleared,j.StoryChapter),
                    "actual replay cannot create extra reward or stamp");
                Need(j.EchoResult?.Mark==(pack?EchoMark.Pack:EchoMark.Bowl),"actual branch remains permanent");
                tested++;await SilenceWorld();
            }
            GD.Print("PASS LANTERN MARKET STORY 2/2 actual Salt/Rice/Plum interactions, true bowl/pack choice, stamp/replay original no extra reward; physical approaches verified separately.");
            GetTree().Quit();
        }
        catch(Exception ex){await SilenceWorld();GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

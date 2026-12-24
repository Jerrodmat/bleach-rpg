using Godot;
using System.IO;

namespace Adventure;

public partial class FoldedSkyCheck:Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/folded-sky-test"));
        string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Use an isolated folded-sky-test headless profile.");GetTree().Quit(1);return;}
        Callable.From(()=>{_=CheckFoldedSky();}).CallDeferred();
    }

    public override void _PhysicsProcess(double delta)
    {
        PinSkyCheckOpponents();
        base._PhysicsProcess(delta);
    }
}

public partial class Expedition
{
    // Keep two ordinary targets still for reproducible ranges. The actual
    // player, release clock, control dispatch, payments and damage run intact.
    protected void PinSkyCheckOpponents()
    {
        foreach(var f in foes)
            if(f.Hp>0){f.Stun=5;f.Brace=5;f.Shove=Vector3.Zero;f.Vertical=0;}
    }

    protected async Task CheckFoldedSky()
    {
        bool tithe=OS.GetCmdlineUserArgs().Contains("sky-tithe-qa");
        var letter=tithe?Schrift.Tithe:Schrift.Horizon;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=1)
        {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void SetKey(Key key,bool pressed)=>Input.ParseInputEvent(
            new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        async Task Tap(Key key){SetKey(key,true);await Frames(2);SetKey(key,false);await Frames(3);}
        async Task Wait(Func<bool> ready,int frames,string why)
        {
            for(int i=0;i<frames&&!ready();i++)await Frames();
            Need(ready(),why);
        }
        async Task Walk(Key key,Func<bool> there)
        {
            SetKey(key,true);
            try{await Wait(there,210,"W/S movement stopped at "+body.Position);}
            finally{SetKey(key,false);}
            await Frames(10);
            Need(body.IsOnFloor(),"actual grounded slide");
        }
        async Task Shot(int art,Foe target)
        {
            await Wait(()=>cooldown[art-1]<=0&&recovery<=0,340,"ordinary cooldown did not expire");
            int hp=target.Hp;
            await Tap(art==1?Key.Key1:Key.Key2);
            Need(target.Hp<hp&&cooldown[art-1]>0,$"missing paid hostile contact {art} at {time} {body.Position}");
        }
        bool Has(string name)=>panel!=null&&panel.FindChildren(name,"",true,false).Count==1;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // Only returning prerequisites are seeded. No challenge marks,
            // ability charge or credits are constructed by this driver.
            string file=ProjectSettings.GlobalizePath("user://folded-sky-prerequisites.json");
            File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":10,"Training":3,"OriginStep":3,"Pages":2,"Cleared":3,"SurveyRank":2,"LongShots":3,"RainHits":3,"Coins":35,"Xp":13}""");
            var next=Journey.Load(file);
            Need(next.EquipSchrift(letter)&&next.CanFoldSky&&next.SkyPageBlank,"post-survey profile");
            var look=Wardrobe.Starter(2);look.Name="Iori QA";
            var path=characters.Create(next,look)??throw new InvalidOperationException("isolated slot");
            Journey Read()=>ExistingCharacters().Single(x=>x.Path==path).Journey;
            EnterJourney(path,next,look);
            var foe=foes[2];var spare=foes[3];
            foreach(var other in foes){other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-3);
            world.Stream(origin,Vector3.Zero);
            body.Position=origin+Vector3.Up*.15f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            yaw=0;SetPhysicsProcess(true);await Frames(18);
            Need(body.IsOnFloor()&&ClearTownPath(origin,origin+Vector3.Forward*16),"open ground lane");
            await Tap(Key.M);
            if(!FoldedSkyEnabled)
            {
                Need(panel?.Name=="SchriftLedger"&&Has("SchriftGrid")&&Has("SchriftCardHorizon")&&
                    Has("SchriftEquipTithe")&&!Has("FoldedSkyCard")&&!Has("FoldedSkyToggle")&&!SkyArmed,
                    "ordinary M ledger and no offer at default launch");
                await Tap(Key.Escape);
                Need(panel==null&&SaveCharacter()&&Read().CurrentSchrift==letter&&Read().SkyPageBlank&&
                    !File.ReadAllText(path).Contains("FoldedSkyInk"),"unchanged ordinary archive shape");
                GD.Print("FOLDED SKY DEFAULT OFF PASS · original M ledger · no offer · no sky save field");
                GetTree().Quit();return;
            }
            Need(panel?.Name=="SchriftLedger"&&Has("FoldedSkySequence"),"actual M offer");
            var toggle=panel!.FindChildren("FoldedSkyToggle","Button",true,false).OfType<Button>().Single();
            Need(!toggle.Disabled,"voluntary assignment is available");
            toggle.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(4);
            Need(panel==null&&SkyArmed,"accepted at M");
            void Place(Foe target,Vector3 point)
            {
                target.Recover();target.A.Pos=point;target.A.Root.Show();
                target.Hp=target.Max=100000;target.Delay=100;
            }
            Place(foe,origin+Vector3.Forward*16);
            float Range()=>body.Position.DistanceTo(foe.A.Pos);
            Need(release.Charge==0,"no free release");
            for(int n=0;n<5;n++)await Shot(1,foe);
            Need(release.Charge==100&&skyWatch!.Run.Marks==0,"paid live charge before wings");
            await Wait(()=>cooldown[0]<=0&&recovery<=0,160,"star cooldown");
            if(tithe)await Walk(Key.W,()=>Range()<=5);
            await Tap(Key.V);Need(Released&&!release.Vollstandig,"bow");
            await Tap(Key.V);Need(release.FinalForm,"Final Form");
            await Tap(Key.V);Need(release.Vollstandig,"wings");
            int first=tithe?2:1;
            await Shot(first,foe);
            var watch=skyWatch!;
            Need(watch.Run.Marks==1&&watch.Ring.Visible,"first payment and return ring");
            if(!tithe)
            {
                await Tap(Key.M);
                Need(watch.Run.Marks==0&&!watch.Ring.Visible,"menu tears the line");
                await Tap(Key.Escape);
                await Shot(first,foe);
                Need(watch.Run.Marks==1,"new first shot after menu");
            }
            var start=body.Position;
            Place(spare,Flat(start)+Vector3.Forward*(tithe?15:3));
            await Shot(3-first,spare);
            Need(Flat(body.Position-start).Length()<.1f&&watch.Run.Marks==1,"secondary range alone cannot fold");
            spare.Hp=0;spare.Respawn=9999;spare.A.Root.Hide();
            if(tithe)await Walk(Key.S,()=>Range()>=15.5f);
            else await Walk(Key.W,()=>Range()<=5);
            var turn=body.Position;
            await Shot(3-first,foe);
            Need(watch.Run.Marks==2&&Flat(turn-start).Length()>=6,"second payment after actual movement");
            if(tithe)await Walk(Key.W,()=>Range()<=5);
            else await Walk(Key.S,()=>Range()>=15.5f);
            Need(Flat(body.Position-start).Length()<3&&Flat(body.Position-turn).Length()>=6,"actual folded return");
            await Shot(first,foe);
            Need(release.Vollstandig&&j.FoldedSky==letter&&!SkyArmed,"commit before expiry");
            Need(Read().FoldedSky==letter,"live completion saved through Progress");
            Need((j.Xp,j.Level,j.Coins,j.Cleared)==(13,10,35,3),"no added rewards");
            FoldedSkyEnabled=false;await Tap(Key.M);
            Need(panel?.Name=="SchriftLedger"&&!Has("FoldedSkyCard"),"opt-out hides the feature");
            await Tap(Key.Escape);
            Need(SaveCharacter()&&Read().FoldedSky==letter,"flag-off write retained ink");
            SetPhysicsProcess(false);
            FoldedSkyEnabled=true;
            EnterJourney(path,Read(),look);await Frames(6);
            await Tap(Key.M);
            Need(Has("FoldedSkyEnding")&&Has(tithe?"FoldedLanternFerry":"FoldedRoofRoad")&&!Has("FoldedSkyToggle"),
                "branch drawing and no replay after re-entry");
            GD.Print($"FOLDED SKY PASS {letter} · live V×3 · range swap rejected · {start} → {turn} → return · saved after opt-out");
            GetTree().Quit();
        }
        catch(Exception e)
        {
            SetKey(Key.W,false);SetKey(Key.S,false);
            GD.PrintErr($"FOLDED SKY FAIL {letter} at {time} s, body {body.Position}, marks {skyWatch?.Run.Marks}: {e}");
            GetTree().Quit(1);
        }
    }
}

using Godot;
using System.IO;
using System.Text.Json;

namespace Adventure;

public partial class PetalBreakCheck:Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/petal-break-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Isolated petal-break-test profile required.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckPetalBreak();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckPetalBreak()
    {
        var args=OS.GetCmdlineUserArgs();
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Wait(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int limit,string why)
        {
            for(int i=0;i<limit&&!done();i++)await Wait(1);
            Need(done(),why+" at "+body.Position+" HP "+life+" charge "+release.Charge);
        }
        static void Move(bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.W,Pressed=pressed});
        void Tap(Key key)
        {
            foreach(bool press in new[]{true,false})
            {
                using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=press};_UnhandledInput(e);
            }
        }
        void Swing()
        {
            foreach(bool press in new[]{true,false})
            {
                using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=press};_UnhandledInput(e);
            }
        }
        Button[] Rows(string label)=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(label,StringComparison.Ordinal)).ToArray();
        async Task Click(string label)
        {
            Need(Rows(label).Length==1,label);
            Rows(label)[0].EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        bool first=args.Contains("--petal-first"),unproven=args.Contains("--petal-student"),
            shikai=args.Contains("--petal-shikai"),skip=args.Contains("--petal-walk");
        const string offer="Petal Break   /";
        async Task Board(){Tap(Key.I);await Wait();await Click("South raid");}
        async Task Call(){await Click(offer);await Click("Call for Petal Break");}
        async Task WalkTo(Vector3 point,float near)
        {
            if(focus!=null)Tap(Key.Tab);
            Need(panel==null&&focus==null,"manual steering");
            Move(true);
            for(int n=0;n<165&&Flat(point-body.Position).Length()>near;n++){
                yaw=Facing(Flat(point-body.Position));await Wait(1);
            }
            Move(false);await Wait(5);
            Need(!InFlight&&Flat(point-body.Position).Length()<near+.65f,"reach "+point+" from "+body.Position);
        }
        try
        {
            string file=ProjectSettings.GlobalizePath("user://orchid.json");
            File.WriteAllText(file,JsonSerializer.Serialize(new{
                Route=1,Training=3,Awakened=true,Level=16,OriginStep=3,Realm=2,Pages=4,Cleared=3,
                BellflowerRank=3,BladeQuestStarted=true,BladeProofs=7,BladePact=true,
                SelectedSchool="Orchid Rain",ProvenSchools=unproven?Array.Empty<string>():new[]{"Orchid Rain"},
                RaidFlags=first?0:4,RaidWins=first?0:1,Coins=120,Uses=new[]{50,50,50,50},Casts=new[]{15,15,15,15}
            }));
            var state=Journey.Load(file);
            Need(state.Equip(new(0,0,0,2),default,false)&&(state.KeyForArt(11)=="5"||state.BindSkill(4,11))&&(state.KeyForArt(12)=="6"||state.BindSkill(5,12)),"bind pair");
            var look=Wardrobe.Starter(1);look.Name="Orchid";
            var slot=characters.Create(state,look)??throw new InvalidOperationException("QA slot");
            EnterJourney(slot,state,look);await Wait(15);
            Need(j.BankaiUnlocked&&j.RaidCleared!=first&&j.KeyForArt(11)=="5"&&j.KeyForArt(12)=="6","save seed");
            // Only the long road is staged. Walk through the boundary, both plates and all checks.
            var road=RaidSite+Vector3.Left*12;
            world.Stream(road,Vector3.Zero);body.Position=road;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();await Wait(12);
            await Board();
            if(!args.Contains("petal-break")||first||unproven){
                Need(Rows(offer).Length==0&&Rows("Call the Bell Eater").Length==1&&petalRead==null,"ordinary raid only");
                GD.Print(first?"PETAL FIRST PASS":unproven?"PETAL STUDENT PASS":"PETAL OFF PASS");
                GetTree().Quit();return;
            }
            await Call();
            var run=petalRead??throw new InvalidOperationException("trial absent");
            var boss=raidBoss??throw new InvalidOperationException("no Bell Eater");
            Need(raid.Responsive&&boss.Hp==1780&&release.Charge==0&&!Released&&energy==100,"ordinary fresh call");
            await WalkTo(SealSite(0),.65f);Need(raid.Lights==1,"west plate");
            await WalkTo(SealSite(1),.65f);Need(raid.Phase==RaidPhase.Retreat,"east plate");
            await WalkTo(RaidSite+Vector3.Right*6.5f,.35f);
            await Until(()=>raid.Phase==RaidPhase.Exposed,135,"first opening");
            Need(!run.Open&&life==MaxLife,"retreat cannot arm");
            await WalkTo(RaidSite,1.35f);
            for(int n=0;n<8&&release.Charge<100;n++){
                await Until(()=>recovery<=0,45,"blade ready");
                Need(raid.Phase==RaidPhase.Exposed&&Closest(3.5f)==boss,"live opening");
                yaw=Facing(Flat(RaidSite-body.Position));int hp=boss.Hp;
                Swing();await Until(()=>boss.Hp<hp,32,"live sword hit");
            }
            Need(release.Charge==100&&!raid.Second,"charge before gate");
            await Until(()=>raid.Phase==RaidPhase.Gather,300,"gather");
            await WalkTo(RaidSite,1.1f);
            Tap(Key.V);await Wait();if(!shikai){Tap(Key.V);await Wait();}
            Need(Released&&release.Bankai!=shikai,"real releases");
            await Until(()=>run.Open,140,"grounded center");
            int before=boss.Hp;
            Tap(Key.Key5);await Wait();
            Need(boss.Hp<before&&extraCooldowns[11]>0&&!raid.Second,"real Petal Storm contact");
            if(shikai){
                Need(!run.Spread&&!run.Won&&run.Miss=="Need Bankai","Shikai refused");
                Tap(Key.V);await Wait();
                Need(release.Bankai&&!run.Open,"late shift cannot backdate");
                GD.Print("PETAL SHIKAI PASS");GetTree().Quit();return;
            }
            Need(run.Spread&&!playSpent,"Storm armed");
            await Until(()=>recovery<=0,35,"orbit");
            if(!skip){
                Tap(Key.Key5);await Wait(14);
                Need(playSpent&&PetalGap>3,"real leap back");
            }
            var direction=Flat(body.Position-RaidSite).Normalized();
            Need(direction!=Vector3.Zero,"outward route");
            await WalkTo(RaidSite+direction*9.5f,.5f);
            yaw=Facing(Flat(RaidSite-body.Position));before=boss.Hp;
            Need(run.Open&&raid.Phase==RaidPhase.Exposed&&PetalGap is >=8 and <=11&&Closest(18,true)==boss,"outer aim");
            Tap(Key.Key6);await Wait();
            Need(boss.Hp<before&&extraCooldowns[12]>0&&run.Won!=skip,"actual ranged finale");
            Need(hud.Objective.Contains(skip?"No recast":"Petal Break complete"),"outcome on HUD");
            await Board();await Click("End raid");
            Need(petalRead==null&&!RaidActive&&j.RaidWins==1&&j.Coins==120,"no award");
            await Board();await Call();
            Need(petalRead is {Won:false,Open:false}&&petalRead!=run&&raidBoss!=boss,"fresh replay");
            await Board();await Click("End raid");
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Wait(15);
            Need(j.CanReadPetals&&!RaidActive&&petalRead==null&&j.RaidWins==1&&j.Coins==120,"clean reload");
            GD.Print(skip?"PETAL WALK PASS":"PETAL BREAK PASS");GetTree().Quit();
        }
        catch(Exception e){Move(false);GD.PrintErr("PETAL FAIL "+e);GetTree().Quit(1);}
    }
}

using Godot;
using System.IO;
namespace Adventure;

public partial class PaperEaterRushCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/paper-eater-rush-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless Paper-eater rush profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(CheckPaperEaterRush).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckPaperEaterRush()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Paper-eater rush: "+why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)=>_UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
        void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
        void Tick(Foe f)
        {
            // Real native encounter, warning and impact path. Player's
            // existing cooldown clock advances at the same 60 Hz step.
            time+=dt;recovery=Mathf.Max(0,recovery-dt);dodge=Mathf.Max(0,dodge-dt);ward=Mathf.Max(0,ward-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
            TickFoe(f,dt);
        }
        async Task RMB(bool down)
        {
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=down});
            await Frames(2);
            Need(Input.IsMouseButtonPressed(MouseButton.Right)==down,"actual held native guard input");
            guard=down&&energy>0&&dodge<=0;
            if(down)GuardCancel(); // same real input action, with held guard state
        }
        Vector3[] dirs=[Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right,
            new Vector3(1,0,1).Normalized(),new Vector3(-1,0,1).Normalized(),
            new Vector3(1,0,-1).Normalized(),new Vector3(-1,0,-1).Normalized()];
        (Vector3 Forward,Vector3 Side) Lane(Vector3 origin,bool needSide)
        {
            foreach(var forward in dirs)
            foreach(int sign in new[]{1,-1})
            {
                var target=origin+forward*4.2f;var side=forward.Cross(Vector3.Up)*sign;
                if(!ClearTownPath(origin,target)||!ClearPhysicalMovementSegment(origin,target))continue;
                if(needSide&&(!ClearPhysicalMovementSegment(target,target+side*5.5f)||
                    !ClearTownPath(origin,target+side*5.5f)))continue;
                return(forward,side);
            }
            throw new InvalidOperationException("No real unobstructed authored midrange lane at "+origin);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();

            (int Route,string Case)[] cases=[(1,"hit"),(2,"hit"),(3,"hit"),(4,"hit"),(5,"hit"),
                (2,"sidestep"),(4,"guard"),(2,"rescue"),(2,"fed"),(3,"retry"),(2,"listening"),(3,"first_hunt")];
            int tested=0;
            foreach(var item in cases)
            {
                bool first=item.Case=="first_hunt",listening=item.Case=="listening";
                var source=Journey.Begin(item.Route);source.StartTestRun();
                var look=Wardrobe.Starter(item.Route);look.Name="Paper-eater native "+item.Route;
                EnterJourney("",source,look);await Frames(4);
                if(j.Opening==OpeningStep.Briefing)
                {
                    Place(OpeningTarget+Vector3.Back*1.5f);
                    Tap(Key.E);await Frames();
                    var briefing=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                        .Single(b=>b.Text is "Protect the class" or "Go after the Hollow");
                    briefing.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
                }
                Need(j.Opening==OpeningStep.Hunt&&foes.Single(f=>f.Hp>0).WorldId==1,"actual original first hunt");
                var f=foes.Single(f=>f.Hp>0);
                if(!first)
                {
                    // Controlled final HP, real ordinary player art and
                    // original first-hunt reward before the actual choice.
                    var approach=dirs.First(v=>ClearTownPath(f.A.Pos+v*2,f.A.Pos));
                    Place(f.A.Pos+approach*2);focus=f;yaw=Facing(-approach);
                    int priorCoins=j.Coins;f.Hp=1;energy=100;recovery=dodge=0;guard=false;cooldown[0]=0;
                    Tap(Key.Key1);
                    Need(j.Opening==OpeningStep.Echo&&j.StoryChapter==0&&j.Coins==priorCoins+5,"actual first-hunt kill and original reward");
                    Place(OpeningTarget+Vector3.Back*1.5f);Tap(Key.E);await Frames();
                    var choice=panel!.FindChildren("StoryAnswer"+(listening?1:0),"Button",true,false).OfType<Button>().Single();
                    int coins=j.Coins;int gift=j.GiftAt(0).Coins;
                    choice.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
                    Need(j.Opening==OpeningStep.Ambush&&j.Awakened&&j.StoryChapter==1&&j.SecondAnswer(0)==listening&&
                        j.Coins==coins+gift&&j.ActiveTalent==(listening?Talent.Edge:Talent.Mercy)&&
                        drain is {Stage:DrainStage.Waiting}&&drain.BreakArt==(listening?1:2),
                        "actual selected story/passive/awakening and original choice gift");
                    f=foes.Single(x=>x.Hp>0);
                    Need(f.WorldId==(listening?3:4)&&j.OpeningEnemy==(listening?"Listening Hollow":"Paper-eater Hollow")&&f.Max==136,
                        "actual named original opening branch enemy");
                }
                var origin=f.Home;f.A.Pos=origin;
                var lane=Lane(origin,item.Case=="sidestep");var target=origin+lane.Forward*4.2f;
                Place(target);await Frames(2);
                time=20+tested*45;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;evadeUntil=perfectUntil=0;
                Array.Clear(cooldown);ResetFlow();focus=f;yaw=Facing(-lane.Forward);
                f.Delay=0;f.NextCast=0;
                if(item.Case is "rescue" or "fed")f.Hp=f.Max*2/3+1; // controlled HP before real threshold crossing
                Need(Engaged(f)&&ClearTownPath(origin,target)&&ClearPhysicalMovementSegment(origin,target)&&
                    !Online&&!PartyJoined&&FieldAtPlayer().Incoming==1,
                    "actual authored encounter and clear 4.2m physical path");
                bool expected=!baseline&&!first&&!listening;
                Tick(f);
                Need(expected?f.HunterLunge&&f.Windup>0&&f.Warning!=null&&f.A.Pos.DistanceTo(origin)<.02f:
                    !f.HunterLunge&&f.Windup<=0&&f.A.Pos.DistanceTo(origin)>.01f,
                    "actual first ready midrange decision, old normal approach / new Paper-eater only");
                int approachTicks=0;
                while(f.Windup<=0&&approachTicks++<200)Tick(f);
                Need(approachTicks<200&&f.Warning!=null&&f.CastUntil==0&&f.Windup>0&&
                    Mathf.Abs(f.Duration-EnemyDuration(f))<.001f,
                    "actual existing full tutorial warning duration");
                var mark=f.Warning!.Position-Vector3.Up*.055f;var takeoff=f.A.Pos;float tell=f.Duration;
                Need(expected?mark.DistanceTo(target)<.02f&&mark.DistanceTo(takeoff)>4.1f:
                    mark.DistanceTo(takeoff)<.02f,"fixed actual warning belongs to committed landing only for Paper-eater");
                Need(InsideAttack(f),"actual stationary target threatened");
                var (damage,rest)=EnemyProgress.Strike(0,j.Realm);
                if(first||listening)
                {
                    Need(!f.HunterLunge&&Mathf.Abs(EnemyRadius(f)-(listening?3.25f:2.7f))<.001f,
                        "original first hunt / Listening Hollow warning geometry");
                    GD.Print($"PAPER {(baseline?"BASELINE":"PASS")} {item.Case} route={item.Route} realm={j.Realm} radius={EnemyRadius(f):F2} tell={tell:F2}");
                    tested++;continue;
                }
                if(item.Case is "rescue" or "fed")
                {
                    var warning=f.Warning;
                    int before=f.Hp;float playerHp=life;recovery=0;cooldown[0]=0;
                    Tap(Key.Key1);
                    Need(f.Hp<before&&drain is {Active:true}&&f.Warning==null&&!f.HunterLunge&&
                        f.Windup==0&&!f.A.Dashing&&relic.Visible,
                        "real accepted art crosses the original threshold and cancels actual warning/lunge");
                    await Frames(2);
                    Need(!GodotObject.IsInstanceValid(warning),"original warning precisely retired");
                    int ticks=(int)Math.Ceiling(tell/dt)+6;
                    for(int i=0;i<ticks;i++)Tick(f);
                    Need(life==playerHp&&drain is {Active:true}&&f.Warning==null&&!f.HunterLunge&&!f.A.Dashing&&
                        (!expected||f.A.Pos.DistanceTo(mark)>2f),
                        "no stale rush movement or damage during real drain");
                    bool rescue=item.Case=="rescue";
                    if(rescue)
                    {
                        int hp=f.Hp,coinsBeforeBreak=j.Coins;recovery=0;cooldown[1]=0;energy=100;
                        Place(f.A.Pos+lane.Forward*3);
                        Tap(Key.Key2);
                        Need(drain is {Stage:DrainStage.Broken}&&f.Hp<hp&&!relic.Visible&&Mathf.Abs(f.Delay-2)<.001f,
                            "real original correct rescue art, bonus damage and original recovery");
                        if(f.Hp<=0)
                        {
                            Need(j.Opening==OpeningStep.Crossing&&j.Coins==coinsBeforeBreak+15+RelicDrain.Prize,
                                "actual lethal rescue art awards original protected relic exactly once");
                            GD.Print($"PAPER {(baseline?"BASELINE":"PASS")} rescue lethal correct art, original actual reward");
                            tested++;continue;
                        }
                    }
                    else
                    {
                        int hp=f.Hp;int wait=0;
                        while(drain!.Active&&wait++<300)Tick(f);
                        Need(wait<300&&drain!.Stage==DrainStage.Fed&&f.Hp==Math.Min(f.Max,hp+f.Max/3)&&!relic.Visible,
                            "real original timeout and exact one-third heal");
                    }
                    // Rest is already verified. Controlled next ready
                    // midrange state after either terminal drain result.
                    ClearWarning(f);f.A.Pos=origin;f.Delay=0;Place(target);Tick(f);
                    Need(!f.HunterLunge&&f.Windup<=0,"after drain original approach; no pending or recurring lunge");
                    Place(f.A.Pos+lane.Forward*2);focus=f;recovery=0;cooldown[0]=0;energy=100;
                    int coins=j.Coins;f.Hp=1;Tap(Key.Key1);
                    Need(j.Opening==OpeningStep.Crossing&&j.Coins==coins+15+(rescue?RelicDrain.Prize:0),
                        "actual final contact original story reward; rescue bonus only once");
                    GD.Print($"PAPER {(baseline?"BASELINE":"PASS")} {item.Case} actual drain, cancellation, terminal heal/rescue and original kill reward");
                    tested++;continue;
                }
                bool side=item.Case=="sidestep",held=item.Case=="guard",retry=item.Case=="retry";
                if(held)await RMB(true);
                if(retry)life=1; // controlled non-full player HP, actual impact owns knockout
                float beforeImpact=life;
                int frames=0;
                while(f.Windup>0&&frames++<150)
                {
                    Need(f.Warning!=null&&f.Warning.Position.IsEqualApprox(mark+Vector3.Up*.055f),"original painted mark remains locked");
                    if(side)
                    {
                        await Frames(1);
                        body.Velocity=lane.Side*6.4f;
                        body.MoveAndSlide();
                    }
                    if(side&&f.Windup<=dt+.00001f)
                        Need(!InsideAttack(f)&&body.Position.DistanceTo(target)>2.9f&&dodge==0&&evadeUntil<=time,
                            "actual native physical sidestep exits painted disc without dodge immunity");
                    Tick(f);
                }
                if(held)await RMB(false);
                Need(frames<150&&f.Warning==null&&!f.HunterLunge&&Mathf.Abs(f.Delay-rest)<.03f,
                    "actual old/new warning retires and exact opening recovery");
                if(retry)
                {
                    Need(life==MaxLife&&f.Hp==f.Max&&drain is {Stage:DrainStage.Waiting}&&j.Opening==OpeningStep.Ambush,
                        "actual knockout begins a fresh original ambush attempt");
                    f.A.Pos=origin;Place(target);f.Delay=0;Tick(f);
                    Need(expected?f.HunterLunge&&f.Warning!=null:!f.HunterLunge&&f.Warning==null,
                        "actual checkpoint retry rearms exactly the one phase rush");
                    ClearWarning(f);
                }
                else
                {
                    float lost=beforeImpact-life;
                    Need(Mathf.Abs(lost-(side?0:held?damage*.3f:damage))<.03f,
                        $"unchanged original opening impact {item.Route}/{j.Realm}, raw={damage}, actual={lost}");
                    if(expected)
                        Need(f.A.Pos.DistanceTo(mark)<.03f&&f.A.Pos.DistanceTo(takeoff)>4.1f,
                            "actual physically swept landing, no transform tracking");
                    if(side&&expected)
                    {
                        var after=f.A.Pos;
                        for(int i=0;i<30;i++)Tick(f);
                        Need(f.A.Pos.DistanceTo(after)<.03f&&f.A.Tag.Text.Contains("OPEN"),"successful escape retains original planted recovery");
                    }
                    if(item.Route==1&&item.Case=="hit")
                    {
                        // Controlled next ready midrange sample, same
                        // living ambush and untriggered relic. No second
                        // rush may be committed in this encounter.
                        f.A.Pos=origin;Place(target);f.Delay=0;Tick(f);
                        Need(!f.HunterLunge&&f.Warning==null,"spent Paper-eater one-time rush, ordinary next approach");
                    }
                    GD.Print($"PAPER {(baseline?"BASELINE":"PASS")} {item.Case} route={item.Route} realm={j.Realm} expectedRaw={damage} loss={lost:F2} recovery={rest:F2} tell={tell:F2}");
                }
                tested++;await Frames(2);
            }
            Need(tested==cases.Length,"all actual branch/origin/control samples");
            GD.Print($"PAPER EATER RUSH {(baseline?"BASELINE":"CANDIDATE")} COMPLETE {tested}");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false});}
    }
}

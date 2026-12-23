using Godot;
using System.IO;

namespace Adventure;

public partial class SaltJackalChargeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/salt-jackal-charge-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Salt Jackal contract profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckSaltJackalCharge();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSaltJackalCharge()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<6;sample++)
            {
                bool stand=sample==0,side=sample==1,intercept=sample==2,blocked=sample==3,
                    laterWall=sample==4,occludedSource=sample==5;
                stage=stand?"original standing lane":side?"physical lateral escape":intercept?"actual air intercept":
                    blocked?"preexisting solid wall":laterWall?"wall introduced during committed tell":"original LOS blocked behind moving body";
                string seed=ProjectSettings.GlobalizePath("user://jackal-"+sample+".json");
                int[] receipts=new int[Contracts.Count];receipts[0]=receipts[1]=3;
                // Staged prior contract unlocks, never injected current HP,
                // wave outcome, strike, launch or reward.
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=25,Training=3,OriginStep=3,Realm=2,Cleared=3,
                    ContractReceipts=receipts
                }));
                j=Journey.Load(seed);Need(j.CanPlayContract(12)&&j.ContractStep(12)==0,"valid staged first tier12 wave");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();await Frames(4);
                LoadContractWave(12,0,true);await Frames(4);EquipStyle(1);
                var jackal=foes.Single(f=>f.ContractKind==8);
                Need(jackal.ContractStats==Contracts.Enemy(12,8)&&jackal.Hp==jackal.Max&&
                    !jackal.Heavyweight&&!jackal.ContractElite&&jackal.ContractStats.Name=="Salt Jackal",
                    "actual authored full HP scout");
                foreach(var other in foes.Where(f=>f!=jackal)){other.Hp=0;other.A.Root.Hide();}
                var origin=jackal.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(d=>
                    ClearFlightPath(origin,origin+d*6.1f)&&ClearTownPath(origin+d*4.65f,origin+d*4.65f+d.Cross(Vector3.Up)*3));
                Need(axis!=Vector3.Zero,"actual open contract lane");
                // Single initial placement, inside six-metre committed lane
                // but outside the ordinary player melee reach.
                body.Position=origin+axis*4.65f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=jackal;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(jackal)&&ClearTownPath(origin,body.Position),"actual clear grounded contract threat");
                StaticBody3D? wall=null;
                async Task Wall(float distance)
                {
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=origin+axis*distance+Vector3.Up*1.25f,
                        Rotation=Vector3.Up*Facing(axis)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(3,2.5f,.22f)}});
                    worldActors.AddChild(wall);
                    await Frames(3);
                }
                if(blocked)
                {
                    await Wall(5.55f);
                    Need(ClearTownPath(origin,body.Position)&&!ClearFlightPath(origin,origin+axis*6),
                        "solid original endpoint obstruction behind actual player");
                }
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    var v=Approach(motion,dt);v.Y=FlightSpeed(dt);
                    var before=body.Position;body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    if(jackal.Hp>0&&foes.Contains(jackal))TickFoe(jackal,dt);
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" body="+body.Position+" jackal="+jackal.A.Pos+" wnd="+jackal.Windup+" hp="+life);
                }
                await Until(()=>jackal.Windup>0,50,"actual first Salt Jackal warning");
                var warning=jackal.Warning;var center=jackal.ContractCenter;float heading=jackal.ContractHeading;
                var takeoff=jackal.A.Pos;
                var lockedAxis=Vector3.Forward.Rotated(Vector3.Up,heading);
                var destination=center+lockedAxis*(jackal.Pattern.Depth-.5f);
                Need(warning!=null&&jackal.Pattern.Lane&&Mathf.Abs(jackal.Duration-.8f)<.001f&&
                    takeoff.IsEqualApprox(origin)&&InsideAttack(jackal)&&
                    Mathf.Abs(takeoff.DistanceTo(destination)-6)<.02f&&
                    ContractThreat(jackal,body.Position),"actual original fixed lane, tell, and endpoint");
                Need((ContractThreatHint()?.Contains("SIDESTEP OR LAUNCH")==true)==!baseline,
                    "actual new movement counterplay cue only on candidate");
                float hp=life,commit=time;int bhp=jackal.Hp;float incoming=FieldAtPlayer().Incoming;
                if(laterWall)
                {
                    await Wall(5.55f);
                    Need(ClearTownPath(origin,body.Position)&&!ClearFlightPath(origin,destination),
                        "new solid obstruction after actual warning, before charge");
                }
                var previous=jackal.A.Pos;
                bool jumped=false,pressed=false,wallPlaced=blocked||laterWall;
                for(int i=0;i<100&&jackal.Windup>0;i++)
                {
                    Need(jackal.ContractCenter==center&&jackal.ContractHeading==heading&&jackal.Warning==warning,
                        "actual committed lane never retargets");
                    if(jackal.Windup>.35f+dt)Need(jackal.A.Pos.IsEqualApprox(takeoff),
                        "old stationary first .45 seconds of original tell");
                    if(intercept&&!jumped&&jackal.Windup<=.32f)
                    {
                        Need(body.IsOnFloor(),"actual ground before Space");Jump();jumped=true;
                        Need(body.Velocity.Y>6.9f,"actual ordinary jump impulse");
                    }
                    if(intercept&&jumped&&!pressed&&jackal.Windup<=.23f)
                    {
                        float gap=body.Position.DistanceTo(jackal.A.Pos);
                        Need(InFlight&&(baseline?gap>3.5f:gap<3.5f),
                            "same actual jump/input time, new charging body enters old melee range gap="+gap);
                        Attack(0);pressed=true;
                        Need((pending?.Target==jackal)==!baseline&&flow.Aerial,
                            "same native airborne LMB accepted only against real reachable moving target");
                    }
                    if(occludedSource&&!wallPlaced&&jackal.Windup<=.145f)
                    {
                        await Wall(2.8f);wallPlaced=true;
                        Need(!ClearTownPath(origin,body.Position),"dynamic collision blocks original captured LOS");
                        if(!baseline)Need(ClearTownPath(jackal.A.Pos,body.Position),
                            "moving actor is now beyond wall, current-body LOS would falsely hit");
                    }
                    var motion=Vector3.Zero;
                    if(side&&Mathf.Abs((body.Position-takeoff).Dot(lockedAxis.Cross(Vector3.Up)))<2.2f)
                        motion=lockedAxis.Cross(Vector3.Up)*6.4f;
                    await Tick(motion);
                    if(!baseline&&jackal.Windup>0)
                    {
                        float traveled=jackal.A.Pos.DistanceTo(previous);
                        Need(traveled<.46f&&ClearFlightPath(previous,jackal.A.Pos),
                            "actual bounded swept charge segment "+traveled);
                        if(blocked)Need(jackal.A.Pos.IsEqualApprox(origin),"preexisting blocked charge stays planted");
                    }
                    previous=jackal.A.Pos;
                }
                Need(jackal.Warning==null&&jackal.Windup<=0,"actual one warning retired");
                if(intercept&&!baseline)
                {
                    Need(jumped&&pressed&&jackal.Hp<bhp&&jackal.Hp>0&&
                        jackal.LastImpact<commit&&jackal.Vertical>0&&life==hp,
                        "actual reachable air basic launches and cancels pending lane before impact");
                    Need(Flat(jackal.A.Pos-takeoff).Length()>1&&
                        Flat(jackal.A.Pos-destination).Length()>.25f,
                        "actual mid-charge intercept position, no old endpoint snap");
                    float beforeDeadline=commit+.8f+.02f;
                    await Until(()=>time>=beforeDeadline,50,"old committed impact deadline passes after interruption");
                    Need(life==hp&&jackal.LastImpact<commit,"canceled warning cannot cause ghost impact");
                }
                else
                {
                    bool avoided=side||occludedSource;
                    Need(avoided?life==hp:Mathf.Abs(hp-life-jackal.ContractStats.Damage*incoming)<.08f,
                        "actual original standing damage or genuine lane/LOS escape");
                    Need(Mathf.Abs(jackal.Delay-jackal.Pattern.Recovery)<.02f&&jackal.LastImpact>=commit,
                        "original single impact and exact recovery");
                    if(blocked||baseline&&(laterWall||occludedSource))
                        Need(jackal.A.Pos.IsEqualApprox(origin),"original blocked endpoint does not teleport");
                    else if(laterWall)
                        Need((jackal.A.Pos-origin).Dot(axis)>3.5f&&(jackal.A.Pos-origin).Dot(axis)<5.48f&&
                            !ClearFlightPath(jackal.A.Pos,destination),"actual swept charge stops before new wall");
                    else Need(jackal.A.Pos.DistanceTo(destination)<.04f,
                        "actual original endpoint reached with no post-impact warp");
                    if(intercept)Need(pressed&&jackal.Hp==bhp,"old out-of-range air input made no contact");
                }
                if(wall!=null){wall.QueueFree();await Frames(3);}
                Need(!jackal.A.Dashing,"one charge owner retired on contact or interrupt");
                GD.Print($"JACKAL {stage} {(baseline?"baseline":"candidate")} travel={Flat(jackal.A.Pos-origin).Length():F2} loss={hp-life:F2} liveHp={jackal.Hp}");
                if(intercept)
                {
                    int coins=j.Coins,xp=j.Xp,level=j.Level;
                    // Real remaining fight using accepted arts/basics and
                    // ordinary controller approach, not fixture damage.
                    for(int i=0;i<700&&jackal.Hp>0;i++)
                    {
                        var delta=Flat(jackal.A.Pos-body.Position);
                        if(recovery<=0&&cooldown[0]<=0&&jackal.A.Pos.DistanceTo(body.Position)<=20)Attack(1);
                        else if(recovery<=0&&jackal.A.Pos.DistanceTo(body.Position)<=3.25f)Attack(0);
                        await Tick(delta.Length()>2?delta.Normalized()*4.5f:Vector3.Zero);
                    }
                    Need(jackal.Hp<=0,"real current single scout defeated");
                    TickContracts();
                    Need(j.ContractStep(12)==1&&contractStep==1&&j.Coins>=coins&&
                        (j.Level>level||j.Xp>xp),"actual original one checkpoint reward and next wave");
                }
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("SALT JACKAL CHARGE COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

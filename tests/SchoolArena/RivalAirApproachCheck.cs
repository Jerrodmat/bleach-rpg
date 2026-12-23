using Godot;
using System.IO;

namespace Adventure;

public partial class RivalAirApproachCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rival-air-approach-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Rival air approach profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRivalAirApproach();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRivalAirApproach()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<5;sample++)
            {
                bool stand=sample==0,side=sample==1,down=sample==2,party=sample==3,high=sample==4;
                stage=stand?"stand in actual aerial lane":side?"real lateral escape":down?"real descent escape":
                    party?"staged multi-member guard":"above existing local height band";
                string seed=ProjectSettings.GlobalizePath("user://rival-air-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0
                }));
                companions.Clear();j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
                Build();if(sample==0)SetupNetwork();await Frames(4);
                Need(j.JoinFaction(Banner.Home),"actual faction choice");
                // Staged patrol prerequisite only; the actual Herald is killed
                // with a paid native skill. No injected phase, damage or HP.
                for(int i=0;i<Journey.PatrolGoal;i++)Need(j.PatrolKill(),"valid patrol prerequisite");
                TickFactions(dt);await Frames(2);
                var herald=invader??throw new InvalidOperationException("actual Herald missing");
                world.Stream(herald.Home,Vector3.Zero);await Frames(3);
                var direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(herald.Home,herald.Home+a*10)&&
                    ClearFlightPath(herald.Home,herald.Home+Vector3.Up*15)&&
                    ClearFlightPath(herald.Home+a*7,herald.Home+a*7+Vector3.Up*15));
                Need(direction!=Vector3.Zero,"actual open east crossing flight shaft");
                Foe active=herald;
                async Task Place(Foe f,float gap)
                {
                    world.Stream(f.Home,Vector3.Zero);await Frames(3);
                    body.Position=f.Home+direction*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    ResetFlow();release=new();guard=false;recovery=dodge=dash=ward=0;
                    life=MaxLife;energy=100;evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);
                    active=f;yaw=Facing(-direction);
                    await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                    Need(body.IsOnFloor()&&Engaged(f)&&ClearTownPath(body.Position,f.A.Pos),"actual initial grounded crossing");
                }
                time=20+60*sample;await Place(herald,4);
                focus=herald;Attack(1);
                Need(herald.Hp<=0&&j.Invasion==RiftPhase.Rival&&invader==null,
                    "actual paid Herald skill kill and next-wave transition");
                TickFactions(dt);await Frames(2);
                var rival=invader??throw new InvalidOperationException("actual Ena missing");
                Need(rival.Hp==rival.Max&&rival.Max==j.RivalHp&&!rival.Heavyweight,"actual authored ordinary rival HP/type");
                foreach(var other in foes.Where(f=>f!=rival)){other.Hp=0;other.A.Root.Hide();}
                await Place(rival,7.4f);focus=null;
                if(party)
                {
                    // Explicit staged roster guard, not a network simulation.
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"actual staged roster exclusion");
                }
                async Task Tick(Vector3 dir=default,bool rise=false,bool descend=false)
                {
                    KeyState(Key.Space,rise);KeyState(Key.Ctrl,descend);
                    await Frames(1);
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    bool combat=MovementCombat;
                    energy=Flying&&combat?Mathf.Max(0,energy-dt*FlightProgress.SpiritDrain(j.Movement.Control)):
                        Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var motion=Approach(dir*6.4f,dt);motion.Y=FlightSpeed(dt);
                    motion=Traverse(motion,dir,dt,false,combat);
                    var before=body.Position;
                    bool wasAirborne=!body.IsOnFloor();
                    body.Velocity=motion;body.MoveAndSlide();
                    if(body.IsOnFloor())
                    {
                        if(Flying&&(!traversal.TakingOff||wasAirborne))TouchDown();
                        flow.Land();
                    }
                    AfterMovement(before,dt);Contact();
                    if(active.Hp>0&&foes.Contains(active))TickFoe(active,dt);
                    TickFactions(dt);
                }
                Vector3 MaintainGap()
                {
                    var delta=Flat(body.Position-rival.A.Pos);
                    return delta.Length()<7.15f?delta.Normalized():Vector3.Zero;
                }
                async Task Until(Func<bool> done,int max,string why,Func<Vector3>? motion=null,bool ascend=false,bool descend=false)
                {
                    for(int i=0;i<max&&!done();i++)await Tick(motion?.Invoke()??Vector3.Zero,ascend,descend);
                    Need(done(),why+" body="+body.Position+" rival="+rival.A.Pos+" spirit="+energy+" cast="+rival.CastUntil);
                }
                // Actual native flight launch, Space ascent and body sweep.
                ToggleFlight();Need(Flying&&traversal.TakingOff,"native F-like flight launch");
                await Until(()=>body.Position.Y>= (high?13.1f:5.8f),350,"actual player controlled Space climb",MaintainGap,true);
                for(int i=0;i<8;i++)await Tick(MaintainGap());
                Need(Flying&&!body.IsOnFloor()&&body.Position.Y>(high?12.8f:5.5f)&&
                    rival.A.Pos.Y<.05f&&rival.CastUntil==0&&!rival.A.Flying&&rival.Hp==rival.Max,
                    "healthy actual rival stays grounded as before");
                Need(Flat(body.Position-rival.A.Pos).Length() is >=5 and <=12,
                    "actual clear horizontal attack band "+Flat(body.Position-rival.A.Pos).Length());
                focus=rival;yaw=Facing(Flat(rival.A.Pos-body.Position));
                int full=rival.Hp;
                Attack(1);
                Need(rival.Hp>0&&rival.Hp<full&&rival.Hp*100<=rival.Max*55&&cooldown[0]>0&&Flying,
                    "actual once-paid air art enters empowered phase without any assigned HP");
                int phaseHp=rival.Hp;
                float hp=life;
                var previous=rival.A.Pos;
                bool inactive=baseline||party||high;
                if(inactive)
                {
                    for(int i=0;i<105;i++)await Tick(MaintainGap());
                    Need(Flying&&rival.A.Pos.Y<.05f&&!rival.A.Flying&&rival.CastUntil==0&&
                        life==hp&&rival.Hp==phaseHp,"old or excluded rival stays floor, no fictitious cast");
                    GD.Print($"RIVAL AIR {stage} {(baseline?"baseline":"candidate")} old/excluded floor={rival.A.Pos.Y:F2} player={body.Position.Y:F2}");
                    companions.Clear();
                    continue;
                }
                for(int i=0;i<180&&rival.CastUntil<=time;i++)
                {
                    await Tick(MaintainGap());
                    var actualStep=rival.A.Pos-previous;
                    Need(actualStep.Length()<=AerialProgress.ChaseDistance(30,dt,false)+.15f&&
                        ClearFlightPath(previous,rival.A.Pos),"actual collision-swept limited approach, not teleport");
                    previous=rival.A.Pos;
                }
                Need(rival.A.Pos.Y>4&&rival.A.Flying&&!rival.Heavyweight&&
                    rival.HadoWarning!=null&&rival.CastUntil>time&&InHado(rival,body.Position),
                    "actual empowered airborne Cero, existing type and threat");
                Need(Mathf.Abs(rival.CastUntil-time-1.55f)<.025f&&
                    Mathf.Abs(rival.NextCast-time-9f)<.025f&&
                    rival.HadoWarning!.Mesh is PlaneMesh lane&&Mathf.Abs(lane.Size.X-2.7f)<.01f&&
                    Mathf.Abs(rival.HadoWarning.Position.Y-rival.HadoOrigin.Y-.075f)<.01f,
                    "original actual Cero duration, cooldown, visible lane and height");
                var origin=rival.HadoOrigin;var ray=rival.HadoAxis;var warning=rival.HadoWarning;
                hp=life;float incoming=FieldAtPlayer().Incoming;
                if(side)
                {
                    var lateralStart=body.Position;
                    var lateral=ray.Cross(Vector3.Up);
                    for(int i=0;i<65&&(body.Position-lateralStart).Dot(lateral)<2.25f&&rival.CastUntil>time;i++)
                        await Tick(lateral);
                    Need((body.Position-lateralStart).Dot(lateral)>2.15f&&!InHado(rival,body.Position)&&
                        rival.CastUntil>time,"actual flying lateral escape from fixed original lane");
                }
                if(down)
                {
                    await Until(()=>body.Position.Y<origin.Y-2.4f,100,
                        "actual Ctrl descent outside committed height",null,false,true);
                    Need(!InHado(rival,body.Position)&&rival.CastUntil>time,"actual altered altitude escapes old Cero cylinder");
                }
                for(int i=0;i<140&&rival.CastUntil>0;i++)
                {
                    Need(rival.HadoOrigin==origin&&rival.HadoAxis==ray&&rival.HadoWarning==warning&&
                        rival.A.Pos.IsEqualApprox(origin),"no movement or retarget during committed beam");
                    await Tick();
                }
                Need(rival.CastUntil==0&&rival.HadoWarning==null&&
                    Mathf.Abs(rival.Delay-1.3f)<.02f&&rival.Hp==phaseHp,
                    "one old Cero resolution and original recovery");
                Need(stand?Mathf.Abs(hp-life-IncomingDamage(rival)*incoming)<.12f:
                    life==hp&&rival.RivalOpening,
                    "actual original standing damage or actual escape with old opening");
                GD.Print($"RIVAL AIR {stage} actual height={origin.Y:F2} loss={hp-life:F2} oldRecovery={rival.Delay:F2}");
                // Actual physical landing and swept enemy return after its
                // original cast/recovery. No snap to ground or forced defeat.
                await Until(()=>body.IsOnFloor()&&!Flying,180,"actual player returns to ground",null,false,true);
                for(int i=0;i<200&&rival.A.Pos.Y>.05f;i++)
                {
                    var oldPos=rival.A.Pos;await Tick();
                    Need(oldPos.DistanceTo(rival.A.Pos)<=AerialProgress.ChaseDistance(30,dt,false)+.15f&&
                        ClearFlightPath(oldPos,rival.A.Pos),"actual enemy descending through clear sweep");
                }
                Need(rival.A.Pos.Y<=.05f&&!rival.A.Flying&&!rival.Heavyweight,
                    "actual enemy lands, original ordinary type preserved");
                if(side)
                {
                    int coins=j.Coins,renown=j.Reputation(j.Allegiance);
                    await Until(()=>cooldown[0]<=0&&recovery<=0,130,"actual prior paid cooldown returns");
                    focus=rival;yaw=Facing(Flat(rival.A.Pos-body.Position));
                    Attack(1);
                    Need(j.RiftWins==1&&j.Reputation(j.Allegiance)==renown+1&&j.Coins>=coins+30&&
                        j.RivalResistance==1&&j.Invasion==RiftPhase.Quiet&&invader==null,
                        "actual existing legitimate win and one original reward");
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
            GD.Print("RIVAL AIR APPROACH COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{KeyState(Key.Space,false);KeyState(Key.Ctrl,false);}
    }
}

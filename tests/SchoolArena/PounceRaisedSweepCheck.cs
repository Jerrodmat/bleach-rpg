using Godot;
using System.IO;

namespace Adventure;

public partial class PounceRaisedSweepCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pounce-raised-sweep-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Bone Choir raised-path profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckPounceRaisedSweep();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckPounceRaisedSweep()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        bool StrictSegment(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool At(float height)
            {
                using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                ray.HitFromInside=true;
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                return hit.Count==0;
            }
            return At(1f)&&At(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<2;sample++)
            {
                bool blocked=sample==1;
                stage=blocked?"actual legal Pounce with overhead obstacle":"actual legal clear Pounce";
                string seed=ProjectSettings.GlobalizePath("user://pounce-raised-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=2,Cleared=2,
                    Examined=new[]{true,true,true},Progress=new[]{0,0,4}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==2,"actual staged guardian-ready checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("actual Bone Choir missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(2,true,true),"actual full HP native boss");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                var home=boss.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(home,home+a*7.2f)&&StrictSegment(home,home+a*6)&&
                    StrictSegment(home+Vector3.Up*1.5f,home+a*6+Vector3.Up*1.5f));
                Need(axis!=Vector3.Zero,"actual open first leap lane");
                // Only initial position may be staged. Real Mind, legal
                // first commitment and actual physics determine the leap.
                body.Position=home+axis*7;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(home,body.Position),
                    "actual initial grounded live encounter");
                async Task Tick()
                {
                    await Frames(1);
                    time+=dt;
                    body.Velocity=Vector3.Up*FlightSpeed(dt);body.MoveAndSlide();
                    TickFoe(boss,dt);
                }
                for(int i=0;i<80&&boss.Windup<=0;i++)await Tick();
                var attack=GuardianAttack.For(GuardianMove.Pounce);
                Need(boss.AttackPlan==attack&&boss.Mind.Turns==1&&boss.Warning!=null&&
                    boss.Windup>1.13f&&GuardianThreat(boss,body.Position),
                    "actual legal first Devouring leap, no assigned attack or altitude");
                float committed=time;float hp=life,incoming=FieldAtPlayer().Incoming;
                int beforeHp=boss.Hp;
                var mark=boss.Mark;var heading=boss.StrikeAxis;var takeoff=boss.Takeoff;var aim=boss.Aim;
                var warning=boss.Warning;var landing=aim-heading*Mathf.Min(1.25f,Flat(aim-takeoff).Length());
                StaticBody3D? wall=null;
                Vector3 from=boss.A.Pos,predicted=from,groundNext=from;
                if(blocked)
                {
                    bool found=false;
                    for(int i=0;i<100&&boss.Windup>0;i++)
                    {
                        float after=Mathf.Max(0,boss.Windup-dt);
                        from=boss.A.Pos;
                        if(after<.48f)
                        {
                            float t=1-after/.48f;
                            groundNext=takeoff.Lerp(landing,t);
                            predicted=groundNext;
                            predicted.Y=Mathf.Min(TraversalCeiling,predicted.Y+6*t*(1-t));
                            if(t is >.29f and <.43f&&from.DistanceTo(predicted)>.12f&&from.Y>.9f&&
                                ClearTownPath(takeoff,groundNext)&&StrictSegment(from,predicted))
                            {found=true;break;}
                        }
                        await Tick();
                    }
                    Need(found&&boss.Warning==warning&&boss.Aim==aim&&boss.Mark==mark&&boss.StrikeAxis==heading,
                        "actual next raised mid-leap segment while old ground path is clear");
                    var travel=Flat(predicted-from).Normalized();
                    Need(travel.LengthSquared()>.95f,"actual forward leap motion");
                    // A low overhead beam only across the real chest sweep,
                    // not the ground sight ray. Registered after the actual
                    // warning with no simulation clock advance.
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                        Position=from.Lerp(predicted,.5f)+Vector3.Up,Rotation=Vector3.Up*Facing(travel)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2.4f,.34f,.06f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    using(var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up,predicted+Vector3.Up,1,[body.GetRid()]))
                    {
                        ray.HitFromInside=true;
                        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                        Need(hit.Count>0&&hit["collider"].AsGodotObject()==wall&&!StrictSegment(from,predicted)&&
                            ClearTownPath(takeoff,groundNext),
                            "physical overhead beam intersects actual raised chest but original unraised path clear");
                        GD.Print($"POUNCE RAISED real segment={from.DistanceTo(predicted):F3} height={from.Y:F2} wall={wall.Position} contact={hit["position"]}");
                    }
                    await Tick();
                    if(baseline)
                        Need(boss.A.Pos.DistanceTo(predicted)<.005f&&!StrictSegment(from,boss.A.Pos)&&boss.Windup>0,
                            "actual baseline actor crossed real overhead beam during raised path");
                    else
                    {
                        Need(boss.A.Pos.DistanceTo(from)<.002f&&boss.Warning==null&&boss.Windup<=0&&
                            Mathf.Abs(boss.Delay-.65f)<.01f&&life==hp&&boss.Hp==beforeHp&&
                            boss.OpenUntil<=time&&boss.ParriedUntil<=time&&exchange==null,
                            "actual raised sweep aborts with existing .65 blocked recovery, no hit or launch/bonus");
                        GD.Print($"POUNCE RAISED candidate stopped={boss.A.Pos} blocked=.65 loss={hp-life:F2}");
                        wall.QueueFree();await Frames(3);continue;
                    }
                }
                for(int i=0;i<120&&boss.Windup>0;i++)
                {
                    Need(boss.Mark==mark&&boss.Aim==aim&&boss.StrikeAxis==heading&&boss.Warning==warning,
                        "actual original landing mark unchanged");
                    await Tick();
                }
                Need(boss.Warning==null&&boss.Windup<=0&&boss.A.Pos.DistanceTo(landing)<.04f&&
                    Mathf.Abs(time-committed-1.16f)<dt*2+.004f&&boss.Hp==beforeHp&&
                    Mathf.Abs(hp-life-attack.Damage*incoming)<.08f,
                    "actual original raw31, landing and 1.16s tell preserved");
                // A real standing Pounce may begin the existing hostile
                // launcher and regroup. Do not replace either with a
                // simplified expected delay; the attack's recovery is unchanged.
                Need(boss.AttackPlan==attack&&(!blocked?exchange?.Enemy==boss&&!exchange.PlayerAttacks:
                    exchange==null||exchange.Enemy==boss&&!exchange.PlayerAttacks),
                    "actual clear hostile launch, or original obstacle-sensitive launch authority");
                GD.Print($"POUNCE RAISED {stage} {(baseline?"baseline":"candidate")} loss={hp-life:F2} landing={boss.A.Pos} recovery={attack.Recovery:F2}");
                if(wall!=null){wall.QueueFree();await Frames(3);}
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("POUNCE RAISED SWEEP COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

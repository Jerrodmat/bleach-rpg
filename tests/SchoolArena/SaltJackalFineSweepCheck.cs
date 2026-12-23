using Godot;
using System.IO;

namespace Adventure;

public partial class SaltJackalFineSweepCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/jackal-fine-sweep-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Salt Jackal fine-segment profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckSaltJackalFineSweep();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckSaltJackalFineSweep()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        // Independent direct rays: the old visibility shortcut is not a
        // valid oracle for physical movement under .1m.
        bool StrictSegment(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool ClearAt(float height)
            {
                using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                ray.HitFromInside=true;
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                return hit.Count==0;
            }
            return ClearAt(1f)&&ClearAt(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<2;sample++)
            {
                bool last=sample==1;
                stage=last?"final eased movement segment":"first eased movement segment";
                string seed=ProjectSettings.GlobalizePath("user://jackal-fine-"+sample+".json");
                int[] receipts=new int[Contracts.Count];receipts[0]=receipts[1]=3;
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=25,Training=3,OriginStep=3,Realm=2,Cleared=3,
                    ContractReceipts=receipts
                }));
                j=Journey.Load(seed);Need(j.CanPlayContract(12)&&j.ContractStep(12)==0,
                    "actual staged prior contract receipts");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();await Frames(4);
                LoadContractWave(12,0,true);await Frames(4);
                var jackal=foes.Single(f=>f.ContractKind==8);
                Need(jackal.Hp==jackal.Max&&jackal.ContractStats==Contracts.Enemy(12,8)&&!jackal.Heavyweight,
                    "actual full authored ordinary solo Salt Jackal");
                foreach(var other in foes.Where(f=>f!=jackal)){other.Hp=0;other.A.Root.Hide();}
                var origin=jackal.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    StrictSegment(origin,origin+a*6.1f)&&ClearTownPath(origin,origin+a*4.65f));
                Need(axis!=Vector3.Zero,"actual originally clear long rush");
                body.Position=origin+axis*4.65f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+60*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=jackal;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(jackal)&&ClearTownPath(origin,body.Position),
                    "actual original ground threat");
                async Task Tick()
                {
                    await Frames(1);
                    time+=dt;
                    var v=Vector3.Up*FlightSpeed(dt);
                    body.Velocity=v;body.MoveAndSlide();
                    TickFoe(jackal,dt);
                }
                for(int i=0;i<60&&jackal.Windup<=0;i++)await Tick();
                Need(jackal.SaltChargeActive&&!jackal.SaltChargeBlocked&&jackal.Warning!=null&&
                    Mathf.Abs(jackal.Windup-.8f)<.02f&&InsideAttack(jackal),
                    "actual original committed swept rush, no injected warning");
                var source=jackal.SaltChargeOrigin;var end=jackal.SaltChargeDestination;
                Need(source.IsEqualApprox(origin)&&Mathf.Abs(source.DistanceTo(end)-6)<.02f&&StrictSegment(source,end),
                    "actual original clear endpoint and locked source");
                float committed=time;float hp=life;int beforeHp=jackal.Hp;
                var mark=jackal.ContractCenter;float heading=jackal.ContractHeading;
                var warning=jackal.Warning;
                Vector3 predicted=source,from=source;
                float length=0;
                bool found=false;
                for(int i=0;i<80&&jackal.Windup>0;i++)
                {
                    Need(jackal.Warning==warning&&jackal.ContractCenter==mark&&jackal.ContractHeading==heading,
                        "actual original mark/timing never retarget");
                    from=jackal.A.Pos;
                    float t=Mathf.Clamp(1-(jackal.Windup-dt)/.35f,0,1);
                    predicted=source.Lerp(end,Mathf.SmoothStep(0,1,t));
                    length=from.DistanceTo(predicted);
                    bool chosen=length is >.008f and <.09f&&(last?
                        predicted.DistanceTo(end)<.02f&&jackal.Windup<=dt+.002f:
                        from.DistanceTo(source)<.01f&&jackal.Windup>.3f);
                    if(chosen){found=true;break;}
                    await Tick();
                }
                Need(found&&length is >.008f and <.09f&&StrictSegment(from,predicted),
                    "actual existing next eased step under visibility shortcut: "+length+" windup="+jackal.Windup);
                float thickness=Mathf.Clamp(length*.30f,.004f,.02f);
                var travel=(predicted-from).Normalized();
                var wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                    Position=from.Lerp(predicted,.5f)+Vector3.Up*1.25f,
                    Rotation=Vector3.Up*Facing(travel)};
                wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(2.5f,2.5f,thickness)}});
                worldActors.AddChild(wall);
                await Frames(3); // native collider registration only, no simulation Tick
                using(var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up,predicted+Vector3.Up,1,[body.GetRid()]))
                {
                    ray.HitFromInside=true;
                    using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                    Need(hit.Count>0&&hit["collider"].AsGodotObject()==wall&&
                        !StrictSegment(from,predicted)&&ClearFlightPath(from,predicted),
                        "real wall physically blocks exact sub-.1m path while old visibility bypass says clear");
                    GD.Print($"JACKAL FINE {stage} step={length:F4} wall={wall.Position} contact={hit["position"]}");
                }
                float incoming=FieldAtPlayer().Incoming;
                bool originalSourceThreat=ContractThreat(jackal,body.Position)&&ClearTownPath(source,body.Position);
                Need(originalSourceThreat==last,
                    "first wall screens existing source LOS; final wall is beyond actual player");
                await Tick();
                if(baseline)
                    Need(jackal.A.Pos.DistanceTo(predicted)<.002f&&!StrictSegment(from,jackal.A.Pos),
                        "actual baseline actor traversed a real thin solid wall on tiny step");
                else
                    Need(jackal.A.Pos.DistanceTo(from)<.001f&&StrictSegment(from,jackal.A.Pos)&&
                        (last||jackal.SaltChargeBlocked),
                        "actual strict segment stops before real wall, no endpoint snap");
                while(jackal.Windup>0)
                {
                    var previous=jackal.A.Pos;await Tick();
                    if(!baseline)Need(StrictSegment(previous,jackal.A.Pos),
                        "candidate every actual remaining movement stays clear");
                }
                Need(jackal.Warning==null&&!jackal.SaltChargeActive&&!jackal.A.Dashing&&
                    jackal.Hp==beforeHp&&Mathf.Abs(jackal.Delay-jackal.Pattern.Recovery)<.02f&&
                    Mathf.Abs(jackal.LastImpact-committed-.8f)<dt*2+.005f,
                    "original one impact, recovery, HP, and warning retirement unchanged");
                Need(last?Mathf.Abs(hp-life-jackal.ContractStats.Damage*incoming)<.08f:life==hp,
                    "original source LOS/damage unaffected by actual motion collision fix");
                Need(baseline?jackal.A.Pos.DistanceTo(end)<.04f:
                    jackal.A.Pos.DistanceTo(from)<.01f&&jackal.A.Pos.DistanceTo(end)>.008f,
                    "no post-impact warp through physical wall in candidate");
                GD.Print($"JACKAL FINE {stage} {(baseline?"baseline crossed":"candidate stopped")} "+
                    $"start={from} final={jackal.A.Pos} originalEndpoint={end} actualLoss={hp-life:F2}");
                wall.QueueFree();await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print("SALT JACKAL FINE SWEEP COMPLETE");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

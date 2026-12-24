using Godot;
using System.IO;

namespace Adventure;

public partial class RivalGroundAdvanceCheck:Expedition
{
    public override void _Ready()
    {
        var sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rival-ground-advance-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated rival-ground-advance profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRivalGroundAdvance();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRivalGroundAdvance()
    {
        const float dt=1f/60f;
        bool enabled=OS.GetCmdlineUserArgs().Contains("--rival-ground-advance");
        string stage="setup";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void Mouse(bool down)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=down});
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        bool Swept(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool Clear(float height)
            {
                using var q=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                q.HitFromInside=true;
                using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);return r.Count==0;
            }
            return Clear(1)&&Clear(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://rival-ground.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=0,Cleared=0
            }));
            j=Journey.Load(path);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            Build();SetupNetwork();await Frames(4);
            Need(j.JoinFaction(Banner.Home),"actual Home faction membership");
            async Task Kill(Foe f)
            {
                world.Stream(f.A.Pos,Vector3.Zero);await Frames(3);
                var direction=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2,f.A.Pos));
                Need(direction!=Vector3.Zero,"actual accepted fixture lethal corridor "+f.WorldId);
                body.Position=f.A.Pos+direction*2;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-direction);ApplyDamage(1,f,9999,8);
                Need(f.Hp<=0,"actual accepted lethal enemy contact "+f.WorldId);
            }
            foreach(var f in foes.Where(x=>x.WorldId is 2 or 4 or 6).ToArray())await Kill(f);
            Need(j.LocalRift&&j.Invasion==RiftPhase.Herald,"actual live faction patrol breaches");
            TickFactions(dt);await Frames(2);var herald=invader??throw new InvalidOperationException("actual Herald absent");
            Need(herald.WorldId==8&&herald.InvasionRole==RiftPhase.Herald,"actual first wave");
            await Kill(herald);
            Need(j.Invasion==RiftPhase.Rival&&invader==null,"actual Herald defeat and next-wave eligibility");
            TickFactions(dt);await Frames(2);var rival=invader??throw new InvalidOperationException("actual Ena absent");
            Need(rival.Hp==rival.Max&&rival.Max==j.RivalHp&&rival.WorldId==9&&!rival.Heavyweight,"real ordinary named rival");
            foreach(var f in foes.Where(f=>f!=rival)){f.Hp=0;f.A.Root.Hide();}
            var home=rival.Home;
            world.Stream(home,Vector3.Zero);await Frames(3);
            var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
            {
                var side=a.Cross(Vector3.Up);
                return Swept(home,home+a*7.4f+side*2.2f)&&Swept(home+a*7.4f,home+a*7.4f+side*2.2f)&&
                    Swept(home+a*7.4f+side*2.2f,home+a*12+side*3.6f);
            });
            Need(axis!=Vector3.Zero,"actual open eastern corridor including lateral exit and retreat");
            var across=axis.Cross(Vector3.Up);
            async Task Place(float gap=7.4f)
            {
                companions.Clear();
                rival.Recover();ClearWarning(rival);rival.A.Pos=home;rival.Delay=rival.NextCast=0;
                rival.A.Skill=2;rival.A.Root.Show();
                body.Position=home+axis*gap;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                ResetFlow();release=new();guard=false;recovery=dodge=dash=ward=0;evadeUntil=perfectUntil=clashReady=0;
                life=MaxLife;energy=100;Array.Clear(cooldown);
                yaw=Facing(-axis);player.Root.Rotation=Vector3.Up*yaw;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,rival.A.Pos)&&Engaged(rival),"actual grounded clear rival fight");
            }
            async Task Tick(Vector3 dir=default)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                if(recovery<AttackBeat.KeyTolerance)recovery=0;
                ward-=dt;dodge-=dt;dash-=dt;
                for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                guard=Input.IsMouseButtonPressed(MouseButton.Right)&&dodge<=0&&energy>0;
                energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                footwork.Tick(dt);
                var v=dodge>0?StepVelocity(dt,MovementInput()):dir*6.4f;
                v=Approach(v,dt);v.Y=FlightSpeed(dt);
                if(dodge>0)v=PursuitVelocity(dt,v);
                var before=body.Position;body.Velocity=v;body.MoveAndSlide();
                if(body.IsOnFloor())flow.Land();
                AfterMovement(before,dt);Contact();
                if(rival.Hp>0&&foes.Contains(rival))TickFoe(rival,dt);
                TickFactions(dt);
            }
            async Task Until(Func<bool> done,int max,string why)
            {
                for(int i=0;i<max&&!done();i++)await Tick();
                Need(done(),why+" player="+body.Position+" rival="+rival.A.Pos+" windup="+rival.Windup);
            }
            bool Cue()=>rival.A.Tag.Text=="SONÍDO · CLOSING";
            StaticBody3D Block(Vector3 center,Vector3 dir,float thickness=.04f)
            {
                var w=new StaticBody3D{Position=center+Vector3.Up*.115f,CollisionLayer=1,CollisionMask=0,
                    Rotation=Vector3.Up*Facing(dir)};
                w.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(1.6f,.23f,thickness)}});
                worldActors.AddChild(w);return w;
            }
            for(int test=0;test<9;test++)
            {
                bool healthy=test==0,stand=test==1,parry=test==2,retreat=test==3,blocked=test==4,
                    interrupted=test==5,jump=test==6,party=test==7,hitCero=test==8;
                stage=test switch{0=>"healthy original grounded wait",1=>"actual empowered Cero to standing Crescent",
                    2=>"actual empowered Cero to real parry",3=>"physical retreat from fixed movement endpoint",
                    4=>"actual low preflight obstruction",5=>"existing actual launch interrupted cast",
                    6=>"old normal jump excludes post-Cero ground response",7=>"staged party exclusion",
                    _=>"actual standing Cero preserves old moving recovery before committed advance"};
                time=10+30*test;await Place(hitCero?11f:7.4f);
                if(test==1)
                {
                    // Accepted ordinary hits through the live encounter
                    // damage path enter the existing 55% health phase.
                    int blows=0;
                    while(rival.Hp*100>rival.Max*55&&blows++<20)ApplyDamage(1,rival,8,8);
                    Need(rival.Hp>0&&RiftRivalEmpowered(rival)&&blows<20,"actual accepted empowerment gate");
                    await Place();
                }
                Need(healthy? !RiftRivalEmpowered(rival):RiftRivalEmpowered(rival),"actual healthy/empowered phase");
                int phaseHp=rival.Hp;
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged roster exclusion, not network simulation");
                }
                if(healthy){ToggleFocus();Need(focus==rival,"actual healthy lock selection");}
                else Need(focus==null,"empowered Cero needs no focus");
                await Until(()=>rival.CastUntil>time,15,"actual original committed Cero");
                var warning=rival.HadoWarning;
                var source=rival.HadoOrigin;var bearing=rival.HadoAxis;
                float commit=time;
                Need(warning!=null&&warning.Name.ToString()=="RiftGranReyLane"&&warning.Mesh is PlaneMesh lane&&
                    Mathf.Abs(lane.Size.X-2.7f)<.002f&&Mathf.Abs(rival.CastUntil-time-1.55f)<.02f&&
                    Mathf.Abs(rival.NextCast-time-9)<.02f&&InHado(rival,body.Position),
                    "exact original lane, duration, cooldown and grounded threat");
                if(interrupted)
                {
                    // Native existing ordinary launch reaction cancels the
                    // old warning; no resolved Cero may grant a new route.
                    Lift(rival,8.4f);
                    Need(rival.CastUntil==0&&rival.HadoWarning==null&&rival.Vertical>0,"real original launch cancellation");
                    for(int i=0;i<100;i++){await Tick();Need(!Cue(),"interrupted unresolved Cero cannot arm a response");}
                    GD.Print("RIVAL GROUND interrupted Cero original launch/cleanup retained");
                    continue;
                }

                var startPlayer=body.Position;
                float hp=life;
                if(!hitCero)
                {
                    for(int i=0;i<35&&(body.Position-startPlayer).Dot(across)<2.05f&&rival.CastUntil>time;i++)
                        await Tick(across);
                    Need((body.Position-startPlayer).Dot(across)>1.9f&&!InHado(rival,body.Position)&&rival.CastUntil>time&&body.IsOnFloor(),
                        "actual native ground sidestep exits original Cero lane");
                }
                while(rival.CastUntil>0)
                {
                    Need(rival.HadoOrigin==source&&rival.HadoAxis==bearing&&rival.HadoWarning==warning&&
                        rival.A.Pos.IsEqualApprox(source),"committed Cero never moves or retargets");
                    await Tick();
                    Need(time-commit<2,"actual original bounded Cero clock");
                }
                float impact=time;
                Need(rival.HadoWarning==null&&Mathf.Abs(rival.Delay-1.3f)<.02f&&rival.Hp==phaseHp&&
                    (hitCero?!rival.RivalOpening&&Mathf.Abs(hp-life-IncomingDamage(rival)*FieldAtPlayer().Incoming)<.08f:
                        life==hp&&rival.RivalOpening),
                    "actual original Cero standing damage or exact sidestep earned miss opening");
                hp=life;
                if(jump)
                {
                    Jump(); // actual ordinary launch input path, no altitude injection
                    await Tick();
                    Need(!body.IsOnFloor()&&body.Position.Y>.02f,"actual normal jump during earned window");
                    await Until(()=>body.IsOnFloor(),85,"actual original normal jump lands");
                    Need(!Cue(),"jump cannot turn old recovery into ground motor");
                }
                for(int i=0;i<100&&rival.Delay>0;i++)
                {
                    var prior=rival.A.Pos;
                    await Tick();
                    Need(!Cue()&&(hitCero?rival.A.Pos.DistanceTo(prior)<=2.6f*dt+.004f:rival.A.Pos.IsEqualApprox(source)),
                        "exact old ordinary hit-recovery movement or entire stationary earned miss opening");
                }
                if(hitCero)
                {
                    Need(rival.A.Pos.DistanceTo(source)>3.1f&&rival.A.Pos.DistanceTo(source)<3.55f&&life==hp,
                        "actual unchanged original Cero hit-recovery movement");
                    source=rival.A.Pos;
                }
                Need(time-impact>=1.3f-dt-.005f&&time-impact<=1.3f+2*dt&&rival.Delay<=0,
                    "actual full original 1.3s recovery complete");

                float earnedRest=time-impact;
                var committedPlayer=body.Position;
                var delta=Flat(committedPlayer-source);
                Need(delta.Length() is >=6 and <=8.2f&&body.IsOnFloor(),"actual post-miss ordinary ground acquisition gap");
                var to=delta.Normalized();
                var goal=source+to*Mathf.Min(6,delta.Length()-2.2f);
                Need(Swept(source,goal),"actual fixed endpoint route originally clear");
                StaticBody3D? wall=null;
                if(blocked)
                {
                    wall=Block(source+to*2.8f,to);await Frames(3);
                    Need(!Swept(source,goal)&&ClearTownPath(source,committedPlayer),
                        "actual low body blocks proposed whole route while chest LOS stays clear");
                }
                bool shouldAdvance=enabled&&(stand||parry||retreat||hitCero);
                await Tick();
                if(shouldAdvance)
                    Need(Cue()&&rival.A.Dashing&&rival.A.Pos.IsEqualApprox(source)&&rival.Warning==null&&life==hp,
                        "actual visible motor cue precedes any displacement/damage");
                else Need(!Cue()&&rival.A.Pos.DistanceTo(source)<.05f,"old or rejected ordinary movement");
                var old=rival.A.Pos;var lastMotorEnd=source;float maxStep=0;
                int steps=0,dashes=shouldAdvance?1:0;
                while(steps++<40&&rival.Warning==null)
                {
                    await Tick(retreat?to:Vector3.Zero);
                    var step=rival.A.Pos-old;
                    maxStep=Mathf.Max(maxStep,step.Length());
                    if(Cue())
                    {
                        dashes++;lastMotorEnd=rival.A.Pos;
                        Need(step.Length()<=9*dt+.002f&&Swept(old,rival.A.Pos)&&
                            Flat(rival.A.Pos-source).Cross(to).Length()<.025f&&rival.A.Pos.DistanceTo(source)<=6.01f&&
                            rival.Warning==null&&life==hp&&rival.Hp==phaseHp,
                            "actual fixed, finite, swept motor, no retargeting or hit during motion");
                    }
                    old=rival.A.Pos;
                }
                float approach=source.DistanceTo(rival.A.Pos);
                if(shouldAdvance)
                {
                    Need(dashes>20&&maxStep>.12f&&lastMotorEnd.DistanceTo(goal)<.025f&&source.DistanceTo(lastMotorEnd)>5,
                        "actual committed route closes >5m, at exact original snapshot endpoint");
                    if(retreat)
                    {
                        Need(body.Position.DistanceTo(committedPlayer)>2.5f&&rival.Warning==null&&
                            rival.A.Pos.DistanceTo(body.Position)>2.35f&&life==hp,
                            "actual moving player escapes committed approach, no automatic hit/warning");
                        for(int i=0;i<30;i++)
                        {
                            await Tick(to);
                            Need(!Cue(),"same completed Cero cannot start another ground route");
                        }
                    }
                    else Need(rival.Warning!=null&&rival.Windup>0,"actual original Crescent reaches grounded still player sooner");
                }
                else
                {
                    Need(dashes==0&&maxStep<=2.6f*dt+.004f&&approach<1.9f&&rival.Warning==null,
                        "actual old normal 2.6m/s approach or excluded response");
                }
                if(stand||parry||hitCero)
                {
                    // Both arms eventually acquire the same real old
                    // warning, with exact original timing and defense.
                    await Until(()=>rival.Warning!=null&&rival.Windup>0,180,"actual ordinary Crescent acquired");
                    var mark=rival.Warning!;var pos=mark.Position;
                    Need(Mathf.Abs(rival.Duration-.81f)<.002f&&mark.Mesh is PlaneMesh crescent&&
                        Mathf.Abs(crescent.Size.X-5.4f)<.002f&&InsideAttack(rival),
                        "unchanged full ordinary .81s warning and actual melee geometry");
                    hp=life;
                    if(parry)
                    {
                        await Until(()=>rival.Windup<=.10f,100,"actual late Crescent defense window");
                        Mouse(true);GuardCancel();
                    }
                    for(int i=0;i<100&&rival.Windup>0;i++)
                    {
                        Need(rival.Warning==mark&&mark.Position==pos,"old committed Crescent remains fixed");
                        await Tick();
                    }
                    Mouse(false);
                    Need(rival.Warning==null&&Mathf.Abs(rival.Delay-1.7f)<.02f&&rival.Hp==phaseHp,
                        "original actual melee contact/recovery, no motor damage");
                    if(parry)Need(life==hp&&counterTarget==rival&&precision=="Perfect parry","actual accepted ordinary Crescent parry");
                    else Need(Mathf.Abs((hp-life)-9*FieldAtPlayer().Incoming)<.08f,"unchanged actual standing Crescent damage");
                }
                GD.Print($"RIVAL GROUND {stage} {(enabled?"candidate":"baseline")} 40tick approach={approach:F3} maxStep={maxStep:F3} motorFrames={dashes} oldCeroRecovery={earnedRest:F2} life={life:F2}");
                if(wall!=null){wall.QueueFree();await Frames(3);}
                companions.Clear();
            }
            // Extra native post-lock physical blocker: preflight clear, add
            // a genuine thin low body on the exact next fine segment.
            stage="actual post-cue blocker cancels one motor tick";
            await Place();time+=30;await Until(()=>rival.CastUntil>time,15,"actual extra empowered Cero");
            var p0=body.Position;
            for(int i=0;i<35&&(body.Position-p0).Dot(across)<2.05f;i++)await Tick(across);
            Need(!InHado(rival,body.Position),"real Cero sidestep");
            await Until(()=>rival.CastUntil==0,130,"actual extra Cero resolves");
            await Until(()=>rival.Delay<=0,120,"actual original full recovered opening");
            var cueSource=rival.A.Pos;
            await Tick();
            if(enabled)Need(Cue()&&rival.A.Pos.IsEqualApprox(cueSource),"actual committed motor before late blocker");
            var begin=rival.A.Pos;var travel=Flat(body.Position-begin).Normalized();
            var next=begin+travel*.15f;
            Need(Swept(begin,next),"actual clear next fine step");
            var late=Block(begin+travel*.075f,travel,.016f);await Frames(3);
            using(var q=PhysicsRayQueryParameters3D.Create(begin+Vector3.Up*.13f,next+Vector3.Up*.13f,1,[body.GetRid()]))
            {
                q.HitFromInside=true;using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
                Need(hit.Count>0&&hit["collider"].AsGodotObject()==late&&!Swept(begin,next)&&ClearTownPath(begin,body.Position),
                    "real new low collider blocks actual next motor segment during clear chest LOS");
            }
            await Tick();
            if(enabled)Need(!Cue()&&!rival.A.Dashing&&rival.A.Pos.IsEqualApprox(begin)&&rival.Warning==null,
                "actual cancellation before blocked displacement, no same-tick unchecked fallback");
            late.QueueFree();await Frames(3);
            for(int i=0;i<15;i++){await Tick();Need(!Cue(),"cancelled attempt not rearmed on clear route");}

            int priorCoins=j.Coins,priorRenown=j.Reputation(j.Allegiance);
            await Kill(rival);
            Need(j.RiftWins==1&&j.Reputation(j.Allegiance)==priorRenown+1&&j.Coins>=priorCoins+30&&
                j.RivalResistance==1&&j.Invasion==RiftPhase.Quiet&&invader==null,
                "original actual faction victory, learned resistance, coins and cleanup");
            int coins=j.Coins;Need(j.DefeatInvader(RiftPhase.Rival,1)==""&&coins==j.Coins,"no duplicate faction reward");
            TickFactions(dt);await Frames(3);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"RIVAL GROUND ADVANCE {(enabled?"PASS":"BASELINE")} COMPLETE 10 original faction reward and controlled reaction constraints");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{Mouse(false);}
    }
}

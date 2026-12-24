using Godot;
using System.IO;

namespace Adventure;

public partial class RailSkitterTeamworkCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rail-skitter-teamwork-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Rail Skitter teamwork profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckRailSkitterTeamwork();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRailSkitterTeamwork()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        bool StrictSegment(Vector3 from,Vector3 to)
        {
            if(from==to)return true;
            bool ClearAt(float height)
            {
                using var q=PhysicsRayQueryParameters3D.Create(from+Vector3.Up*height,to+Vector3.Up*height,1,[body.GetRid()]);
                q.HitFromInside=true;
                using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);return r.Count==0;
            }
            return ClearAt(1f)&&ClearAt(.13f);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int test=0;test<6;test++)
            {
                bool stand=test==0,evade=test==1,single=test==2,opposed=test==3,blocked=test==4,interrupt=test==5;
                bool shouldFlank=!baseline&&(stand||evade||interrupt);
                stage=test switch{0=>"standing twin authored wave",1=>"actual sidestep from both new lanes",
                    2=>"single skitter",3=>"already opposed skitters",4=>"controlled real .13m low swept blocker",_=>"actual original warning interruption"};
                int tier=single?8:20;
                string seed=ProjectSettings.GlobalizePath("user://skitter-team-"+test+".json");
                int[] receipts=new int[Contracts.Count];
                for(int t=8;t<tier;t+=2)receipts[(t-8)/2]=3;
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=30,Training=3,OriginStep=3,Realm=0,Cleared=3,ContractReceipts=receipts
                }));
                companions.Clear();j=Journey.Load(seed);
                Need(j.CanPlayContract(tier)&&j.ContractStep(tier)==0,"actual authored unlocked first-wave checkpoint");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(test==0)SetupNetwork();await Frames(4);
                LoadContractWave(tier,0,true);await Frames(4);
                var pack=foes.Where(f=>f.ContractKind>=0).ToArray();
                Need(pack.Length==(single?1:2)&&pack.All(f=>f.ContractKind==0&&f.ContractStats==Contracts.Enemy(tier,0)&&
                    f.Hp==f.Max&&!f.ContractElite&&!f.ContractGuardian&&f.A.Pos.IsEqualApprox(f.Home)),
                    "actual full authored Rail Skitter group, not spawned replacement");
                var first=pack[0];Foe? second=single?null:pack[1];
                int firstHp=first.Hp,secondHp=second?.Hp??0;
                var firstStart=first.A.Pos;var secondStart=second?.A.Pos??Vector3.Zero;
                foreach(var other in foes.Where(f=>!pack.Contains(f))){other.Hp=0;other.A.Root.Hide();}
                var middle=single?firstStart:firstStart.Lerp(secondStart,.5f);
                if(!single)Need(Mathf.Abs(firstStart.DistanceTo(secondStart)-5)<.02f,"actual authored 5m formation");
                Vector3 axis=new[]{Vector3.Back,Vector3.Forward}.FirstOrDefault(a=>
                    ClearTownPath(firstStart,middle+a*4.8f)&&(single||ClearTownPath(secondStart,middle+a*4.8f))&&
                    (!evade||StrictSegment(middle+a*4.8f,middle+a*4.8f+Vector3.Right*6.1f)||
                        StrictSegment(middle+a*4.8f,middle+a*4.8f+Vector3.Left*6.1f)));
                Need(axis!=Vector3.Zero,"authored clear road approach");
                body.Position=opposed?middle:middle+axis*4.8f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(-axis);
                time=10+60*test;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=null;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(first)&&(single||Engaged(second!))&&
                    ClearTownPath(first.A.Pos,body.Position)&&(single||ClearTownPath(second!.A.Pos,body.Position)),
                    "actual grounded engaged authored pack");
                var playerStart=body.Position;
                float AngleDot()=>single?-1:Flat(playerStart-firstStart).Normalized().Dot(Flat(playerStart-second!.A.Pos).Normalized());
                float beginningDot=AngleDot(),committedDot=beginningDot;
                Need(single||opposed?beginningDot<-.9f:beginningDot>.52f&&beginningDot<.65f,
                    "actual authored same-side/fully opposed approach angle");
                float originalGap=single?0:Flat(playerStart-secondStart).Length();
                Need(single||originalGap<=5.6f+.001f,"original stationary waiting band");
                StaticBody3D? wall=null;
                if(blocked)
                {
                    var forward=Flat(playerStart-secondStart).Normalized();
                    var partner=Flat(playerStart-firstStart).Normalized();
                    var lateral=forward.Cross(Vector3.Up);
                    var plus=(Flat(playerStart-(secondStart+lateral*3.2f*dt))).Normalized().Dot(partner);
                    var minus=(Flat(playerStart-(secondStart-lateral*3.2f*dt))).Normalized().Dot(partner);
                    var dir=plus<minus?lateral:-lateral;
                    var next=secondStart+dir*(3.2f*dt);
                    Need(StrictSegment(secondStart,next)&&ClearTownPath(secondStart,next),"original lateral fine step unobstructed");
                    wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,Position=secondStart+dir*.026f+Vector3.Up*.115f,
                        Rotation=Vector3.Up*Facing(dir)};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(.45f,.23f,.012f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    using var q=PhysicsRayQueryParameters3D.Create(secondStart+Vector3.Up*.13f,next+Vector3.Up*.13f,1,[body.GetRid()]);
                    q.HitFromInside=true;
                    using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
                    Need(r.Count>0&&r["collider"].AsGodotObject()==wall&&!StrictSegment(secondStart,next)&&
                        ClearTownPath(secondStart,next)&&ClearTownPath(secondStart,playerStart),
                        "real controlled low body blocks exact proposed step, normal chest LOS clear");
                }

                float fImpact=-1,sImpact=-1,firstDamage=0,secondDamage=0;
                bool fOutside=false,sOutside=false,observedFlank=false;
                float maxLateral=0;int waiting=0;
                async Task Tick(Vector3 planar=default)
                {
                    await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);footwork.Tick(dt);
                    var motion=dodge>0?StepVelocity(dt,MovementInput()):planar;
                    motion=Approach(motion,dt);motion.Y=FlightSpeed(dt);
                    if(dodge>0)motion=PursuitVelocity(dt,motion);
                    var before=body.Position;body.Velocity=motion;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();
                    foreach(var f in pack)
                    {
                        if(f.Hp<=0||!foes.Contains(f))continue;
                        bool committed=f.Windup>0;float prior=f.LastImpact,hp=life;
                        bool outside=committed&&!ContractThreat(f,body.Position);
                        var old=f.A.Pos;
                        TickFoe(f,dt);
                        if(f==second&&first.Windup>0&&f.Windup<=0)
                        {
                            waiting++;
                            var change=Flat(f.A.Pos-old);
                            if(change.Length()>.0001f)
                            {
                                Need(change.Length()<=3.2f*dt+.001f&&StrictSegment(old,f.A.Pos),
                                    "actual waiting movement bounded and independently physics swept");
                                Need(Mathf.Abs(change.Normalized().Dot(Flat(playerStart-old).Normalized()))<.01f,
                                    "actual movement lateral rather than extra pressure or teleport");
                                Need(f.A.Tag.Text=="FLANKING","actual flank presentation only during movement");
                                observedFlank=true;maxLateral=Mathf.Max(maxLateral,Flat(f.A.Pos-secondStart).Length());
                            }
                        }
                        if(f.LastImpact>prior)
                        {
                            if(f==first&&fImpact<0){fImpact=time;firstDamage=hp-life;fOutside=outside;Need(Mathf.Abs(f.Delay-1.2f)<.002f,"original first recovery");}
                            if(f==second&&sImpact<0){sImpact=time;secondDamage=hp-life;sOutside=outside;Need(Mathf.Abs(f.Delay-1.2f)<.002f,"original second recovery");}
                        }
                    }
                }
                async Task Until(Func<bool> done,int max,string why)
                {
                    for(int i=0;i<max&&!done();i++)await Tick();
                    Need(done(),why+" player="+body.Position+" first="+first.Windup+" second="+second?.Windup);
                }
                await Until(()=>first.Windup>0,45,"actual first fixed rush records warning");
                Need(first.Warning!=null&&first.Duration==.85f&&first.ContractStats.Damage==Contracts.Enemy(tier,0).Damage&&
                    first.Pattern.Width==1.25f&&first.Pattern.Depth==4&&first.Pattern.Reach==7&&
                    first.A.Pos.IsEqualApprox(firstStart)&&first.Pattern.Recovery==1.2f&&InsideAttack(first),
                    "unchanged real first warning, dimensions and damage");
                float firstCommit=time;var firstMark=first.ContractCenter;float firstHeading=first.ContractHeading;
                if(!single)Need(second!.Windup==0&&second.Warning==null,"original scheduling denies immediate second warning");
                if(interrupt)
                {
                    for(int i=0;i<12;i++)await Tick();
                    Need(first.Warning!=null&&first.Windup>.5f&&second!.Warning==null,"real first commitment before existing interruption");
                    if(shouldFlank)Need(observedFlank&&maxLateral>.45f,"actual interrupted partner had begun a flank");
                    else Need(!observedFlank&&second.A.Pos.IsEqualApprox(secondStart),"old interrupted wait remains planted");
                    var stopped=second.A.Pos;
                    // Existing ordinary launch reaction owns the cancellation; this control invokes the real effect directly.
                    Lift(first,8.4f);
                    Need(first.Vertical>0&&first.Stun>0&&first.Warning==null,"actual launch reaction cancelled first warning");
                    await Tick();
                    Need(first.Warning==null&&first.LastImpact==0&&second.Windup>0&&second.Warning!=null&&second.A.Pos.IsEqualApprox(stopped),
                        "original clear releases partner immediately, no stale flank or hit");
                    GD.Print($"SKITTER {stage} {(baseline?"BASELINE":"PASS")} flank={maxLateral:F3} nextTell={second.Duration:F2}");
                    await Frames(3);continue;
                }
                if(!single)
                {
                    await Until(()=>second!.Windup>0,80,"actual second scheduler grants full original tell");
                    Need(first.Warning!=null&&first.ContractCenter==firstMark&&first.ContractHeading==firstHeading&&
                        first.A.Pos.IsEqualApprox(firstStart)&&second!.Warning!=null&&Mathf.Abs(second.Duration-.85f)<.001f&&
                        first.Windup is >0 and <.19f&&time-firstCommit>=.66f&&time-firstCommit<.72f,
                        "unchanged first lane and no earlier second commitment");
                    committedDot=AngleDot();
                    if(shouldFlank)
                        Need(observedFlank&&maxLateral>=.8f&&maxLateral<=2.2f&&AngleDot()<beginningDot-.11f&&
                            Flat(second.A.Pos-secondStart).Length()>=.8f&&InsideAttack(second),
                            "actual waiting flank widens two approach bearings, new genuine second lane hits initial player");
                    else Need(!observedFlank&&second.A.Pos.IsEqualApprox(secondStart)&&Mathf.Abs(AngleDot()-beginningDot)<.002f,
                        "old/control waiting skitter does not shift or offset the tell");
                    if(evade)
                    {
                        var dir=new[]{Vector3.Right,Vector3.Left,axis,-axis}.FirstOrDefault(v=>
                            StrictSegment(body.Position,body.Position+v*6.1f)&&
                            !ContractThreat(first,body.Position+v*3)&&!ContractThreat(second,body.Position+v*3)&&
                            !ContractThreat(first,body.Position+v*6)&&!ContractThreat(second,body.Position+v*6));
                        Need(dir!=Vector3.Zero,"actual clear independent common sidestep of committed pair");
                        focus=null;yaw=Facing(dir);KeyState(Key.W,true);Dodge();
                        Need(dodge>0,"actual accepted native directional step");
                        for(int i=0;i<40&&dodge>0;i++)await Tick();
                        KeyState(Key.W,false);
                        Need(body.IsOnFloor()&&Flat(body.Position-playerStart).Length()>=3&&
                            !ContractThreat(first,body.Position)&&!ContractThreat(second,body.Position),
                            "actual physical exit from both committed lane shapes");
                    }
                }
                await Until(()=>fImpact>0&&(single||sImpact>0),120,"actual first and second original impacts both resolve");
                Need(first.Hp==firstHp&&first.Warning==null&&first.ContractCenter==firstMark&&first.ContractHeading==firstHeading,
                    "no allied damage or first lane retarget");
                if(!single)Need(second!.Hp==secondHp&&second.Warning==null&&sImpact-fImpact>=.66f&&sImpact-fImpact<=.72f,
                    "unchanged original staggered contact timing and no self damage");
                if(evade)Need(fOutside&&sOutside&&firstDamage==0&&secondDamage==0&&dodge<=0,
                    "actual physical escape at both contact ticks, not only iframe protection");
                else
                {
                    float expected=first.ContractStats.Damage*FieldAtPlayer().Incoming;
                    Need(Mathf.Abs(firstDamage-expected)<.06f&&(single||Mathf.Abs(secondDamage-expected)<.06f),
                        "unchanged real standing loss per original hit");
                }
                GD.Print($"SKITTER {stage} {(baseline?"BASELINE":"PASS")} waitFrames={waiting} lateral={maxLateral:F3} angleDot={beginningDot:F3}->{committedDot:F3} gap={sImpact-fImpact:F3} hp={firstDamage:F2}/{secondDamage:F2} outside={fOutside}/{sOutside}");
                if(wall!=null){wall.QueueFree();await Frames(3);}
                await Frames(2);
            }
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong cleanup=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-cleanup<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio owner retired");
            GD.Print($"RAIL SKITTER TEAMWORK {(baseline?"BASELINE":"PASS")} COMPLETE 6");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally{KeyState(Key.W,false);}
    }
}

using Godot;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Adventure;

public partial class AerialStepActingCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/aerial-step-acting-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated aerial step acting profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckAerialStepActing();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
    internal void Deliver(InputEvent e)=>base._UnhandledInput(e);
    internal void ControllerTick(double dt)=>base._PhysicsProcess(dt);
}

internal sealed partial class Actor
{
    internal (Vector3 Left,Vector3 Right,float Bank,float Pitch,float Mix,float DefenseAge,bool Defending) AerialStepQaPose()
    {
        for(int i=0;i<2;i++)
        {
            float scale=thighs[i].Scale.Y;
            if(Mathf.Abs(thighs[i].Position.DistanceTo(knees[i].Position)-.43f*scale)>.002f||
                Mathf.Abs(knees[i].Position.DistanceTo(feet[i].Position)-.292f*scale)>.002f||
                !float.IsFinite(feet[i].Position.LengthSquared())||
                useSkeleton&&bones.GetBoneGlobalPose(limbs[i].Foot).Origin.DistanceTo(feet[i].Position)>.006f)
                throw new InvalidOperationException("Original two-link IK or native skinned pose detached");
        }
        return (feet[0].Position,feet[1].Position,Rig.UpperBodyPivot.Rotation.Z,
            Rig.UpperBodyPivot.Rotation.X,currentMix,defenseAge,defense==Defense.Evade);
    }
}

public partial class Expedition
{
    protected async Task CheckAerialStepActing()
    {
        const float dt=1f/60f;
        bool candidate=OS.GetCmdlineUserArgs().Contains("aerial-step-acting");
        int exitCode=0,cases=0;
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static bool Near(float a,float b,float tolerance=.002f)=>Mathf.Abs(a-b)<tolerance;
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        float Weight()=>typeof(Actor).GetField("aerialStepWeight",flags)?.GetValue(player) is float x?x:0;
        Vector3 Bearing()=>typeof(Actor).GetField("aerialStepBearing",flags)?.GetValue(player) is Vector3 x?x:Vector3.Zero;
        int Lead()=>typeof(Actor).GetField("aerialStepLead",flags)?.GetValue(player) is int x?x:-1;
        bool Armed()=>typeof(Actor).GetField("aerialStepArmed",flags)?.GetValue(player) is true;
        var scene=(AerialStepActingCheck)this;
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tick(){await Frames();scene.ControllerTick(dt);}
        void Deliver(Key key,bool pressed=true)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed};
            Input.ParseInputEvent(e);scene.Deliver(e);
        }
        void Tap(Key key){Deliver(key);Deliver(key,false);}
        void Strike(){using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};scene.Deliver(e);}
        async Task Held(Key key)
        {
            Deliver(key);await Frames(2);
            Need(Input.IsKeyPressed(key),"Actual native held input "+key);
        }
        void ReleaseKeys(){foreach(var key in new[]{Key.A,Key.D,Key.S,Key.W,Key.Shift,Key.Space,Key.Ctrl})Deliver(key,false);}
        void ClearAudio(){foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}}
        Journey Profile(int route)
        {
            string file=ProjectSettings.GlobalizePath($"user://aerial-step-{route}.json");
            File.WriteAllText(file,$$"""
                {"Route":{{route}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Realm":2,"Cleared":2,"SurveyRank":2,"Remembered":7}
                """);
            var state=Journey.Load(file);state.StartTestRun();return state;
        }
        void ResetFoe(Foe f)
        {
            f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.Respawn=9999;f.Delay=60;f.A.Root.Hide();
        }
        var profiles=new[]{1,2,3,4,5};
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(int route in profiles)
            {
                j=Profile(route);wardrobe=Wardrobe.Starter(route);Build();
                if(route==1)SetupNetwork();
                await Frames(4);
                Need(Form==route&&!j.OpeningActive&&j.Realm==2,"Actual native awakened faction "+route);
                string[] modes=route==1?["left","right","back","forward","ground","vertical","travel","blocked","midblocked","interrupt","cast-hit","cast-iframe"]:
                    ["left","back","forward"];
                foreach(string mode in modes)
                {
                    ReleaseKeys();await Frames(2);
                    Close();ResetMovement();ResetFlow();release=new();EndRegalia();Refit();await Frames(2);
                    life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                    evadeUntil=perfectUntil=clashReady=0;time=20+cases*20;saveAt=0;
                    Array.Clear(cooldown);Array.Clear(extraCooldowns);focus=null;
                    bool midblocked=mode=="midblocked";
                    bool cast=mode.StartsWith("cast-"),blocked=mode is "blocked" or "midblocked",travel=mode=="travel",ground=mode=="ground";
                    bool vertical=mode=="vertical",interrupt=mode=="interrupt";
                    bool sideways=mode is "left" or "right" or "interrupt" or "cast-iframe" or "cast-hit";
                    bool eligible=sideways||mode=="back";
                    var foe=foes.Single(f=>f.WorldId==3);
                    foreach(var f in foes)ResetFoe(f);
                    // Original authored clear Hueco field/caster line, not
                    // a guessed camera direction or fabricated body motion.
                    var center=foe.Home;
                    var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                        ClearTownPath(center,center+v*7.5f)&&
                        ClearTownPath(center,center+v*7.5f+v.Cross(Vector3.Up)*5.5f)&&
                        ClearTownPath(center,center+v*7.5f-v.Cross(Vector3.Up)*5.5f));
                    Need(axis!=Vector3.Zero,"Actual authored open field");
                    body.Position=center+axis*7.5f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    yaw=Facing(-axis);player.Root.Rotation=Vector3.Up*yaw;
                    await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                    Need(body.IsOnFloor(),"Actual native floor");
                    if(!travel&&!blocked)
                    {
                        foe.Hp=foe.Max;foe.Respawn=0;foe.NextCast=0;foe.Delay=cast?0:60;
                        foe.A.Pos=center;foe.A.Root.Show();Tap(Key.Tab);
                        Need(focus==foe&&MovementCombat&&!Friendly(foe),"Actual Tab selected native field foe");
                    }
                    else if(blocked)combatUntil=time+10;
                    else Need(!MovementCombat&&TravelStep,"Actual idle travel");
                    await Tick();
                    StaticBody3D? blocker=null;
                    if(blocked)
                    {
                        // Controlled physical collider: no orbit/target and
                        // a real wall immediately beside the existing capsule.
                        blocker=new StaticBody3D{CollisionLayer=1};
                        var left=Vector3.Left.Rotated(Vector3.Up,yaw);
                        // The second placement allows the original first
                        // movement tick(s), then consumes real requested
                        // movement while the existing paid step is live.
                        blocker.Position=body.Position+left*(.389f+(midblocked?1.45f:0))+Vector3.Up*1.5f;
                        blocker.Rotation=Vector3.Up*yaw;
                        blocker.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(.10f,5,4)}});
                        worldActors.AddChild(blocker);await Frames(2);
                    }
                    float castDeadline=0;
                    if(cast)
                    {
                        for(int n=0;n<45&&foe.CastUntil==0;n++)await Tick();
                        Need(foe.CastUntil>time&&foe.HadoWarning==null&&IncomingName(foe)=="Bala",
                            "Actual ordinary tracking Bala commitment");
                        castDeadline=foe.CastUntil;
                        while(castDeadline-time>(mode=="cast-iframe"?.425f:.55f))await Tick();
                    }
                    if(!ground)
                    {
                        Tap(Key.Space);
                        for(int n=0;n<17;n++)await Tick();
                        Need(InFlight&&!body.IsOnFloor()&&player.InAir&&body.Position.Y>center.Y+.65f,
                            "Actual player jumped into airborne step "+mode);
                    }
                    Key direction=mode=="right"?Key.D:mode=="back"?Key.S:mode=="forward"?Key.W:Key.A;
                    await Held(direction);
                    if(vertical)await Held(Key.Ctrl);
                    int price=StepCost;float sp=energy,ex=Exertion;
                    var start=body.Position;float started=time,lifeBefore=life;
                    Tap(Key.Shift);
                    Need(dodge==Footwork.Duration&&dash>0&&
                        (travel?Near(Exertion,ex-price)&&energy==sp:Near(sp-energy,price)&&Exertion==ex),
                        "Actual accepted existing paid step "+mode);
                    float originalDash=dash;
                    Need(Armed()==(candidate&&(eligible||blocked)),
                        "Only paid eligible airborne horizontal input arms; collision rejection occurs on real movement sample "+mode);
                    if(vertical)Need(verticalStep==-1,"Actual vertical Shift control");
                    var heading=footwork.Heading;
                    ReleaseKeys();await Frames(2);
                    // Source/current build comparison records actual authority
                    // at every native tick independently of the pose overlay.
                    using var authority=new MemoryStream();using var writer=new BinaryWriter(authority);
                    void F(float x)=>writer.Write(Math.Round(x,4));
                    void V(Vector3 p){F(p.X);F(p.Y);F(p.Z);}
                    float peak=0,maxSpan=0,maxBank=0,peakPitch=0,travelled=0,maxAirFootChange=0;
                    float nativeSpan=float.NegativeInfinity,nativeBank=float.NegativeInfinity,nativePitch=float.NegativeInfinity;
                    Vector3 actualInitialBearing=Vector3.Zero;
                    int actualLead=-1;
                    Vector3 priorFoot=player.AerialStepQaPose().Left,priorRightFoot=player.AerialStepQaPose().Right;
                    float priorVisualWeight=0,priorDefenseAge=0,priorDodge=dodge,maxExitDelta=0;
                    bool priorArmed=Armed(),priorAir=player.InAir,priorDefending=false;
                    Vector3 priorMotion=player.LocalMotion;
                    int retainedLead=-1,ticksPaid=0,activeTicks=0;
                    Vector3 priorPos=body.Position;
                    bool contactResolved=false,interruptSent=false,blockSawMotion=false,blockSawPin=false;
                    for(int n=0;n<52;n++)
                    {
                        await Tick();
                        var pose=player.AerialStepQaPose();
                        // Capture all fields for this completed native pose
                        // before an actual new LMB correctly clears them.
                        float weight=Weight();
                        var sampledBearing=Bearing();
                        int sampledLead=Lead();
                        bool sampledArmed=Armed(),sampledAir=player.InAir;
                        float plannedFraction=0;
                        if(dodge>0)
                        {
                            var interval=footwork.ProgressInterval(dodge,dt);
                            plannedFraction=interval.To-interval.From;
                        }
                        if(blocked&&dodge>0)
                        {
                            if(player.LocalMotion.LengthSquared()>=.25f)blockSawMotion=true;
                            else if(plannedFraction>.01f)
                            {
                                // A 6m ordinary step requesting >.01 of its
                                // path per 60Hz tick is decidedly nonzero.
                                blockSawPin=true;
                                Need(weight==0,"Actual physical block cannot invent directional acting");
                                if(candidate&&midblocked&&blockSawMotion)
                                    Need(!sampledArmed,"Previously moving step clears its bearing on real collision");
                            }
                        }
                        float adjacentL=priorFoot.DistanceTo(pose.Left),adjacentR=priorRightFoot.DistanceTo(pose.Right);
                        if(priorVisualWeight>0&&weight==0)
                            maxExitDelta=Mathf.Max(maxExitDelta,Mathf.Max(adjacentL,adjacentR));
                        // The first inactive pose is still part of the
                        // continuity test. It cannot hide behind the active
                        // weight filter, including accepted action reentry.
                        if((weight>0||priorVisualWeight>0)&&sampledAir&&priorAir)
                            Need(adjacentL<.25f&&adjacentR<.25f,
                                $"AERIAL STEP EXIT/ENTRY route={route} mode={mode} frame={n} priorWeight={priorVisualWeight:R} weight={weight:R} priorDefenseAge={priorDefenseAge:R} defenseAge={pose.DefenseAge:R} priorDefending={priorDefending} defending={pose.Defending} priorArmed={priorArmed} armed={sampledArmed} prevDodge={priorDodge:R} dodge={dodge:R} requestedProgress={plannedFraction:R} priorMotion={priorMotion} localMotion={player.LocalMotion} leftDelta={adjacentL:R} rightDelta={adjacentR:R} prevL={priorFoot} newL={pose.Left} prevR={priorRightFoot} newR={pose.Right} strike={player.StrikeStep}");
                        if(dodge>0)
                        {
                            ticksPaid++;
                            if(player.InAir&&player.LocalMotion.LengthSquared()>.25f)
                            {
                                var b=player.LocalMotion.Normalized();
                                if(actualInitialBearing==Vector3.Zero)
                                {
                                    actualInitialBearing=b;
                                    actualLead=Mathf.Abs(b.X)>.28f?(b.X>0?1:0):1;
                                }
                                var lead=actualLead==0?pose.Left:pose.Right;
                                var trail=actualLead==0?pose.Right:pose.Left;
                                // Native same paid frame comparison does not
                                // depend on the candidate's optional state.
                                if(n is >=4 and <=8)
                                {
                                    nativeSpan=Mathf.Max(nativeSpan,(lead-trail).Dot(b));
                                    nativeBank=Mathf.Max(nativeBank,-b.X*pose.Bank);
                                    nativePitch=Mathf.Max(nativePitch,pose.Pitch);
                                }
                            }
                        }
                        if(cast&&foe.CastUntil==0&&!contactResolved)
                        {
                            contactResolved=true;
                            if(mode=="cast-iframe")Need(dodge>0&&Near(life,lifeBefore),"Real Bala lands during existing iframe without HP loss");
                            else Need(dodge<=0&&life<lifeBefore,"Real Bala lands outside existing iframe and hurts");
                        }
                        if(interrupt&&!interruptSent&&dodge<=0&&n>=10)
                        {
                            // Actual next accepted LMB, not an injected
                            // actor pose. The older visual sample still
                            // belongs to the current just-finished tick.
                            float priorWeight=weight;
                            Strike();interruptSent=true;
                            Need(flow.Attacking&&player.StrikeStep>0&&Weight()==0&&!Armed(),
                                $"Actual accepted next attack clears old acting (prior={priorWeight:F3})");
                        }
                        if(weight>0)
                        {
                            float leftDelta=priorFoot.DistanceTo(pose.Left),rightDelta=priorRightFoot.DistanceTo(pose.Right);
                            Need(leftDelta<.25f&&rightDelta<.25f,
                                $"Actual directional joint motion stays bounded across adjacent native frames route={route} mode={mode} frame={n} weight={weight:R} defenseAge={pose.DefenseAge:R} bearing={sampledBearing} lead={sampledLead} leftDelta={leftDelta:R} rightDelta={rightDelta:R} prevL={priorFoot} currL={pose.Left} prevR={priorRightFoot} currR={pose.Right} localMotion={player.LocalMotion} dodge={dodge:R}");
                            Need(candidate&&(eligible||midblocked)&&player.InAir&&pose.Defending&&pose.DefenseAge<.275f,
                                "Only airborne existing defense owns gesture");
                            if(retainedLead<0)retainedLead=sampledLead;
                            Need(retainedLead==sampledLead&&retainedLead is 0 or 1,"Lead knee never changes in the same paid step");
                            var b=sampledBearing;
                            Need(Near(b.Length(),1,.004f),"Measured direction normalized");
                            if(weight>.45f)
                            {
                                var lead=retainedLead==0?pose.Left:pose.Right;
                                var trail=retainedLead==0?pose.Right:pose.Left;
                                maxSpan=Mathf.Max(maxSpan,(lead-trail).Dot(b));
                                maxBank=Mathf.Max(maxBank,-b.X*pose.Bank);
                                peakPitch=Mathf.Max(peakPitch,pose.Pitch);
                            }
                            peak=Mathf.Max(peak,weight);activeTicks++;
                        }
                        if(player.InAir)maxAirFootChange=Mathf.Max(maxAirFootChange,priorFoot.DistanceTo(pose.Left));
                        priorFoot=pose.Left;priorRightFoot=pose.Right;
                        priorVisualWeight=weight;priorDefenseAge=pose.DefenseAge;priorDodge=dodge;
                        priorArmed=sampledArmed;priorAir=sampledAir;priorDefending=pose.Defending;priorMotion=player.LocalMotion;
                        travelled+=Flat(body.Position-priorPos).Length();priorPos=body.Position;
                        if(!player.InAir||pose.DefenseAge>=.29f||player.StrikeStep>0)
                            Need(Weight()==0,"Landing/recovery/actual strike clears visual acting");
                        V(body.Position);V(body.Velocity);V(player.Root.Rotation);F(energy);F(life);F(dodge);F(dash);
                        F(pose.Mix);F(pose.DefenseAge);writer.Write(pose.Defending);writer.Write(player.StrikeStep);
                        if(n==18)
                        {
                            Need(dodge<=0&&Weight()==0,"Exact existing recovery/no stale directional effect");
                            if(!cast&&!interrupt)
                            {
                                float hp=life;
                                // Controlled direct real damage resolver
                                // after recovery confirms ordinary authority.
                                Hurt(10);
                                Need(life<hp,"Original out-of-iframe damage authority");
                            }
                        }
                    }
                    if(cast)Need(contactResolved,"Actual authored Bala resolved");
                    if(candidate&&midblocked)
                        Need(peak>0&&peak<.60f&&activeTicks>=1&&blockSawMotion&&blockSawPin,
                            "Real early moving step poses briefly, then clears on actual normal-request block");
                    else if(candidate&&eligible)
                    {
                        Need(peak>.60f&&activeTicks>=5&&maxSpan>.30f,$"Material actual directional IK pose {mode}: peak={peak:F3} span={maxSpan:F3} ticks={activeTicks}");
                        if(sideways)Need(maxBank>.08f,"Actual torso leans into lateral step");
                    }
                    else Need(peak==0&&activeTicks==0,"Exact fallback pose; no active overlay "+mode);
                    if(blocked)
                    {
                        Need(blockSawPin,"Actual non-negligible requested movement met native physical collision");
                        if(midblocked)Need(blockSawMotion&&travelled>1.0f&&travelled<1.8f,
                            "Controlled actual midstep blocker permits approach but stops remainder "+travelled);
                        else Need(travelled<.22f&&!blockSawMotion,"Controlled real initial collision prevents displacement "+travelled);
                        blocker!.QueueFree();await Frames(2);
                    }
                    else if(!vertical)Need(travelled>2,"Actual physical paid horizontal move "+mode);
                    Need(ticksPaid==11&&Footwork.Duration==.19f&&!Armed(),"Existing step duration and final lease clear");
                    if(interrupt)Need(interruptSent,"Actual follow-up input delivered");
                    if(!float.IsFinite(nativeSpan))nativeSpan=nativeBank=nativePitch=0;
                    writer.Flush();
                    string hash=Convert.ToHexString(SHA256.HashData(authority.ToArray())).ToLowerInvariant();
                    GD.Print($"AERIAL STEP route={route} mode={mode} candidate={candidate} authority={hash} heading={heading} cost={price} CD={originalDash:F3} paid={ticksPaid} physical={travelled:F3} peak={peak:F3} span={maxSpan:F3} bank={maxBank:F3} pitch={peakPitch:F3} footDelta={maxAirFootChange:F3} exitDelta={maxExitDelta:F3} nativeSpan={nativeSpan:F3} nativeBank={nativeBank:F3} nativePitch={nativePitch:F3}");
                    cases++;
                }
            }
            Need(cases==24,"All actual movement and gate cases");
            GD.Print("AERIAL STEP ACTING COMPLETE: real input, collision, 5 factions, live tracking Bala and exact existing clocks; native joint evidence, not rendered GPU proof.");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            ReleaseKeys();ClearAudio();
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();await Frames(4);
            }
            GetTree().Quit(exitCode);
        }
    }
}

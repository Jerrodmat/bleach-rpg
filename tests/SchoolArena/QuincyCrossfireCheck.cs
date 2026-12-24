using Godot;
using System.IO;

namespace Adventure;

public partial class QuincyCrossfireCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/quincy-crossfire-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Quincy crossfire test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckQuincyCrossfire();}).CallDeferred();
    }

    // The physical key state below is native. Dispatch its one corresponding
    // base input event explicitly, not twice through the injected event.
    public override void _UnhandledInput(InputEvent e){}
    internal void Deliver(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckQuincyCrossfire()
    {
        const float dt=1f/60f;
        bool candidate=OS.GetCmdlineUserArgs().Contains("--quincy-crossfire");
        string[] cases=["reference","left","right","reentry","step only","sidestep","late","neutral",
            "X","party","short SP","cooldown","Bala","lost lock","wall","rebind","wrong form","buffered"];
        int ordinaryDamage=0;
        static string Phase(Foe f)=>typeof(Foe).GetField("Crossfire")?.GetValue(f)?.ToString()??"None";
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Deliver(Key key,bool pressed=true)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed};
            if(key is Key.Shift or Key.A or Key.D)Input.ParseInputEvent(e);
            ((QuincyCrossfireCheck)this).Deliver(e);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<cases.Length;sample++)
            {
                stage=cases[sample];
                bool bala=stage=="Bala", party=stage=="party", rebound=stage=="rebind";
                int realm=bala?2:1, route=stage=="wrong form"?1:2;
                string seed=ProjectSettings.GlobalizePath("user://quincy-crossfire-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=route,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm
                }));
                j=Journey.Load(seed);Need(j.Realm==realm&&j.Route==route&&j.Awakened,"actual ordinary field profile");
                if(rebound) Need(j.BindSkill(9,1),"remap Star Arrow to actual 0 key");
                j.StartTestRun();wardrobe=Wardrobe.Starter(route);Build();RefreshSkills();if(sample==0)SetupNetwork();
                await Frames(4);
                var foe=foes.Single(f=>f.WorldId==3);
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                Need(FieldCastActor(foe)&&foe.Hp==foe.Max&&foe.CastUntil==0&&!Friendly(foe),
                    "actual authored local ordinary sentry");
                var origin=foe.A.Pos;
                // Check both actual arc corridors before one precombat placement.
                bool Room(Vector3 a)
                {
                    foreach(int sign in new[]{-1,1})
                    {
                        var last=origin+a*7.5f;
                        for(int n=0;n<=12;n++)
                        {
                            var p=origin+a.Rotated(Vector3.Up,sign*.8f*n/12)*7.5f;
                            if(!ClearTownPath(origin,p)||!ClearPhysicalMovementSegment(last,p))return false;
                            last=p;
                        }
                    }
                    return true;
                }
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(Room);
                Need(axis!=Vector3.Zero,"actual unobstructed north road and side");
                var initial=origin+axis*7.5f;
                // One initial staging on the real field, followed by
                // native lock, movement, held Shift and attack delivery.
                body.Position=initial;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+35*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();yaw=Facing(-axis);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"actual local ground and engagement");
                async Task Tick(Vector3 walk=default)
                {
                    await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var motion=dodge>0?StepVelocity(dt,MovementInput()):walk.LimitLength(6.4f);
                    motion=Approach(motion,dt);motion.Y=FlightSpeed(dt);
                    motion=MoveAdventure(motion,walk.Normalized(),dt);
                    var before=body.Position;
                    body.Velocity=motion;body.MoveAndSlide();
                    if(body.IsOnFloor())flow.Land();
                    AfterMovement(before,dt);Contact();FollowUp();
                    if(foe.Hp>0)TickFoe(foe,dt);
                }
                Deliver(Key.Tab);
                Need(focus==foe && Form==route && hud.SkillIds[rebound?9:0]==1,"actual lock and binding");
                Key shot=rebound?Key.Key0:Key.Key1;
                int hp0=foe.Hp, xp=j.Xp, coins=j.Coins;
                float playerHp=life;
                if(stage=="reference")
                {
                    Deliver(shot);
                    ordinaryDamage=hp0-foe.Hp;
                    Need(ordinaryDamage>0 && foe.Hp>0 && energy==90 && cooldown[0]==2 &&
                        recovery==.18f && clash==null && Phase(foe)=="None","stock Star Arrow reference");
                    GD.Print($"COMBAT-12 reference damage={ordinaryDamage}");continue;
                }
                for(int i=0;i<20 && foe.CastUntil==0;i++)await Tick();
                float deadline=foe.CastUntil, next=foe.NextCast;
                var lane=foe.HadoWarning;
                var fixedAxis=foe.HadoAxis;
                var fixedStart=foe.HadoOrigin;
                Need(Mathf.Abs(deadline-time-1.55f)<.002f && Mathf.Abs(next-time-9)<.002f &&
                    (bala?lane==null:lane!=null&&InHado(foe,body.Position)),"original committed tell");
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"isolated staged two-member roster");
                }
                if(stage=="short SP")energy=StepCost+1;
                if(stage=="cooldown")cooldown[0]=1.5f;
                hud.CombatHint="";OfferClash();
                if(stage=="left")Need(hud.CombatHint.Contains("A/D + Shift")==candidate,"contextual route invitation");
                StaticBody3D? block=null;
                if(stage=="sidestep")
                {
                    for(int i=0;i<36;i++)await Tick(axis.Cross(Vector3.Up)*6.4f);
                    Need(!InHado(foe,body.Position)&&energy==100,"safe walk with no paid step");
                }
                else
                {
                    var side=stage=="left"?Key.A:Key.D;
                    if(stage=="wall")
                    {
                        var normal=WorldMotion(System.Numerics.Vector2.UnitX,Facing(-axis));
                        block=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                            Position=initial+normal*1.65f+Vector3.Up,
                            Rotation=Vector3.Up*Facing(normal)};
                        block.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(5f,2f,.12f)}});
                        worldActors.AddChild(block);await Frames(3);
                        Need(!ClearPhysicalMovementSegment(initial,initial+normal*3),"actual lateral obstruction");
                    }
                    if(stage!="neutral") { Deliver(side);await Frames(1);Need(Input.IsKeyPressed(side),"physical A/D"); }
                    int cost=StepCost;float before=energy;
                    Deliver(Key.Shift);
                    Need(dodge>0 && footwork.Orbiting && before-energy==cost && !TravelStep,
                        "existing paid locked Hirenkyaku");
                    Deliver(Key.Shift,false);
                    if(stage=="buffered")
                    {
                        for(int n=0;n<12 && dodge>.11f;n++)await Tick();
                        float pre=energy;
                        Deliver(shot);
                        Need(dodge>0 && flow.BufferedSlot==1 && energy==pre && foe.Hp==hp0,
                            "queued actual Star Arrow, no early spend or contact");
                        float payable=0;
                        for(int n=0;n<18 && dodge>0;n++)
                        {
                            payable=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                            await Tick();
                        }
                        Deliver(side,false);
                        Need(dodge<=0 && flow.BufferedSlot==-1 && Mathf.Abs(payable-energy-10)<.02f &&
                            !InHado(foe,body.Position),"one buffered legal payment after movement");
                        if(candidate)
                            Need(clash==null && Phase(foe)=="Landed" && foe.CastUntil==deadline &&
                                 foe.HadoWarning==lane && hp0-foe.Hp==ordinaryDamage,
                                 "same accepted, still-live lane via FollowUp");
                        else
                            Need(foe.CastUntil==0 && (clash!=null || clashReady>time),"baseline buffered intercept");
                        if(clash!=null)Deliver(Key.Escape);
                        GD.Print($"COMBAT-12 buffered paid candidate={candidate}");
                        continue;
                    }
                    for(int i=0;i<22 && dodge>0;i++)await Tick();
                    if(stage!="neutral") Deliver(side,false);
                    Need(dodge<=0 && body.IsOnFloor() && foe.CastUntil==deadline && foe.HadoWarning==lane,
                        "step completes, no cast retarget");
                    if(block!=null)
                    {
                        Need(Mathf.Abs((body.Position-initial).Dot(axis.Cross(Vector3.Up)))<2f,
                            "swept wall actually cut orbit short");
                        block.QueueFree();await Frames(3);
                    }
                    else if(!bala)
                        Need(!InHado(foe,body.Position)&&Flat(body.Position-initial).Length()>4,
                            "real lateral exit from hostile lane");
                }
                if(stage=="late")
                    for(int n=0;n<100 && deadline-time>.26f;n++)await Tick();
                if(stage=="lost lock")
                {
                    Deliver(Key.Tab);await Tick();
                    Need(focus==null && Phase(foe)=="None","loss of lock spends route");
                    Deliver(Key.Tab);Need(focus==foe,"real retarget");
                }
                bool earn=candidate && (stage is "left" or "right" or "reentry" or "rebind" or "step only" or "X");
                hud.CombatHint="";OfferClash();
                bool prompt=hud.CombatHint.Contains((rebound?"0":"1")+" crossfire · 10 SP");
                Need(earn==prompt,$"actual current key and window expected={earn} hint={hud.CombatHint} phase={Phase(foe)}");
                Need(foe.NextCast==next && foe.CastUntil==deadline && life==playerHp &&
                    foe.Hp==hp0 && foe.HadoWarning==lane,"unchanged cast before shot");
                float sp=energy,cd=cooldown[0];
                bool refused=stage is "short SP" or "cooldown";
                bool press=stage!="step only";
                if(stage=="X")
                {
                    Need(FindClash().Target==foe,"original elective X available");
                    Deliver(Key.X);
                }
                else if(press)Deliver(shot);
                if(party)companions.Clear();
                if(press&&!refused&&(!earn||stage=="X"))
                {
                    Need(foe.CastUntil==0 && foe.HadoWarning==null && Phase(foe)=="None" &&
                         (clash!=null||clashReady>time) && challenged==(stage=="X") &&
                         Mathf.Abs(sp-energy-(stage=="X"?15:10))<.02f,"original paid intercept retained");
                    GD.Print($"COMBAT-12 {stage} intercept SP={sp-energy:F0}");
                    if(clash!=null) Deliver(Key.Escape);
                    Need(clash==null,"original clash cleanup");
                    continue;
                }
                if(refused||!press)
                {
                    Need(sp==energy && cooldown[0]==cd && foe.Hp==hp0 && clash==null &&
                         Phase(foe)!="Landed","no free or automatic shot");
                    GD.Print($"COMBAT-12 {stage} no shot");
                }
                else
                {
                    Need(foe.Hp>0 && hp0-foe.Hp==ordinaryDamage && sp-energy==10 &&
                         cooldown[0]==2 && recovery==.18f && clash==null && clashReady<=time &&
                         Phase(foe)=="Landed" && foe.Stun>0 && foe.CastUntil==deadline && foe.HadoWarning==lane,
                         $"one positive native primary through actual reaction {hp0-foe.Hp}, stock {ordinaryDamage}");
                    int after=foe.Hp;float remaining=energy;
                    Deliver(shot);
                    Need(foe.Hp==after && energy==remaining,"no second paid shot during recovery");
                    GD.Print($"COMBAT-12 {stage} paid damage={ordinaryDamage} SP={sp-energy:F0}");
                }
                bool returnIntoLane=stage=="reentry";
                var destination=origin+axis*6f;
                bool sawOwner=false;
                for(int n=0;n<120 && foe.CastUntil>0;n++)
                {
                    Need(foe.HadoAxis==fixedAxis && foe.HadoOrigin==fixedStart && foe.HadoWarning==lane &&
                        foe.CastUntil==deadline && foe.NextCast==next && life==playerHp,"locked, live, no early damage");
                    var to=Flat(destination-body.Position);
                    await Tick(returnIntoLane && to.Length()>.08f ? to.LimitLength(.106f)/dt : Vector3.Zero);
                    sawOwner|=foe.A.Tag.Text.Contains("SHOT LANDED");
                }
                float loss=playerHp-life;
                Need(foe.CastUntil==0 && foe.HadoWarning==null && Mathf.Abs(time-deadline)<dt+.004f &&
                    foe.NextCast==next && Mathf.Abs(foe.Delay-1.3f)<.002f && Phase(foe)=="None" &&
                    sawOwner==(earn&&press&&!refused) && Mathf.Abs(loss-(returnIntoLane?17:0))<.03f &&
                    j.Coins==coins && j.Xp==xp,"real release, full lane damage and cleanup "+loss);
                GD.Print($"COMBAT-12 {stage} release loss={loss:F0} next={next:F2}");
            }
            GD.Print($"COMBAT-12 COMPLETE candidate={candidate} cases={cases.Length}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
        finally
        {
            if(j!=null){Deliver(Key.Shift,false);Deliver(Key.A,false);Deliver(Key.D,false);}
        }
    }
}

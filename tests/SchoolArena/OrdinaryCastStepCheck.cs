using Godot;
using System.IO;

namespace Adventure;

public partial class OrdinaryCastStepCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ordinary-cast-step-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated ordinary cast step test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckOrdinaryCastStep();}).CallDeferred();
    }

    // The physical key state below is native. Dispatch its one corresponding
    // base input event explicitly, not twice through the injected event.
    public override void _UnhandledInput(InputEvent e){}
    internal void Deliver(InputEvent e)=>base._UnhandledInput(e);
}

public partial class Expedition
{
    protected async Task CheckOrdinaryCastStep()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Deliver(Key key,bool pressed=true)
        {
            using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed};
            if(key==Key.Shift)Input.ParseInputEvent(e);
            ((OrdinaryCastStepCheck)this).Deliver(e);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<7;sample++)
            {
                bool hado=sample!=1,tracking=sample==1,safe=sample==2,cover=sample==3,
                    locked=sample==4,idle=sample==5,party=sample==6;
                int realm=tracking?2:1;
                stage=sample==0?"actual unlocked Hadō danger":tracking?"actual unlocked tracking Bala":
                    safe?"actual safe Hadō sidestep":cover?"actual obstructed Hadō":
                    locked?"actual explicit lock control":idle?"uncommitted travel control":"staged offline roster";
                string seed=ProjectSettings.GlobalizePath("user://ordinary-cast-step-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm
                }));
                j=Journey.Load(seed);Need(j.Realm==realm&&j.Route==1&&j.Awakened,"actual ordinary field profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var foe=foes.Single(f=>f.WorldId==3);
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                Need(FieldCastActor(foe)&&foe.Hp==foe.Max&&foe.CastUntil==0&&!Friendly(foe),
                    "actual authored local ordinary sentry");
                var origin=foe.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*7.5f)&&
                    ClearTownPath(origin,origin+a*7.5f+a.Cross(Vector3.Up)*2.1f)&&
                    ClearTownPath(origin+a*7.5f,origin+a*7.5f+a.Cross(Vector3.Up)*2.1f));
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
                    if(foe.Hp>0&&!idle)TickFoe(foe,dt);
                }
                if(idle)
                {
                    // Real unlocked controller with no attack commitment:
                    // tap remains the existing Exertion-funded travel step.
                    Need(!MovementCombat&&TravelStep&&foe.CastUntil==0,"no actual attack active");
                    float idleSp=energy,idleEx=Exertion;int idleCost=StepCost;
                    Deliver(Key.Shift);await Frames(1);
                    Need(Input.IsKeyPressed(Key.Shift)&&shiftPending&&dodge<=0&&
                        energy==idleSp&&Exertion==idleEx,"actual idle press waits for tap/sprint");
                    Deliver(Key.Shift,false);
                    Need(dodge>0&&energy==idleSp&&Mathf.Abs(Exertion-(idleEx-idleCost))<.02f,
                        "actual idle release uses only original travel exertion");
                    GD.Print($"ORDINARY CAST STEP {stage} exertion={idleEx}->{Exertion}");
                    continue;
                }
                Deliver(Key.Tab);
                Need(focus==foe,"actual Tab locks distant caster");
                for(int i=0;i<30&&foe.CastUntil==0;i++)await Tick();
                Need(foe.CastUntil>time&&Mathf.Abs(foe.CastUntil-time-1.55f)<.002f&&
                    Mathf.Abs(foe.NextCast-time-9)<.002f&&((foe.HadoWarning!=null)==hado),
                    "actual original paid cast commitment");
                float started=time,deadline=foe.CastUntil,next=foe.NextCast;
                var warning=foe.HadoWarning;
                if(!locked)
                {
                    Deliver(Key.Tab);
                    Need(focus==null&&foe.CastUntil==deadline&&!CommittedToCombat,
                        "actual Tab unlock preserves live cast but no prior combat state");
                }
                if(safe)
                {
                    var dest=initial+axis.Cross(Vector3.Up)*2.1f;
                    for(int i=0;i<75&&Flat(body.Position-dest).Length()>.08f;i++)
                        await Tick(Flat(dest-body.Position).Normalized()*6.4f);
                    Need(Flat(body.Position-dest).Length()<.16f&&foe.CastUntil==deadline&&
                        !InHado(foe,body.Position)&&Engaged(foe),"actual sidestep clears fixed lane, cast remains");
                }
                if(party)
                {
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(!Online&&PartyMembers.Count==2,"staged offline roster only");
                }
                for(int i=0;i<100&&deadline-time>.095f;i++)await Tick();
                Need(foe.CastUntil==deadline&&deadline>time&&deadline-time<=.095f&&
                    foe.HadoWarning==warning&&foe.NextCast==next,"actual closing original cast");
                StaticBody3D? wall=null;
                if(cover)
                {
                    wall=new StaticBody3D{Position=(foe.A.Pos+body.Position)*.5f+Vector3.Up,
                        Rotation=Vector3.Up*Facing(Flat(foe.A.Pos-body.Position)),CollisionLayer=1,CollisionMask=0};
                    wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2.4f,2,.12f)}});
                    worldActors.AddChild(wall);await Frames(3);
                    Need(!ClearTownPath(foe.A.Pos,body.Position)&&foe.CastUntil==deadline,
                        "actual physical obstruction before normal cast cancellation");
                }
                bool immediate=locked||!baseline&&!safe&&!cover&&!party;
                Need(MovementCombat==immediate&&TravelStep==!immediate,
                    "true actual cast danger owns movement only in candidate eligible case");
                bool noHit=safe||cover||immediate;
                float sp=energy,ex=Exertion,hp=life;int cost=StepCost;
                var pressPos=body.Position;
                Deliver(Key.Shift);await Frames(1);
                Need(Input.IsKeyPressed(Key.Shift),"actual held native Shift");
                Need(immediate?dodge>0&&!shiftPending&&Mathf.Abs(sp-energy-cost)<.02f&&Exertion==ex:
                    dodge<=0&&shiftPending&&energy==sp&&Exertion==ex,
                    "actual immediate paid SP or prior travel-pending press; sp="+sp+"->"+energy);
                Need(perfectUntil<=time&&counterTarget==null,"no invented precision from ordinary cast");
                float until=deadline-time,impactStart=time;
                int due=(int)Mathf.Ceil(until/dt);
                for(int i=0;i<=due&&foe.CastUntil>0;i++)await Tick();
                Need(foe.CastUntil==0&&foe.HadoWarning==null&&foe.NextCast==next,
                    "original cast resolves/cancels and cooldown unchanged");
                if(!cover)Need(time-impactStart>=until-.002f&&time-impactStart<=until+dt+.002f,
                    "original native impact deadline exactly");
                float raw=IncomingDamage(foe)*FieldAtPlayer().Incoming;
                Need(noHit?life==hp:Mathf.Abs(hp-life-raw)<.08f,
                    "actual standing old raw or timely native dodge / original safety "+(hp-life));
                if(immediate)Need(dodge>0&&Flat(body.Position-pressPos).Length()>.25f,
                    "actual physically swept active dodge at original impact");
                else Need(dodge<=0,"no old/safe delayed Step before release");
                Need(perfectUntil<=time&&counterTarget==null,"no invented precision at impact");
                GD.Print($"ORDINARY CAST STEP {stage} {(baseline?"old":"new")} immediate={immediate} cost={cost} "+
                    $"lost={hp-life:F2} physical={Flat(body.Position-pressPos).Length():F2} elapsed={time-started:F3}");
                if(safe||cover)
                {
                    Need(!MovementCombat&&TravelStep&&shiftPending,"actual finished/covered threat remains travel");
                    float tappedSp=energy,tappedEx=Exertion;int travelCost=StepCost;
                    Deliver(Key.Shift,false);
                    Need(!shiftPending&&dodge>0&&energy==tappedSp&&Mathf.Abs(tappedEx-Exertion-travelCost)<.02f,
                        "actual safe quick release remains Exertion-only travel step");
                }
                else
                {
                    // Hold past tap threshold, so old missed timing cannot
                    // count a late release as an immediate dodge.
                    while(time-shiftAt<.205f)await Tick();
                    Deliver(Key.Shift,false);
                    Need(!shiftPending&&!shifting,"actual held release cannot replay a tap");
                }
                if(wall!=null)wall.QueueFree();if(party)companions.Clear();
                await Frames(2);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int count=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
            while(count<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio retired");
            GD.Print("ORDINARY CAST STEP COMPLETE 7");GetTree().Quit();
        }
        catch(Exception ex){Deliver(Key.Shift,false);GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}

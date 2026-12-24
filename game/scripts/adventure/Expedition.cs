using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using BleachRpg.GodotGame.Audio;
namespace Adventure;

public partial class Expedition : Node3D
{
    readonly CharacterBody3D body=new();
    readonly Camera3D camera=new(){Fov=62,Far=600};
    readonly ProceduralAnimeAudio audio=new();
    readonly AdventureHud hud=new();
    readonly CanvasLayer menus=new(){Layer=10};
    readonly Vector3 mentorPos=new(0,0,5);
    readonly Vector3 gatePos=new(-10,0,-8.65f);
    Journey j=null!;
    Wardrobe wardrobe=new();
    int Form=>j.Awakened?j.Route:0;
    Look CurrentLook=>wardrobe.Forms[Form];
    Pressure spirit=null!;
    Color SpiritTone=>CurrentLook.AuraColor;
    Actor player=null!,mentor=null!;
    WorldArt world=null!;
    Control? panel;
    float time, yaw, pitch=.14f, zoom=6.8f, energy=100, recovery, dash, dodge, ward, messageTime, bossView;
    float saveAt, trainingHintUntil;
    bool finishDrills;
    readonly float[] cooldown=new float[4];
    bool guard;
    sealed partial class Foe(Actor actor,Vector3 home,int max,bool boss){
        public Actor A=actor;
        public Vector3 Home=home;
        public int Hp=max,Max=max;
        public bool Boss=boss;
        public bool IsRaid => WorldId==10;
        public bool Heavyweight => Boss||IsRaid||ContractGuardian;
        public float Delay,Windup,Respawn;
        public float Duration;
        public bool Ring;
        public MeshInstance3D? Warning;
    }
    readonly List<Foe> foes=new();
    static Vector3 Flat(Vector3 v)=>new(v.X,0,v.Z);
    static float Facing(Vector3 v)=>Mathf.Atan2(-v.X,-v.Z);
    static readonly Color ember=new("ff6443"), cyan=new("55eae6");
    public override void _Ready(){
        FormationCitationBook.Enabled=OS.GetCmdlineUserArgs().Contains("formation-citations");
        OathRole.Enabled=OS.GetCmdlineUserArgs().Contains("oath-roles");
        TrainingFolioBook.Enabled=OS.GetCmdlineUserArgs().Contains("training-folios");
        CompanionBondBook.Enabled=OS.GetCmdlineUserArgs().Contains("companion-bonds");
        LastTransmissionBook.Enabled=OS.GetCmdlineUserArgs().Contains("last-transmission");
        MasteredRivalBook.Enabled=OS.GetCmdlineUserArgs().Contains("mastered-rivals");
        MawChoiceBook.Enabled=OS.GetCmdlineUserArgs().Contains("maw-choices");
        ReturnRoutesBook.Enabled=OS.GetCmdlineUserArgs().Contains("return-routes");
        WatchLanternBook.Enabled=OS.GetCmdlineUserArgs().Contains("watch-lantern");
        if(!inDojo||!j.IsDraftRehearsal)ReadPreferences();
        QaCapture.Attach(this);
        if(!inDojo)j=new Journey();
        hud.Visible=false;
        AddChild(audio); AddChild(body); AddChild(camera); AddChild(hud); AddChild(menus);
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        hud.PlayerName="Wanderer"; hud.Cooldowns=cooldown;
        if(inDojo){BuildDojo();return;}
        SetupNetwork();
        OpenJourneys();
    }
    void OpenStudio(){
        if(duel)return;
        Close();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        var studio=new Studio{SwordStyle=swordStyle};
        panel=studio;menus.AddChild(studio);
        studio.Open(wardrobe,Form,updated=>{
            if(!j.IsTestRun&&!SaveAppearance(updated))return false;
            wardrobe=updated;
            Refit();Close();Notify(j.IsTestRun?"Test appearance applied":"Appearance saved   ·   C to customize");
            return true;
        },Close);
    }
    void Build(){
        ResetContract();
        ResetRaid();
        ResetWar();
        ResetReiatsu();
        clashReady=0;
        release=new();
        ResetFlow();
        if(world!=null){RemoveChild(world);world.QueueFree();}
        crossingBell=null;
        practice=null;finishDrills=false;reticle=null;foes.Clear();
        world=new WorldArt(); AddChild(world);world.Build(duel?0:j.Realm,duel);
        ApplyRainGraphicsQuality();
        foreach(var member in companions.Values) member.Model?.RefreshFieldLight();
        townPin=null;
        worldActors=new Node3D();world.AddChild(worldActors);
        Refit();
        body.Position=duel?new(0,0,Multiplayer.IsServer()?5:-5):new(0,0,8);
        yaw=duel&&!Multiplayer.IsServer()?Mathf.Pi:0; pitch=.14f;
        body.Velocity=Vector3.Zero;
        body.ResetPhysicsInterpolation();
        player.Root.Rotation=new(0,yaw,0);
        life=MaxLife;energy=100;ward=dodge=recovery=dash=0;Array.Clear(cooldown);
        if(!Online)Array.Clear(extraCooldowns);
        hud.Visible=true;
        openingCast.Clear();
        if(duel)return;
        if(j.OpeningActive){BuildOpening();return;}
        hud.Controls=["E Interact","J Journal","O Co-op","Shift Dodge","LMB Strike","RMB Guard","Tab Target"];
        mentor=new Actor(worldActors,2,"◆   Nao   /   Guide"){Pos=mentorPos};
        mentor.Root.RotationDegrees=new(0,180,0);
        if(j.Realm==2)world.BuildGarganta(gatePos);
        else world.BuildSenkaimon(gatePos);
        // Retain the six stable co-op hunt IDs, including the western patrol at ID 6.
        Spawn(j.Realm==0?new(-128,0,-64):new(-66,0,0),false);
        Spawn(j.Realm==0?new(224,0,0):new(66,0,0),false);
        foreach(var p in new Vector3[]{new(0,0,-15),new(16,0,0),new(0,0,23),new(-24,0,0)}) Spawn(p,false);
        AddQuestSites();
        BuildPlatform();
        BuildOriginEcho();
        BuildResidents();
        BuildNameGuest();
        BuildSettlements();
        BuildRoosts();
        BuildTownLife();
        BuildChime();
        BuildStampRally();
        BuildRealmVisits();
        BuildDistrictLife();
        BuildEvents();
        BuildChronicle();
        BuildWindwardSurvey();
        if(j.BossReady&&!Guest) Spawn(new(0,0,-24),true);
        BuildFactions();
        BuildWar();
        RefreshCrossing();
    }
    void Refit(){
        ClearBenihimeWard();
        ClearKyokaHypnosis();
        ClearAntithesis();
        EndRegalia();
        player?.RestoreMenosV4Concealment();
        player?.Root.QueueFree();
        player=new Actor(body,Form,"",look:CurrentLook){SwordStyle=swordStyle};
        ApplyHollowForm();
        FitKeepsake();
        ConfigureFootwork();
        spirit=player.AttachPressure();
        RefreshReiatsu();
        if(Released)ShowRegalia();
        hud.PlayerName=j.IsTestRun?TestLabel:wardrobe.Name;
        hud.ArtRoute=Form;hud.ArtTint=SpiritTone;
        hud.SetPortrait(Form,CurrentLook);
        FitContractBadge();
        RefreshSkills();
    }
    void Spawn(Vector3 pos,bool boss){
        var actor=boss ? CreateGuardian() : new Actor(worldActors,3,j.EnemyName,true);
        actor.Pos=pos;
        if(boss)actor.DressGuardian(j.Realm);
        foes.Add(new(actor,pos,Balance.FoeHp(j.Realm,boss,j.Awakened),boss){WorldId=boss?7:foes.Count+1});
    }
    void Notify(string msg){hud.Message=msg;messageTime=3.2f;}
    void SaveJourney(){
        if(j.IsTestRun){saveAt=0;return;}
        if(SaveCharacter()){saveAt=0;return;}
        saveAt=time+5;
        Notify("Save failed. Check disk access.");
    }
    public override void _ExitTree(){
        graphicsQuality?.Restore();
        if(saveAt>0)SaveJourney();
        // Retired rigs and effects can still hold native resources after several
        // form changes. Drain their finalizers before Godot tears down C# bindings.
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
    void Learn(Discipline discipline,bool sparring,string reward="",string technique=""){
        bool training=j.InTraining;
        int priorRank=j.MovementRank;
        var gain=j.RecordUse(discipline,sparring);
        if(priorRank>0&&j.MovementRank>priorRank)technique=$"{j.Mobility.Title} movement   ·   N to invest";
        if(technique.Length>0||gain.Changed){
            hud.TrainingHint=technique.Length>0?technique:
                $"{discipline}   ·   {j.Count(discipline)} / {j.NextRank(discipline)} mastery";
            trainingHintUntil=time+1.8f;
        }
        if(training&&!j.InTraining&&practice!=null)finishDrills=true;
        if(gain.Notice is {Length:>0} notice){
            audio.Play(AnimeSfxKind.KidoChime);
            reward=reward.Length>0?reward+" · "+notice:notice;
        }
        if(reward.Length>0)Progress(reward);
        else if(gain.Changed&&saveAt==0)saveAt=time+1;
    }
    void Progress(string msg){
        if(inDojo)return;
        Notify(msg);
        SaveJourney();
        if(j.OpeningActive){
            if(hud.ArtRoute!=Form){Refit();spirit.Burst();}
            else RefreshSkills();
            if(shownStep!=j.Opening)ShowOpeningStep();
            else FinishAcademySpar();
            return;
        }
        clue.Visible=j.NeedsClue;
        RefreshCrossing();
        if(hud.ArtRoute!=Form){
            RefreshHuntHealth();Refit();
            energy=100;life=MaxLife;Array.Clear(cooldown);
            spirit.Burst();
            audio.Play(AnimeSfxKind.BankaiBurst);
            Notify($"{j.Race} awakened   ·   {j.KeyForArt(1)}  {j.Skill(1)}     /     {j.KeyForArt(2)}  {j.Skill(2)}     /     F1  Skills");
        }
        else RefreshSkills();
        life=Mathf.Min(life,j.MaxHp);
        if(!Guest&&j.BossReady&&!foes.Any(f=>f.Boss))Spawn(new(0,0,-24),true);
    }
    static StandardMaterial3D Glow(Color c)=>new(){AlbedoColor=c,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,EmissionEnabled=true,Emission=c,EmissionEnergyMultiplier=1.6f};
    void Pulse(Vector3 pos,float size,Color color,float seconds=.3f){
        var fx=new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=1.8f,OuterRadius=2},Position=pos+Vector3.Up*.2f,
            MaterialOverride=Glow(color),Scale=Vector3.One*.1f};
        AddChild(fx);var t=fx.CreateTween();
        t.TweenProperty(fx,"scale",Vector3.One*size,seconds);
        t.TweenCallback(Callable.From(fx.QueueFree));
    }
    void Beam(Vector3 from,Vector3 to,Color? color=null,float width=.1f){
        float len=from.DistanceTo(to); if(len<.1f)return;
        var fx=new MeshInstance3D{Mesh=new BoxMesh{Size=new(width,width,len)},MaterialOverride=Glow(color??SpiritTone),Position=(from+to)/2+Vector3.Up};
        AddChild(fx);fx.LookAt(to+Vector3.Up,Mathf.Abs((to-from).Normalized().Y)>.99f?Vector3.Right:Vector3.Up);
        var t=fx.CreateTween();t.TweenProperty(fx,"scale",new Vector3(.01f,.01f,1),.18f);t.TweenCallback(Callable.From(fx.QueueFree));
    }
    public override void _UnhandledInput(InputEvent e){
        // A newer explicit command wins over an unspent combat step.
        // Direction keys and Shift release are not new commands.
        if(bufferedCombatStepUntil>0&&
            (e is InputEventKey {Pressed:true,Echo:false} next&&next.Keycode is not
                (Key.Shift or Key.W or Key.A or Key.S or Key.D or Key.Ctrl)||
             e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left or MouseButton.Right or MouseButton.Middle}))
            DropBufferedCombatStep();
        if(dojo!=null){DojoInput(e);return;}
        if(e is InputEventKey { Keycode:Key.Shift, Pressed:false })ReleaseShift();
        if(DuelContestInput(e))return;
        if(ClashInput(e))return;
        if(e is InputEventKey k&&k.Pressed&&!k.Echo){
            if(OnlineBusy){if(k.Keycode==Key.Escape)LeaveOnline("Connection canceled.");return;}
            if(k.Keycode==Key.Escape && JourneyMenuBack())return;
            if(k.Keycode==Key.Escape){if(panel!=null)Close();else MainMenu();return;}
            if(panel is SkillBook skills && skills.Handle(k.Keycode))return;
            if(panel is ArtsBook arts && arts.Handle(k.Keycode))return;
            if(k.Keycode==Key.J && panel?.Name=="JourneyOverview"){Close();return;}
            if(k.Keycode==Key.Z&&panel?.Name=="KarakuraMap"){Close();return;}
            if(k.Keycode==Key.F10&&panel?.Name=="AdminMenu"){Close();return;}
            if(k.Keycode==Key.G && panel is PathBook book && !book.Searching){Close();return;}
            if(panel!=null)return;
            if(k.Keycode==Key.F10){OpenAdmin();return;}
            if(j.OpeningActive && OpeningInput(k.Keycode))return;
            if(j.IsTestRun && k.Keycode is Key.O or Key.P){Notify("Leave testing to play online.");return;}
            switch(k.Keycode){
                case Key.F2: if(!duel)OpenContracts();break;
                case Key.O: if(!duel)OpenOnline();break;
                case Key.I: if(!duel)OpenDistrict();break;
                case Key.H: if(!duel)OpenEvents();break;
                case Key.Y: if(PartyJoined)SendPartyAid();break;
                case Key.U: if(PartyJoined)SendRally();break;
                case Key.J: Journal();break;
                case Key.Z: if(!duel)OpenTownMap();break;
                case Key.G: if(!duel)OpenPath();break;
                case Key.F1: OpenSkills(true);break;
                case Key.L: if(!duel&&j.Route>0)OpenArts();break;
                case Key.M: OpenMastery();break;
                case Key.R: if(!duel)ToggleReiatsu();break;
                case Key.T: if(!duel)OpenFactions();break;
                case Key.V: ActivateRelease();break;
                case Key.B: OpenTraining();break;
                case Key.N: if(!duel)OpenMovement();break;
                case Key.Backspace: if(courseGate!=null){StopCourse();Notify("Course canceled");}
                    else if(roostLead!=null)StopRoostLead("Paper Swallow returned");
                    else if(PitchCatchActive)EndPitchCatch("Thanks for playing with the club");break;
                case Key.K: OpenKendo();break;
                case Key.F:
                    if(practice==null)ToggleFlight();
                    else if(practice.Windup<=0&&practice.Stun<=0&&!practice.A.InAir)Warn(practice);
                    break;
                case Key.C: OpenStudio();break;
                case Key.P: NetworkMenu();break;
                case Key.E:
                    if(k.CtrlPressed&&focus!=null&&focus==allyFocus&&Friendly(focus))RallySelectedPatrol();
                    else if(!duel&&!Participating)StoryInteract();
                    break;
                case Key.Space: Jump();break;
                case Key.Tab: ToggleFocus(k.CtrlPressed);break;
                case Key.Shift: PressShift();break;
                case >= Key.Key0 and <= Key.Key9: PressSkillKey(k.Keycode);break;
            }
        }
        if(panel!=null)return;
        if(e is InputEventMouseMotion m){
            if(m.Relative.LengthSquared()>.25f)ClearReleaseSilhouetteFraming();
            if(focus==null)yaw-=m.Relative.X*.003f;
            pitch=Mathf.Clamp(pitch+m.Relative.Y*.003f,Flying?-1.25f:-.16f,Flying?1.35f:1.1f);
        }
        if(e is InputEventMouseButton b&&b.Pressed){
            ClearReleaseSilhouetteFraming();
            if(b.ButtonIndex==MouseButton.Left)InputStrike(0);
            if(b.ButtonIndex==MouseButton.Right)GuardCancel();
            if(b.ButtonIndex==MouseButton.Middle)ToggleFocus();
            if(b.ButtonIndex==MouseButton.WheelUp)zoom=Mathf.Max(2.4f,zoom-.6f);
            if(b.ButtonIndex==MouseButton.WheelDown)zoom=Mathf.Min(10,zoom+.6f);
        }
    }
    Vector3 Forward=>Vector3.Forward.Rotated(Vector3.Up,yaw);
    public override void _PhysicsProcess(double delta){
        if(panel!=null)transmissionListen.Reset();
        // The solo clock can pause in menus or special control modes.
        // Drop the queued edge even while that clock is stopped.
        if(bufferedCombatStepUntil>0&&(panel!=null||dojo!=null||duel||Online||OnlineBusy||
            PartyJoined||clash!=null||Participating))DropBufferedCombatStep();
        if(hangingChime is WindChimeArt chime&&(panel!=null||duel||dojo!=null||j.Realm!=0||j.OpeningActive))
            chime.Silence();
        if(railPanel!=null&&(panel!=null||duel||dojo!=null||j.Realm!=0||j.OpeningActive)&&
            (nearSignal||autoPlatformPulse))CancelPlatformFieldPulse();
        if(j.Route==0 || dojo!=null)return;
        TickOnline((float)delta);
        if(TickDuelContest((float)delta))return;
        if(TickClash())return;
        float dt=(float)delta;
        if(panel==null||duel||Online){
            time+=dt;messageTime-=dt;dash-=dt;dodge-=dt;ward-=dt;recovery-=dt;
            TickRelease(dt);
            TickBenihimeWard();
            TickReiatsu(dt);
            if(saveAt>0&&time>=saveAt)SaveJourney();
            if(duel||time>=trainingHintUntil)hud.TrainingHint="";
            if(recovery<AttackBeat.KeyTolerance)recovery=0;
            if(messageTime<=0)hud.Message="";
            for(int i=0;i<4;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
            for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
            if(!duel)Track(dt);
            DispatchBufferedCombatStep();
            guard=panel==null&&dodge<=0&&Input.IsMouseButtonPressed(MouseButton.Right)&&energy>0 &&
                (!Participating || !exchange!.PlayerAttacks);
            var field=FieldAtPlayer();
            energy=Flying && MovementCombat
                ? Mathf.Max(0,energy-dt*FlightProgress.SpiritDrain(j.Movement.Control))
                : Mathf.Min(100,energy+dt*(guard?2:11)*field.Regen);
            if(!duel)life=field.Health(life,MaxLife,dt);
            footwork.Tick(dt);
            var input=panel==null?MovementInput():default;
            var dir=WorldMotion(input,yaw).Normalized();
            var v=dodge>0?StepVelocity(dt,input):dir*(guard?3:6.4f);
            if(dodge<=0&&!player.Dashing)v=Flat(body.Velocity).MoveToward(v,dt*(dir==Vector3.Zero?65:50));
            if(!duel&&(guard||recovery>0))v=v.LimitLength(guard?3:6.4f);
            var movement=Approach(v,dt);
            bool approached=movement!=v;
            bool wasAirborne=!body.IsOnFloor();
            movement.Y=FlightSpeed(dt);
            var before=body.Position;
            if(!duel){
                if(!inDojo)world.Stream(before,body.Velocity);
                if(!Participating){
                    movement=MoveAdventure(movement,dir,dt);
                    if(ApplySchoolMotion(ref movement,dt))approached=true;
                }
                MoveExchange(dt,ref movement);
            }
            body.Velocity=movement;body.MoveAndSlide();
            ResolveExchange();
            if(body.IsOnFloor()){
                if(Flying && (!traversal.TakingOff || wasAirborne))TouchDown();
                flow.Land();
                if(wasAirborne&&flow.Aerial&&flow.Attacking&&flow.Step==3&&recovery>0){
                    Pulse(body.Position,.98f,SpiritTone,.18f);
                    kick=.065f;
                }
            }
            if(approached)body.Velocity=new(v.X,body.Velocity.Y,v.Z);
            float limit=duel?16:WorldArt.Limit;
            var p=body.Position;
            if(p.Y < -5)p=j.OpeningActive?OpeningStart:new(0,0,8);
            body.Position=new(Mathf.Clamp(p.X,-limit,limit),p.Y,Mathf.Clamp(p.Z,-limit,limit));
            if(!duel)AfterMovement(before,dt);
            if(!Participating&&(dir!=Vector3.Zero||guard)&&pending==null&&time>=duelStepUntil)player.Root.Rotation=new(0,Mathf.LerpAngle(player.Root.Rotation.Y,guard?yaw:Facing(dir),.25f),0);
            if(!Participating&&focus!=null){
                var toTarget=Flat(focus.A.Pos-body.Position);
                if(dodge>0&&footwork.Orbiting&&toTarget.Length()>.55f)
                    yaw=Mathf.LerpAngle(yaw,Facing(toTarget),1-Mathf.Exp(-dt*24));
                player.Root.Rotation=Vector3.Up*yaw;
            }
            player.Dashing=dodge>0||FlashChase;
            ShowFooting();
            bool actualFloor=body.IsOnFloor();
            player.InAir=!actualFloor&&!AirWalking&&!WallRunning;
            player.VerticalSpeed=body.Velocity.Y;
            player.LocalMotion=Flat(body.GetRealVelocity()-FloorMotion).Rotated(Vector3.Up,-player.Root.Rotation.Y);
            if(player.AerialStepActingArmed)
            {
                if(!AerialStepActingContext)player.ClearAerialStepActing();
                // Reuse the existing pre-collision horizontal request.
                // A spent movement curve can reach near zero before the
                // authoritative dodge window ends, without hitting a wall.
                else player.ObserveAerialStepRequest(dodge>0&&Flat(v).LengthSquared()>=.25f);
            }
            if(!duel&&!Participating)player.ObserveGroundedTouchdown(wasAirborne,actualFloor,guard);
            float priorGroundStride=player.GroundAudioStride;
            player.Pose(time,dt,player.LocalMotion.LengthSquared()>.03f,guard);
            ObserveGroundFootfall(priorGroundStride,before,dir,dt,wasAirborne,actualFloor,approached);
            if(!duel)Contact();
            if(panel==null)FollowUp();
            worldActors.Visible=!duel;
            if(duel)TickNetwork(dt);
            else if(inDojo)TickDojo(dt);
            else if(j.OpeningActive)TickOpening(dt);
            else{
                mentor.Pose(time,dt,false);
                TickResidents(dt);
                TickNameGuest(dt);
                if(j.Realm==0){
                    if(Online)world.LocalTimeOffset=0;
                    world.TickTown(WorldTime,body.Position,j.CanTravel(1));
                    TickPlatform();
                    TickTownLife(dt);
                    TickPitchRally();
                    TickWindChime();
                }else{
                    world.TickSpiritRealm(body.Position);
                    TickRealmVisits(dt);
                    RefreshAftermathPassageArt();
                }
                CheckTownPin();
                TickDistrictLife(dt);
                TickSettlements(dt);
                TickRoosts(dt);
                TickEvents(dt);
                TickChronicle(dt);
                TickWindwardSurvey(dt);
                TickWar(dt);
                TickRaid(dt);
                if(practice!=null&&body.Position.DistanceTo(mentorPos)>19)EndPractice();
                if(!Guest&&!WarActive&&!RaidActive&&!ContractActive)TickFactions(dt);
                TickContracts(dt);
                foreach(var f in foes){
                    // This transient visual owns only its original hold lease,
                    // even when special encounter motion skips a foe update.
                    if(f.RimeFreezeMesh!=null)f.UpdateRimeFreeze(time);
                    if(f.IsRaid||exchange?.Enemy==f)continue;
                    if(f.Boss)f.A.AnimateGuardian(j.Realm,WorldTime,f.SignatureLocked);
                    if(Guest&&f!=practice)TickReplica(f,dt);
                    else TickFoe(f,dt);
                }
                TickFormationCitation();
                TickQuietRoad();
                if(Online){TickParty(dt);TickCoop(dt);}
                if(finishDrills)FinishLessons();
                if(body.Position.DistanceTo(mentorPos)<4)life=Mathf.Min(MaxLife,life+dt*18);
            }
        }
        bool nearbyBoss=!duel&&foes.Exists(f=>f.Heavyweight&&f.A.Pos.DistanceSquaredTo(body.Position)<196);
        bossView=Mathf.MoveToward(bossView,nearbyBoss?1:0,dt*2.5f);
        cameraLift=Mathf.Lerp(cameraLift,body.Position.Y,1-Mathf.Exp(-dt*(Flying||Participating?32:14)));
        var aim=Flat(body.Position)+Vector3.Up*(cameraLift+(SmallHollow?1.04f:1.48f)+.48f*bossView);
        float tilt=Mathf.Lerp(pitch,Mathf.Max(pitch,.44f),bossView);
        var lens=FrameCombat(dt,ref aim,ref tilt);
        var end=aim+(-Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*(zoom+bossView*3.1f)*lens.X;
        FrameReleaseSilhouette(ref aim,ref end,dt);
        PlaceCombatCamera(aim,end,panel!=null&&!duel?0:dt);
        if(camera.Position.DistanceTo(aim)>.01f){
            camera.LookAt(aim);
            FrameTravelLookAhead(aim,dt);
            camera.RotateObjectLocal(Vector3.Back,lens.Z);
        }
        if(!duel&&!inDojo){world.UpdateBroadcastStreetfront(camera.GlobalPosition);world.UpdateWorld01Block(camera.GlobalPosition);}
        foreach(var foe in foes){
            if(PatrolStanding.Grade(foe.WorldId)>=0){
                bool ally=Friendly(foe);
                foe.A.Tag.Modulate=ally?new Color("85f3cd"):new Color("ffc5ac");
                if(ally&&foe.Windup>0)foe.A.Tag.Text=FoeName(foe);
                if(foe.Warning!=null)foe.Warning.Visible=!ally;
            }
            UpdateOrbitVisibility(foe,aim);
        }
        UpdateHud();
        UpdateFieldNameplates();
    }

    Node3D worldActors=null!;
    Foe? Closest(float range,bool aimed=false,bool ally=false){
        Foe? best=null;
        foreach(var f in foes){
            if(f.Hp<=0||!CanFightHere(f,body.Position)||Friendly(f)!=ally)continue;
            var d=f.A.Pos-body.Position;
            if(d.Length()>range||aimed&&Flat(d).Normalized().Dot(Forward)<.55f)continue;
            if(!ClearTownPath(body.Position,f.A.Pos))continue;
            best=f;range=d.Length();
        }
        return best;
    }
    void Attack(int slot){
        if(Participating)return;
        bool link=!duel&&slot>0&&flow.CanLink(time);
        bool counter=slot==0&&flow.CounterUntil>time;
        if(recovery>0&&!link||dodge>0||guard&&!counter||duel&&!DuelActive)return;
        // Do not consume an actually earned ground counter into empty air
        // when its existing trained re-entry is currently the valid choice.
        if(counter&&GroundCounterOutsideReach())
        {
            Notify("W + Shift to pursue · Then LMB counter");
            return;
        }
        bool aerial=slot==0&&InFlight;
        if(!duel && slot>0 && !j.Unlocked(slot)){
            string need=slot==2?"Awaken":$"Reach Lv {(slot==3?4:6)}"+(j.Awakened?"":" and awaken");
            Notify(j.Route==0?"Choose an origin first":$"{j.Skill(slot)}   ·   {need}   /   L   Arts");
            return;
        }
        if(aerial&&flow.AirSpent)return;
        float range=slot switch{0=>3.5f,1=>20,2=>6,_=>9};
        bool beam=!duel&&Form==5&&slot==4;
        if((!duel&&Form==2&&slot==1)||beam)range=30;
        if(slot==0)range=Form==1&&!aerial?Kendo.Styles[swordStyle].Range:AttackBeat.For(Form,1).Range;
        if(slot==0 && !aerial && !counter && !duel && !Online && !j.OpeningActive && Form==3)
            range=j.HollowGroundClawReach;
        if(counter)range=AttackBeat.Counter(Form).Range;
        if(aerial&&!counter)range+=TrainingAirReach();
        var target=!duel&&(slot<=1||beam)&&focus is {Hp:>0}?focus:Closest(range,beam||slot==1||slot==0&&Form==2);
        if(!duel&&aerial&&focus==null&&lastHit is {Hp:>0} lifted&&lifted.A.InAir&&lifted.A.Pos.DistanceTo(body.Position)<=range)target=lifted;
        if(!duel&&counter&&counterTarget is {Hp:>0} source&&source.A.Pos.DistanceTo(body.Position)<=range)target=source;
        if(!duel&&(slot<=1||beam)&&(target==null||target.A.Pos.DistanceTo(body.Position)>range||!ClearTownPath(body.Position,target.A.Pos))){
            // The old rejection still owns combat. The opening recovery
            // only explains why this exact input did not find a contact.
            bool explained=ExplainFirstHuntMiss(slot,range);
            if(slot==1||beam){if(!explained)Notify("Aim at an enemy in range");return;}
            target=null;
        }
        if(slot>0){
            if(!duel&&(slot==1||beam)&&target is {SignatureLocked:true}){Notify("Guardian shielded   ·   Wait for stagger");return;}
            if(slot==SealedSlot){Notify("Break the seal with a finisher or counter.");return;}
            if(cooldown[slot-1]>0)return;
            float cost=slot*10;
            if(energy<cost){Notify("Not enough spirit");return;}
            energy-=cost;cooldown[slot-1]=slot switch{1=>2,2=>5,3=>12,_=>16};
        }
        if(AirWalking||WallRunning||Flying)body.Velocity=Flat(body.Velocity);
        if(slot==0){
            var strike=flow.Strike(time,Form,aerial,swordStyle);
            if(Flying&&flow.Step==3)EndFlight();
            var beat=flow.Beat;
            if(aerial&&!counter)ConsumeTrainingReach();
            if(aerial&&!Flying&&flow.Step<3){
                float lift=flow.Step==1?(body.Velocity.Y>=6?8.5f:5.6f):3.05f;
                if(body.Position.Y<1.7f&&body.Velocity.Y<lift)
                    body.Velocity=new(body.Velocity.X,lift,body.Velocity.Z);
            }
            recovery=strike.Recovery;
            player.BeginStrike(flow.Step,aerial,counter);
            if(counter)CutIn(target?.A.Pos);
            player.ShotTarget=null;
            if(flow.Step==3)spirit.Burst();
            audio.PlayBasicWindup(Form,flow.Step,PanteraBasicClaw);
            if(duel){DuelAttack(0);return;}
            if(target!=null){
                int damage=Balance.Basic(j.Power,Form,flow,strike.PowerPercent);
                pending=new(target,damage,range,time+beat.Contact,flow.Step,counter);
            }else if(Form==0)Slash(Forward,flow.Step,counter);
            return;
        }
        if(flow.Attacking)CancelBasic();
        recovery=.38f;player.Swing=.34f;player.Skill=slot;player.TwinCrossCue=false;
        // A real piercing Cero/Bala already owns its discharge sound at
        // committed damage (or clash). Do not stack a generic chime.
        if(duel)audio.Play(AnimeSfxKind.KidoChime);
        else if(Form!=5 || !Piercing(slot))
            audio.PlayCoreArt(Form,slot,Released&&CurrentVisual.BurstPower>0,Form==3?j.HollowEvolutionStage:0);
        player.StrikeStep=0;
        spirit.Burst();
        if(slot>1&&!beam&&duel)Pulse(body.Position,slot==3?2:range,SpiritTone);
        if(duel){DuelAttack(slot);return;}
        if(slot==3)AbilityEffect(3,body.Position,body.Position,0);
        if(slot==3){ward=Journey.CoreWardDuration(Form);life=Mathf.Min(MaxLife,life+j.Stats.WardHeal);CreditArt(3);return;}
        int power=ArtPower(slot);
        recovery=.18f;
        if(target==null){AbilityEffect(slot,body.Position,body.Position,range);return;}
        if(!Online&&(slot==1||beam)&&time>=clashReady&&
            (target.CastUntil>time||ChoirCeroContest(target))&&!TakeQuincyCrossfire(target,slot)){
            BeginContest(target,slot,false);
            return;
        }
        if(slot==1&&Form!=4&&!Piercing(slot))Beam(body.Position,target.A.Pos);
        player.Root.Rotation=new(0,Facing(target.A.Pos-body.Position),0);
        ApplyDamage(slot,target,power,range,link,paidCoreCast:true);
    }
    void ApplyDamage(int slot,Foe target,int power,float range,bool linked=false,float remaining=1,int techniqueId=0,int schoolBonus=0,
        AntithesisAttempt? antithesis=null,bool deferRimeHoldAudio=false,PendingHit? localBasicContact=null,
        bool deferWolfPackAudio=false,bool deferShinsoAcceptedAxis=false,bool paidCoreCast=false){
        bool extra=techniqueId!=0;
        bool localBasicSoundPlayed=false;
        if(!extra && slot>0)AbilityEffect(slot,body.Position,target.A.Pos,slot==1||Piercing(slot)?0:range);
        var discipline=slot!=0?Discipline.Arts:flow.Countering?Discipline.Hakuda:
            flow.Aerial?Discipline.Hoho:Discipline.Zanjutsu;
        var stats=j.Stats;
        var school=techniqueId is 11 or 12 ? j.ActiveSchool : null;
        if(school!=null)discipline=school.Stat;
        power=stats.Damage(power,j.AttackStat(discipline,Released,release.Segunda));
        if(!extra)power=HollowPower(power,slot);
        bool live=false, awakenedAtStart=j.Awakened;
        string roleHint="";
        bool landedPair=false, legacyPrimary=false, twinPrimary=false, actualRimeHold=false;
        string reward="";
        float distance=target.A.Pos.DistanceTo(body.Position);
        var axis=(target.A.Pos-body.Position).Normalized();
        if(axis==Vector3.Zero)axis=Forward;
        // Full-reach Cero is still the cast silhouette; its strongest impact
        // belongs to an actually accepted victim, not the empty ray endpoint.
        bool cero=!extra&&Form==5&&slot==4;
        var ceroOrigin=body.Position;
        bool ceroPeak=cero&&GranRey,ceroPrimary=false;
        float ceroDistance=float.PositiveInfinity;
        Vector3? ceroContact=null;
        bool east=techniqueId==12 && Form==1 && Released && release.Bankai &&
            school?.Name=="Ember Compass" && !Guest;
        var eastOrigin=body.Position;var eastTarget=target.A.Pos;
        var eastContacts=east?new List<(Vector3 Feet,float Height)>(5):null;
        bool orchidFork=techniqueId==12 && Form==1 && Released && release.Bankai &&
            school?.Name=="Orchid Rain" && !Guest;
        var orchidContacts=orchidFork?new List<(Vector3 Feet,float Height,bool Primary)>(3):null;
        var shinsoOrigin=body.Position;var shinsoAim=target.A.Pos;var shinsoForward=Forward;
        bool shinsoPeak=release.Bankai;
        Vector3? shinsoAcceptedContact=null;
        bool rimeBurst=RimeTargetBurstArtActive(techniqueId,school);
        var rimeOrigin=body.Position;var rimeTarget=target.A.Pos;bool rimePeak=release.Bankai;
        var rimeContacts=rimeBurst?new List<ZanInkCinematics.RimeBurstContact>(5):null;
        bool wolfPack=Form==5 && techniqueId is 11 or 12 && school?.Name=="Wolf Arsenal" && !Guest && !inDojo && practice==null;
        var wolfOrigin=body.Position;var wolfAim=target.A.Pos;bool wolfPeak=Released&&release.Segunda;
        var wolfContacts=wolfPack?new List<LosLobosPackArt.Contact>(techniqueId==11?3:5):null;
        if(!extra&&Piercing(slot)){
            if(!cero)Beam(body.Position,body.Position+axis*range,SpiritTone,Form==5?.62f:.16f);
            if(Form==5)audio.PlayArrancarPiercing(cero,ceroPeak);
        }
        if(Released&&Form==1&&slot==0&&flow.Step==3)power+=j.Power;
        if(Released&&release.Bankai)power+=release.BankaiBonus(power);
        if(Released && release.FinalForm)power+=power/5;
        if(Released && release.Vollstandig)power+=power*3/10;
        float liveRange=-1;
        var reports=Guest?new List<int>():null;
        var area=school?.Play.AreaFor(techniqueId)??Area.Point;
        var splash=school==null || target==practice ? null : SchoolSplash(area,body.Position,target,range);
        // The precise accepted Kageyoshi branches replace generic beam-to-foe
        // markers. All other ground/line/range footprints are untouched.
        if(school!=null && !orchidFork)ShowFootprint(area,target,range,splash);
        int secondary=school==null ? power : SchoolPlay.Splash(area,techniqueId==11?school.Starter:school.Finale,power,splash?.Count??0);
        var braceletBind=!extra&&slot==2&&linked?ReserveBraceletBind(target):null;
        foreach(var f in foes.ToArray()){
            bool hit=school!=null ? f.Hp>0 && (f==target || splash?.Contains(f)==true) :
                extra?f.Hp>0&&(f==target||slot==2&&body.Position.DistanceTo(f.A.Pos)<=range):
                InStrike(f,target,slot,range,axis);
            if(!hit||!CanFightHere(f,body.Position)||!ClearTownPath(body.Position,f.A.Pos))continue;
            if(Friendly(f)&&(f!=target||f!=allyFocus||f!=focus))continue;
            if(f.IsRaid&&!RaidVulnerable(body.Position)||f.Boss&&f.SignatureLocked)continue;
            bool wardedAtContact=ward>0;
            if(f==target && f!=practice)AbilityContact(extra?techniqueId:slot,f,linked,distance);
            if(!extra&&f==target)IdentityHit(f,slot,linked,distance);
            if(f!=practice)live=true;
            int dealt=f==target?ReiatsuDamage(power,f):secondary;
            if(!extra)dealt=ArrancarDamage(f,slot,SchriftDamage(f,slot,dealt));
            dealt=FactionDamage(f,slot,dealt,!extra&&slot==0&&f==target&&f==lastHit&&flow.Countering&&flow.Confirmed);
            if(remaining<1)dealt=Mathf.Max(1,Mathf.RoundToInt(dealt*remaining));
            if(!Guest && (f.Heavyweight||f.ContractElite))dealt=j.Trophy.Damage(dealt,slot,flow.Step,flow.Countering);
            if(f.IsRaid&&!Guest)
            {
                dealt=RaidDamage(dealt,body.Position);
                if(f==target)OathContact(f,dealt,slot,extra,wardedAtContact);
            }
            if(f.Boss&&!Guest)dealt=GuardianDamage(f,dealt);
            if(f.ContractKind>=0&&!Guest)dealt=ContractDamage(f,dealt,body.Position);
            if(j.Opening==OpeningStep.Ambush)dealt=DefendRelic(f,dealt,slot);
            if(f==target&&techniqueId==12&&antithesis!=null)
                dealt=ApplyAntithesisBudget(antithesis,f,dealt);
            // The already accepted, post-defense damage owns the cue once
            // per real local LMB action, including a released sweep. No
            // early success on a shield/friendly/field or zero-damage reject.
            if(dealt>0&&!localBasicSoundPlayed&&localBasicContact is {} contact)
            {
                audio.PlayAcceptedBasicContact(Form,contact.Step,PanteraBasicClaw,contact.Counter);
                localBasicSoundPlayed=true;
            }
            if(OathRole.Enabled&&!extra&&f==target&&dealt>0&&slot is 1 or 2)
                roleHint=ApplyOathRole(f,slot,dealt,linked,distance,wardedAtContact);
            if(dealt>0&&!Guest&&OnWatch(f)&&j.PatrolIdentity.Attitude(f.WorldId)<0)Provoke(f,1);
            if(cero && dealt>0 && (f==target || !ceroPrimary && f.A.Pos.DistanceSquaredTo(ceroOrigin)<ceroDistance))
            {
                // Primary whenever it actually participates; otherwise the
                // closest accepted pierced foe. Snapshot before reactions.
                ceroPrimary=f==target;
                ceroDistance=f.A.Pos.DistanceSquaredTo(ceroOrigin);
                ceroContact=f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.36f);
            }
            if(dealt>0 && f!=practice && !Friendly(f))
            {
                liveRange=Mathf.Max(liveRange,f.A.Pos.DistanceTo(body.Position));
                // Snapshot the actual post-defense hit before the foe reacts,
                // moves, disappears or changes phase. Never retarget a visual.
                eastContacts?.Add((f.A.Pos,f.Heavyweight?2.1f:1.36f));
                orchidContacts?.Add((f.A.Pos,f.Heavyweight?2.1f:1.36f,f==target));
                if(f!=bladeShadow)rimeContacts?.Add(new(f.WorldId,f.A.Pos,f.Heavyweight?2.1f:1.36f));
                if(deferShinsoAcceptedAxis&&f==target&&f!=bladeShadow)
                {
                    shinsoAcceptedContact=f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.36f);
                    player.RegaliaFx?.CueShinsoAccepted(techniqueId,worldActors.ToGlobal(shinsoAcceptedContact.Value));
                }
                if(f==target&&f!=bladeShadow&&BenihimeRestructureActingActive(techniqueId,school))
                    player.RegaliaFx?.CueBenihimeRestructureHit(f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.36f));
                if(f!=bladeShadow)wolfContacts?.Add(new(f.WorldId,f.A.Pos,f.Heavyweight?2.1f:1.36f,f==target));
            }
            if(dealt>0 && schoolBonus>0 && f==target && f!=practice && !Friendly(f))landedPair=true;
            if(dealt>0&&f==target&&techniqueId==12)FormationContact(f,techniqueId,dealt,school);
            if(dealt>0&&f==target&&(techniqueId is 7 or 8 or 10)&&f!=practice&&f!=bladeShadow&&!Friendly(f))
                ConfirmedCompanionBond(techniqueId,distance);
            if (!Guest && !extra && slot==1 && f==target && dealt>0 && f.Crossfire==CrossfireBeat.Firing)
                ConfirmQuincyCrossfire(f);
            if(!Guest && !extra && slot==0 && f==target && dealt>0)
            {
                IndigoContact(f,flow.Countering,flow.Aerial);
                PrecisionBountyContact(f);
            }
            if(!Online && !inDojo && !extra && slot==0 && f==target && f!=practice && f!=bladeShadow && dealt>0 && !Friendly(f))
                legacyPrimary=true;
            if(Released && release.DemiPath && !Online && !OnlineBusy && !inDojo &&
                j.ActiveSchool?.Name=="Night Arc" && !extra && slot==0 && flow.Countering &&
                f==target && f==counterTarget && f!=practice && f!=bladeShadow && dealt>0 && !Friendly(f) &&
                release.TryPrimeDemi(true))
                Notify("Demi-Hollow ready · Press V");
            if(Released && release.TrueTwin && !Online && !OnlineBusy && !inDojo && school?.Name=="Night Arc" && techniqueId==12 &&
                schoolBonus==school.Bonus && f==target && f!=practice && f!=bladeShadow && dealt>0 && !Friendly(f))
                twinPrimary=true;
            if(Guest&&f!=practice){
                reports!.Add(f.WorldId);
                reports.Add(dealt);
            }else if(inDojo)
            {
                dojoDamage+=dealt;
                if(dealt>0&&f==target)
                    DojoTrialContact(f,slot,extra,techniqueId,schoolBonus);
            }
            else f.Hp-=dealt;
            if(!extra&&slot==1&&f==target&&dealt>0&&Form==5&&range==20&&cooldown[0]>0)OfferStingChase(f);
            if(f==target&&techniqueId==11){RecordKyokaSight(f,dealt);RecordAntithesisSight(f,dealt);}
            if(f.Hp<=0 && f.RimeFreezeMesh!=null)f.ClearRimeFreeze();
            // The host reports actual damage after scaling and phase transitions.
            // Only a confirmed live primary of an actually qualified finale
            // gets the strong visual contact; not its collateral, failed pair,
            // practice, reflection or guest-predicted hit. ReactToHit and all
            // interrupt, knockback, timing and damage rules stay independent.
            bool pairedImpact=techniqueId==12&&school!=null&&schoolBonus==school.Bonus&&
                dealt>0&&f==target&&!Guest&&f!=practice&&f!=bladeShadow&&!Friendly(f);
            if(petalRead!=null&&f==target&&f==raidBoss&&techniqueId is 11 or 12)
                PetalHit(techniqueId,dealt,pairedImpact);
            if(!Guest||f==practice)DamageNumber(f,dealt,pairedImpact||slot==4||slot==0&&flow.Step==3);
            if(slot==0)player.Impact(flow.Step==3);
            if(f==target)ImpactCue(f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.36f),slot,pairedImpact,localBasicContact!=null);
            if(f==practice)f.Hp=f.Max;
            // The reflection tests forms and cannot be farmed for kill rewards.
            if(f==bladeShadow)f.Hp=f.Max;
            ReactToHit(f,slot);
            if(techniqueId==14 && !Guest)BindOrdinary(f,j.ActiveDiscipline);
            if(techniqueId==11 && school!=null && !Guest)ControlFoe(f,school.Play.Footing,body.Position);
            if(Released && !Online && !OnlineBusy && !inDojo && school?.Name=="Rime Crown" &&
                techniqueId==12 && schoolBonus==school.Bonus && InFlight &&
                f==target && f!=practice && f!=bladeShadow && dealt>0 && f.Hp>0 && !Friendly(f) &&
                !f.Heavyweight && !f.ContractElite && f.ContractKind<0 && !f.FieldGuard &&
                release.ClaimRimeHold(true))
            {
                // No additional damage. The normal Hold helper preserves existing
                // collision/reaction and is never applied to protected encounters.
                float prior=f.Stun;
                ControlFoe(f,Footing.Hold,body.Position);
                float hold=f.Stun; // exactly the existing hold assignment
                f.Stun=Mathf.Max(prior,hold);
                f.ShowRimeFreeze(time,hold);
                actualRimeHold=true; // the existing authoritative once-use gate succeeded
                Notify("Complete Daiguren · Brief hold (ordinary foe only)");
            }
            if(!extra)TrainingReaction(f,slot);
            if(!extra&&f==target&&slot==0&&dealt>0)BreakBruteHinge(f);
            if(f.ContractKind>=0&&!Guest)ContractHit(f,slot,slot is 2 or 4||slot==0&&flow.Step==3,body.Position,
                !extra&&slot==0&&dealt>0&&f==target&&f==lastHit&&flow.Confirmed&&
                !flow.Aerial&&!flow.Countering&&(flow.Step is 1 or 2),
                actualPaidCore:paidCoreCast&&!extra&&slot>0&&dealt>0&&f==target);
            if(!extra)StrikeEffect(f,target,slot);
            if(!extra&&f==target)
            {
                if(Form==4)ObserveBraceletContact(f,slot,dealt,localBasicContact);
                FullbringContact(f,slot,linked,
                    dealt>0&&localBasicContact is {Step:3,Counter:false}&&flow.Confirmed&&!flow.Aerial,
                    dealt>0?braceletBind:null);
            }
            else if(braceletBind!=null&&braceletBind.Pulled==f&&dealt>0&&f.Hp>0)
                braceletBind.Landed=true;
            if(instinctPair!=null&&!extra&&dealt>0&&f==target&&
                (slot==0?localBasicContact!=null&&flow.Confirmed&&f==lastHit:paidCoreCast))
                NoteInstinct(f,slot);
            if(!f.IsRaid&&(!Online||f.Hp>0))ObserveHollow(f,slot);
            if(Guest)continue;
            if(f.IsRaid){RaidHit(f);continue;}
            if(f.Boss&&f.Hp>0)OnGuardianHit(f,slot,technique:extra?j.TechniqueName(techniqueId):null);
            if(f.Hp>0)continue;
            if(f.ContractKind>=0){DefeatContractFoe(f);continue;}
            if(OnlineHost){CoopDefeat(f,1,slot);continue;}
            if(j.Awakened&&j.Route==3)life=Mathf.Min(MaxLife,life+16);
            if(focus==f){focus=null;reticle?.Hide();}
            ClearWarning(f);f.A.Tag.Hide();f.Respawn=17;
            if(j.OpeningActive){
                reward=j.Opening==OpeningStep.Ambush ? j.FinishAmbush(drain!) : j.SoloKillReward();
                continue;
            }
            if(f.FieldGuard){CheckCalm();MawChoiceDeath(f);}
            if(FactionKill(f,slot,ref reward))continue;
            if(f.Boss){
                f.ClearArt();
                foes.Remove(f);
                if(GuardianLastBreathEligible(f))
                    GuardianLastBreath(f);
                else
                {
                    var fade=f.A.Root.CreateTween();
                    fade.TweenProperty(f.A.Root,"scale",Vector3.One*.01f,.23f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                    fade.TweenCallback(Callable.From(f.A.Root.QueueFree));
                }
            }
            else j.RecordBountyKill(j.Realm);
            string outcome=j.SoloKillReward(f.Boss);
            if(outcome.Length>0)reward=reward.Length>0?reward+" · "+outcome:outcome;
        }
        if(braceletBind is {Bind:>0})ResolveBraceletBind(braceletBind,target);
        // Exactly one existing finale cue, in the same synchronous cast.
        // Only the real claimed hold gets the crystalline lock material;
        // spent, unqualified, protected or no accepted hold keeps the original.
        if(deferRimeHoldAudio && (!actualRimeHold || !audio.PlayRimeHoldFinale()))
            audio.PlaySchoolSignature("Rime Crown",true,false,true);
        if(cero)
            AQInk.Cero(worldActors,ceroOrigin,ceroOrigin+axis*range,Forward,camera.GlobalTransform.Basis.Z,ceroPeak,ceroContact);
        if(eastContacts!=null)
            ZanInkCinematics.ZankaEast(worldActors,eastOrigin,eastTarget,Forward,range,eastContacts);
        if(orchidContacts!=null)
            ZanInkCinematics.OrchidFork(worldActors,eastOrigin,eastTarget,Forward,orchidContacts);
        if(rimeContacts!=null)
            ZanInkCinematics.RimeTargetBurst(worldActors,rimeOrigin,rimeTarget,range,rimePeak,rimeContacts);
        if(deferShinsoAcceptedAxis)
            ShinsoBladeArt.Draw(worldActors,shinsoOrigin,shinsoAim,shinsoForward,shinsoPeak,techniqueId==12,
                player.RegaliaFx,shinsoAcceptedContact);
        // Only an actual successful existing wound return changes this
        // ONE reserved admitted cue. Failed allocation retains the original
        // QuincyFate cue at the same synchronous transaction.
        if(antithesis!=null&&!(antithesis.Budget.Applied&&audio.PlayAntithesisExchange(release.FinalForm||release.Vollstandig))&&
            !PlayFactionCue(school?.Name,false,true))
            audio.Play(AnimeSfxKind.KidoChime,.78f,-8);
        // Exactly one admitted Pack Salvo cast sound, not one per victim.
        // The actual contact collection determines its spectral texture.
        // A neutral/empty contact list retains the old ordinary Sonic cue.
        if(deferWolfPackAudio&&!(wolfContacts is {Count:>0}&&audio.PlayWolfPackFinale(wolfPeak))&&
            !PlayFactionCue(school?.Name,false,true))
            audio.Play(AnimeSfxKind.KidoChime,.78f,-8);
        if(wolfContacts!=null)
            LosLobosPackArt.Draw(worldActors,wolfOrigin,wolfAim,Forward,range,techniqueId,wolfPeak,wolfContacts);
        // A confirmed primary ground finisher earns at most one solo Hihiō reward,
        // not one per splash victim, prop, or reflected training hit.
        if(Released && release.LegacyZabimaru && !Online)
            energy=Mathf.Min(100,energy+release.LegacyFinisherSpirit(legacyPrimary,!extra && slot==0 && flow.Step==3 && !flow.Aerial && !flow.Countering));
        if(Released && !Online && !OnlineBusy && release.ClaimTwinPair(twinPrimary))
        {
            energy=Mathf.Min(100,energy+15);
            if(release.DemiActive)
                Notify("Cero Getsuga · Demi-Hollow pair · +15 SP");
            else
            {
                dash=0;
                Notify("Getsuga Jūjishō · Twin pair · +15 SP, step ready");
            }
        }
        if (!Online && !extra && slot==1 && target.Crossfire == CrossfireBeat.Firing)
            target.ForgetCrossfire();
        // A collectible uses the move ID and release variant in place of core slot and combo step.
        if(reports is {Count:>0})RpcId(1,nameof(RequestPartyStrike),j.Realm,extra?techniqueId:slot,target.WorldId,
            extra?j.TechniqueVariant(techniqueId,release.Segunda):flow.Step,flow.Aerial,flow.Countering,Released,reports.ToArray(),linked,contractSerial);
        if(extra){
            FinishHunt(ref reward);
            if(landedPair && !Online && school!=null && j.ProveSchool(school,techniqueId,schoolBonus) is {Length:>0} proof)
                reward=reward.Length==0?proof:reward+" · "+proof;
            if(reward.Length>0)Progress(reward);
            return;
        }
        // One confirmed action, even if a sweep hits a crowd.
        if(liveRange>=0 && awakenedAtStart){
            int previousCoins=j.Coins;
            CreditOrigin(slot,distance,ref reward);
            CreditFormQuest(slot,liveRange,ref reward);
            if(!Online)reward=j.WithFightCoins(previousCoins,reward);
        }
        if(live&&awakenedAtStart&&Form==1)ApplySpiritBond(slot);
        FinishHunt(ref reward);
        if(Released&&Form==4&&slot==0&&flow.Step==3)cooldown[0]=0;
        if(Released&&Form==2&&slot==1)cooldown[0]*=.5f;
        string technique="";
        if(stats.RefreshShot(discipline==Discipline.Zanjutsu&&flow.Step==3)&&cooldown[0]>0){
            cooldown[0]=0;
            technique=$"Zanjutsu   ·   {j.Skill(1)} ready";
        }
        if(discipline==Discipline.Hakuda&&live&&stats.CounterHeal>0&&life<MaxLife){
            life=Mathf.Min(MaxLife,life+stats.CounterHeal);
            technique="Hakuda   ·   Counter heal";
        }
        if(slot>0){
            float previous=cooldown[slot-1];
            cooldown[slot-1]=stats.ArtCooldown(previous,linked);
            if(cooldown[slot-1]<previous)technique="Arts   ·   Half cooldown";
        }
        if(live)TrainingContact(target,discipline,linked,ref technique);
        if(roleHint.Length>0&&trainingHintUntil<=time+1.8f)technique=roleHint;
        Learn(discipline,!live,reward,technique);
        if(live&&awakenedAtStart&&slot>0)CreditArt(slot);
    }
    void Hurt(float amount,Foe? attacker=null){
        if(!Guest&&attacker!=null&&Friendly(attacker))return;
        if(attacker is {FieldGuard:true}&&!InDanger(body.Position))return;
        amount*=FieldAtPlayer().Incoming;
        combatUntil=time+2;
        if(dodge>0 || time<evadeUntil)return;
        if(!duel&&flow.TryParry(time,guard)){Perfect("Perfect parry",attacker);return;}
        if(!Guest&&attacker!=null&&amount>0)amount*=PatrolCover(attacker,1,body.Position,j.PatrolIdentity);
        if(!duel&&guard&&attacker!=null)Learn(Discipline.Hakuda,false);
        if(Flying&&!guard&&amount>0)EndFlight();
        if(Released&&Form==5)amount*=2f/3;
        if(ContractActive&&amount>0)contractClean=false;
        float beforeHit=life;
        life=Mathf.Max(0,life-amount*(guard?.3f:1)*(ward>0?.5f:1));
        if(inDojo)life=Mathf.Max(1,life);
        RecordAntithesisInjury(attacker,beforeHit);
        bool benihimeContact=life<beforeHit && ward>0 && BenihimeWardImpact(attacker?.A.Pos);
        // Normal grounded close PvE hits previously only flashed the player.
        // Apply a purely cosmetic reaction on a real, nonlethal loss. Existing
        // guard/duel/launch/flight/attack cues retain full visual priority.
        if(life>0&&life<beforeHit&&!duel&&!Online&&!Participating&&!guard&&
            !(recovery>0&&flow.Attacking)&&player.Swing<=0&&!player.Dashing&&!player.InAir&&!player.OnWall&&
            attacker is {Heavyweight:false,ContractElite:false}&&
            attacker.A.Pos.DistanceSquaredTo(body.Position)<=16f)
            player.ReactCloseHit(attacker.A.Pos,ward>0);
        player.Flash=.12f;
        // Actual held guard still owns the original metal contact. A real
        // unguarded, active Blood Mist pane replaces only the generic body hit.
        if(guard || !benihimeContact || !audio.PlayBenihimeWardContact())
            audio.Play(guard?AnimeSfxKind.SwordClash:AnimeSfxKind.HitImpact);
        if(life<=0&&!duel){
            ResetReiatsu();
            release=new();EndRegalia();RefreshSkills();
            body.Position=j.OpeningActive?OpeningStart:new(0,0,8);body.ResetPhysicsInterpolation();life=MaxLife;
            ResetFlow();
            body.Velocity=Vector3.Zero;
            if(!Online)foreach(var f in foes){if(f.IsRaid)continue;f.Recover();f.ClearArt();f.A.Pos=f.Home;ClearWarning(f);if(f.Hp>0)f.Hp=f.Max;}
            if(j.Opening==OpeningStep.Ambush)BeginAmbush();
            if(j.OpeningActive){FaceOpeningTarget();energy=100;Array.Clear(cooldown);Notify("Try again   ·   Hold RMB to guard when the red circle closes.");}
            else if(ContractActive)contractRetry=true;
            else Notify("Nao brought you back to safety.");
        }
    }
    bool Engaged(Foe f) => inDojo ? dojoDuel : j.OpeningActive ? f.Hp>0 && (f.Hp<f.Max || f.A.Pos.DistanceTo(body.Position)<9) :
        Friendly(f)?false:f.FieldGuard ? InDanger(body.Position) :
        InsideRaid(body.Position) ? f.IsRaid : !f.IsRaid && InHuntRange(f,body.Position,DetectionRadius(f))
        && body.Position.DistanceTo(mentorPos) > 4;
    void TickFoe(Foe f,float dt){
        CancelInvalidRivalGroundAdvance(f);
        if(f.Hp<=0 && f.RimeFreezeMesh!=null)f.ClearRimeFreeze();
        if(f.Sting!=null&&(!Released||time>=f.StingUntil||f.Hp<=0))f.ClearSting();
        if(f.ContractKind>=0){if(f.Hp>0)TickContractFoe(f,dt);return;}
        var a=f.A;
        if(f.Hp<=0){
            f.Respawn-=dt;
            if(f.Respawn>16.74f&&!f.FieldGuard)TickReaction(f,dt);
            else if(f.Respawn>0||j.OpeningActive)a.Root.Hide();
            else{
                f.Recover();f.Hp=f.Max;a.Pos=f.Home;f.Windup=0;
                a.Root.ResetPhysicsInterpolation();a.Root.Show();a.Tag.Show();
            }
            return;
        }
        if(TickDrain(f,dt) || TickReaction(f,dt))return;
        if(TickEscort(f,dt))return;
        if(f.Boss&&TickSignature(f,dt))return;
        if(f.Boss){
            TickGuardian(f);
            if(!Online && TickGuardianTactics(f,dt))return;
        }
        if(f==practice){
            var facing=Flat(body.Position-a.Pos);
            if(facing.LengthSquared()>.01f)a.Root.Rotation=Vector3.Up*Facing(facing);
            if(f.Windup>0){
                TickSpar(f,dt);
                a.Pose(time,dt,false);return;
            }
            a.Tag.Text="Training Hollow";
            bool returning=a.Pos.DistanceTo(f.Home)>.2f&&time>flow.ChainUntil;
            if(returning)a.Pos=a.Pos.MoveToward(f.Home,dt*2.5f);
            a.Pose(time,dt,returning);return;
        }
        // Sonído misdirects pursuit. Existing telegraphs still hit the real player.
        var sensed=f.FieldGuard?body.Position:TrainingTarget(f);
        bool aggro=Engaged(f);
        if(OnlineHost)sensed=HuntTarget(f,sensed,ref aggro);
        if(aggro&&!ClearTownPath(a.Pos,sensed))aggro=false;
        if(TickMawBasinAttack(f,aggro,dt))return;
        if(TickRiftRival(f,aggro,dt))return;
        if(TickRivalAirApproach(f,aggro,dt))return;
        if(f.Boss && PursueInAir(f,sensed,aggro,dt,3))return;
        var d=Flat(sensed-a.Pos);float distance=sensed.DistanceTo(a.Pos);
        // Keep ordinary attack warnings off the guardian pattern and its counter window.
        var guardian=Guardian;
        bool retreat=EnemyProgress.Role(f.WorldId)!=EnemyRole.None && guardian!=null
            && a.Pos.DistanceSquaredTo(guardian.A.Pos)<16*16
            && (guardian.SignatureUntil!=0 || !Online && guardian.Mind.Turns>0);
        if(retreat){
            ClearWarning(f);
            f.Delay=.8f;
            sensed=guardian!.A.Pos;
        }
        else if(!Online&&!j.OpeningActive&&!inDojo&&TickCast(f,aggro,distance,dt))return;
        if(!retreat&&TickWestDefense(f,sensed,aggro,dt))return;
        // The hypnosis changes idle pursuit only, after all actual
        // detection, special encounter and ranged-cast checks.
        if(!retreat&&aggro&&KyokaFalseBearing(f,out var reflection))sensed=reflection;
        if(!retreat&&TickRivalGroundAdvance(f,sensed,aggro,dt))return;
        if(TickEnemy(f,sensed,aggro||retreat,dt,retreat))return;
        float reach=f.Boss?5:2.7f;
        bool move=false;
        f.Delay-=dt;
        if(f.Windup>0){
            ((ShaderMaterial)f.Warning!.MaterialOverride).SetShaderParameter("progress",1-f.Windup/f.Duration);
            bool flankClaw=HuecoFlankingClaw(f);
            if(flankClaw)a.TelegraphFlankClaw(FlankClawSide(f),1-Mathf.Max(0,f.Windup-dt)/f.Duration);
            if((f.Windup-=dt)<=0){
                ClearWarning(f);a.Swing=.34f;
                if(flankClaw)a.FinishFlankClaw(FlankClawSide(f));
                var (damage,rest)=f.Boss?(26+j.Realm*4,1.2f):
                    EnemyProgress.Strike(j.OpeningActive?0:f.WorldId,j.Realm);
                float before=life;var playerBefore=body.Position;
                float priorPrecision=perfectUntil;
                bool struck=InsideAttack(f)&&aggro;
                if(OnlineHost)PartyBlast(f,f.A.Pos,Radius(f),f.Ring,damage,f.Boss&&!f.Ring);
                else if(struck)Hurt(damage,f);
                f.Delay=rest;
                if(aggro)RiftRivalMiss(f,before,playerBefore);
                WitnessRivalCrescentParry(f,struck,before,priorPrecision);
            }
        }else if(aggro&&distance<reach-.35f){
            if(f.Delay<=0)Warn(f,announceOrdinary:true);
        }else{
            var patrol=f.Boss?Vector3.Zero:new Vector3(Mathf.Sin(time*.53f+f.Home.Z),0,Mathf.Cos(time*.36f+f.Home.X))*1.25f;
            var dest=(aggro?Flat(sensed):f.Home+patrol)+Vector3.Up*a.Pos.Y;
            move=dest.DistanceTo(a.Pos)>.15f;
            if(move)a.Pos=a.Pos.MoveToward(dest,dt*(f.Boss?3.9f:2.6f));
            if(!aggro)d=dest-a.Pos;
        }
        if(d.Length()>.05f)a.Root.Rotation=new(0,Facing(d),0);
        a.Tag.Text=f.RivalOpening?RivalOpenCue(f):f.Windup>0?
            (RiftRivalFight(f)?"CRESCENT · DODGE / PARRY":f.Ring?"CLOSE IN":"DODGE"):
            (f.Boss?j.BossName:FoeName(f));
        a.Pose(time,dt,move);
    }
    void UpdateHud(){
        hud.Tracked = null;
        hud.SchoolLinkReady=false;
        hud.TargetDistance=-1;
        hud.Reward=hud.Stakes="";
        hud.Bearing = "";
        hud.PendingReleaseQuest = "";
        hud.NewTechniqueCount=duel||inDojo||j.OpeningActive||j.IsTestRun?0:newTechniques.Count;
        hud.NewCoreArtLabel=duel||inDojo||j.OpeningActive||j.IsTestRun?"":newCoreArts.Label(j);
        hud.OpeningScene = j.OpeningActive;
        hud.AcademyArrival = j.OpeningActive && j.Route==1 && j.Opening==OpeningStep.Briefing;
        hud.Fighting = j.OpeningActive ? AcademyCombat : MovementCombat;
        hud.RecastName=SchoolRecastName();
        Sense();
        UpdateFocusLockMark();
        hud.Race=Form==3&&!duel?j.HollowTitle:j.Race;hud.Level=j.Level;
        hud.Zone=duel?j.RealmName:DistrictLabel(body.Position);
        if(!j.OpeningActive&&!inDojo){FieldHud();QuietRoadFieldHud();SkylineRelayFieldHud();RoostLeadFieldHud();TransmissionHud();MawChoiceHud();WatchLanternHud();}
        hud.MasteryLabel=duel||!j.Awakened?"":MasteryName;
        hud.PressureHint=j.OpeningActive?"":ReiatsuHint();
        hud.ReleaseLabel=duel||!j.ReleaseUnlocked?"":Released && player.RegaliaFx is {} fx
            ? ReleaseTitles.StageTitle(fx.Visual,fx.Stage) : j.ReleaseTitle;
        if(Released && release.DemiPath && !release.DemiActive)
            hud.ReleaseLabel+=" · "+(release.DemiPrimed?"V · Awaken":"Counter to awaken");
        else if(Released && release.TrueTwin)
            hud.ReleaseLabel+=" · "+(release.TwinPairReady?"Pair reward ready":"Pair reward spent");
        hud.ReleaseFraction=release.Gauge;
        hud.ReleaseSeconds=release.Remaining;
        if(Released && release.RimeCompletionPath && !release.RimeComplete && !release.RimeCanComplete)
            hud.ReleaseLabel+=$" · {release.RimeFlowers} flowers";
        if(Released && release.RimeComplete)
            hud.ReleaseLabel+=" · "+(release.RimeHoldReady?"Hold ready":"Hold spent");
        if(Released && release.NextForm(j,allowLegacy:!Online && !OnlineBusy,
            allowRime:!Online && !OnlineBusy && !inDojo) is {Length:>0} nextForm)
            hud.ReleaseLabel="→  "+nextForm;
        hud.GuardianHint=duel||Participating?"":ContractActive?ContractThreatHint()??"":RaidHint()??GuardianHint();
        hud.GuardianSealHint=!duel&&!Participating&&!ContractActive&&!RaidActive&&!Online&&!OnlineBusy&&
            j.Realm==1&&Guardian is {} warden?WardenSealHint(warden):"";
        if(hud.GuardianSealHint.Length>0&&hud.GuardianHint==hud.GuardianSealHint)hud.GuardianHint="";
        hud.GuardianEncounter=!duel&&!Participating&&!ContractActive&&!RaidActive&&
            (hud.GuardianHint.Length>0||hud.GuardianSealHint.Length>0)&&Guardian!=null;
        if(!Participating&&hud.GuardianHint.Length==0&&hud.GuardianSealHint.Length==0)hud.GuardianHint=MawBasinHint();
        if(!Participating&&hud.GuardianHint.Length==0&&hud.GuardianSealHint.Length==0)hud.GuardianHint=IndigoHint();
        hud.SealedSlot=SealedSlot;
        hud.PrimedSealSlot=PrimedSealSlot;
        hud.StepCharge=1-Mathf.Clamp(Mathf.Max(dash/StepCooldown,dodge/Footwork.Duration),0,1);
        hud.StepCost=StepCost;
        UpdateMovementHud();
        hud.Hp=life;hud.MaxHp=MaxLife;hud.Energy=energy;hud.MaxEnergy=100;hud.Xp=j.Xp;hud.NextXp=j.NextXp;
        hud.BuildHint=duel?"":j.TrainingAvailable>0?$"B   Builds   ·   {j.TrainingAvailable} training available":
            j.Available>0?$"B   Builds   ·   {j.Available} focus available":"B   Training & builds";
        if(duel){DuelHud();return;}
        if(!j.OpeningActive&&!inDojo)UpdateStoryObjective();
        if(FormationStatus() is {Length:>0} formationHint)hud.Objective+="\n"+formationHint;
        var f=Participating ? exchange!.Enemy : focus??pending?.Target??Closest(Form==2?18:11);
        hud.CombatHint=LaunchHint(f) is {} launch ? launch : perfectUntil>time&&flow.CounterUntil>time?
            (CanPursue && pursuitTarget!.Heavyweight ? "W + Shift  Pursue   /   LMB  Counter" : precision+"   ·   LMB  Counter"):
            f is { Windup:>0 } && InsideAttack(f)?(f.MawMove!=MawPattern.None?MawTell(f):
                f.Ring?"Move inside the ring":"Dodge or parry"):
            flow.Countering&&recovery>0?flow.Beat.Name+"   ·   COUNTER":
            CanPursue?"W + Shift   ·   Pursue":
            flow.ChainUntil>time?$"{flow.Beat.Name}   {flow.Step} / 3"+(flow.Aerial?"   ·   AIR":flow.Confirmed&&recovery>0&&lastHit?.Heavyweight!=true?"   ·   Space  Launch":""):
            WallRunning?"Wall run   ·   Space  Rebound":
            Flying?FlightHint():
            AirWalking?"Air walk   ·   Space  Rise    /    Ctrl  Descend":
            InFlight&&!flow.AirSpent?(Form!=0&&!AirSpent?
                "Space again   ·   Air step     /     LMB   Air combo":"LMB   Air combo"):PatrolRallyHint();
        if(braceletPull!=null)BraceletReelHint(f);
        hud.TargetName=f==null?"":(focus!=null?"◆  ":"")+(f==practice?"Training Hollow":f.Boss?j.BossName:FoeName(f));
        hud.TargetHp=f?.Hp??0;hud.TargetMaxHp=f?.Max??1;
        if(f!=null && !f.Heavyweight && !j.OpeningActive && (focus!=null || j.ActiveSchool!=null))
            hud.TargetDistance=Mathf.Snapped(f.A.Pos.DistanceTo(body.Position),.1f);
        if(inDojo){DojoHud();return;}
        if(j.OpeningActive){OpeningHud();return;}
        hud.Prompt=Participating?"":StoryPrompt();
        if(practice!=null){
            hud.QuestTitle=j.InTraining?$"Nao’s drills   {j.Training} / 3":"Combo practice";
            if(!j.InTraining)hud.Objective="LMB  Strike   ·   Space  Launch\nF  Incoming strike   ·   K  Kendo\nReturn to Nao to finish";
        }
        RefreshCoach();
        OfferClash();
        CourseHud();
        DistrictHud();
        IdentityHud();
        ContractHud();
    }
}

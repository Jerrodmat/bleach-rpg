using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    static float Duration(int step)=>step switch{1=>.28f,2=>.32f,3=>.47f,_=>.35f};
    readonly Node3D[] thighs=new Node3D[2], feet=new Node3D[2], elbows=new Node3D[2];
    readonly Node3D wrist=new();
    readonly MeshInstance3D?[] trouser=new MeshInstance3D?[2];
    public Vector3 LocalMotion;
    public float VerticalSpeed;
    public bool InAir;
    int skill;
    public int Skill {get=>skill;set{skill=value;wolfPresentationAim=null;ClearGinjoNamedPose();ClearForniNamedPose();}}
    float air,land,recoil,turn,previousYaw,hitStop,attackAge=2;
    bool airborne;
    Vector3 travel=Vector3.Forward;
    float trailTime;
    readonly record struct Edge(Vector3 Hilt,Vector3 Tip,float Stamp);
    readonly List<Edge> edges=[];
    readonly List<Edge> twinEdges=[];
    ReleaseRegalia? twinTraceOwner;
    Node3D? twinTracePart;
    void ClearTrails(){
        edges.Clear();twinEdges.Clear();twinTraceOwner=null;twinTracePart=null;
        ClearOrchidTrails();
        if(claws!=null)foreach(var paw in claws)foreach(var line in paw.Trails)line.Clear();
        if(ribbonMesh!=null && ribbonMesh.GetSurfaceCount()>0)ribbonMesh.ClearSurfaces();
    }
    Key currentPose,previousPose;
    float currentMix,previousMix,cancelFade;
    const float CancelBlend=.074f;
    ImmediateMesh? ribbonMesh;
    MeshInstance3D? strikeRibbon;
    StandardMaterial3D? trailPaint;
    public void Impact(bool finisher){
        hitStop=finisher?.046f:.021f;
    }

    public int SwordStyle;
    // Read-only joints for close-fitting Complete Daiguren visual armor.
    internal Node3D RimeElbow(int side) => elbows[side];
    internal Node3D RimeKnee(int side) => knees[side];
    internal Node3D RimeFoot(int side) => feet[side];
    internal Node3D? TwinBladeSocket { get; private set; }
    internal bool TwinCrossCue;
    internal bool TwinGripReady => seated<.08f;
    internal bool TwinIndependentGrip => gripBlend<.01f;
    internal float TwinLeftGrip => useSkeleton?limbs[0].Grip:1f;
    int activeStyle;
    enum Defense { None, Evade, Deflect }
    Defense defense;
    bool wasDashing,countering;
    float defenseAge;
    AttackBeat attackBeat;
    StrikeTiming strikeTiming;
    public void Parry(bool contact=false){
        if(beast)return;
        CancelStrike();
        BeginDefense(Defense.Deflect);
        if(contact)defenseAge=.058f;
        CapturePrecisionPlant(active:true,counter:false);
    }
    void BeginDefense(Defense action){
        ClearCloseHitPose();
        previousMix=currentMix;
        previousPose=currentPose;
        cancelFade=0;
        defense=action;defenseAge=0;
        precisionPlantActive=false;
        BeginGroundEvadeGesture(action);
        if(action!=Defense.Evade)ClearAerialStepActing();
    }

    public bool AirStrike {get;private set;}
    public void BeginStrike(int step,bool aerial=false,bool counter=false){
        ClearAerialStepActing();
        ClearCloseHitPose();
        CaptureSwordAirCarry(aerial,counter);
        CapturePrecisionPlant(active:counter&&!aerial,counter:true);
        defense=Defense.None;
        countering=counter;
        activeStyle=SwordStyle;
        if(race==1)hasFought=true;
        attackBeat=counter?AttackBeat.Counter(race):aerial?AttackBeat.Air(race,step):
            race==1?AttackBeat.Sword(SwordStyle,step):AttackBeat.For(race,step);
        AirStrike=aerial;
        cancelFade=0;
        previousMix=currentMix;
        previousPose=currentPose;
        StrikeStep=step; Skill=0; Swing=0; TwinCrossCue=false; attackAge=hitStop=0;
        strikeTiming=default;
        ClearTrails();
    }

    public void CancelStrike(){
        ClearContractChampionActing();
        ClearCloseHitPose();
        precisionPlantActive=false;
        // The damage window closes immediately. Ease the joints out of the interrupted pose.
        if(currentMix>0&&cancelFade<=0){
            previousMix=currentMix;
            previousPose=currentPose;
            cancelFade=CancelBlend;
        }
        defense=Defense.None;
        countering=false;
        AirStrike=false;StrikeStep=0;
        Swing=0;TwinCrossCue=false;wolfPresentationAim=null;ClearGinjoNamedPose();ClearForniNamedPose();attackAge=2;hitStop=0;ClearTrails();
    }

    void BindMotion(Material bone){
        for(int i=0;i<2;i++){
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            var leg=thighs[i]=Rig.VisualRoot.GetChild<Node3D>(i);
            // Keep joint space uniform. Non-uniform parent scaling shears the shins when flexed.
            var shin=(MeshInstance3D)knees[i];
            shin.Reparent(Rig.VisualRoot,false);
            shin.Scale=leg.Scale;
            var foot=feet[i]=new Node3D();
            Rig.VisualRoot.AddChild(foot);
            foot.Scale=leg.Scale;
            var boot=school?Dye(new("332b32")):shin.MaterialOverride;
            shin.Mesh=hollowTarsusV9?HollowShin(i*2-1):Garment("BootShin")??Shape(new(.035f,.093f,.101f),new(-.095f,.097f,.098f,.016f),new(-.199f,.078f,.083f,.018f),
                new(-.26f,.069f,.079f),new(-.312f,.066f,.069f));
            if(hollowTarsusV9){
                MakeHollowPaw(foot,i*2-1,boot!,bone);
                Part(shin,bone,HollowTarsusShell(i*2-1),default).Name="HollowTarsusShellV9";
            }
            else if(heroUniformSculpt)ReaperTabi(foot,i*2-1,boot);
            else
            {
                Part(foot,boot,Garment("BootFoot")??Shape(new(.058f,.068f,.077f),new(-.03f,.077f,.091f),
                    new(-.071f,.1f,.173f,-.073f),new(-.102f,.105f,.183f,-.077f),new(-.116f,.103f,.18f,-.076f),new(-.118f,0,0)),default);
                Part(foot,Dye(new Color("212333")),Garment("BootSole")??Shape(new(-.104f,.106f,.184f,-.077f),new(-.12f,.106f,.184f,-.077f)),default);
            }
            foreach(var child in shin.GetChildren())
                if(child is MeshInstance3D mesh&&mesh.GetAabb().GetCenter().Y<-.34f){
                    mesh.Reparent(foot,false);mesh.Position+=Vector3.Up*.29f;
                }
            var elbow=elbows[i]=new Node3D{Position=new(0,-.263f,-.1f)};
            arm.AddChild(elbow);
            foreach(var node in arm.GetChildren()){
                if(node is not MeshInstance3D part || part==Rig.ChantOrbMesh)continue;
                var center=part.Transform*part.GetAabb().GetCenter();
                if(center.Y>-.315f || part.GetAabb().Size.X>.31f)continue;
                part.Reparent(elbow,false);part.Position-=elbow.Position;
            }
            Part(elbow,Rig.BodyMaterial,new SphereMesh{Radius=.088f,Height=.168f},default);
        }
        if(race==1 && !beast)
        {
            // Match the articulated hand's palm position, not the shoulder.
            TwinBladeSocket=new Node3D{Name="TwinBladeSocket",Position=new(0,-.239f,-.105f),
                RotationDegrees=new(-55f,0,12f)};
            elbows[0].AddChild(TwinBladeSocket);
        }
        var weapon=Rig.WeaponSocket;
        wrist.Position=race==2&&!beast?new(0,-.239f,-.105f):weapon.Position-elbows[1].Position;
        elbows[1].AddChild(wrist);
        weapon.Reparent(wrist,false);
        weapon.Position=Vector3.Zero;
        if(!beast&&race is 1 or 5)FitSword();
    }

    // Two-link leg IK. During the stance portion the foot travels back at ground speed.
    void Plant(int index,Gait gait,float height,float sway,float weight,float drive,float mix,float stanceWidth,float tuck,float rest,float split,float visualAge,GroundReleaseBraceFrame brace){
        int side=2*index-1;
        float scale=thighs[index].Scale.Y;
        float femur=.43f*scale,calf=.292f*scale,sole=.12f*scale;
        float cycle=Mathf.PosMod(stride/Mathf.Tau+index*.5f,1);
        float stance=gait.Planted;
        float swing=Mathf.Clamp((cycle-stance)/(1-stance),0,1);
        // Kick the heel back before the knee comes through, then snap the
        // lower leg forward and leave a short straight catch before planting.
        float lift=Mathf.Sin(swing*Mathf.Pi);
        float reach=cycle<stance?1-2*cycle/stance:2*Ramp(swing,.095f,.88f)-1;
        float pace=wind*(1-rush)*(1-air)*(1-mix);
        var hip=new Vector3(HipWidth*side+sway,height,-.09f*drive);
        var foot=new Vector3(side*(.135f+.077f*block+.068f*weight+.024f*rest),sole,
            side*Mathf.Lerp(.047f,split,rest));
        float halfStep=beast?.444f:Mathf.Min(.445f,3.2f*Mathf.Tau*stance/Mathf.Lerp(8.4f,gait.Frequency,wind));
        foot+=travel*(reach*halfStep*pace);
        float heel=Mathf.Lerp(gait.Heel,.15f,Ramp(swing,.28f,.84f));
        foot.Y+=pace*lift*heel;
        foot.Z+=side*(.166f*weight+.117f*block);
        foot.Z=Mathf.Lerp(foot.Z,side*stanceWidth,mix);
        float pivot=0,roll=0;
        if(StrikeStep>0&&Skill==0&&!AirStrike&&!countering&&defense==Defense.None&&mix>0&&cancelFade<=0){
            if(race==1)SwordStep(index,mix,split,stanceWidth,ref foot,out pivot,out roll);
            else GroundStep(index,mix,ref foot,out pivot,out roll);
        }
        float precisionToe=0,precisionCarry=0;
        ShapePrecisionPlant(index,mix,visualAge,ref foot,out precisionToe,out precisionCarry);
        foot.Y+=tuck*(index==0?.46f:.36f);
        ShapeGroundReleaseLeg(index,brace,ref foot);
        var rushFoot=new Vector3(.15f*side,sole+(index==0?.08f:.005f),side*.41f);
        float evadeToe=0;
        if(groundEvadeWeight>0)ShapeGroundEvadeLeg(index,sole,ref rushFoot,out evadeToe);
        foot=foot.Lerp(rushFoot,rush);
        float lead=race==2?1:-1;
        var floating=new Vector3((race==3?.207f:.137f)*side,
            sole+(side==lead?.39f:.116f),side*lead*-.238f-.041f);
        float airToe=0,airHandoff=0;
        if(AirStrike&&mix>0){
            int front=StrikeStep==2?1:0;
            float curl=StrikeStep==3?1-Ramp(attackAge,.069f,attackBeat.Contact):1;
            float kneeLift=race switch{2=>.32f,3=>.53f,_=>.45f};
            floating=floating.Lerp(new Vector3((race==3?.24f:.18f)*side,sole+(index==front?kneeLift:.07f)*curl,
                (index==front?-.32f:.46f)*(.48f+.52f*curl)),mix);
            if(race==1&&!beast&&!countering&&Skill==0&&defense==Defense.None&&cancelFade<=0&&StrikeStep is >=1 and <=3)
                ShapeSwordAirLeg(index,visualAge,mix,ref floating,out airToe,out airHandoff);
        }
        if(glide>0){
            float leadBend=side==lead?.18f:.04f;
            var trailing=new Vector3(.115f*side,sole+leadBend,.06f+side*lead*.105f);
            floating=floating.Lerp(trailing,glide*(1-mix));
        }
        // The original floating stance overrides rush feet once air
        // settles. Apply the paid airborne gesture on that same IK target.
        if(aerialStepWeight>0)ShapeAerialStepLeg(index,sole,ref floating,ref airToe);
        foot=foot.Lerp(floating,air);
        float touchdownPlant=ShapeGroundedTouchdown(index,sole,ref foot);
        // Keep the support sole on the floor when the full stride would
        // exceed the fitted leg length. During flight the leg may extend freely.
        if(!beast&&foot.Y<=sole+.001f&&height>sole){
            var along=new Vector3(foot.X-hip.X,0,foot.Z-hip.Z);
            float span=femur+calf-.001f;
            float drop=height-sole;
            float available=Mathf.Sqrt(Mathf.Max(0,span*span-drop*drop));
            foot=new Vector3(hip.X,foot.Y,hip.Z)+along.LimitLength(available);
        }
        Vector3 down=(foot-hip).Normalized();
        float length=Mathf.Clamp(hip.DistanceTo(foot),.24f,femur+calf-.001f);
        float offset=(femur*femur+length*length-calf*calf)/(2*length);
        Vector3 bendAxis=Vector3.Forward.Rotated(Vector3.Up,-side*.16f);
        bendAxis=(bendAxis-down*bendAxis.Dot(down)).Normalized();
        Vector3 knee=hip+down*offset+bendAxis*Mathf.Sqrt(Mathf.Max(0,femur*femur-offset*offset));
        foot=hip+down*length;
        var thigh=thighs[index];
        thigh.Position=hip;
        thigh.Quaternion=new Quaternion(Vector3.Down,(knee-hip).Normalized());
        knees[index].Position=knee;
        knees[index].Quaternion=new Quaternion(Vector3.Down,(foot-knee).Normalized());
        // Let the pleated fabric follow both segments instead of kicking out rigidly with the thigh.
        if(trouser[index] is {} fabric){
            var relative=thigh.Quaternion.Inverse()*knees[index].Quaternion;
            var bend=Quaternion.Identity.Slerp(relative,.82f);
            fabric.SetInstanceShaderParameter("knee_turn",new Vector4(bend.X,bend.Y,bend.Z,bend.W));
        }
        feet[index].Position=foot;
        float toe=-.94f*lift*(1-Ramp(swing,.4f,.88f))+.15f*Ramp(swing,.67f,.91f)*(1-Ramp(swing,.91f,1));
        float footPitch=toe*pace-.34f*air+roll-.38f*glide+air*airToe;
        if(airHandoff>0)footPitch=Mathf.Lerp(footPitch,swordAirToeCarry[index],airHandoff*air);
        footPitch+=rush*evadeToe+precisionToe;
        if(precisionCarry>0)footPitch=Mathf.Lerp(footPitch,precisionPlantToe[index],precisionCarry);
        if(touchdownPlant>0)footPitch*=1-touchdownPlant;
        feet[index].Rotation=new(footPitch,-side*(.12f+.12f*rest+pivot)+turn*.08f,0);
    }

    static float Ease(float dt,float rate)=>1-Mathf.Exp(-dt*rate);
    static float Ramp(float t,float start,float end)=>Mathf.SmoothStep(start,end,t);
    public void Pose(float time,float dt,bool moving,bool guarding=false){
        // Guardian art is a one-pose observation from the real committed
        // attack frame. No latent gesture after a canceled/reset warning.
        var guardianActing=guardianRushActingFrame;
        guardianRushActingFrame=default;
        if(hitStop>0&&!Dashing){
            float paused=Mathf.Min(dt,hitStop);dt-=paused;hitStop-=paused;
        }
        var championActing=SampleContractChampionActing(dt);
        TickReaction(dt);
        if(OnWall)moving=true;
        var travelInput=OnWall?Vector3.Forward*6.4f:LocalMotion.LengthSquared()>.001f?LocalMotion:Vector3.Forward;
        float desired=moving?Mathf.Clamp(travelInput.Length()/6.4f,.38f,1):0;
        if(moving&&LocalMotion==Vector3.Zero)desired=.78f;
        if(moving)travel=travel.Lerp(travelInput.Normalized(),Ease(dt,22));
        wind=Mathf.Lerp(wind,desired,Ease(dt,desired>wind?16:12));
        rush=Mathf.Lerp(rush,Dashing?1:0,Ease(dt,Dashing?35:16));
        block=Mathf.Lerp(block,guarding?1:0,Ease(dt,24));
        float yaw=Root.Rotation.Y;
        float yawRate=dt>0?Mathf.Clamp(Mathf.AngleDifference(previousYaw,yaw)/dt,-6,6):0;
        previousYaw=yaw;
        turn=Mathf.Lerp(turn,yawRate/6,Ease(dt,11));
        if(airborne&&!InAir)land=1;
        airborne=InAir;
        air=Mathf.Lerp(air,InAir?1:0,Ease(dt,19));
        land=Mathf.Max(0,land-dt*4.8f);
        float compression=Mathf.Sin(Mathf.Pi*land);
        recoil=Mathf.Lerp(recoil,Mathf.Clamp(Flash*9,0,1),Ease(dt,26));
        Flash=Mathf.Max(0,Flash-dt);
        Rig.BodyMaterial.SetShaderParameter("hit_flash_amount",Flash*5);
        var gait=TravelGait(dt,moving,guarding);
        stride=Mathf.PosMod(stride+dt*Mathf.Lerp(8.4f,gait.Frequency,wind)*(1-.81f*air),Mathf.Tau);
        float walk=Mathf.Cos(stride-.09f*Mathf.Pi)*wind*(1-rush)*(1-air);
        float breath=Mathf.Sin(time*gait.Breath);
        if(Swing>=.3399f){
            ClearCloseHitPose();
            attackAge=0;AirStrike=countering=false;defense=Defense.None;
            if(!beast&&Skill is >=1 and <=4){
                previousPose=currentPose;previousMix=currentMix;cancelFade=0;
                ClearTrails();
                if(race==1)hasFought=true;
            }
        }
        if(!beast&&Dashing&&!wasDashing)BeginDefense(Defense.Evade);
        wasDashing=Dashing;
        defenseAge+=dt;
        if(defenseAge>=.29f)defense=Defense.None;
        UpdateGroundEvadeGesture(dt);
        UpdateAerialStepActing(dt,guarding);
        if(Swing==0&&Dashing)attackAge=2;
        Swing=Mathf.Max(0,Swing-dt);
        if(Swing<=0){TwinCrossCue=false;wolfPresentationAim=null;ClearGinjoNamedPose();ClearForniNamedPose();}
        float duration=Duration(StrikeStep);
        bool authored=!beast&&Skill==0&&StrikeStep>0&&defense==Defense.None;
        bool art=!beast&&Skill is >=1 and <=4&&Swing>0&&defense==Defense.None;
        attackAge+=dt;
        float age=attackAge;
        var beat=attackBeat;
        bool sword=authored&&race==1&&!AirStrike&&!countering;
        var clip=race is 4 or 5?PathClip(art,authored):
            defense==Defense.Evade?DodgeClips[race]:defense==Defense.Deflect?ParryClips[race]:
            art?ArtClips[race*4+Skill-1]:
            !authored?null:countering?CounterClips[race]:AirStrike?Flight(race,StrikeStep):
            sword?SwordClips[activeStyle*3+StrikeStep-1]:race==0?FistClips[StrikeStep-1]:Clips[(race-2)*3+StrikeStep-1];
        float cursor=defense==Defense.None?age:defenseAge;
        float enter=Ramp(cursor,0,art?.036f:defense==Defense.None?.062f:.044f);
        float release=art?.214f:defense==Defense.None?beat.Recovery:.18f;
        float exit=art?.34f:defense!=Defense.None?.285f:sword?release+.112f:clip==null?1:clip[^1].At+.103f;
        float mix=clip==null?0:Mathf.Lerp(previousMix,1,enter)*(1-Ramp(cursor,release,exit));
        float poseAge=authored?strikeTiming.Sample(beat,age,dt,hitStop>0,countering||StrikeStep==3,race==2):age;
        if(authored)cursor=ActionTime(poseAge,beat);
        if(sword)cursor=.5f*(cursor<=beat.Contact?cursor/beat.Contact:1+(cursor-beat.Contact)/(beat.Recovery-beat.Contact));
        Key key=mix>0?Sample(clip!,cursor):default;
        if(authored&&mix>0&&age<beat.Recovery){
            key=LeadStrike(clip!,key,poseAge,beat,sword);
            if(sword)key=ShapeCut(key,cursor);
        }
        if(mix>0&&previousMix>0&&enter<1){
            float weight=enter/mix;
            key=new(age,previousPose.Spine.Lerp(key.Spine,weight),previousPose.Hips.Lerp(key.Hips,weight),
                previousPose.Right.Lerp(key.Right,weight),previousPose.Left.Lerp(key.Left,weight),
                previousPose.Bend.Lerp(key.Bend,weight),previousPose.Grip.Lerp(key.Grip,weight));
        }
        if(cancelFade>0){
            cancelFade=Mathf.Max(0,cancelFade-dt);
            mix=previousMix*Ramp(cancelFade,0,CancelBlend);
            key=previousPose;
        }
        currentPose=key;currentMix=mix;
        AdvanceGroundedTouchdown(dt,moving,guarding,mix);
        const float rad=Mathf.Pi/180;
        float t=authored||art?1:Mathf.Min(1,age/duration);
        float ready=Ramp(t,0,.18f), cut=Ramp(t,.13f,.54f), settle=1-Ramp(t,.56f,1);
        int direction=StrikeStep==2?-1:1;
        float raising=ready*(1-cut);
        float finish=cut*settle;
        float lunge=Ramp(t,.12f,.46f)*(1-Ramp(t,.5f,1));
        bool overhead=StrikeStep==3;
        bool shoot=race==2&&Skill==1;
        bool cast=Skill>0;
        motion=Mathf.Lerp(motion,ready*settle,Ease(dt,46));
        float twist=overhead?.32f:shoot?.72f:1;
        arc=Mathf.Lerp(arc,(finish*.98f-raising*.74f)*direction*twist,Ease(dt,40));
        if(race==1)SwordRest(dt,RegaliaFx==null&&!guarding&&!moving&&!Dashing&&!InAir&&motion<.01f&&mix<.01f&&crumple<.01f,mix);
        var stance=Bearing(time,out var gaze);
        float rest=beast?0:(1-wind)*(1-rush)*(1-motion)*(1-mix)*(1-block)*(1-air);
        // A deliberately quiet airborne release is a pose, not ordinary
        // travel: the old (1-air) rest term hid every gather/unfold gesture
        // once sustained flight settled. Only hovering receives a separate
        // contribution, still suppressed by authored action/guard/dash blends.
        float hoverRelease=0;
        if(!beast&&Flying&&!OnWall&&RegaliaFx is { } manifestation&&
            (manifestation.Gather>0||manifestation.Spread>0))
        {
            float still=(1-Ramp(LocalMotion.Length(),.35f,2.1f))*
                (1-Ramp(Mathf.Abs(VerticalSpeed),.45f,2.8f));
            hoverRelease=.82f*air*still*(1-wind)*(1-rush)*(1-motion)*(1-mix)*(1-block);
        }
        float groundGather=(RegaliaFx?.Gather??0)*rest;
        float hoverGather=(RegaliaFx?.Gather??0)*hoverRelease;
        float gather=groundGather+hoverGather, spread=(RegaliaFx?.Spread??0)*(rest+hoverRelease);
        var performance=ReleasePerformance(RegaliaFx,gather,spread)??TwinRiversDraw(moving,guarding,mix);
        var stageSpine=performance?.Spine(gather,spread)??Vector3.Zero;
        float bodyYaw=Mathf.Lerp(arc,key.Spine.Y*rad,mix)+stance.Yaw*rest+stageSpine.Y;
        float run=wind*(1-rush)*(1-air)*(1-mix);
        float sway=-.031f*Mathf.Cos(stride-.34f*Mathf.Pi)*run+(.009f*Mathf.Sin(time*1.3f)+stance.Shift)*rest+.044f*bodyYaw;
        sway+=performance?.Shift(gather,spread)??0;
        float height=HipHeight-.016f*rest-.077f*run-.061f*block-.115f*rush-.066f*lunge-.125f*compression-.04f*air
            -gait.Rise*run*Mathf.Cos(2*stride-2*gait.Planted*Mathf.Pi);
        float drive=(overhead?1.34f:.92f)*lunge;
        float stalk=race==3&&!beast?(1-mix)*(.23f+.77f*wind):0;
        height+=key.Hips.X*.01f*mix-.083f*stalk-.31f*crumple;
        // Move the hovering hip and torso together through the existing IK.
        // Leave the original ground gather and all physical travel intact.
        height-=.112f*hoverGather;
        // Ground release previously lowered only the chest *after* Plant.
        // The optional brace carries that same local compression into IK;
        // leave the original upper body math, weapon and contact keys intact.
        var brace=GroundReleaseBrace(rest,groundGather,mix,moving,guarding);
        float styleWeight=travelBlend*run;
        height+=styleWeight*(activeTravelStyle switch{1=>-.065f,2=>-.022f,4=>.041f,_=>0});
        drive+=key.Hips.Y*.081f*mix;
        if(sword&&mix>0){
            // Shift onto the lead hip before the last third of a strike.
            float side=activeStyle>=3?-1:1;
            float load=Ramp(cursor,.18f,.46f)*(1-Ramp(cursor,.72f,.98f));
            sway+=side*mix*(load*.068f-.026f);
            height-=mix*load*(StrikeStep==3?.061f:.038f);
        }
        float tuck=!countering&&!AirStrike&&race==3&&StrikeStep==3?mix*Ramp(age,.093f,.17f)*(1-Ramp(age,.18f,.265f)):0;
        trailingYaw=Mathf.Lerp(trailingYaw,bodyYaw,posed?Ease(dt,10):1);
        trailingLean=Mathf.Lerp(trailingLean,wind+.9f*rush+.42f*styleWeight, Ease(dt,9));
        float lag=Mathf.Clamp(trailingYaw-bodyYaw,-1,1);
        for(int i=0;i<2;i++){
            Plant(i,gait,height-brace.Drop,sway,motion,drive,mix,key.Hips.Z*.01f,tuck,rest,stance.Split,poseAge,brace);
            int s=2*i-1;
            float flutter=Mathf.Sin(time*5+s);
            tails[i].Rotation=new(-.18f-.46f*trailingLean-.065f*flutter,.42f*lag-.18f*bodyYaw,s*(.13f+.15f*wind)+.13f*lag);
            ribbons[i].Rotation=new(-.31f-.52f*trailingLean+.12f*flutter,-.39f-.23f*bodyYaw+.53f*lag,-.39f+.15f*s+.15f*flutter);
        }
        float recoilPitch=.16f*recoil*(closeHitLocal==Vector3.Zero?1:closeHitLocal.Z);
        float pitch=-gait.Pitch*run-.57f*rush-.18f*drive-.19f*compression+recoilPitch-(beast?.29f:0)
            +air*Mathf.Clamp(VerticalSpeed*.023f,-.17f,.12f);
        pitch=Mathf.Lerp(pitch,key.Spine.X*rad,mix)-.37f*stalk;
        pitch+=flinch.X-crumple*.96f;
        bodyYaw+=flinch.Y;
        float bank=flinch.Z+stance.Lean*rest+Mathf.Lerp(.095f*arc+.23f*turn*wind-.055f*walk,key.Spine.Z*rad,mix);
        if(activeTravelStyle==2)bank+=.37f*turn*styleWeight;
        bank-=.18f*groundEvadeDirection.X*groundEvadeWeight;
        if(aerialStepWeight>0)
        {
            // Sideways air steps lean along real travel, backwards steps
            // lift out of the generic forward dash tuck. No root tilt,
            // pose keys, contact clock or weapon socket overrides.
            bank-=.24f*aerialStepBearing.X*aerialStepWeight*air;
            pitch+=.30f*(.55f+Mathf.Max(0,aerialStepBearing.Z))*aerialStepWeight*air;
        }
        bank-=.16f*recoil*closeHitLocal.X;
        float chestTurn=bodyYaw+(gait.Twist*walk+.12f*block)*(1-mix);
        height-=.112f*groundGather;
        pitch+=.21f*gather-.15f*spread+stageSpine.X;
        bank+=stageSpine.Z;
        chestTurn+=(race==1?.46f:.21f)*(gather-spread);
        if(guardianActing.Active){
            pitch+=guardianActing.Torso.X;chestTurn+=guardianActing.Torso.Y;bank+=guardianActing.Torso.Z;
        }
        if(championActing.Active){
            pitch+=championActing.Torso.X;chestTurn+=championActing.Torso.Y;bank+=championActing.Torso.Z;
        }
        head.Rotation=new(-.71f*pitch+.016f*rest*Mathf.Sin(time*1.7f),-.78f*chestTurn+.058f*rest*Mathf.Sin(time*1.15f)+.13f*turn,-.055f*walk-.49f*bank);
        head.Rotation+=gaze*rest+Vector3.Right*(.62f*flightLean);
        if(guardianActing.Active)head.Rotation+=guardianActing.Head;
        if(championActing.Active)head.Rotation+=championActing.Head;
        if(race==1){
            // Lead the sword back to the hip with the eyes, then look up
            // just before the guard settles. Any new attack takes priority.
            float glance=Ramp(seated,0,.29f)*(1-Ramp(seated,.64f,.91f));
            head.Rotation+=new Vector3(-.20f,.29f,.068f)*(rest*glance);
        }
        Vector3 recoilOffset=(closeHitLocal==Vector3.Zero?Vector3.Back:closeHitLocal)*(.061f*recoil);
        Rig.UpperBodyPivot.Position=new Vector3(sway,height+(beast?.054f:.079f)+.007f*breath,-.124f*drive)+recoilOffset;
        Rig.UpperBodyPivot.Rotation=new(pitch,chestTurn,bank);
        if(!beast&&mix>0)SightLine(mix,pitch,chestTurn,bank);
        if(!beast)ActWithFace(dt);
        var characterActing=ReleaseCharacterActing(moving,guarding,
            authored&&age<beat.Recovery+.12f||art||defense!=Defense.None,mix);
        if(characterActing.Active)
            head.Quaternion=(head.Quaternion*Quaternion.FromEuler(characterActing.Head)).Normalized();
        float reach=motion*(1-rush);
        float shoulderLift=overhead?2.53f-1.62f*cut:1.31f;
        float shoulderRoll=overhead?.25f:direction*(1.18f-2.01f*cut);
        float support=overhead?1.84f-1.22f*cut:-.28f;
        if(cast){shoulderLift=1.18f;shoulderRoll=shoot?.05f:.36f;support=shoot?1.07f:.75f;}
        float swing=walk*gait.Swing;
        var right=new Vector3(-.08f+swing-.74f*rush+.027f*breath,0,.16f+.08f*wind);
        if(race is 1 or 5)right=right.Lerp(new(-.57f+.23f*walk-.36f*rush,-.19f,.45f),wind);
        var left=new Vector3(-.12f-swing-.75f*rush+.017f*breath,0,-.17f-.09f*wind);
        if(!beast&&race==3){
            right=right.Lerp(new(-.57f+swing,0,.76f),stalk);
            left=left.Lerp(new(-.57f-swing,0,-.76f),stalk);
        }
        if(race==2){
            right=right.Lerp(new(-.1f,-.28f,.47f),wind);
            left=left.Lerp(new(.12f-swing,0,-.32f),wind);
        }
        AirArms(ref right,ref left);
        if(glide>0){
            right=right.Lerp(new Vector3(-.32f,-.15f,race==3?.76f:.49f),glide);
            left=left.Lerp(new Vector3(-.16f,.17f,-.42f-.15f*wind),glide);
        }
        TravelArms(walk,ref right,ref left,out var travelBends);
        right=right.Lerp(stance.SwordArm+Vector3.Right*(.02f*breath),rest);
        left=left.Lerp(stance.FreeArm+Vector3.Right*(.025f*breath),rest);
        right=right.Lerp(new(.63f,.48f,.36f),block).Lerp(new(shoulderLift,arc*.22f,shoulderRoll),reach);
        left=left.Lerp(new(.68f,-.53f,-.32f),block).Lerp(new(support,-arc*.37f,-.43f),reach);
        right+=new Vector3(-flinch.X+crumple,0,Mathf.Abs(flinch.X)*1.36f);
        left+=new Vector3(-flinch.X+crumple,0,-Mathf.Abs(flinch.X)*1.36f);
        // Feed the release through the ordinary shoulder blend. Input, impact
        // reactions and authored attacks always take precedence over the flourish.
        if(race==2 && RegaliaFx!=null)
            right=right.Lerp(new(.41f,-.14f,.57f),rest);
        ReleasePerformanceArms(race,performance,gather,spread,ref right,ref left);
        if(guardianActing.Active){right+=guardianActing.Right;left+=guardianActing.Left;}
        if(championActing.Active){right+=championActing.Right;left+=championActing.Left;}
        void Shoulder(Node3D arm,Vector3 basePose,Vector3 keyed){
            var goal=Quaternion.FromEuler(basePose).Slerp(Quaternion.FromEuler(keyed*rad),mix);
            arm.Quaternion=posed&&mix<.995f?arm.Quaternion.Slerp(goal,Ease(dt,39+110*mix)):goal;
        }
        bool twinPose=RegaliaFx?.TwinVisible==true;
        var leftKey=key.Left;
        if(twinPose)
        {
            // Left blade remains free instead of attaching to the right wrap.
            // A modest outward guard and distinct cross-cast sweep preserve
            // the exact existing attack blend and timing.
            left=left.Lerp(new Vector3(-.38f,-.12f,-.48f),.62f*rest*
                (performance!=null?1-Mathf.Clamp(gather+spread,0,1):1));
            float cross=TwinCrossCue && art?Ramp(age,.018f,.16f):0;
            var twinKey=new Vector3(-31f,-12f,Mathf.Lerp(-55f,12f,cross));
            leftKey=leftKey.Lerp(twinKey,TwinCrossCue && art?.78f:.38f);
        }
        FlankClawArms(dt,ref right,ref left,out int clawSide,out float clawWeight,out float clawBend);
        Shoulder(Rig.RightArmPivot,right,key.Right);
        Shoulder(Rig.LeftArmPivot,left,leftKey);
        float crook=.09f+.61f*wind*(1-rush)+.81f*block+.27f*air;
        elbows[1].Rotation=new(Mathf.Lerp(race is 1 or 5?crook-.51f*wind*(1-rush):crook,.74f*raising+.045f,reach),.12f*block,0);
        elbows[0].Rotation=new(Mathf.Lerp(crook,shoot?1.48f:.54f,reach),-.21f*block,0);
        if(travelBlend>0){
            elbows[1].Rotation=elbows[1].Rotation.Lerp(Vector3.Right*travelBends.X,travelBlend);
            elbows[0].Rotation=elbows[0].Rotation.Lerp(Vector3.Right*travelBends.Y,travelBlend);
        }
        elbows[1].Rotation=elbows[1].Rotation.Lerp(Vector3.Right*stance.Elbows.X,rest);
        elbows[0].Rotation=elbows[0].Rotation.Lerp(Vector3.Right*stance.Elbows.Y,rest);
        if(performance is {} stagePose)
        {
            float coil=gather*stagePose.Strength,open=spread*stagePose.Strength;
            elbows[1].Rotation=elbows[1].Rotation.Lerp(Vector3.Right*stagePose.GatherElbow.X,coil)
                .Lerp(Vector3.Right*stagePose.OpenElbow.X,open);
            elbows[0].Rotation=elbows[0].Rotation.Lerp(Vector3.Right*stagePose.GatherElbow.Y,coil)
                .Lerp(Vector3.Right*stagePose.OpenElbow.Y,open);
        }
        // Authored contact keys own the elbow after the presentation gesture.
        elbows[1].Rotation=elbows[1].Rotation.Lerp(Vector3.Right*key.Bend.X*rad,mix);
        elbows[0].Rotation=elbows[0].Rotation.Lerp(Vector3.Right*key.Bend.Y*rad,mix);
        if(championActing.Active){
            elbows[1].Rotation+=Vector3.Right*championActing.Elbows.X;
            elbows[0].Rotation+=Vector3.Right*championActing.Elbows.Y;
        }
        if(clawSide>=0 && clawWeight>0)
            elbows[clawSide].Rotation=elbows[clawSide].Rotation.Lerp(Vector3.Right*clawBend,clawWeight);
        var tilt=new Vector3(-.12f*wind-.08f*breath,0,.1f*wind);
        if(race==1){
            var relaxed=female?new Vector3(-.64f,-.32f,-.18f):new Vector3(-.36f,-.19f,.04f);
            if(SwordStyle==1)relaxed+=new Vector3(-.45f,.18f,-.25f);
            if(SwordStyle==2)relaxed+=new Vector3(-.36f,.07f,.11f);
            if(SwordStyle==4)relaxed+=new Vector3(-.72f,.19f,-.28f);
            tilt=tilt.Lerp(relaxed-Vector3.Right*(.025f*breath),rest);
            tilt=tilt.Lerp(new(-.23f-.12f*walk,.13f,.09f),wind);
            tilt=tilt.Lerp(new(-1.6f,.12f,.12f),block);
            tilt=tilt.Lerp(new(-1.94f+.69f*raising,.29f*direction,.38f*direction),reach);
        }else if(race==5){
            tilt=tilt.Lerp(new(-.68f,-.24f,-.19f),rest);
            tilt=tilt.Lerp(new(-.28f-.11f*walk,.1f,.14f),wind);
            tilt=tilt.Lerp(new(-1.57f,.46f,.17f),block);
        }else if(race==2){
            tilt.X-=right.X+.38f;
            tilt.Y-=.12f*rest;
            tilt.Z-=.22f*rest;
            // Carry the upper limb outside the face while sprinting.
            tilt+=new Vector3(-.34f,-.17f,-.45f)*run;
        }
        var target=Quaternion.FromEuler(tilt);
        if(race==2 && RegaliaFx!=null && rest>0)
        {
            // Roll the stave out into profile. The normal bow draw can take
            // over at any time, even during the initial arm extension.
            var hand=Root.GlobalBasis.Inverse()*elbows[1].GlobalBasis;
            var display=hand.Inverse()*Basis.FromEuler(new(-.11f,-1.16f,-.18f));
            var grip=display.Orthonormalized().GetRotationQuaternion();
            target=target.Slerp(grip*Rig.WeaponSocket.Quaternion.Inverse(),rest);
        }
        if(race==5&&rest>0){
            // Keep the blade clear of the long coat even when viewed head-on.
            var palm=Root.GlobalBasis.Inverse()*elbows[1].GlobalBasis;
            var bladeAxis=(palm.Inverse()*new Vector3(.63f,.52f+.045f*breath,-.59f)).Normalized();
            var grip=target*Rig.WeaponSocket.Quaternion;
            var lifted=new Quaternion((grip*Vector3.Up).Normalized(),bladeAxis)*target;
            target=target.Slerp(lifted,rest);
        }
        if(mix>0&&race is 1 or 2 or 5){
            // Counter-rotate the socket so the blade tracks its authored arc and the bow sights forward.
            var aim=key.Grip*rad;
            if(race is 1 or 5)aim.X-=Mathf.Pi/2;
            var parent=Root.GlobalBasis.Inverse()*elbows[1].GlobalBasis;
            // Anisotropic scale on the torso would skew the edge of an
            // otherwise straight cut. Lock Y to the blade before finding roll.
            var local=parent.Inverse()*Basis.FromEuler(aim);
            var axis=local.Y.Normalized();
            var across=axis.Cross(local.Z).Normalized();
            var grip=new Basis(across,axis,across.Cross(axis)).GetRotationQuaternion();
            target=target.Slerp(grip*Rig.WeaponSocket.Quaternion.Inverse(),mix);
        }
        if(race==5&&WolfPairedCast&&mix>0)
        {
            var local=(elbows[1].GlobalBasis.Inverse()*StarrkAimDirection).Normalized();
            var sideAxis=local.Cross(Vector3.Back).Normalized();
            if(sideAxis.LengthSquared()<.01f)sideAxis=local.Cross(Vector3.Up).Normalized();
            if(sideAxis.LengthSquared()>.01f)
            {
                var grip=new Basis(sideAxis,local,sideAxis.Cross(local)).GetRotationQuaternion();
                target=target.Slerp(grip*Rig.WeaponSocket.Quaternion.Inverse(),mix);
            }
        }
        if(race==1&&ShinsoBladeArt.AcceptedAxisEnabled&&art&&mix>0)
            target=AimAcceptedShinsoWrist(target);
        wrist.Quaternion=posed&&mix<.995f?wrist.Quaternion.Slerp(target,Ease(dt,42+120*mix)):target;
        posed=true;
        bool both=sword&&(activeStyle is 0 or 3 or 4)
            ||race==1&&((art&&Skill==4)||(authored&&AirStrike&&StrikeStep==3));
        gripBlend=twinPose?0:both?mix:race==1?Mathf.Max(block,defense==Defense.Deflect?mix:0):0;
        if(gripBlend>.001f)JoinGrip(gripBlend);
        if(race is 1 or 5)CarrySword(lag);
        RegaliaFx?.UpdateShinsoPose();
        if(race==3&&!beast)Rake(mix);
        bool active=authored&&age>beat.Contact-.085f&&age<beat.Contact+.08f;
        bool panteraTrace=RegaliaFx?.PanteraClawsOwned==true;
        bool traceDrawing=authored?active:art?age<.152f&&(race==1&&Skill!=3||race==3&&Skill is 2 or 4||race==5&&Skill==2):
            t>.065f&&t<.65f&&!cast;
        if(race==2)BowShot(age,beat,authored||art&&Skill is 1 or 2?mix:0,art);
        else if(!panteraTrace)Trace(dt,traceDrawing);
        ClothMotion(dt,wind,Mathf.Max(rush,tuck),compression);
        UpdateExpression(time,dt,Mathf.Max(motion,mix),block>.5f,characterActing);
        FollowFringe(dt);
        DriveSkeleton(dt);
        if(panteraTrace)Trace(dt,traceDrawing); // exact same contact window, freshly solved fingertips
        RegaliaFx?.RefreshRimeJoints(); // after actual IK/pose, never one frame behind
        RegaliaFx?.RefreshSantaTeresa();
        RegaliaFx?.RefreshStarrk();
        RegaliaFx?.RefreshGinjo();
        RegaliaFx?.RefreshFornicaras();
        RegaliaFx?.RefreshBrujeria();
        RegaliaFx?.RefreshGamuzaJoints();
        RegaliaFx?.UpdateSogyoCord();
        RegaliaFx?.UpdateKyokaVeil();
    }

    void JoinGrip(float weight){
        var socket=Rig.WeaponSocket;
        var upper=Rig.UpperBodyPivot;
        var wrap=new Vector3(0,-.209f,0);
        var target=socket.ToGlobal(wrap);
        var relative=upper.ToLocal(target)-Rig.LeftArmPivot.Position;
        // When a high cut takes the lower wrap past full extension, bring
        // both arms in together, preserving the authored direction of the edge.
        float reach=(Rig.LeftArmPivot.Scale*(elbows[0].Position+new Vector3(0,-.239f,-.105f))).Length()*.94f;
        if(relative.Length()>reach){
            var correction=relative.Normalized()*reach-relative;
            var direction=socket.GlobalBasis;
            AimPalm(1,wrist.GlobalPosition+upper.GlobalBasis*correction,weight);
            var local=elbows[1].GlobalBasis.Inverse()*direction;
            var y=local.Y.Normalized();
            var x=y.Cross(local.Z).Normalized();
            wrist.Quaternion=new Basis(x,y,x.Cross(y)).GetRotationQuaternion()*socket.Quaternion.Inverse();
            target=socket.ToGlobal(wrap);
        }
        AimPalm(0,target,weight);
    }

    // The nonuniform sleeve scale changes the reach as the elbow folds.
    // Solve for the bend first, then swing the arm to the target in chest space.
    void AimPalm(int side,Vector3 target,float weight){
        var arm=side==0?Rig.LeftArmPivot:Rig.RightArmPivot;
        var elbow=elbows[side];
        var desired=Rig.UpperBodyPivot.ToLocal(target)-arm.Position;
        if(desired.LengthSquared()<.00001f)return;
        var scale=arm.Scale;
        var joint=elbow.Position;
        var palm=new Vector3(0,-.239f,-.105f);
        Vector3 Offset(float angle)=>scale*(joint+palm.Rotated(Vector3.Right,angle));
        float lo=0,hi=2.48f;
        for(int i=0;i<10;i++){
            float mid=(lo+hi)*.5f;
            if(Offset(mid).LengthSquared()>desired.LengthSquared())lo=mid;
            else hi=mid;
        }
        var from=arm.Quaternion;
        var align=new Quaternion((from*Offset(hi)).Normalized(),desired.Normalized());
        arm.Quaternion=from.Slerp((align*from).Normalized(),weight);
        elbow.Quaternion=elbow.Quaternion.Slerp(new Quaternion(Vector3.Right,hi),weight);
    }

    readonly MeshInstance3D[] strings=new MeshInstance3D[2];
    MeshInstance3D? arrow;
    public Vector3? ShotTarget;
    void BowShot(float age,AttackBeat beat,float mix,bool art){
        if(strings[0]==null)return;
        float release=age-(art?Skill==1?.062f:.093f:beat.Contact);
        if(Mathf.Abs(release)<AttackBeat.KeyTolerance)release=0;
        var socket=Rig.WeaponSocket;
        var gripPoint=Root.ToLocal(socket.GlobalPosition);
        pressure?.SetGrip(gripPoint);
        RegaliaFx?.SetGrip(gripPoint);
        float size=RegaliaFx?.BowScale??1;
        var rest=socket.ToGlobal(new(0,0,.118f*size));
        float pull=mix*(1-Ramp(release,0,.026f));
        if(pull>.001f){
            // Seat the drawing fingers just beneath the cheek, allowing
            // the bow to cant while the draw stays on the aiming line.
            var cheek=head.ToGlobal(new(-.162f,-.19f,-.19f));
            var draw=Ramp(age,0,(art?.046f:beat.Contact*.78f));
            var grip=rest.Lerp(cheek,.33f+.67f*draw);
            AimPalm(0,grip,pull*.91f);
        }
        var nock=rest.Lerp(elbows[0].ToGlobal(new(0,-.239f,-.105f)),pull);
        if(release>0&&mix>0){
            float bounce=Mathf.Sin(release*176)*Mathf.Exp(-release*24);
            nock+=socket.GlobalBasis.Z.Normalized()*(.059f*bounce*mix);
        }
        for(int i=0;i<2;i++){
            var tip=socket.ToGlobal(new Vector3(0,(i*2-1)*.816f,.118f)*size);
            Segment(strings[i],tip,nock,size>.08f?.005f*size:0);
        }
        // Skills have their own projectile effects. Animate the draw alone.
        if(art||mix<=0||release>.115f){
            arrow?.Hide();return;
        }
        if(arrow==null){
            arrow=new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=1,BottomRadius=.15f,Height=1,RadialSegments=8},
                MaterialOverride=Dye(spiritColor.Lightened(.42f),true),TopLevel=true};
            Root.AddChild(arrow);
        }
        arrow.Show();
        var at=socket.GlobalPosition;
        var aim=ShotTarget??(at-Root.GlobalBasis.Z*9);
        var direction=(aim-at).Normalized();
        float arrowWidth=StrikeStep==3?.024f:.015f;
        if(release<=0)Segment(arrow,nock,at+direction*.49f,arrowWidth*pull);
        else Segment(arrow,at.Lerp(aim,Ramp(release,.005f,.115f)),aim,arrowWidth*1.5f*(1-Ramp(release,0,.12f)));
    }

    static void Segment(MeshInstance3D node,Vector3 a,Vector3 b,float width){
        var axis=b-a;
        if(axis.LengthSquared()<.000001f||width<.00001f){node.Hide();return;}
        node.Show();
        var basis=new Basis(new Quaternion(Vector3.Up,axis.Normalized()));
        node.GlobalTransform=new Transform3D(basis*Basis.FromScale(new(width,axis.Length(),width)),(a+b)*.5f);
    }

    void EnsureStrikeRibbon(){
        if(strikeRibbon!=null)return;
        ribbonMesh=new ImmediateMesh();
        trailPaint=new(){VertexColorUseAsAlbedo=true,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        strikeRibbon=new MeshInstance3D{Mesh=ribbonMesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,TopLevel=true};
        Root.AddChild(strikeRibbon);
    }

    void Trace(float dt,bool drawing){
        if(beast||!Root.IsInsideTree()||!Root.IsVisibleInTree()){
            if(orchidTraceOwner!=null)ClearTrails();
            return;
        }
        trailTime+=dt;
        ReleaseRegalia? orchid=ReleaseRegalia.OrchidBasicPetalTraceEnabled&&
            Skill==0&&StrikeStep>0&&RegaliaFx?.OrchidOwnsBasicTrace==true?RegaliaFx:null;
        if(!ReferenceEquals(orchid,orchidTraceOwner)){
            ClearTrails();orchidTraceOwner=orchid;
        }
        if(orchid!=null){TraceOrchidBasics(dt,drawing,orchid);return;}
        Vector3 pairRH=default,pairRT=default,pairLH=default,pairLT=default;
        bool leftLive=false;
        var pairOwner=RegaliaFx;
        bool paired=pairOwner!=null&&pairOwner.TryPairedBladeTrail(out pairRH,out pairRT,
            out pairLH,out pairLT,out leftLive);
        bool pantera=pairOwner?.PanteraClawsOwned==true;
        Vector3 clawRoot=default,clawTip=default;
        bool clawLive=pantera&&pairOwner!.TryPanteraTrace(out clawRoot,out clawTip);
        bool starrk=pairOwner?.StarrkHeld==true;
        Vector3 starrkRoot=default,starrkTip=default;
        bool starrkLive=starrk&&pairOwner!.TryStarrkTrace(out starrkRoot,out starrkTip);
        var activeOwner=paired||pantera||starrk?pairOwner:null;
        var activePart=pantera?pairOwner!.PanteraTracePart:starrk?pairOwner!.StarrkTracePart:activeOwner?.PairedTrailPart;
        if(!ReferenceEquals(activeOwner,twinTraceOwner)||!ReferenceEquals(activePart,twinTracePart)){
            edges.Clear();twinEdges.Clear();
            twinTraceOwner=activeOwner;twinTracePart=activePart;
        }
        if(!leftLive)twinEdges.Clear();
        if(!paired&&pairOwner?.PairedBladeTraceVisible==true||pantera&&!clawLive||starrk&&!starrkLive)drawing=false;
        while(twinEdges.Count>0&&trailTime-twinEdges[0].Stamp>.098f)twinEdges.RemoveAt(0);
        while(edges.Count>0&&trailTime-edges[0].Stamp>.098f)edges.RemoveAt(0);
        if(claws!=null)foreach(var paw in claws)foreach(var line in paw.Trails)
            while(line.Count>0&&trailTime-line[0].Stamp>.098f)line.RemoveAt(0);
        if(drawing&&dt>0){
            EnsureStrikeRibbon();
            if(claws!=null){
                for(int side=0;side<2;side++){
                    if(side!=LeadingHand&&!BothClaws)continue;
                    var paw=claws[side];
                    for(int k=0;k<3;k++){
                        var tip=paw.Tip[k].GlobalTransform;
                        paw.Trails[k].Add(new(tip*new Vector3(0,-.082f,-.04f),
                            tip*new Vector3(0,-.159f,-.11f),trailTime));
                    }
                }
            }else if(race is 0 or 4){
                var hand=elbows[LeadingHand].GlobalTransform;
                edges.Add(new(hand*new Vector3(0,-.18f,-.115f),hand*new Vector3(0,-.326f,-.109f),trailTime));
            }else if(pantera){
                edges.Add(new(clawRoot,clawTip,trailTime));
            }else if(starrk){
                edges.Add(new(starrkRoot,starrkTip,trailTime));
            }else if(paired){
                edges.Add(new(pairRH,pairRT,trailTime));
                if(leftLive)twinEdges.Add(new(pairLH,pairLT,trailTime));
            }else{
                var hand=Rig.WeaponSocket.GlobalTransform;
                var tip=RegaliaFx is {} fx && fx.TryShinsoTraceTip(out var shinsoTip)
                    ? shinsoTip : hand*new Vector3(0,1.43f*bladeLength,.106f);
                edges.Add(new(hand.Origin,tip,trailTime));
            }
        }
        if(ribbonMesh==null)return;
        if(ribbonMesh.GetSurfaceCount()>0)ribbonMesh.ClearSurfaces();
        Paint(edges);
        if(twinEdges.Count>1)PaintEdge(twinEdges,companion:true);
        if(claws!=null)foreach(var paw in claws)foreach(var line in paw.Trails)Paint(line);
    }

    void Paint(List<Edge> samples){
        if(samples.Count<2)return;
        if(race is 1 or 5){
            PaintEdge(samples);
            return;
        }
        // A tapered brush follows each fingertip or fist. Dropping the tail
        // at a held pose avoids drawing a solid sheet over the weapon hand.
        void Stripe(float inner,float outer,float opacity,bool rim){
            ribbonMesh!.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip,trailPaint);
            for(int i=0;i<samples.Count-1;i++){
                var a=samples[i];var b=samples[i+1];
                var p=samples[Mathf.Max(0,i-1)];var n=samples[Mathf.Min(i+2,samples.Count-1)];
                for(int j=i==0?0:1;j<=3;j++){
                    float t=j/3f;
                    var root=a.Hilt.CubicInterpolate(b.Hilt,p.Hilt,n.Hilt,t);
                    var end=a.Tip.CubicInterpolate(b.Tip,p.Tip,n.Tip,t);
                    float life=1-(trailTime-Mathf.Lerp(a.Stamp,b.Stamp,t))/.098f;
                    float phase=(i+t)/(samples.Count-1);
                    float strength=life*Ramp(phase,0,.33f);
                    float width=(outer-inner)*Ramp(phase,0,.72f);
                    ribbonMesh.SurfaceSetColor(new Color(spiritColor,rim?strength*.83f:0));
                    ribbonMesh.SurfaceAddVertex(root.Lerp(end,outer-width));
                    ribbonMesh.SurfaceSetColor(new Color(spiritColor.Lightened(rim?.91f:.29f),opacity*strength));
                    ribbonMesh.SurfaceAddVertex(root.Lerp(end,outer));
                }
            }
            ribbonMesh.SurfaceEnd();
        }
        if(race==3){
            Stripe(.21f,1,.89f,false);
            Stripe(.884f,1.018f,1,true);
        }else{
            Stripe(.07f,1,.66f,false);Stripe(.927f,1,.97f,true);
            Stripe(.20f,.242f,.63f,true);
        }
    }
}

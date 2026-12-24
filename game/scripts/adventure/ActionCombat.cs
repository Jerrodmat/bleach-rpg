using Godot;
using System;
using BleachRpg.GodotGame.Audio;

namespace Adventure;
public partial class Expedition
{
    CombatFlow flow=new();
    Foe? focus;
    MeshInstance3D? reticle;
    float kick, perfectUntil;
    string precision="";
    sealed record PendingHit(Foe Target,int Power,float Reach,float At,int Step,bool Counter);
    PendingHit? pending;
    float duelStepUntil;
    Foe? lastHit,counterTarget;
    bool jumpQueued;
    float cameraLift;
    bool InFlight=>!body.IsOnFloor()||body.Velocity.Y>0;

    // Match the actual visible claw owner, not a guessed school name or
    // a stale saved preference. The previous one-shot boundaries remain.
    bool PanteraBasicClaw=>Form==5&&Released&&player.RegaliaFx?.PanteraClawsActive==true;

    void CancelBasic(){
        pending=null;
        jumpQueued=false;
        flow.Cancel();
        player.CancelStrike();
        recovery=0;
    }

    void Jump(){
        if(dodge>0||Participating)return;
        if(InFlight && !(recovery>0 && flow.Attacking && (pending?.Target.Heavyweight==true || lastHit?.Heavyweight==true))){CatchAir();return;}
        if(!duel&&recovery>0&&flow.Attacking){
            // An early jump waits for the sword, arrow or fist to connect.
            if(!flow.CanLink(time)){jumpQueued=true;return;}
            if(lastHit!=null){
                if(lastHit.Heavyweight && LaunchBoss(lastHit))return;
                if(InFlight)return;
                Lift(lastHit,9.05f);
                if(inDojo)DojoTrialLaunch(lastHit);
                OfferPursuit(lastHit);
            }
            bool bufferedAttack=flow.Take(time)==0;
            CancelBasic();
            if(bufferedAttack)flow.Queue(0,time);
        }
        body.Velocity=new(body.Velocity.X,7,body.Velocity.Z);
    }

    void GuardCancel(){
        flow.DropTechnique();
        if(Participating && (exchange!.PlayerAttacks || time-exchange.Start>=LaunchProgress.Smash))return;
        if(dodge>0||energy<=0)return;
        if(!duel&&flow.Attacking)CancelBasic();
        if(!flow.RaiseGuard(time,Kendo.Window(Form,swordStyle)))return;
        if(!duel||recovery<=0)player.Parry();
        if(DuelActive)RpcId(rivalId,nameof(DuelGuard));
    }

    float FlightSpeed(float dt){
        float speed=body.Velocity.Y-21*dt;
        if(!flow.Aerial||!flow.Attacking||recovery<=0||dodge>0)return speed;
        if(flow.Step<3)return Mathf.Max(speed,-1.05f);
        // Finish the swing at the boss's altitude before the finisher drops us.
        if(pending?.Target is { Heavyweight:true, A.Flying:true } && time<=pending.At)return 0;
        if(Form==2)return Mathf.Max(speed,-4.8f);
        float age=time-flow.Started;
        if(age<.058f)return Mathf.Max(speed,-1);
        float remaining=Mathf.Max(dt,flow.Beat.Contact-age+dt);
        return Mathf.Min(speed,-Mathf.Min(19,Mathf.Max(.02f,body.Position.Y)/remaining));
    }

    void FollowUp(){
        if(Participating)return;
        if((guard&&flow.CounterUntil<=time)||dodge>0)return;
        bool link=!duel&&recovery>0&&flow.CanLink(time);
        if(jumpQueued&&(link||recovery<=0)){
            jumpQueued=false;
            Jump();
        }
        // Learned techniques have always required full recovery. Use the
        // ordinary buffer, but never consume an optional technique in the
        // confirmed-basic -> core-art early-link window.
        if(recovery>0&&(!link||flow.BufferedSlot<=0||flow.BufferedSlot>4))return;
        int queued=flow.TakeOnPhysicsTick(time);
        if(queued>4){
            if(Array.IndexOf(hud.SkillIds,queued)>=0)CastTechnique(queued);
        }
        else if(queued>=0)Attack(queued);
        else if(recovery<=0&&Input.IsMouseButtonPressed(MouseButton.Left))Attack(0);
    }

    // Apply only the displacement in this tick. The controller handles walls and ground.
    Vector3 Approach(Vector3 input,float dt){
        if(pending==null&&(!DuelActive||duelStepUntil<=time-dt))return input;
        var beat=flow.Beat;
        float age=time-(pending?.At??duelStepUntil)+beat.Contact;
        var target=pending?.Target.A.Pos??rivalPos;
        var delta=Flat(target-body.Position);
        if(!duel&&flow.Aerial&&flow.Step==1&&pending is { } opener&&opener.Reach>beat.Range)
            beat=beat with { Advance=beat.Advance+opener.Reach-beat.Range };
        if(Form==2)player.ShotTarget=target+Vector3.Up*(pending?.Target.Boss==true?2:1.2f);
        if(duel&&delta.LengthSquared()>.02f)
            player.Root.Rotation=Vector3.Up*Mathf.LerpAngle(player.Root.Rotation.Y,Facing(delta),.6f);
        if(!body.IsOnFloor()&&!flow.Aerial||beat.Advance==0||delta.Length()<.01f)return input;
        float travel=beat.Travel(age)-beat.Travel(age-dt);
        float distance=delta.Length();
        travel=Mathf.Clamp(travel,-Mathf.Max(0,beat.Range-distance-.1f),Mathf.Max(0,distance-1.35f));
        return input*.35f+delta.Normalized()*travel/dt;
    }

    void Contact(){
        if(pending is not {} hit)return;
        var delta=hit.Target.A.Pos-body.Position;
        if(delta.LengthSquared()>.02f)
            player.Root.Rotation=Vector3.Up*Mathf.LerpAngle(player.Root.Rotation.Y,Facing(delta),.58f);
        if(time+AttackBeat.KeyTolerance<hit.At)return;
        pending=null;
        if(hit.Target.Hp<=0||delta.Length()>hit.Reach||!ClearTownPath(body.Position,hit.Target.A.Pos))return;
        if(Form==0&&!hit.Counter)Slash(Flat(delta).Normalized(),hit.Step,hit.Counter);
        // Solo ordinary hits own their accepted contact inside ApplyDamage.
        // Keep remote/party prediction on its original audio route.
        bool localContact=!Online&&!duel;
        if(!localContact)audio.PlayBasicContact(Form,hit.Step,PanteraBasicClaw);
        // A live shield can close between the input and actual contact.
        // The ordinary damage resolver rejects exactly these protected
        // primaries; do not grant a confirmed link or replace the last
        // genuine target for that local miss. Keep resolving the sweep so
        // any legitimately accepted collateral retains its original hit.
        bool shieldReject=localContact&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
            (hit.Target.Boss&&hit.Target.SignatureLocked||hit.Target.IsRaid&&!RaidVulnerable(body.Position));
        if(!shieldReject){lastHit=hit.Target;flow.Confirm();}
        ApplyDamage(0,hit.Target,hit.Power,hit.Reach,localBasicContact:localContact?hit:null);
    }

    void ResetFlow(){
        ResetIndigoWitness();
        ResetPrecisionBountyWitness();
        ResetFormationCitation();
        ResetSkylineFlight();
        EndExchange(true);
        ResetAbilities();
        ResetTrainingCombat();
        ResetIdentity();
        footwork=new();
        ResetMovement();
        pursuitTarget=null;groundPrecisionPursuit=false;pursuitOffset=Vector3.Zero;
        player?.CancelStrike();duelStepUntil=cameraLift=0;
        lastHit=counterTarget=null;jumpQueued=false;
        ClearCamera();
        flow=new();focus=allyFocus=null;pending=null;kick=perfectUntil=0;
        if(IsInstanceValid(reticle))reticle!.Hide();
        hud.CombatHint="";
    }
    Foe? allyFocus;
    void ToggleFocus(bool ally=false){
        if(duel)return;
        allyFocus=null;
        if(focus!=null){focus=null;reticle?.Hide();if(!ally)return;}
        var aimed=Closest(32,true,ally);
        var nearby=Closest(16,false,ally);
        // Preserve deliberate ranged targeting except when a point-blank
        // attacker would otherwise be passed over for a distant patrol.
        focus=nearby!=null && EnemyProgress.PreferClose(
            nearby.A.Pos.DistanceTo(body.Position),aimed?.A.Pos.DistanceTo(body.Position)??float.PositiveInfinity)
            ? nearby : aimed??nearby;
        if(focus==null){Notify(ally?"No allied patrol in reach":"No enemy in reach");return;}
        if(ally){
            allyFocus=focus;
            Notify("Ally selected   ·   "+PatrolRallyHint()+"   ·   Hitting provokes");
        }
        if(!IsInstanceValid(reticle)){
            reticle=new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=1.75f,OuterRadius=1.86f},MaterialOverride=Glow(new Color("ffe9a2"))};
            worldActors.AddChild(reticle);
        }
        reticle!.Show();
    }
    // Check chest height so roofs and walls screen targets but curbs do not.
    bool ClearTownPath(Vector3 from,Vector3 to)
    {
        if(duel||from.DistanceSquaredTo(to)<.01f)return true;
        using var ray=PhysicsRayQueryParameters3D.Create(from+Vector3.Up,to+Vector3.Up,1,[body.GetRid()]);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count==0;
    }
    void Track(float dt){
        if(focus==null)return;
        var d=focus.A.Pos-body.Position;
        if(focus.Hp<=0||!CanFightHere(focus,body.Position)||Friendly(focus)&&focus!=allyFocus||d.Length()>36||!ClearTownPath(body.Position,focus.A.Pos)){
            focus=null;reticle?.Hide();return;
        }
        reticle!.Position=focus.A.Pos+Vector3.Up*.065f;
        reticle.Scale=Vector3.One*(focus.Heavyweight?1.65f:1);
        if(Flat(d).Length()>.55f)yaw=Mathf.LerpAngle(yaw,Facing(d),1-Mathf.Exp(-dt*12));
    }
    void Dodge(){
        if(Participating){
            if(exchange!.PlayerAttacks || !LaunchProgress.CanEscape(time-exchange.Start) || energy<StepCost)return;
            EndExchange(true);
        }
        if(!SpendStep())return;
        BeginQuincyCrossfire();
        if(duel){player.CancelStrike();flow.Cancel();duelStepUntil=0;if(duelHits[0]?.Slot==0)duelHits[0]=null;return;}
        CancelBasic();
        foreach(var foe in foes){
            if(foe.Hp<=0||foe.Windup<=0||foe.Windup>dodge||Friendly(foe)||!InsideAttack(foe))continue;
            Perfect("Perfect dodge",foe);
            return;
        }
        if(WardenFinalLatticeDodge())return;
        RiftCeroDodge();
    }
    void Perfect(string label,Foe? source){
        CancelBasic();
        // A new precision reward replaces any prior ground lane pursuit.
        if(groundPrecisionPursuit){pursuitTarget=null;groundPrecisionPursuit=false;}
        counterTarget=source;
        if(dodge<=0)player.Parry(true);
        DefendCue(source?.A.Pos,dodge>0);
        precision=label;perfectUntil=time+1.15f;flow.RewardTiming(time);
        PrecisionBountyDefense(source,label);
        FormationDefense(source,label);
        energy=Mathf.Min(100,energy+22);recovery=0;
        // A precision evade already owns its origin's movement cue. Reward
        // that non-contact timing with a short pitched spirit chime, not
        // the real anvil/metal contact used for a successful parry.
        if(dodge>0)audio.Play(AnimeSfxKind.KidoChime,1.47f,-3f);
        else audio.Play(AnimeSfxKind.PerfectParry);
        Pulse(body.Position,2.2f,SpiritTone);spirit.Burst();
        if(!duel&&source!=null){
            if(source.Heavyweight && source.A.Flying && !source.SignatureLocked && j.Movement.Footwork>0){
                // Leave time to finish the chase before the counter expires.
                pursuitTarget=source;
                pursuitUntil=perfectUntil-Footwork.Duration;
                dash=Mathf.Min(dash,Footwork.Duration);
            }
            else if(GroundPrecisionOffer(label,source))
            {
                // Exactly the established aerial chase's existing lease,
                // normal trained reach and paid follow-up step.
                groundPrecisionPursuit=true;
                pursuitTarget=source;
                pursuitUntil=perfectUntil-Footwork.Duration;
                dash=Mathf.Min(dash,Footwork.Duration);
            }
            if(source!=practice && CurrentPlay is {Trick:Adventure.Trick.Parry} play && cooldown[3]>0)
            {
                cooldown[3]=Mathf.Max(0,cooldown[3]-3);
                PlayReward(play);
            }
            if(source!=practice)TrainingDefense(source);
            bool reset=dodge>0&&j.Stats.RefreshDash;
            if(reset)dash=0;
            Learn(dodge>0?Discipline.Hoho:Discipline.Hakuda,source==practice,technique:reset?"Hoho   ·   Dash ready":"");
            HearNameTrailDefense(source,label);
            IndigoDefense(source,label);
            WatchLanternDefense(source,label);
            if(inDojo)DojoTrialDefense(source,label);
        }
    }
    void InputStrike(int slot){
        if(Participating)return;
        // A newer explicit core/basic command wins over a buffered technique.
        flow.DropTechnique();
        bool skillLink=!duel&&slot>0&&flow.Attacking;
        if(skillLink&&flow.CanLink(time)&&dodge<=0){Attack(slot);return;}
        if(recovery>0||dodge>0){
            if(Mathf.Max(recovery,dodge)<=.16f||skillLink&&flow.CanBufferLink(time))flow.Queue(slot,time);
            return;
        }
        Attack(slot);
    }

    // Telegraph and damage use the same radii. The boss alternates a blast and a safe-center ring.
    float Radius(Foe f)=>f==practice?4.2f:f.Boss?(f.Ring?9:5):EnemyRadius(f);
    bool InsideAttack(Foe f)=>f.MawMove!=MawPattern.None?MawThreat(f,body.Position):
        (f.ContractKind>=0?ContractThreat(f,body.Position):
        f.Boss && f.Windup>0 && !Online ? GuardianThreat(f,body.Position) :
        InsideBlast(body.Position,f.HunterLunge?f.HunterLanding:f.A.Pos,Radius(f),f.Ring))&&
        ClearTownPath(body.Position,f.HunterLunge?f.HunterLanding:SaltJackalWarningOrigin(f));
    static bool InsideBlast(Vector3 point,Vector3 center,float radius,bool ring)=>
        AerialProgress.InBlast(Flat(point-center).Length(),point.Y-center.Y,radius,ring);
    void Warn(Foe f,bool announceOrdinary=false){
        bool fresh=announceOrdinary&&f.Warning==null&&f.Windup<=0;
        f.Ring=f.Boss&&!f.Ring;
        f.Duration=EnemyDuration(f);
        f.Windup=f.Duration;
        if(HuecoFlankingClaw(f))f.A.TelegraphFlankClaw(FlankClawSide(f),0);
        float radius=Radius(f);
        var mat=new ShaderMaterial{Shader=warningShader};
        mat.SetShaderParameter("inner",f.Ring?2.35f/radius:0f);
        f.Warning=new MeshInstance3D{Mesh=new PlaneMesh{Size=Vector2.One*radius*2},MaterialOverride=mat,
            Position=f.A.Pos+Vector3.Up*.055f,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        worldActors.AddChild(f.Warning);
        if(fresh)AnnounceOrdinaryThreat(f);
    }
    readonly Shader warningShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never;
        uniform float inner;
        uniform float progress;
        uniform bool echo_mark=false;
        void fragment(){
            float r=length(UV*2.-1.);
            if(r>1.||r<inner)discard;
            float edge=step(.975,r)+step(r,inner+.018)*step(.01,inner);
            float front=1.-smoothstep(.006,.025,abs(r-mix(inner,1.,progress)));
            ALBEDO=mix(vec3(1.,.112,.018),vec3(1.,.73,.22),max(edge,front));
            if(echo_mark) ALBEDO=mix(vec3(.45,.06,.87),vec3(1.,.68,1.),max(edge,front));
            ALPHA=min(.96,.19+.26*progress+.63*max(edge,front));
        }
        """};
    static void ClearWarning(Foe f,bool preserveChampionPose=false){
        if(!preserveChampionPose)f.A.ClearContractChampionActing();
        ClearEnemyCast(f);
        CancelHunterLunge(f);
        CancelMawPattern(f);
        CancelSaltJackalCharge(f);
        CancelCantorRetreat(f);
        ClearRivalGroundAdvance(f);
        f.LancerActualThreat=false;
        f.A.CancelFlankClaw();
        f.Windup=0;f.Warning?.QueueFree();f.Warning=null;
    }
    void Slash(Vector3 facing,int step,bool counter){
        var mesh=new ImmediateMesh();
        var material=Glow(counter?new Color("ffe39e"):SpiritTone);
        material.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip,material);
        for(int i=0;i<=28;i++){
            float t=i/28f;
            var direction=facing.Rotated(Vector3.Up,(t-.5f)*(step==3?4.6f:2.8f));
            var lift=Vector3.Up*((step==2?-1:1)*(t-.5f)*.85f);
            mesh.SurfaceAddVertex(direction*1.75f+lift);
            mesh.SurfaceAddVertex(direction*(1.75f+.18f*Mathf.Sin(t*Mathf.Pi))+lift);
        }
        mesh.SurfaceEnd();
        var arc=new MeshInstance3D{Mesh=mesh,Position=body.Position+Vector3.Up,Scale=Vector3.One*.48f};
        worldActors.AddChild(arc);var tween=arc.CreateTween();
        tween.TweenProperty(arc,"scale",Vector3.One*(counter?1.9f:1.28f),.13f);
        tween.TweenCallback(Callable.From(arc.QueueFree));
    }
    void DamageNumber(Foe f,int amount,bool heavy){
        var text=Actor.Label(worldActors,amount.ToString(),0,heavy?new Color("ffdb83"):Colors.White);
        text.Position=f.A.Pos+new Vector3(.49f,f.Heavyweight?4:1.7f,.12f);
        text.FontSize=heavy?76:58;
        var tween=text.CreateTween();
        tween.TweenProperty(text,"position",text.Position+new Vector3(.4f,1.15f,0),.47f);
        tween.TweenCallback(Callable.From(text.QueueFree));
        kick=heavy?.095f:.037f;
    }
}

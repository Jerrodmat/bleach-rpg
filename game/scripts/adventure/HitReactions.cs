using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    Vector3 flinch,impulse;
    Vector3 closeHitWorld,closeHitLocal;
    float reactionAge=1,reactionLength,slamAge=1,crumple;
    public void Slam(){
        slamAge=0;
        React(1,false);
    }
    public void React(int side,bool heavy,bool lifted=false,bool armored=false){
        closeHitWorld=closeHitLocal=Vector3.Zero;
        Flash=heavy?.145f:.096f;
        reactionAge=0;
        reactionLength=lifted?.34f:heavy?.32f:.19f;
        impulse=new Vector3(lifted?.79f:heavy?.57f:.25f,side*(heavy?.49f:.31f),-side*(lifted?.28f:.18f));
        if(armored)impulse*=.46f;
        if(!beast)impulse*=.58f;
    }
    // Ordinary unguarded PvE damage uses the existing light-hit envelope,
    // with the victim's recoil directed away from the actual source. No
    // control lock, hit stop, interruption, movement or damage authority.
    internal void ReactCloseHit(Vector3 source,bool armored){
        var away=Root.GlobalPosition-source;
        away.Y=0;
        if(away.LengthSquared()<.0001f)return;
        var world=away.Normalized();
        var local=Root.GlobalBasis.Inverse()*world;
        React(local.X<0?-1:1,false,false,armored);
        closeHitWorld=world;
    }
    void ClearCloseHitPose(){
        if(closeHitWorld==Vector3.Zero)return;
        closeHitWorld=closeHitLocal=Vector3.Zero;
        flinch=Vector3.Zero;
        reactionAge=reactionLength;
    }
    void TickReaction(float dt){
        if(closeHitWorld!=Vector3.Zero){
            var local=Root.GlobalBasis.Inverse()*closeHitWorld;
            local.Y=0;
            closeHitLocal=local.Normalized();
        }
        slamAge+=dt;
        crumple=Ramp(slamAge,0,.045f)*(1-Ramp(slamAge,.078f,.29f));
        if(reactionAge>=reactionLength){
            flinch=Vector3.Zero;
            // Keep the bearing through the existing hit-flash recoil tail;
            // never snap sideways recoil back to the generic backward lean.
            if(Flash<=0&&this.recoil<.01f)ClearCloseHitPose();
            return;
        }
        reactionAge+=dt;
        float t=reactionAge/reactionLength;
        float recoil=Ramp(t,0,.17f)*(1-Ramp(t,.24f,.91f))-.13f*Ramp(t,.68f,.86f)*(1-Ramp(t,.86f,1));
        flinch=closeHitLocal==Vector3.Zero?impulse*recoil:
            new Vector3(closeHitLocal.Z*impulse.X,impulse.Y*.60f,-closeHitLocal.X*impulse.X)*recoil;
    }
}

public partial class Expedition
{
    sealed partial class Foe
    {
        public Vector3 Shove;
        public float Stun,Vertical,Brace;
        public void Recover(){
            ClearRimeFreeze();
            Duty.Reset();
            Shove=Vector3.Zero;
            Stun=Vertical=Brace=0;
            Tracking = A.FastTravel = A.Flying = A.InAir = false;
            A.VerticalSpeed = BurstUntil = NextBurst = 0;
            LaunchReady = NextPunish = ParriedUntil = 0;
            BruteRestUntil = CrownRestUntil = 0;
            HunterRestUntil = 0;
            MawMove=MawPattern.None;
            MawSpent=MawRecovering=false;
            RivalPhaseSeen=RivalOpening=RivalAirApproach=false;
            RivalCrescentParryUntil=0;
            ClearRivalGroundAdvance(this);
        }
    }

    void Lift(Foe f,float speed){
        if(f.Heavyweight||f.Hp<=0||f.ContractElite&&time<f.ResistLaunchUntil)return;
        ClearWarning(f);
        f.A.CancelStrike();
        f.Vertical=speed;
        f.Stun=.26f;
        f.Shove*=.23f;
        f.A.React(flow.Step==2?-1:1,true,true);
    }

    void ReactToHit(Foe f,int slot){
        bool basic=slot==0;
        bool heavy=basic?flow.Step==3:slot is 2 or 4;
        bool launch=basic&&flow.Aerial&&!heavy;
        int side=basic&&flow.Step==2?-1:1;
        var away=Flat(f.A.Pos-body.Position).Normalized();
        f.A.React(side,heavy,false,f.Heavyweight);
        HitSparks(f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.34f),away,heavy);
        if(f.Heavyweight||f.ContractElite&&f.Windup>0)return;
        bool canChase=basic&&f==lastHit&&(launch||heavy)&&f.Hp>0&&j.Movement.Footwork>0;
        if(canChase)OfferPursuit(f);
        if(f.Hp>0&&launch){
            Lift(f,f.A.Pos.Y>.33f?4.17f:8.4f);
            return;
        }
        if(heavy||f.Hp<=0){
            ClearWarning(f);
            f.A.CancelStrike();
            f.Stun=flow.Aerial&&basic?.42f:.28f;
            f.Brace=.74f;
            // A committed finisher creates room for a specialist to follow.
            // Networked knockback remains under the host's existing rules.
            f.Shove=away*(f.Hp<=0?6:canChase&&!Online?38:8);
            f.Vertical=f.A.Pos.Y>.05f?-13:2.6f;
        }else if(f.Windup<=0&&f.Brace<=0){
            f.Stun=.095f;
            f.Shove=away*1.48f;
            f.Brace=.41f;
        }
    }

    // Foes have no CharacterBody. Integrate the launched body separately and yield
    // control back to the AI only when both the landing and hit stun are finished.
    bool TickReaction(Foe f,float dt){
        f.Brace=Mathf.Max(0,f.Brace-dt);
        if(f.Boss||f.Stun<=0&&f.Vertical==0)
        {
            if(f.RimeFreezeMesh!=null)f.UpdateRimeFreeze(time);
            return false;
        }
        f.Stun=Mathf.Max(0,f.Stun-dt);
        if(f.RimeFreezeMesh!=null)f.UpdateRimeFreeze(time);
        var p=f.A.Pos;
        var shift=f.Shove*dt;
        if(shift.LengthSquared()>.000001f){
            var ray=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*.6f,
                p+Vector3.Up*.6f+shift+shift.Normalized()*.48f,1,[body.GetRid()]);
            if(GetWorld3D().DirectSpaceState.IntersectRay(ray).Count==0)p+=shift;
            else f.Shove=Vector3.Zero;
        }
        f.Shove*=Mathf.Exp(-dt*9);
        // Only launch reactions give ordinary enemies vertical motion.
        if(f.Vertical!=0){
            f.Vertical-=dt*23;
            p.Y+=f.Vertical*dt;
        }
        if(p.Y<=0){
            if(f.ContractElite&&f.Vertical<0)f.ResistLaunchUntil=time+3;
            if(f.Vertical < -7){
                Pulse(Flat(p),.86f,SpiritTone,.16f);
                f.A.Slam();
                f.Stun=Mathf.Max(f.Stun,.22f);
            }
            f.Vertical=p.Y=0;
        }
        f.A.Pos=new(Mathf.Clamp(p.X,-WorldArt.Limit,WorldArt.Limit),p.Y,Mathf.Clamp(p.Z,-WorldArt.Limit,WorldArt.Limit));
        f.A.InAir=p.Y>0;
        f.A.VerticalSpeed=f.Vertical;
        f.A.Tag.Text=f.A.InAir?"AIRBORNE":FoeName(f);
        f.A.Pose(time,dt,false);
        return true;
    }

    void HitSparks(Vector3 origin,Vector3 away,bool heavy){
        var mesh=new ImmediateMesh();
        var paint=Glow(SpiritTone.Lightened(.49f));
        paint.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,paint);
        if(away.IsZeroApprox())away=Vector3.Forward;
        var axis=Mathf.Abs(away.Y)>.95f ? Vector3.Forward : Vector3.Up;
        var across=away.Cross(axis);
        for(int i=0;i<(heavy?13:7);i++){
            float a=i*2.4f+time;
            var direction=across*Mathf.Cos(a)+axis*Mathf.Sin(a);
            var tangent=direction.Cross(away)*.021f;
            var start=direction*.16f;
            mesh.SurfaceAddVertex(start+tangent);
            mesh.SurfaceAddVertex(start-tangent);
            mesh.SurfaceAddVertex(direction*(.48f+.14f*(i%4))+away*(.16f*(i%3)-.12f));
        }
        mesh.SurfaceEnd();
        var flash=new MeshInstance3D{Mesh=mesh,Position=origin,Scale=Vector3.One*.27f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        worldActors.AddChild(flash);
        var tween=flash.CreateTween();
        tween.TweenProperty(flash,"scale",Vector3.One*(heavy?1.4f:.88f),.074f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(flash,"scale",Vector3.One*.015f,.064f);
        tween.TweenCallback(Callable.From(flash.QueueFree));
    }
}

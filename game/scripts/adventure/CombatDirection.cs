using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;
public partial class Expedition
{
    const string PreferencesPath="user://combat-v1.cfg";
    int swordStyle;
    bool cinematic=true;
    float defendedAt=-10,counterAt=-10,impactAt=-10,impactWeight,panSide=1;
    Vector3 subject,framing;
    float lensYaw,lensPitch,lensRoll,dolly=1;
    // Negative is disarmed; only a successful local V activation arms it.
    float releaseRevealPower=-1,releaseRevealAt;
    float lockRise,lockPitch,lockDistance;
    CombatCameraArm combatArm;
    ColorRect? speedLines;
    // Vendored MIT REEBOO one-shot particles. Only confirmed heavy contacts and
    // counters use these; camera-off mode keeps the simpler original brushwork.
    PackedScene? contactSpark;
    readonly List<Node3D> liveContactSparks = new();

    void StrongContactSpark(Vector3 point,bool counter)
    {
        if(!cinematic)return;
        liveContactSparks.RemoveAll(node=>!GodotObject.IsInstanceValid(node)||node.IsQueuedForDeletion());
        if(liveContactSparks.Count>=8)return;
        contactSpark??=GD.Load<PackedScene>("res://addons/reeboo_vfx/effects/hit_spark.tscn");
        if(contactSpark==null)return;
        var effect=contactSpark.Instantiate<Node3D>();
        effect.Position=point;
        effect.Scale=Vector3.One*(counter?.55f:.43f);
        var flash=effect.GetNodeOrNull<OmniLight3D>("Light");
        if(flash!=null){flash.LightEnergy=counter?1.4f:.75f;flash.OmniRange=2.2f;}
        liveContactSparks.Add(effect);
        worldActors.AddChild(effect);
    }

    void ReadPreferences(){
        var settings=new ConfigFile();
        if(settings.Load(PreferencesPath)!=Error.Ok)return;
        int index=settings.GetValue("combat","kendo",0).AsInt32();
        swordStyle=Kendo.Valid(index)?index:0;
        cinematic=settings.GetValue("combat","cinematic",true).AsBool();
    }
    void SavePreferences(){
        if(j.IsTestRun)return;
        var settings=new ConfigFile();
        settings.SetValue("combat","kendo",swordStyle);
        settings.SetValue("combat","cinematic",cinematic);
        if(settings.Save(PreferencesPath)!=Error.Ok)Notify("Could not save combat preferences.");
    }
    void EquipStyle(int index){
        if(duel||!Kendo.Valid(index))return;
        Close();
        swordStyle=index;
        player.SwordStyle=index;
        Notify(Kendo.Styles[index].Name+(Form==1?"   ·   Equipped":"   ·   Ready for Soul Reaper"));
        SavePreferences();
    }

    void TickSpar(Foe target,float dt){
        var mat=(ShaderMaterial)target.Warning!.MaterialOverride;
        mat.SetShaderParameter("progress",1-target.Windup/target.Duration);
        bool ready=target.Windup<=Kendo.Window(Form,swordStyle);
        target.A.Tag.Text=ready?"PARRY":"INCOMING";
        if((target.Windup-=dt)>0)return;
        ClearWarning(target);
        target.A.Swing=.34f;
        if(!InsideAttack(target)){Notify("Step inside the ring and press F to retry.");return;}
        if(dodge>0)return;
        if(flow.TryParry(time,guard))Perfect("Perfect parry",target);
        else if(guard){Notify("Guard held · Tap RMB just before impact to counter.");Learn(Discipline.Hakuda,true);}
        else Notify("Press RMB as the ring closes. F to retry.");
    }

    void ClearCamera(){
        defendedAt=counterAt=impactAt=-10;
        kick=impactWeight=lensYaw=lensPitch=lensRoll=0;
        dolly=1;framing=Vector3.Zero;
        releaseRevealPower=-1;
        ClearReleaseSilhouetteFraming();
        lockRise=lockPitch=lockDistance=0;
        warningCameraWeight=0;
        combatArm.Reset();
        travelLook=Vector2.Zero;
        speedLines?.Hide();
    }

    // Do not call this from ShowRegalia: refits, snapshot hydration and remote
    // wear operations are not new local transformations.
    void CueReleaseCamera(float ageOffset=0)
    {
        releaseRevealPower=cinematic?CurrentVisual.BurstPower:-1f;
        releaseRevealAt=ageOffset;
        ArmReleaseSilhouetteFraming();
        CueReleaseCharacterActing();
    }

    void EvadeCue(Vector3 dodgeDirection){
        panSide=dodgeDirection.Dot(Vector3.Right.Rotated(Vector3.Up,yaw))<0?-1:1;
        var origin=body.Position+Vector3.Up*.83f;
        if(Form==1 && !duel)
            SchoolSignatures.Shunpo(worldActors,body.Position,dodgeDirection,camera.GlobalTransform.Basis.Z);
        else Accent(origin,dodgeDirection,SpiritTone,Form,0);
    }

    void DefendCue(Vector3? enemy,bool evaded){
        defendedAt=time;
        subject=enemy??body.Position+Forward*1.6f;
        Vector3 dir=Flat(subject-body.Position).Normalized();
        if(dir==Vector3.Zero)dir=Forward;
        if(!evaded){
            panSide=Form==2?-1:1;
            player.Root.Rotation=Vector3.Up*Facing(dir);
        }
        var point=body.Position+Vector3.Up*(Form==3?1.08f:1.43f)+dir*.66f;
        Accent(point,dir,SpiritTone,Form,1);
    }

    void CutIn(Vector3? enemy){
        counterAt=time;
        subject=enemy??body.Position+Forward*2;
        if(enemy!=null)player.Root.Rotation=Vector3.Up*Facing(subject-body.Position);
    }

    void ImpactCue(Vector3 point,int slot,bool pairedSchool=false,bool localBasicSoundOwned=false){
        bool counter=slot==0&&flow.Countering;
        // School arts only borrow Shot/Wave animation slots. Their actually
        // qualified paired finale deserves the existing strong contact envelope.
        // This is presentation, never the displacement/interrupting heavy flag.
        bool heavy=pairedSchool||slot==4||slot==0&&flow.Step==3;
        impactAt=time;
        impactWeight=counter?1:heavy?.62f:.22f;
        if(!counter)panSide=flow.Step==2?-1:1;
        if(counter||heavy){
            var dir=Flat(point-body.Position).Normalized();
            if(dir==Vector3.Zero)dir=Forward;
            Accent(point,dir,SpiritTone,Form,counter?3:2);
            StrongContactSpark(point,counter);
            if(counter){
                if(!localBasicSoundOwned)audio.Play(AnimeSfxKind.HitImpact,.64f,-4);
                player.Impact(true);
            }
        }
    }

    // Use offsets from the player's normal orbit. Mouse aim and the wall ray remain authoritative.
    void FrameAltitude(float dt,ref Vector3 aim,ref float tilt)
    {
        var subjectFoe=Participating ? exchange!.Enemy : focus;
        var delta=!duel&&subjectFoe is { Hp: >0 } enemy?enemy.A.Pos-body.Position:Vector3.Zero;
        float height=Mathf.Abs(delta.Y);
        float span=Flat(delta).Length();
        float mix=Mathf.SmoothStep(.5f,3.5f,height);
        float response=1-Mathf.Exp(-dt*10);
        // Widen for near-vertical exchanges. Aim partway to the opponent so
        // the player's feet remain on screen even at minimum user zoom.
        float radius=zoom+bossView*3.1f;
        float extra=Mathf.Max(0,4.6f+.68f*height-.22f*span-radius)*mix;
        float pitchToTarget=-Mathf.Atan2(delta.Y,span+radius+extra);
        lockRise=Mathf.Lerp(lockRise,delta.Y*.34f*mix,response);
        lockPitch=Mathf.Lerp(lockPitch,(pitchToTarget-tilt)*mix*.84f,response);
        lockDistance=Mathf.Lerp(lockDistance,extra,response);
        aim.Y=Mathf.Max(.45f,aim.Y+lockRise);
        tilt+=lockPitch;
    }

    // Collision return is independent of scripted dolly, lock or mouse aim.
    // Use the same authoritative ray as before; delay only re-extension.
    void PlaceCombatCamera(Vector3 aim,Vector3 end,float dt)
    {
        using var ray=PhysicsRayQueryParameters3D.Create(aim,end,1,[body.GetRid()]);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        float desired=aim.DistanceTo(end);
        float safe=hit.Count==0?desired:aim.DistanceTo(((Vector3)hit["position"]).Lerp(aim,.09f));
        float distance=combatArm.Resolve(desired,safe,dt);
        camera.Position=desired>.0001f?aim+(end-aim)*(distance/desired):aim;
    }

    Vector3 FrameCombat(float dt,ref Vector3 aim,ref float tilt){
        if(panel!=null&&!duel)dt=0;
        FrameAltitude(dt,ref aim,ref tilt);
        float guardAge=time-defendedAt,cutAge=time-counterAt,hitAge=time-impactAt;
        float focus=1-Mathf.SmoothStep(.08f,.46f,guardAge);
        float attack=1-Mathf.SmoothStep(.14f,.51f,cutAge);
        float burst=impactWeight*(1-Mathf.SmoothStep(.008f,.22f,hitAge));
        float slip=dodge>0?Mathf.Sin(Mathf.Pi*dodge/Footwork.Duration):0;
        float close=Mathf.Max(focus,attack);
        float mix=cinematic?1:0;
        float warning=AdvanceWarningCamera(dt,close);
        float spectacle=1-.72f*warning;
        float ease=1-Mathf.Exp(-dt*17);
        // Move to a three-quarter view so the two silhouettes stay distinct.
        float sideView=Participating ? Mathf.SmoothStep(0,.32f,time-exchange!.Start)*
            Mathf.SmoothStep(0,.35f,exchange.Path.Finish-(time-exchange.Start)) : 0;
        var lead=Participating ? Flat(exchange!.Enemy.A.Pos-body.Position)*.48f :
            Flat(subject-body.Position).LimitLength(3.6f)*(.31f*close);
        // Optional local framing for an otherwise depth-stacked explicit lock.
        // Existing defense/release/altitude/action envelopes remain dominant.
        float priority=Mathf.Max(warning,Mathf.Max(close,Mathf.Max(burst,Mathf.Max(slip,sideView))));
        var composition=LockShot(aim,tilt,priority);
        framing=framing.Lerp(lead*mix*spectacle+composition.Lead,ease);
        aim+=framing;
        lensYaw=Mathf.Lerp(lensYaw,Mathf.Lerp(panSide*(.21f*focus+.43f*attack+.057f*slip),1.06f,sideView)*mix*spectacle+composition.Yaw,ease);
        lensPitch=Mathf.Lerp(lensPitch,(-.086f*focus+.075f*attack-.038f*slip)*mix*spectacle,ease);
        lensRoll=Mathf.Lerp(lensRoll,panSide*(.037f*slip-.049f*focus+.063f*burst)*mix*spectacle,ease);
        // Give the opening wings/weapon room during their actual unfold phase.
        // Counter, dodge and exchange framing retain priority; the ordinary
        // orbit, FOV, collision ray and mouse aim are not changed by this cue.
        float reveal=ReleaseCameraProgress.Reveal(ReleaseAge-releaseRevealAt,releaseRevealPower,
            cinematic && Released && !guard && !Participating,priority);
        dolly=Mathf.Lerp(dolly,1+((-.14f*focus-.075f*attack+.05f*burst-.22f*sideView+reveal)*spectacle+.09f*warning)*mix,ease);
        float radius=zoom+bossView*3.1f;
        float framedDistance=radius*dolly+lockDistance;
        float floorAngle=Mathf.Asin(Mathf.Clamp((.3f-aim.Y)/framedDistance,-.94f,1));
        tilt=Mathf.Clamp(tilt+lensPitch,duel?-.16f:floorAngle,Flying?1.35f:1.1f);
        kick=Mathf.Max(0,kick-dt);
        camera.HOffset=mix*spectacle*panSide*.058f*burst*Mathf.Sin(hitAge*99);
        camera.VOffset=mix*spectacle*(kick*Mathf.Sin(kick*95)+.047f*burst*Mathf.Sin(hitAge*80));
        float rush=Participating ? Mathf.SmoothStep(10,55,body.GetRealVelocity().Length()) :
            !duel&&Traveling?Mathf.SmoothStep(10,60,TravelSpeed):0;
        float fov=62+mix*spectacle*(7*slip-6*focus+3*attack+7*burst+9*rush);
        camera.Fov=Mathf.Lerp(camera.Fov,fov,1-Mathf.Exp(-dt*21));
        EdgeLines(mix*(1-.92f*warning)*Mathf.Max(.31f*rush,Mathf.Max(.54f*slip,Mathf.Max(.36f*focus,burst))));
        return new(framedDistance/radius,lensYaw,lensRoll);
    }

    // One unlit draw per cue. Taper the ends of each brush stroke and let the
    // leading edge stay white while the rest dissolves into the actor's aura.
    void Accent(Vector3 at,Vector3 forward,Color tone,int form,int phase){
        var mesh=new ImmediateMesh();
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        var x=forward.Cross(Vector3.Up).Normalized();
        var up=Vector3.Up;
        var core=tone.Lightened(.78f);
        void Point(Vector3 p,Color c){mesh.SurfaceSetColor(c);mesh.SurfaceAddVertex(p);}
        void Stroke(Vector3 a,Vector3 b,Vector3 width){
            var mid=a.Lerp(b,.47f);
            Point(a,new Color(tone,.04f));Point(mid-width,tone);Point(mid+width,core);
            Point(mid-width,tone);Point(b,core);Point(mid+width,core);
        }
        void Arc(float r,float start,float span,float width,float slant){
            Vector3 Axis(float angle)=>x*Mathf.Cos(angle)+(up*Mathf.Cos(slant)+forward*Mathf.Sin(slant))*Mathf.Sin(angle);
            for(int i=0;i<32;i++){
                float t=i/32f;
                var a=Axis(start+t*span);var b=Axis(start+(t+1f/32)*span);
                float w=width*Mathf.Sin(t*Mathf.Pi);
                float v=width*Mathf.Sin((t+1f/32)*Mathf.Pi);
                Point(a*r,core);Point(b*r,core);Point(a*(r-w),tone);
                Point(a*(r-w),tone);Point(b*r,core);Point(b*(r-v),tone);
            }
        }
        if(phase==0){
            for(int i=0;i<9;i++){
                float a=i*2.4f;
                var offset=x*(.48f*Mathf.Cos(a))+up*(.61f*Mathf.Sin(a));
                Stroke(offset-forward*.32f,offset+forward*(1.33f+.34f*(i%4)),offset*.052f);
            }
        }
        if(form==2){
            for(int i=0;i<4;i++){
                var a=up.Rotated(forward,i*Mathf.Pi/2);
                var b=a.Rotated(forward,Mathf.Pi/2);
                Stroke(a,b,(a+b)*.041f);
                Stroke(a*.71f,b*.71f,(a+b)*.017f);
                Stroke(a*.9f,a*1.41f,b*.049f);
            }
        }else if(form==3){
            for(int i=-1;i<=1;i++){
                var offset=x*(i*.32f);
                Stroke(offset-x*.68f+up,offset+x*.68f-up,(x+up*.68f)*.066f);
            }
        }else if(form==4){
            // Interlocking diamonds echo the chain from the rear fist.
            var along=(x+up*.48f).Normalized();
            var across=along.Cross(forward);
            for(int i=-1;i<=1;i++){
                var center=along*(i*.68f);
                var side=across*(i==0?.19f:.32f);
                for(int sign=-1;sign<=1;sign+=2){
                    var tip=center+sign*along*.47f;
                    Stroke(tip,center+side,(along+across*sign)*.035f);
                    Stroke(tip,center-side,(along-across*sign)*.035f);
                }
            }
        }else if(form==5){
            Arc(.87f,.67f,4.96f,.147f,-.29f);
            Arc(1.04f,2.13f,2.84f,.036f,.39f);
            Stroke(-x*.89f-up*1.28f,x*.89f+up*1.28f,(x-up*.66f)*.063f);
        }else if(form==1){
            Arc(1,-.73f,4.89f,.082f,.33f);
            Arc(1.13f,2.41f,3.45f,.033f,-.24f);
            Stroke(-x*1.63f-up*.65f,x*1.63f+up*.65f,up*.043f);
        }else{
            Arc(.78f,0,Mathf.Tau,.076f,.11f);
            Arc(1,.38f,5.68f,.031f,-.14f);
        }
        if(phase>0){
            for(int i=0;i<14;i++){
                var dir=up.Rotated(forward,i*2.4f);
                Stroke(dir*.35f,dir*(.73f+.19f*(i%5))+forward*(i%3-.8f)*.37f,dir.Cross(forward)*.024f);
            }
        }
        mesh.SurfaceEnd();
        var fx=new MeshInstance3D{Mesh=mesh,Position=at,Scale=Vector3.One*.23f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        AddChild(fx);
        var tween=fx.CreateTween().SetParallel();
        float size=phase switch{0=>1,1=>.86f,2=>.89f,_=>1.44f};
        tween.TweenProperty(fx,"scale",Vector3.One*size,.21f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if(phase==0)tween.TweenProperty(fx,"position",at+forward*2.14f,.16f);
        tween.TweenProperty(fx,"transparency",1f,.17f).SetDelay(.046f);
        tween.Chain().TweenCallback(Callable.From(fx.QueueFree));
    }

    void EdgeLines(float intensity){
        if(intensity<.02f){speedLines?.Hide();return;}
        if(speedLines==null){
            var layer=new CanvasLayer{Layer=-1};AddChild(layer);
            speedLines=new ColorRect{MouseFilter=Control.MouseFilterEnum.Ignore,Material=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type canvas_item;
                uniform float power;
                uniform vec4 tint:source_color;
                void fragment(){
                    vec2 d=UV-vec2(.5);
                    float r=length(d);
                    float a=atan(d.y,d.x)*44.;
                    float seed=fract(sin(floor(a)*93.81)*1784.19);
                    float line=1.-smoothstep(.012,.095,abs(fract(a)-.5));
                    float rim=smoothstep(.30+.16*seed,.63,r);
                    COLOR=vec4(mix(tint.rgb,vec3(1.),seed),power*rim*(.09+line*.84));
                }
                """}}};
            layer.AddChild(speedLines);speedLines.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        speedLines.Show();
        var mat=(ShaderMaterial)speedLines.Material!;
        mat.SetShaderParameter("power",intensity);
        mat.SetShaderParameter("tint",SpiritTone);
    }
}

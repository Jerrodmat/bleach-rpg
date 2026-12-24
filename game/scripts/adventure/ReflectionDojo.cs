using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // The real character, enemy AI, cooldowns and position stay paused behind
    // this menu. The rehearsal has its own physics space and no network hooks.
    Expedition? dojo;
    Action? dojoReturn;
    QaReleaseWarmup? dojoWarmup;
    bool inDojo, dojoDuel;
    bool dojoMasteredRival;
    MasteredRival dojoRival=MasteredRival.Hunter;

    bool MasteredSentry(Foe f)=>inDojo&&dojoMasteredRival&&dojoRival==MasteredRival.Sentry&&
        foes.Count==1&&f==foes[0]&&f.WorldId==(int)MasteredRival.Sentry;
    void CycleMasteredRival()
    {
        if(!inDojo||!dojoMasteredRival)return;
        mirrorRelay?.Leave();
        dojoRival=MasteredRivalBook.Next(dojoRival);
        dojoDuel=true;
        ResetDojo();
        Notify("Rival · "+MasteredRivalBook.Caption(dojoRival));
    }
    int dojoDamage, dojoCombos;
    string? dojoPracticeLabel;
    float dojoCelebration;

    void TrySchool(int index)
    {
        if(Online || duel || inDojo || Participating || School.Find(j.Route,index)==null)return;
        using var qaEntry=QaPhaseTape.IsArmed&&QaDojoMsaa.SelectArm(OS.GetCmdlineUserArgs())!=QaDojoMsaa.Arm.None
            ?QaPhaseTape.Measure(QaPhase.DojoEnter):default;
        MountRehearsal(j.Rehearsal(index));
    }

    void MountRehearsal(Journey guest,Action? returnToDraft=null,string? practiceLabel=null)
    {
        // Resolve on the actual real parent, never the synthetic, unsaved
        // rehearsal or its copied mastery. Default and locked previews stay
        // exactly as before; G, recorded sets and B drafts share this gate.
        bool masteredRival=!Online&&!OnlineBusy&&!PartyJoined&&!duel&&!inDojo&&
            guest.Route==j.Route&&MasteredRivalBook.Available(j,guest.ActiveSchool);
        Close();
        dojoReturn=returnToDraft;
        var frame=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore};
        menus.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var room=new SubViewport{OwnWorld3D=true,AudioListenerEnable3D=true,GuiDisableInput=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        QaDojoMsaa.Configure(this,room,guest.ActiveSchool?.Name);
        graphicsQuality?.ConfigureRehearsal(room);
        frame.AddChild(room);
        void Fit()=>room.Size=(Vector2I)frame.Size.Max(Vector2.One*2);
        frame.Resized+=Fit;
        Fit();
        frame.Texture=room.GetTexture();
        panel=frame;
        dojo=new Expedition{inDojo=true,j=guest,wardrobe=guest.IsDraftRehearsal?wardrobe.Draft():wardrobe,
            dojoPracticeLabel=practiceLabel,dojoMasteredRival=masteredRival,
            swordStyle=guest.IsDraftRehearsal?swordStyle:0,cinematic=guest.IsDraftRehearsal?cinematic:true};
        room.AddChild(dojo);
        if(masteredRival&&CanMountMirrorRelay(guest))dojo.mirrorRelay=new();
        var rehearsal=dojo;
        dojoWarmup=guest.IsDraftRehearsal?null:QaReleaseWarmup.TryStart(this,frame,room,rehearsal,rehearsal.worldActors,rehearsal.camera,
            guest.ActiveSchool?.Name,()=>{
                if(dojo!=rehearsal||panel!=frame)return;
                LeaveRehearsal();
            });
    }

    void LeaveRehearsal()
    {
        if(dojo==null)return;
        int index=dojo.j.SchoolIndex;
        var back=dojoReturn;
        dojoReturn=null;dojoWarmup=null;dojo=null;
        if(back!=null)back();
        else OpenPath(index);
    }

    void DojoInput(InputEvent e)
    {
        if(dojo==null)return;
        if(GodotObject.IsInstanceValid(dojoWarmup)&&dojoWarmup!.BlocksInput)
        {
            // Existing exit keys still exit immediately during preparation.
            if(e is InputEventKey {Pressed:true,Echo:false} leave&&leave.Keycode is Key.Escape or Key.G)
                dojoWarmup.CancelForLeave();
            else return;
        }
        if(e is InputEventKey k)
        {
            if(k.Echo)return;
            switch(k.Keycode)
            {
                case Key.B:
                    if(k.Pressed&&dojo.j.IsDraftRehearsal)LeaveRehearsal();
                    return;
                case Key.Escape: case Key.G:
                    if(k.Pressed)LeaveRehearsal();
                    return;
                case Key.R: if(k.Pressed)dojo.ResetDojo();return;
                case Key.J: if(k.Pressed)dojo.NextMirrorRelay();return;
                case Key.H: if(k.Pressed)dojo.CycleDojoTrial();return;
                // T is the field faction key, but this isolated input
                // router already consumes it before any field action.
                case Key.T: if(k.Pressed)dojo.CycleMasteredRival();return;
                case Key.F:
                    if(k.Pressed)
                    {
                        if(dojo.mirrorRelay is {Passed:true})return;
                        dojo.mirrorRelay?.ClearWindow();
                        dojo.dojoDuel=!dojo.dojoDuel;
                        ClearWarning(dojo.foes[0]);
                        dojo.foes[0].Delay=.25f;
                        if(dojo.dojoMasteredRival)
                        {dojo.foes[0].SentryRest=default;dojo.foes[0].SentryUntil=0;}
                    }
                    return;
                case Key.Tab: case Key.Shift: case Key.V: case Key.Space:
                case >=Key.Key0 and <=Key.Key9:break;
                default:return;
            }
        }
        dojo._UnhandledInput(e);
    }

    void BuildDojo()
    {
        SetProcessUnhandledInput(false);
        world=new WorldArt();
        AddChild(world);
        world.BuildLake();
        worldActors=new Node3D();
        world.AddChild(worldActors);
        Refit();
        var foe=new Actor(worldActors,Form,"Reflection",true,look:CurrentLook);
        foes.Add(new(foe,Vector3.Zero,1000,false){WorldId=1});
        hud.Visible=true;
        hud.Rehearsing=true;
        hud.Controls=["","","","Shift Dodge","LMB Strike","RMB Parry","Tab Target"];
        ResetDojo();
    }

    void ResetDojo()
    {
        using var qa=QaPhaseTape.Measure(QaPhase.DojoReset);
        EndRegalia();
        ResetFlow();
        Array.Clear(cooldown);
        Array.Clear(extraCooldowns);
        release=new();
        release.Land(true,false,false,false);
        dash=ward=recovery=dodge=0;
        life=MaxLife*.7f;
        energy=100;
        hud.Message=hud.TrainingHint="";
        yaw=0; pitch=.14f; zoom=6;
        dojoDamage=dojoCombos=0;
        dojoTrial.Reset();
        if(mirrorRelay is {Active:true})ResetMirrorRelay();
        dojoCelebration=0;
        body.Position=new(0,0,4);
        body.Velocity=Vector3.Zero;
        body.ResetPhysicsInterpolation();
        player.Root.Rotation=Vector3.Zero;
        var f=foes[0];
        var s=j.ActiveSchool!;
        float gap=s.Pattern is Pattern.Barrage or Pattern.Siege ? Math.Min(s.Starter.Range,9) : 2.9f;
        f.Recover();
        ClearWarning(f);
        if(dojoMasteredRival)
        {
            f.WorldId=(int)dojoRival;
            f.SentryRest=default;f.SentryUntil=0;
            f.A.Tag.Text="Reflection · "+dojoRival;
        }
        f.Hp=s.Pattern==Pattern.Reap ? f.Max/2 : f.Max;
        f.Delay=.6f;
        f.A.Pos=f.Home=body.Position+Vector3.Forward*gap;
        f.A.Root.ResetPhysicsInterpolation();
        f.A.Root.Rotation=Vector3.Up*Mathf.Pi;
        RefreshSkills();
        ToggleFocus();
    }

    void TickDojo(float dt)
    {
        var f=foes[0];
        if(body.Position.Length()>29 || f.A.Pos.Length()>31 || life<=1)
        {
            ResetDojo();
            Notify("Back to the center   ·   V to release");
            return;
        }
        if(!Released)release.Land(true,false,false,false);
        if(dojoDuel)TickFoe(f,dt);
        else if(!TickReaction(f,dt))
        {
            var toward=Flat(body.Position-f.A.Pos);
            if(toward.LengthSquared()>.01f)f.A.Root.Rotation=Vector3.Up*Facing(toward);
            f.A.Tag.Text=dojoMasteredRival?"Reflection · "+dojoRival:"Reflection";
            f.A.LocalMotion=Vector3.Zero;
            f.A.Pose(time,dt,false);
        }
        if(mirrorRelay is {Active:true})ObserveMirrorSweep(f);
    }

    void DojoSuccess(School s)
    {
        dojoCombos++;
        dojoCelebration=time+2.5f;
        Pulse(foes[0].A.Pos,3,SpiritTone,.5f);
        audio.Play(AnimeSfxKind.KidoChime,1.32f,-8);
        Notify($"Perfect pair   ·   {s.Title}   +{s.Bonus}%");
    }

    void DojoHud()
    {
        var s=j.ActiveSchool!;
        hud.Zone=dojoPracticeLabel!=null?"Mirror lake   /   "+dojoPracticeLabel:
            j.IsDraftRehearsal?$"Mirror lake   /   Draft {(j.UsingB?"B":"A")}":"Mirror lake   /   Practice";
        hud.PlayerName=wardrobe.Name;
        hud.PressureHint=hud.MovementLine=hud.MasteryLabel=hud.FieldNotice=hud.GuardianHint="";
        if(dojoMasteredRival)
        {
            hud.FieldAlert=false;
            hud.FieldNotice="T Rival · "+MasteredRivalBook.Caption(dojoRival);
        }
        hud.BuildHint=$"R Reset · F {(dojoDuel?"Pause":"Spar")} · "+(j.IsDraftRehearsal?"B Back":"H Lesson");
        hud.TrainingHint=$"Damage   {dojoDamage}      ·      Pairs   {dojoCombos}";
        hud.TargetName="";
        float gap=body.Position.DistanceTo(foes[0].A.Pos);
        bool setup=sequence.Marked(foes[0],time);
        string start=j.KeyForArt(11),end=j.KeyForArt(12);
        string next=time<dojoCelebration ? $"Pair complete!   +{s.Bonus}% finale damage" :
            !Released ? "V   Release your power. The gauge refills here." :
            s.Name=="Black Antlers" && !release.Segunda ? "V again   ·   Invoke Segunda Etapa" :
            !setup ? $"{start}   {CombatTechniqueName(11)} within {s.Starter.Range} m" :
            LocalSchoolLinkHint(s)+$"\n{CombatTechniqueName(12)} within {s.Finale.Range} m";
        string tip=s.Pattern==Pattern.Riposte ? "F to spar. Tap RMB at impact, then LMB." :
            s.Pattern==Pattern.Siphon ? "Spend SP on arts before the finale." :
            s.Pattern==Pattern.Weave ? $"Hit with {j.KeyForArt(1)} or {j.KeyForArt(2)} between the two moves." :
            s.Pattern is Pattern.Rampart or Pattern.Rescue ? $"{j.KeyForArt(3)} grants a ward." : s.Play.Guide;
        string pair=next+"\n"+tip;
        if(dojoTrial.Mode==DojoTrialMode.Free)
            hud.Track(new(s.Title,pair,Done:time<dojoCelebration?3:setup?2:Released?1:0,Total:3),$"{gap:0.0} m   ·   No saves");
        else
            hud.Track(new("Mirror lesson · "+dojoTrial.Name,DojoTrialInstruction(pair),Done:dojoTrial.Step,Total:DojoTrialProgress.Goal),
                $"{gap:0.0} m   ·   No saves");
        hud.IdentityLine=$"V    →    {start}    →    {end}    ·    +{s.Bonus}% finale";
        if(mirrorRelay!=null)MirrorRelayHud();
    }
}

public partial class WorldArt
{
    // A walkable version of Bellflower's lake. The concentric ripples double
    // as range marks for weapons that reward distance or deliberate retreats.
    internal void BuildLake()
    {
        _solid=new StaticBody3D();
        AddChild(_solid);
        Collider(new(0,-.5f,0),new(100,1,100));
        Atmosphere(2,false,false);
        if(MirrorLakeVistaArt.Enabled){MirrorLakeVistaArt.Build(this);return;}
        void Part(Mesh mesh,Vector3 pos,Material material) =>
            AddChild(new MeshInstance3D{Mesh=mesh,Position=pos,MaterialOverride=material});
        var water=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded;
            varying vec2 p;
            void vertex(){p=VERTEX.xz;}
            void fragment(){
                float r=length(p);
                float wave=sin(p.y*14.+2.*sin(p.x*.62+TIME)+sin(p.x*3.7+p.y*2.2-TIME*2.));
                float gleam=smoothstep(.35,1.,wave)*exp(-abs(p.x+wave)*.4);
                float ring=1.-smoothstep(.025,.06,abs(mod(r+2.,4.)-2.));
                vec3 lake=mix(vec3(.008,.015,.052),vec3(.017,.09,.14),.53+.22*wave);
                ALBEDO=lake+vec3(.4,.68,.88)*(gleam*.38+ring*.28+exp(-.12*r)*.15);
            }
            """}};
        Part(new PlaneMesh{Size=new(240,240)},Vector3.Zero,water);
        var wood=new StandardMaterial3D{AlbedoColor=new Color("ae3843")};
        var dark=new StandardMaterial3D{AlbedoColor=new Color("18213a")};
        var light=new StandardMaterial3D{AlbedoColor=new Color("ffe0ae"),EmissionEnabled=true,Emission=new Color("ffbe6b"),EmissionEnergyMultiplier=2};
        void Beam(Vector3 p,Vector3 size,Material mat)=>Part(new BoxMesh{Size=size},p,mat);
        for(int n=0;n<4;n++)
        {
            float angle=n*Mathf.Pi/2;
            void Bar(float x,float y,float z,float w,float h,float d,Material m) =>
                Beam(new Vector3(x,y,z).Rotated(Vector3.Up,angle),n%2==0?new(w,h,d):new(d,h,w),m);
            foreach(int side in new[]{-1,1})
            {
                Bar(6*side,5,-33,1,11,1,wood);
                Bar(6*side,1,-33,1.35f,2,1.35f,dark);
                for(int k=0;k<6;k++)
                {
                    float x=(k+1)*4.8f*side;
                    Bar(x,.7f,-31,.35f,1.4f,.35f,dark);
                    Bar(x,1.6f,-31,.55f,.65f,.55f,light);
                    Bar(x,2,-31,.86f,.18f,.86f,dark);
                }
            }
            Bar(0,7.8f,-33,16,.46f,.7f,wood);
            Bar(0,9.4f,-33,19,.65f,1.3f,wood);
            Bar(0,10,-33,20,.58f,1.8f,dark);
            Bar(0,8.6f,-33,.84f,1.5f,.5f,light);
        }
    }
}

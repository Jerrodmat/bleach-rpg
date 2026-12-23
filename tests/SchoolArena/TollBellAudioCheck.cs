using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class TollBellAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/toll-bell-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Toll bell audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckTollBellAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckTollBellAudio()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const string impact="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        const string chime="bfa1e9b884564ecec133e8c9c6a4b75f874f5a494cba56734ba2d5d330e7bd8c";
        const string clash="3b4ed540dcfd9aeb0121b5c5dbb9e3bd0ba2933c9712642de1106dd085104a36";
        string[] bellHash=[
            "d734dc8ecfdf54e9cac166debe640c9e367c2e68f677fe55ff103abc115fefa4",
            "b2919d1e5c32cd7f89cbed40e583aa9ef5f9943c53e94777b42455ee38d27a69",
            "c7e9648197a9d1fb23e9b3939ef7516d02b9fca8b4d2ff64650873b6d0dea141"
        ];
        int[] lengths=[19845,15266,11674];
        float[] pitches=[.8f,1.04f,1.36f];
        int exitCode=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.004f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No extra/repeated sound "+label);
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        bool guardHeld=false;
        void HoldGuard(bool active)
        {
            if(guardHeld==active)return;
            guardHeld=active;
            using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=active};
            Input.ParseInputEvent(e);
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;ulong[] resources=new ulong[3];int cases=0;
            for(int scenario=0;scenario<4;scenario++)
            {
                HoldGuard(false);companions.Clear();
                bool safe=scenario==0||scenario==3,guarded=scenario==2,roster=scenario==3;
                string label=roster?"roster legacy":safe?"physical safe route":guarded?"actual long held guard":"actual damage";
                string seed=ProjectSettings.GlobalizePath("user://toll-bell-"+scenario+".json");
                // Isolated actual guardian-ready rematch profile, not an
                // injected boss HP, attack, signature timer or target mark.
                File.WriteAllText(seed,"""
                    {"Route":1,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,"Pages":2,
                     "Realm":0,"Cleared":0,"Examined":[true,false,false],"Progress":[4,0,0],"Uses":[5,5,5,5]}
                    """);
                byte[] saved=File.ReadAllBytes(seed);
                j=Journey.Load(seed);Need(j.Realm==0&&j.BossReady&&j.Level==100,"Actual guardian rematch profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();if(scenario==0)SetupNetwork();await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("Actual Tollkeeper missing");
                Need(boss.Hp==boss.Max&&boss.Max==Balance.FoeHp(0,true,true),"Actual full authored guardian HP");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.Respawn=9999;other.A.Root.Hide();}
                var center=boss.A.Pos;
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(center,center+a*6.5f)&&ClearTownPath(center+a*2.7f,center+a*6.5f));
                Need(axis!=Vector3.Zero,"Actual open radial physical route");
                body.Position=center+axis*(safe?5.3f:2.7f);
                body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+30*scenario;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=0;Array.Clear(cooldown);Array.Clear(extraCooldowns);ResetFlow();focus=boss;
                yaw=Facing(Flat(center-body.Position));
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,center),"Actual ground and boss engagement");
                using(var input=new InputEventKey{Keycode=Key.Key4,Pressed=true})_UnhandledInput(input);
                Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&boss.SignatureBeat==0&&boss.Sigil!=null,
                    "Actual paid key4 art crosses full-HP health gate: "+boss.Hp);
                float deadline=boss.SignatureUntil;
                var pattern=Toll;
                bool fused=!baseline&&!roster&&pattern==TollPattern.Returning;
                if(roster)
                {
                    // Same real world roster boundary as other native boss
                    // fixtures, not claimed remote packets or simulation.
                    companions[1]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    companions[2]=new PartyMember{Hp=0,Position=Vector3.One*200};
                    Need(PartyMembers.Count>1,"Actual roster fallback boundary");
                }
                if(guarded)HoldGuard(true);
                async Task Tick(Vector3 motion=default)
                {
                    await Frames(1);time+=dt;
                    recovery=Mathf.Max(0,recovery-dt);if(recovery<AttackBeat.KeyTolerance)recovery=0;
                    ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    guard=panel==null&&dodge<=0&&Input.IsMouseButtonPressed(MouseButton.Right)&&energy>0&&
                        (!Participating||!exchange!.PlayerAttacks);
                    bool combat=MovementCombat;
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);
                    footwork.Tick(dt);
                    var v=Approach(motion.LimitLength(6.4f),dt);v.Y=FlightSpeed(dt);
                    v=Traverse(v,motion.Normalized(),dt,false,combat);
                    bool airborne=!body.IsOnFloor();var before=body.Position;
                    body.Velocity=v;body.MoveAndSlide();
                    if(body.IsOnFloor()){if(Flying&&(!traversal.TakingOff||airborne))TouchDown();flow.Land();}
                    AfterMovement(before,dt);Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                for(int beat=0;beat<3;beat++)
                {
                    Need(boss.SignatureBeat==beat&&boss.SignatureLocked&&Near(boss.SignatureUntil,deadline),"Real committed beat and clock");
                    var band=SignatureProgress.Band(beat,pattern);
                    var mat=(ShaderMaterial)boss.Sigil!.MaterialOverride!;
                    Need(mat.GetShaderParameter("band").AsVector2().IsEqualApprox(new Vector2(band.Inner,band.Outer))&&
                        Near(mat.GetShaderParameter("return_disc").AsSingle(),band.Disc),"Original authoritative warning footprint");
                    if(safe&&beat>0)
                    {
                        float wanted=beat==1?2.7f:pattern==TollPattern.Classic?3.3f:5.8f;
                        var target=center+axis*wanted;
                        for(int i=0;i<64&&Flat(body.Position-target).Length()>.18f;i++)
                            await Tick(Flat(target-body.Position).Normalized()*6.4f);
                        Need(Flat(body.Position-target).Length()<.35f&&!SignatureThreat(body.Position,center,beat),
                            "Actual physical safe route reaches authored band before attack; pos="+body.Position+" beat="+beat);
                    }
                    float limit=SignatureProgress.Remaining(0,beat+1);
                    ClearAudio();
                    for(int i=0;i<160&&boss.SignatureUntil-time-limit>dt*1.6f&&boss.SignatureBeat==beat;i++)
                    {
                        await Tick();Silent("unchanged phase no repeated audio");
                    }
                    Need(boss.SignatureLocked&&boss.SignatureBeat==beat&&Near(boss.SignatureUntil,deadline),
                        "Immediately before real impact; no manually authored phase");
                    bool threatened=SignatureThreat(body.Position,center,beat);
                    bool danger=!safe&&(beat==0||beat==2&&pattern!=TollPattern.Classic);
                    Need(threatened==danger&&(!guarded||guard),"Actual logical and physical authored threat / held guard");
                    var old=GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                    float lifeBefore=life,incoming=FieldAtPlayer().Incoming;
                    for(int i=0;i<4&&boss.SignatureLocked&&boss.SignatureBeat==beat;i++)await Tick();
                    var outcome=pattern!=TollPattern.Returning?TollOutcome.Standard:
                        danger?(guarded?TollOutcome.Guarded:TollOutcome.Hit):TollOutcome.Avoided;
                    Need(beat<2?boss.SignatureLocked&&boss.SignatureBeat==beat+1&&Near(boss.SignatureUntil,deadline):
                        boss.SignatureUntil<0&&boss.SignatureBeat==0&&boss.Sigil==null&&boss.Mind.Toll==outcome&&
                            Near(-boss.SignatureUntil-time,SignatureProgress.Stagger(outcome)),
                        "Original next beat or genuine final avoid/guard/hit stagger");
                    float hurt=lifeBefore-life;
                    Need(Near(hurt,danger?21*incoming*(guarded?.3f:1):0)&&boss.Hp==SignatureProgress.Gate(boss.Max),
                        "Actual world damage and safe route/held guard unchanged: "+hurt);
                    var pulses=GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())&&
                        m.Mesh is TorusMesh t&&Near(t.OuterRadius,2)).ToArray();
                    Need(pulses.Length==(band.Disc>0?2:1)&&pulses.All(m=>m.Position.DistanceTo(center+Vector3.Up*.2f)<.004f),
                        "Actual original single or union torus phase impact");
                    var pool=Pool();var active=pool.Where(p=>p.Stream!=null).ToArray();
                    Need(pool.Length==8,"Original capped ordinary pool");
                    AudioStreamPlayer Find(string sha,float pitch,float gain)
                    {
                        var found=active.Where(p=>p.Stream is AudioStreamWav x&&Sha(x.Data)==sha&&Near(p.PitchScale,pitch)&&Near(p.VolumeDb,gain)).ToArray();
                        Need(found.Length==1,"Exact actual sound owner SHA/pitch/gain "+sha+" "+pitch+" "+gain);
                        return found[0];
                    }
                    if(fused)
                    {
                        var voice=Find(bellHash[beat],1,-5);var clip=(AudioStreamWav)voice.Stream!;
                        Need(clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&clip.MixRate==44100&&!clip.Stereo&&
                            clip.Data.Length/2==lengths[beat]&&Sample(clip.Data,0)==0&&Sample(clip.Data,lengths[beat]-1)==0,
                            "Exact original combined duration, format and endpoints");
                        if(resources[beat]==0)resources[beat]=clip.GetInstanceId();
                        else Need(resources[beat]==clip.GetInstanceId(),"True repeated beat reuses its exact prewarm");
                        Need(active.Length==(danger?2:1),"One bronze phase voice plus only genuine contact if hit");
                    }
                    else
                    {
                        Find(impact,.75f+.15f*beat,-7);
                        if(pattern!=TollPattern.Classic)Find(chime,pitches[beat],-5);
                        else if(beat<2)Find(chime,.68f+.22f*(beat+1),danger?-9:-7);
                        int expected=(pattern!=TollPattern.Classic?2:beat<2?2:1)+(danger?1:0);
                        Need(active.Length==expected,"Original actual legacy phase/next warning and independent Hurt");
                    }
                    if(danger)
                    {
                        // Requested real Hurt gain remains -5; actual ordinary
                        // headroom is naturally -2dB only with two older phase voices.
                        Find(guarded?clash:impact,1,!fused&&pattern!=TollPattern.Classic?-7:-5);
                    }
                    GD.Print($"TOLL BELL {(baseline?"OLD":"NEW")} {label} {pattern} beat={beat} phase={(fused?1:pattern==TollPattern.Classic?1:2)} realContact={danger} hpLoss={hurt:F2} next={(beat<2?"beat":"stagger")} {outcome}");
                    ClearAudio();
                    await Tick();Silent("no late or repeating phase");
                    Need(Near(life,lifeBefore-hurt)&&boss.Hp==SignatureProgress.Gate(boss.Max),"No additional attack or late damage");
                }
                Need(saved.SequenceEqual(File.ReadAllBytes(seed)),"No real profile file changed");
                HoldGuard(false);companions.Clear();cases++;
            }
            if(!baseline&&Toll==TollPattern.Returning)Need(resources.All(id=>id!=0)&&resources.Distinct().Count()==3,
                "All three exact distinct prewarms observed");
            Need(cases==4,"Twelve genuine phase impacts, safe/hit/guard plus real roster control");
            GD.Print("TOLL BELL AUDIO COMPLETE actual full health gate/three strikes, physical safe, actual Hurt and guard, roster fallback, no extra phase/timer/HP.");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            HoldGuard(false);companions.Clear();
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong start=Time.GetTicksMsec();int n=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
                while(n<4||Time.GetTicksMsec()-start<250);
                audio.QueueFree();await Frames(4);
            }
            GetTree().Quit(exitCode);
        }
    }
}

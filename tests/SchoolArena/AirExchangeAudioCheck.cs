using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class AirExchangeAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/air-exchange-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated air-exchange-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckAirExchangeAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckAirExchangeAudio()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        // Current pre-AUDIO48 source had the real material-specific
        // windups but no player-contact audio. Keep the old --baseline
        // movement comparator independently runnable.
        bool contactBaseline=baseline||OS.GetCmdlineUserArgs().Contains("contact-baseline");
        int exit=0;
        string label="setup";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            byte[] file=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            Need(Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant()=="16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact immutable V3 bank");
            using var read=new MemoryStream(file,false);
            Need(InkSoundBank.TryReadCinematic(read,out var bank)&&bank.Count==290,"Actual V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Exact existing audio pool");
            var streamIds=new Dictionary<Voice,ulong>();
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(pool.All(p=>p.Stream==null),"Unexpected duplicate or blocked exchange cue");
            void Verify(Voice voice,float pitch,float volume)
            {
                var cues=pool.Where(p=>p.Stream!=null).ToArray();
                Need(cues.Length==1,"Exactly one accepted exchange cue");
                var stream=cues[0].Stream as AudioStreamWav;
                Need(stream!=null&&stream.MixRate==44100&&!stream.Stereo&&
                    stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    stream.Data.AsSpan().SequenceEqual(bank[new(voice,false,false,false,0)])&&
                    Mathf.IsEqualApprox(cues[0].PitchScale,pitch)&&Mathf.IsEqualApprox(cues[0].VolumeDb,volume),
                    "Exact actual PCM, pitch and gain "+voice);
                ulong id=stream!.GetInstanceId();
                if(streamIds.TryGetValue(voice,out ulong prev))Need(prev==id,"Prewarmed audio resource rebuilt");
                else streamIds[voice]=id;
            }
            // Same exact already-prewarmed AUDIO32 physical materials.
            // The old source can reconstruct them for a purely read-only
            // comparator; no production resource is constructed here.
            byte[][] materials=[
                InkAcceptedContactCue.Blade(bank[new(Voice.Slash,false,false,false,0)],bank[new(Voice.Impact,false,false,false,0)]),
                bank[new(Voice.BasicArrowImpact,false,false,false,0)],
                bank[new(Voice.BasicClawImpact,false,false,false,0)],
                bank[new(Voice.BasicFistImpact,false,false,false,0)]
            ];
            string[] expected=[
                "cba5729556022f0cb96e7046fbb3e8c6095fc1dfc1bcc0349572cb4d99d016ba",
                "c1aebf06c2910f9d67e5e2d6ea8b18dab8673f6e95d1aa758bbd5daa1b7a17c7",
                "d193fb8e3377060b28987f93cda930c2fd5d019513fe306717e4f6b556ee27d0",
                "3498f0dd4cdd3d32f4f520a79ab55ada8bca28954cbb312fdd30f41f38f6ff77"
            ];
            for(int i=0;i<materials.Length;i++)
                Need(Convert.ToHexString(SHA256.HashData(materials[i])).ToLowerInvariant()==expected[i],"Exact physical source "+i);
            var contactIds=new Dictionary<int,ulong>();
            int positiveContacts=0;
            AudioStreamPlayer[] PhysicalContacts()=>pool.Where(p=>p.Stream is AudioStreamWav wav&&
                materials.Any(m=>wav.Data.AsSpan().SequenceEqual(m))).ToArray();
            void VerifyPlayerContact(int family,int beat)
            {
                var contact=PhysicalContacts();
                // The deliberate Hoho 2→5 mastery seed earns its original
                // chime on contact three. Quincy also unlocks a Schrift
                // on that same accepted third hit. Both independent old
                // owners must survive exactly; they precede the new contact
                // and invoke the existing pool's -2 dB dense-input rule.
                var other=pool.Where(p=>p.Stream!=null&&!contact.Contains(p)).ToArray();
                int oldVoices=beat==3?(Form==2?2:1):0;
                Need(other.Length==oldVoices,
                    $"Exact old progression voice count: form {Form} beat {beat}, expected {oldVoices}, actual {other.Length}");
                bool OldChime(AudioStreamPlayer p,float pitch,float gain)=>
                    p.Playing&&p.Stream is AudioStreamWav chime&&
                    chime.Data.AsSpan().SequenceEqual(bank[new(Voice.Chime,false,false,false,0)])&&
                    chime.MixRate==44100&&!chime.Stereo&&chime.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,gain);
                if(beat==3)
                {
                    Need(other.Count(p=>OldChime(p,1,-5))==1,"Exact old mastery chime and gain");
                    if(Form==2)Need(other.Count(p=>OldChime(p,1.4f,-9))==1,"Exact old Schrift unlock chime and gain");
                }
                if(contactBaseline){Need(contact.Length==0,"Previously silent actual player-contact control");return;}
                float expectedGain=oldVoices==2?-11f:-9f;
                Need(contact.Length==1&&contact[0].Playing&&contact[0].Stream is AudioStreamWav wav&&
                    wav.Data.AsSpan().SequenceEqual(materials[family])&&wav.MixRate==44100&&!wav.Stereo&&
                    wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    Mathf.IsEqualApprox(contact[0].PitchScale,beat==3?.78f:1.1f)&&
                    Mathf.IsEqualApprox(contact[0].VolumeDb,expectedGain),
                    $"One actual accepted physical contact at original material pitch and exact pool gain: form {Form} beat {beat}, expected {expectedGain}, " +
                    $"count {contact.Length}, gains {string.Join(",",contact.Select(p=>p.VolumeDb))}");
                var id=contact[0].Stream!.GetInstanceId();
                if(contactIds.TryGetValue(family,out ulong prev))Need(prev==id,"Physical contact prewarm replaced");
                else contactIds[family]=id;
                positiveContacts++;
                if(oldVoices==2)GD.Print($"AIR CONTACT EXACT existing mastery + Schrift chimes retained; contact pitch=.78 gain={expectedGain}");
            }
            int sample=0,interruptions=0;
            foreach(var (form,school,active,playerAttacks,interrupt) in new (int,string,bool,bool,bool)[]{
                (1,"",false,true,false),(2,"",false,true,false),(3,"",false,true,false),(4,"",false,true,false),
                (5,"Blue Prowler",false,true,false),(5,"Blue Prowler",true,true,false),(5,"Flood Shark",true,true,false),
                (2,"",false,false,false),(1,"",false,true,true)})
            {
                label=$"origin {form}/{school}/{active}/{playerAttacks}/{interrupt}";
                string seed=ProjectSettings.GlobalizePath("user://air-exchange-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=form,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=1,Cleared=1,
                    Examined=new[]{true,true,false},Progress=new[]{0,4,0},Remembered=7,Uses=new[]{26,2,2,2}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.Realm==1&&j.Cleared==1,"Actual staged guardian checkpoint");
                if(school.Length>0)
                {
                    int index=Array.FindIndex(j.Schools,s=>s.Name==school);
                    Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name==school,"Actual equipped school");
                }
                j.StartTestRun();wardrobe=Wardrobe.Starter(form);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                Need(Form==form,"Actual constructor/player origin");
                var boss=Guardian??throw new InvalidOperationException("Actual guardian missing");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                // Keep health far above the actual boss signature gate;
                // geometry and damage below still use the real live actor.
                boss.Hp=boss.Max=100000;
                body.Position=boss.Home+Vector3.Back*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);
                time=10+40*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&ClearTownPath(body.Position,boss.A.Pos),"Actual grounded clear exchange lane");
                if(active)
                {
                    Need(j.ResurreccionUnlocked,"Actual Arrancar release eligibility");
                    release.Land(true,false,false,false);ActivateRelease();TickRelease(.5f);
                    Need(Released&&player.RegaliaFx is {Ending:false},"Actual release committed");
                }
                bool claw=active&&school=="Blue Prowler";
                Need(PanteraBasicClaw==claw,"Actual visible weapon owner");
                int beforeHp=boss.Hp;float beforeLife=life,beforeSP=energy;
                boss.ParriedUntil=0;boss.NextPunish=boss.LaunchReady=0;
                if(playerAttacks)
                {
                    ClearAudio();
                    Need(!StartExchange(boss,1,body.Position,true)&&exchange==null,"Blocked non-staggered exchange");
                    Silent();Need(energy==beforeSP&&boss.Hp==beforeHp&&boss.NextPunish==0,"Blocked exchange untouched");
                    // Staged *existing* stagger eligibility for a controlled
                    // audio test; real parry/input reverse is separately
                    // covered by AirReverseCheck. Native StartExchange
                    // still checks the real world collision and all gates.
                    boss.ParriedUntil=time+1.15f;
                }
                ClearAudio();
                float start=time;
                Need(StartExchange(boss,1,body.Position,playerAttacks)&&exchange is { },"Actual accepted exchange");
                var e=exchange!;
                Need(e.Start==start&&e.PlayerAttacks==playerAttacks&&e.Path.Top>body.Position.Y+6&&
                    energy==beforeSP&&(playerAttacks?boss.NextPunish==time+5:boss.LaunchReady==time+6),
                    "Original launch path, cost and cooldown");
                Verify(Voice.Impact,.84f,-6);
                if(interrupt)
                {
                    // A real obstruction introduced AFTER native admission,
                    // as ordinary world geometry can change during pursuit.
                    // Its actual ray/capsule sweep ends the launch before
                    // first impact; do not set any launch/contact flags.
                    var obstacle=new StaticBody3D{Position=e.Victim+Vector3.Up*2.8f};
                    obstacle.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(8,.35f,8)}});
                    AddChild(obstacle);await Frames(3);
                    for(int i=0;i<45&&exchange==e;i++)
                    {
                        await Frames(1);time+=dt;var motion=Vector3.Zero;
                        ClearAudio();MoveExchange(dt,ref motion);
                        Need(PhysicalContacts().Length==0,"No physical contact in interrupted rise");
                        if(exchange!=e)break;
                        body.Velocity=motion;body.MoveAndSlide();
                        ClearAudio();ResolveExchange();
                        Need(e.Contacts==0&&PhysicalContacts().Length==0,"Native blocked path cannot emit accepted physical cue");
                    }
                    Need(exchange==null&&e.Contacts==0&&boss.Hp==beforeHp&&life==beforeLife,
                        "Actual obstruction interrupted accepted launch before any HP loss");
                    obstacle.QueueFree();await Frames(3);interruptions++;sample++;continue;
                }
                var step=baseline||!playerAttacks||form==1?(Voice.FlashStep,1.26f,-5f):form switch
                {
                    2=>(Voice.StepReishi,1.26f,-7f),
                    3=>(Voice.StepSonido,1.26f*.94f,-6.5f),
                    4=>(Voice.StepBringer,1.26f*.96f,-3.75f),
                    _=>(Voice.StepSonido,1.26f*1.02f,-6.5f)
                };
                Voice weapon=baseline||!playerAttacks?Voice.Slash:form switch
                {
                    2=>Voice.BasicBow,3=>Voice.BasicClaw,4=>Voice.BasicFist,
                    5 when claw=>Voice.BasicClaw,_=>Voice.Slash
                };
                int stepCount=0,windCount=0,landingCount=0,contactCount=0;
                for(int i=0;i<160&&exchange==e;i++)
                {
                    await Frames(1);time+=dt;
                    bool didStep=e.Stepped;int winds=e.Windups,contacts=e.Contacts;bool landed=e.Landed;
                    var motion=Vector3.Zero;
                    ClearAudio();MoveExchange(dt,ref motion);
                    if(!didStep&&e.Stepped)
                    {
                        Need(winds==e.Windups&&time-e.Start>=LaunchProgress.StepStart&&time-e.Start<LaunchProgress.StepStart+dt+.001f,
                            "Exact existing pursuit beat");
                        Verify(step.Item1,step.Item2,step.Item3);stepCount++;
                    }
                    else if(e.Windups>winds)
                    {
                        float due=e.Windups switch{1=>.35f,2=>.62f,_=>.88f};
                        Need(e.Windups==winds+1&&time-e.Start>=due&&time-e.Start<due+dt+.001f&&
                            (!playerAttacks||player.AirStrike&&player.StrikeStep==e.Windups),
                            "Exact existing native aerial attack animation beat");
                        Verify(weapon,e.Windups==3?.78f:1.2f,-8);windCount++;
                    }
                    else Silent();
                    if(exchange!=e)break;
                    body.Velocity=motion;body.MoveAndSlide();
                    int hp=boss.Hp;float playerHp=life;
                    ClearAudio();ResolveExchange();
                    if(e.Contacts>contacts)
                    {
                        Need(e.Contacts==contacts+1&&(playerAttacks?boss.Hp<hp:life<playerHp),"Actual live exchange contact");
                        float due=e.Contacts switch{1=>LaunchProgress.First,2=>LaunchProgress.Second,_=>LaunchProgress.Smash};
                        Need(time-e.Start>=due&&time-e.Start<due+dt+.001f,"Actual original primary contact boundary");
                        if(playerAttacks)
                        {
                            int family=form switch{2=>1,3=>2,4=>3,5 when claw=>2,_=>0};
                            VerifyPlayerContact(family,e.Contacts);
                        }
                        else
                        {
                            Need(PhysicalContacts().Length==0,"Hostile exchange never owns player weapon");
                            var hurt=pool.Where(p=>p.Stream is AudioStreamWav wav&&
                                wav.Data.AsSpan().SequenceEqual(bank[new(Voice.Impact,false,false,false,0)])&&
                                Mathf.IsEqualApprox(p.PitchScale,1f)&&Mathf.IsEqualApprox(p.VolumeDb,-5f)).ToArray();
                            Need(hurt.Length==1,"Original actual independent hostile Hurt");
                        }
                        contactCount++;
                    }
                    else Need(PhysicalContacts().Length==0,"No invented contact in noncontact frames");
                    if(!landed&&e.Landed)
                    {
                        Verify(Voice.Impact,.58f,-3);landingCount++;
                    }
                    player.Pose(time,dt,false);
                }
                Need(exchange==null&&e.Contacts==3&&e.Landed&&stepCount==1&&windCount==3&&landingCount==1&&contactCount==3&&
                    (playerAttacks?boss.Hp<beforeHp&&life==beforeLife:life<beforeLife&&boss.Hp==beforeHp)&&
                    (playerAttacks?boss.NextPunish==start+5:boss.LaunchReady==start+6)&&j.Cleared==1,"Actual completed launch: original 3 contacts, one landing and cooldown");
                GD.Print($"AIR EXCHANGE AUDIO {label} seek={step.Item1} weapon={weapon} step=1 windups=3 contacts=3 landing=1 " +
                    $"damage={beforeHp-boss.Hp} lifeLoss={beforeLife-life:F2} start={start:F2} end={time:F2}");
                sample++;
            }
            Need(sample==9&&interruptions==1&&streamIds.Count==(baseline?3:9),"Actual all route/stage/hostile/interruption coverage");
            Need(contactBaseline?positiveContacts==0&&contactIds.Count==0:positiveContacts==21&&contactIds.Count==4,
                "All 21 actual local primary contacts and four exact physical prewarms, or old silent contacts");
            GD.Print($"AIR EXCHANGE AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE contacts={(contactBaseline?"OLD SILENT":"EXACT NEW")} player={positiveContacts} material={contactIds.Count} interruption={interruptions}");
        }
        catch(Exception ex){GD.PushError(label+" "+ex);exit=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio))
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();await Frames(5);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Actual owned voice pool not retired");exit=1;}
            }
            GetTree().Quit(exit);
        }
    }
}

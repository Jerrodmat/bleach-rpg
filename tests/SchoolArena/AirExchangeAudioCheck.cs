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
            int sample=0;
            foreach(var (form,school,active,playerAttacks) in new (int,string,bool,bool)[]{
                (1,"",false,true),(2,"",false,true),(3,"",false,true),(4,"",false,true),
                (5,"Blue Prowler",false,true),(5,"Blue Prowler",true,true),(5,"Flood Shark",true,true),
                (2,"",false,false)})
            {
                label=$"origin {form}/{school}/{active}/{playerAttacks}";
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
                        contactCount++;
                    }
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
            Need(sample==8&&streamIds.Count==(baseline?3:9),"Actual all route/stage/hostile coverage");
            GD.Print($"AIR EXCHANGE AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE");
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

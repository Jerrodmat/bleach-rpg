using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class PanteraAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pantera-audio-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated pantera-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckPanteraAudio();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckPanteraAudio()
    {
        int exitCode=0;
        const int targetHp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool acceptedBlade=!baseline&&!OS.GetCmdlineUserArgs().Contains("legacy-contact");
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static string Sha(byte[] raw)=>Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            byte[] bankFile=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            Need(Sha(bankFile)=="16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned V3 bank");
            using var input=new MemoryStream(bankFile,false);
            Need(InkSoundBank.TryReadCinematic(input,out var bank)&&bank.Count==290,"Actual V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing eight-voice pool");
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            void Silent()=>Need(Cues().Length==0,"Blocked/whiff/early contact emitted another cue");
            var streams=new System.Collections.Generic.Dictionary<Voice,ulong>();
            void Verify(Voice v,float pitch,float gain,string label)
            {
                var active=Cues();Need(active.Length==1,"Exactly one accepted sound owner "+label);
                var clip=active[0].Stream as AudioStreamWav;
                Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    (acceptedBlade&&v==Voice.Impact?Sha(clip.Data)==
                        "cba5729556022f0cb96e7046fbb3e8c6095fc1dfc1bcc0349572cb4d99d016ba":
                        clip.Data.AsSpan().SequenceEqual(bank[new(v,false,false,false,0)]))&&
                    Mathf.IsEqualApprox(active[0].PitchScale,pitch)&&Mathf.IsEqualApprox(active[0].VolumeDb,gain),
                    "Exact material/pitch/gain "+label);
                ulong id=clip!.GetInstanceId();
                if(streams.TryGetValue(v,out ulong old))Need(id==old,"Prewarmed material rebuilt");
                else streams[v]=id;
            }
            Voice Wind(bool claw)=>claw&&!baseline?Voice.BasicClaw:Voice.Slash;
            Voice Hit(bool claw)=>claw&&!baseline?Voice.BasicClawImpact:Voice.Impact;
            int tested=0;
            foreach(string key in new[]{"Blue Prowler","Sky Panther","Flood Shark"})
            {
                string file=ProjectSettings.GlobalizePath("user://pantera-audio-"+tested+".json");
                File.WriteAllText(file,"""
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                     "Cleared":3,"Remembered":7,"Uses":[26,2,2,2]}
                    """);
                j=Journey.Load(file);
                Need(j.Route==5&&j.ResurreccionUnlocked&&j.SegundaEtapa&&j.EquipTalent(Talent.None),"Actual Arrancar profile");
                int index=Array.FindIndex(j.Schools,s=>s.Name==key);
                Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name==key,"Actual equipped "+key);
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(tested==0)SetupNetwork();
                await Frames(4);
                var foe=foes[2];var origin=new Vector3(0,0,-10);
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                var axis=axes.First(a=>ClearTownPath(origin,origin+a*3.4f));
                foreach(var f in foes.Where(f=>f!=foe)){f.Hp=0;f.A.Root.Hide();}
                foe.Hp=foe.Max=targetHp;foe.A.Root.Show();
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                for(int i=0;i<12&&!body.IsOnFloor();i++)
                {
                    await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();
                }
                Need(body.IsOnFloor(),"Actual grounded basic lane");
                origin=body.Position;
                bool isPantera=key!="Flood Shark";
                void ResetBout()
                {
                    ResetFlow();time+=15;
                    guard=false;ward=dodge=dash=recovery=0;life=MaxLife;energy=100;
                    body.Velocity=Vector3.Zero;body.Position=origin;body.ResetPhysicsInterpolation();
                    foe.Recover();ClearWarning(foe);foe.ClearArt();foe.Hp=foe.Max=targetHp;
                    foe.A.Pos=origin+axis*2.2f;foe.A.Root.Show();
                    focus=foe;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                    Need(!Friendly(foe)&&!Shielded(foe)&&ClearTownPath(body.Position,foe.A.Pos),"Actual melee lane");
                }
                void Bout(bool claw,int count,string label)
                {
                    ResetBout();
                    for(int step=1;step<=count;step++)
                    {
                        ClearAudio();float start=time;int before=foe.Hp;
                        Attack(0);
                        var beat=AttackBeat.For(5,step);var hit=pending;
                        Need(hit!=null&&hit.Step==step&&flow.Step==step&&!flow.Aerial&&foe.Hp==before&&
                            hit.At==start+beat.Contact&&Mathf.IsEqualApprox(recovery,beat.Recovery),
                            "Actual unchanged authored windup clock "+label+"/"+step);
                        Verify(Wind(claw),step==3?.88f:1.1f,-7,label+" windup "+step);
                        ClearAudio();Attack(0);Silent();
                        Need(foe.Hp==before&&pending==hit,"Blocked recovery changed pending hit");
                        time=hit!.At-.02f;Contact();Silent();
                        Need(foe.Hp==before&&pending==hit,"Early sample was not contact");
                        int rank=j.Rank(Discipline.Zanjutsu),uses=j.Count(Discipline.Zanjutsu);
                        time=hit.At;Contact();
                        Need(pending==null&&foe.Hp<before&&j.Count(Discipline.Zanjutsu)==uses+1&&
                            j.Rank(Discipline.Zanjutsu)==rank,"Actual live contact; no unrelated mastery cue");
                        Verify(Hit(claw),step==3?.78f:1.1f,-9,label+" contact "+step);
                        ClearAudio();Contact();Silent();
                        // Advance to the original recovery boundary (outside
                        // the pending hit, inside the normal combo window).
                        time=start+beat.Recovery+.001f;recovery=0;
                    }
                    GD.Print($"PANTERA AUDIO {key}/{label} steps={count} damage={targetHp-foe.Hp} claw={claw}");
                }
                Bout(false,1,"sealed");
                release.Land(true,false,false,false);ActivateRelease();TickRelease(.5f);
                Need(Released&&player.RegaliaFx is {Ending:false} baseFx&&baseFx.Stage==Manifestation.Resurreccion&&
                    baseFx.PanteraClawsActive==isPantera,"Actual base release claw ownership");
                Bout(isPantera,isPantera?3:1,"Resurreccion");
                ActivateRelease();TickRelease(.5f);
                Need(Released&&release.Segunda&&player.RegaliaFx is {Ending:false} peakFx&&peakFx.Stage==Manifestation.Segunda&&
                    peakFx.PanteraClawsActive==isPantera,"Actual peak release claw ownership");
                Bout(isPantera,isPantera?3:1,"Segunda");
                if(isPantera)
                {
                    ResetBout();ClearAudio();int hp=foe.Hp;Attack(0);
                    var miss=pending;Need(miss!=null,"Real missed attack was not queued");
                    Verify(Wind(true),1.1f,-7,"claw whiff startup");
                    foe.A.Pos=origin+axis*8;
                    ClearAudio();time=miss!.At;Contact();Silent();
                    Need(pending==null&&foe.Hp==hp,"Whiff generated damage/contact");
                    ResetBout();ClearAudio();Attack(0);
                    var fold=pending;Need(fold!=null,"Fold-boundary swing absent");
                    Verify(Wind(true),1.1f,-7,"claw before fold");
                    // True release expiry, not a fake visual toggle; actual
                    // contact should follow the now inactive claw owner.
                    TickRelease(ReleaseState.Duration);
                    Need(!Released&&player.RegaliaFx is {Ending:true,PanteraClawsOwned:true,PanteraClawsActive:false},
                        "Actual claw became inactive on release expiry");
                    ClearAudio();time=fold!.At;hp=foe.Hp;Contact();
                    Need(pending==null&&foe.Hp<hp,"Actual fold-boundary contact");
                    Verify(Voice.Impact,1.1f,-9,"sealed fold contact");
                    TickRelease(1f);
                    Need(player.RegaliaFx==null,"Actual fold completed");
                    Bout(false,1,"after fold");
                }
                tested++;
            }
            Need(tested==3&&streams.Count==(baseline?2:4),"Real two Pantera schools and nonclaw control");
            GD.Print($"PANTERA AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE base/peak/sealed/fold, actual 3-hit timing, whiff/blocked, nonclaw control.");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed after native drain");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class GuardianPressureAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-pressure-audio-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated guardian-pressure-audio-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(CheckGuardianPressureAudio).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckGuardianPressureAudio()
    {
        const float dt=1f/60f;int exitCode=0;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool projectileBaseline=baseline||OS.GetCmdlineUserArgs().Contains("projectile-baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            byte[] bankBytes=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            Need(Sha(bankBytes)=="16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact V3 bank");
            using var input=new MemoryStream(bankBytes,false);
            Need(InkSoundBank.TryReadCinematic(input,out var bank)&&bank.Count==290,"Actual V3 bank parse");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing pool size");
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            void Silent()=>Need(Cues().Length==0,"Uncommitted or ongoing tell emitted an extra cue");
            bool Match(AudioStreamPlayer p,Voice v,float pitch,float gain)=>
                p.Stream is AudioStreamWav wav&&wav.MixRate==44100&&!wav.Stereo&&
                wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                wav.Data.AsSpan().SequenceEqual(bank[new(v,false,false,false,0)])&&
                Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,gain);
            string[] projectileHashes=[
                "98cea81f28065c2c601c30b640561bb5f9e4ca01e0f0737065e280e9854932a5",
                "0ba1d45281d811cdc0d5e417df11ff8ff79969c53641e3c0c62c4f52a0bebacc",
                "3ffa4dd2cd7442451f58136564a81f2ea14c6e4741dc05a20aecf2a777e66a7c"];
            float[] projectileDurations=[.30f,.36f,.54f];
            ulong[] projectileIds=new ulong[3];
            bool MatchesProjectile(AudioStreamPlayer p,int family)
            {
                if(projectileBaseline)return Match(p,Voice.Impact,.95f,-6);
                if(p.Stream is not AudioStreamWav clip||clip.MixRate!=44100||clip.Stereo||
                    clip.Format!=AudioStreamWav.FormatEnum.Format16Bits||
                    Sha(clip.Data)!=projectileHashes[family]||
                    !Mathf.IsEqualApprox(clip.Data.Length/88200f,projectileDurations[family])||
                    !Mathf.IsEqualApprox(p.PitchScale,.95f)||!Mathf.IsEqualApprox(p.VolumeDb,-6))return false;
                ulong identity=clip.GetInstanceId();
                Need(projectileIds[family]==0||projectileIds[family]==identity,"Prewarmed discharge resource rebuilt");
                projectileIds[family]=identity;
                return true;
            }
            var expected=new[]{GuardianMove.Rain,GuardianMove.Binding,GuardianMove.Tremor};
            var normal=new[]{GuardianMove.Repulse,GuardianMove.DrawCut,GuardianMove.Bite};
            string[] hash={
                "2df3e3c8ce3d1182c98bd5b5963cebd696ae863fe8fe5c73c7a26a72ab0d0fa5",
                "1729a74e394e2910cd3a8da05f4bb6a5212dc7613b798cf81ef0f724974e0280",
                "d19c7895848fec7c84bb6b01ad843b862a213844b72641716c32654c6a287f4f"
            };
            float[] gains={-10.25f,-11.5f,-11.25f},durations={1.08f,1.11f,1.13f};
            ulong[] tellIds=new ulong[3];
            for(int realm=0;realm<3;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://guard-pressure-"+realm+".json");
                var progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray();
                var clues=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray();
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,
                    Realm=realm,Cleared=realm,Examined=clues,Progress=progress,
                    Uses=new[]{2,2,2,2}
                }));
                j=Journey.Load(file);
                Need(j.Realm==realm&&j.BossReady,"Actual guardian-ready realm "+realm);
                j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();
                if(realm==0)SetupNetwork();await Frames(4);
                var foe=Guardian??throw new InvalidOperationException("Missing actual guardian");
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                void ResetCase()
                {
                    ResetFlow();release=new();EndRegalia();
                    foe.ClearArt();foe.Recover();ClearWarning(foe);
                    foe.A.Pos=foe.Home;foe.Hp=foe.Max;
                    body.Position=foe.Home+Vector3.Back*2.4f;
                    body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    focus=foe;time+=15;life=MaxLife;energy=100;
                    guard=false;dodge=dash=ward=recovery=evadeUntil=0;
                    foe.Delay=0;foe.NextArt=time+100;Array.Clear(cooldown);
                    Need(Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"Actual close guardian lane");
                    ClearAudio();
                }
                void Tick(){time+=dt;TickFoe(foe,dt);}
                float oldPitch=realm==2?.68f:1.22f;
                ResetCase();Tick();
                Need(foe.Mind.Turns==1&&foe.AttackPlan.Move==normal[realm]&&
                    Cues().Length==1&&Match(Cues()[0],Voice.Chime,oldPitch,-8),
                    "Ordinary nonpressure tell changed "+realm);
                for(int test=0;test<2;test++)
                {
                    bool inside=test==0;
                    ResetCase();
                    // Real guard observation while actual recovery expires,
                    // not injection of a plan, pressure counter or attack.
                    guard=true;foe.Delay=.58f;
                    for(int frame=0;frame<29;frame++)
                    {Tick();Need(foe.Mind.Turns==0&&foe.Windup<=0,"Early guard response");Silent();}
                    Need(foe.Mind.Blocking>=.45f&&foe.Delay>0,"Observed actual held guard during blocked commit");
                    int waiting=0;
                    while(foe.Windup<=0&&waiting++<20){Tick();if(foe.Windup<=0)Silent();}
                    var attack=foe.AttackPlan;
                    Need(waiting<20&&foe.Mind.Turns==1&&attack.Move==expected[realm]&&
                        attack.GuardPressure&&foe.Warning!=null&&Mathf.IsEqualApprox(foe.Windup,attack.Tell),
                        "Actual pressure plan, original committed clock");
                    var owner=Cues();Need(owner.Length==1,"Exactly one actual pressure tell");
                    var stream=owner[0].Stream as AudioStreamWav;
                    Need(stream!=null&&stream.MixRate==44100&&!stream.Stereo&&
                        stream.Format==AudioStreamWav.FormatEnum.Format16Bits,"Actual tell stream");
                    if(baseline)Need(Match(owner[0],Voice.Chime,oldPitch,-8),"Actual original Kido tell");
                    else
                    {
                        Need(Sha(stream!.Data)==hash[realm]&&Mathf.IsEqualApprox(owner[0].PitchScale,1)&&
                            Mathf.IsEqualApprox(owner[0].VolumeDb,gains[realm])&&
                            Mathf.Abs(stream.Data.Length/88200f-durations[realm])<.001f&&
                            durations[realm]<attack.Tell-.10f&&durations[realm]>attack.Tell-.17f,
                            "Exact non-contact pressure PCM duration / gain");
                        // Actual protected playback remains when ordinary
                        // transients saturate the existing fixed pool.
                        for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1f,-11f);
                        Need(owner[0].Stream==stream&&owner[0].Playing&&pool.Length==8,"Pressure tell lost under ordinary burst");
                    }
                    ulong id=stream!.GetInstanceId();
                    Need(tellIds[realm]==0||tellIds[realm]==id,"Prewarmed warning rebuilt");
                    tellIds[realm]=id;
                    ClearAudio();
                    var mark=foe.Mark;var axis=foe.StrikeAxis;
                    if(!inside)
                    {
                        // Real geometric escape: step aside from Rain/Seal;
                        // regain vertical clearance over the Tremor shock.
                        var side=axis.Cross(Vector3.Up);
                        Vector3 next=realm==2?body.Position+Vector3.Up*1.2f:
                            mark+side*(attack.Width+.5f);
                        if(!ClearTownPath(foe.A.Pos,next)&&realm!=2)next=mark-side*(attack.Width+.5f);
                        body.Position=next;body.ResetPhysicsInterpolation();
                    }
                    Need(ClearTownPath(foe.A.Pos,body.Position)&&GuardianThreat(foe,body.Position)==inside,
                        "Actual committed pressure hit/escape geometry");
                    float hp=life,sp=energy;
                    int ticks=0;
                    while(foe.Windup>0&&ticks++<120)
                    {
                        Need(mark==foe.Mark&&axis==foe.StrikeAxis,"Pressure tell retargeted");
                        Tick();if(foe.Windup>0)Silent();
                    }
                    Need(ticks<120&&Mathf.Abs(ticks*dt-attack.Tell)<=dt+.001f&&foe.Warning==null,
                        "Original tell duration / retirement");
                    var impact=Cues();Need(impact.Length==(inside?2:1)&&
                        impact.Count(p=>realm==0?MatchesProjectile(p,2):Match(p,realm==1?Voice.Slash:Voice.Impact,.95f,-6))==1,
                        "Actual Rain discharge or unchanged other realm impact owner");
                    if(inside)
                    {
                        Need(impact.Count(p=>Match(p,Voice.Clash,1,-5))==1&&life<hp&&
                            Mathf.IsEqualApprox(energy,sp-35)&&foe.OpenUntil<=time,
                            "Actual guarded contact, unchanged strain and impact");
                    }
                    else Need(Mathf.IsEqualApprox(life,hp)&&Mathf.IsEqualApprox(energy,sp)&&foe.OpenUntil>time,
                        "Real escape did not harm or strain guard");
                    GD.Print($"GUARD PRESSURE AUDIO {realm}/{attack.Move} inside={inside} tell={attack.Tell:F2} "+
                        $"damage={hp-life:F2} SP={sp-energy:F2} one owner; blocked and no replay");
                }
                if(realm==0)
                {
                    // Two actual paired guardian sequences, first Arrow
                    // then next Volley. One hit and one geometric escape
                    // for each. No injected attack plans or mind turns.
                    for(int sequence=0;sequence<2;sequence++)
                    {
                        ResetCase();
                        body.Position=foe.Home+Vector3.Back*8;
                        body.ResetPhysicsInterpolation();
                        foe.Delay=.16f;
                        for(int frame=0;frame<4;frame++)
                        {
                            Tick();Need(foe.Mind.Turns==0&&foe.Windup<=0,"Existing recovery blocks projectile");
                            Silent();
                        }
                        for(int family=0;family<2;family++)
                        {
                            bool inside=family==sequence;
                            int wait=0;
                            while(foe.Windup<=0&&wait++<300)
                            {Tick();if(foe.Windup<=0)Silent();}
                            var plan=foe.AttackPlan;
                            Need(wait<300&&foe.Mind.Turns==family+1&&foe.Windup==plan.Tell&&
                                plan.Move==(family==0?GuardianMove.Arrow:GuardianMove.Volley)&&
                                foe.Warning!=null&&GuardianThreat(foe,body.Position)&&ClearTownPath(foe.A.Pos,body.Position),
                                "Actual guardian arrow then volley commitments");
                            Need(Cues().Length==1&&Match(Cues()[0],Voice.Chime,1.22f,-8),
                                "Ordinary bow warning unchanged");
                            var mark=foe.Mark;var axis=foe.StrikeAxis;
                            if(!inside)
                            {
                                // Midpoint between the simultaneous lanes is
                                // safe for either shape; never simulated dodge.
                                var side=axis.Cross(Vector3.Up);Vector3 origin=body.Position;
                                var next=origin+side*1.8f;
                                if(!ClearTownPath(foe.A.Pos,next))next=origin-side*1.8f;
                                body.Position=next;body.ResetPhysicsInterpolation();
                            }
                            Need(GuardianThreat(foe,body.Position)==inside&&ClearTownPath(foe.A.Pos,body.Position),
                                "Actual arrow/volley shape geometry");
                            ClearAudio();
                            float hp=life,sp=energy;
                            int ticks=0;
                            while(foe.Windup>0&&ticks++<120)
                            {
                                Need(mark==foe.Mark&&axis==foe.StrikeAxis,"No retarget");
                                Tick();if(foe.Windup>0)Silent();
                            }
                            Need(ticks<120&&foe.Warning==null&&Mathf.Abs(ticks*dt-plan.Tell)<=dt+.001f,
                                "Original projectile duration / retirement");
                            var cues=Cues();
                            Need(cues.Length==(inside?2:1)&&cues.Count(p=>MatchesProjectile(p,family))==1,
                                "One actual committed projectile/discharge owner");
                            if(inside)Need(cues.Count(p=>Match(p,Voice.Impact,1,-5))==1&&life<hp&&
                                energy==sp&&foe.OpenUntil<=time,"Existing actual body hit; no extra damage or SP");
                            else Need(life==hp&&energy==sp&&foe.OpenUntil>time,
                                "Real sidestep no damage and original punish");
                            GD.Print($"GUARDIAN PROJECTILE {plan.Move} inside={inside} tell={plan.Tell:F2} damage={hp-life:F2} SP={sp-energy:F2}");
                            ClearAudio();
                            if(family==0)
                            {
                                // Return to a clear firing lane, then let real
                                // recovery/reposition/next commitment run.
                                body.Position=foe.A.Pos+Vector3.Back*8;
                                body.ResetPhysicsInterpolation();
                                Need(ClearTownPath(foe.A.Pos,body.Position),"Next live clear firing lane");
                            }
                        }
                    }
                    // A genuinely cancelled existing projectile warning
                    // cannot reach or replay its discharge.
                    ResetCase();body.Position=foe.Home+Vector3.Back*8;
                    body.ResetPhysicsInterpolation();Tick();
                    Need(foe.AttackPlan.Move==GuardianMove.Arrow&&foe.Warning!=null&&foe.Windup>0,
                        "Actual cancellable projectile");
                    ClearAudio();ClearWarning(foe);foe.Delay=10;
                    float preserved=life;
                    for(int i=0;i<90;i++){Tick();Silent();}
                    Need(life==preserved&&foe.Windup<=0&&foe.Warning==null,"Cancelled arrow remains silent");
                }
            }
            Need(projectileBaseline||projectileIds.All(id=>id!=0)&&projectileIds.Distinct().Count()==3,
                "Three actual distinct prewarmed projectile discharges");
            GD.Print($"GUARD PRESSURE AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE 3 controls / 6 guarded-hit or escape.");
            GD.Print($"GUARDIAN PROJECTILE AUDIO {(projectileBaseline?"BASELINE":"NATIVE")} COMPLETE Arrow/Volley/Rain paired hit/escape and blocked/cancelled.");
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

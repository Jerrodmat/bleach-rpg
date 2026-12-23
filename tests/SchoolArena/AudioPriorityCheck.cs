using Godot;
using System;
using System.IO;
using System.Linq;
using System.Buffers.Binary;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class AudioPriorityCheck : Node
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/audio-priority-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated headless audio-priority-test profile.");GetTree().Quit(1);return;}
        Callable.From(Run).CallDeferred();
    }

    static void Need(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }

    // A deterministic, same-start dry PCM estimate at the real current
    // per-voice gain/pitch. This checks the representative burst only,
    // NOT the device mixer, arbitrary phase offsets or world/music buses.
    static float DryPeak(AudioStreamPlayer[] pool)
    {
        const int rate=44100;
        var mix=new float[rate*2];
        foreach(var voice in pool.Where(p=>p.Playing))
        {
            Need(voice.Stream is AudioStreamWav,"Actual burst stream not PCM");
            var wav=(AudioStreamWav)voice.Stream!;
            Need(wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&wav.MixRate==rate&&!wav.Stereo,"V3 PCM format changed");
            var bytes=wav.Data;
            int samples=bytes.Length/2;
            float gain=Mathf.Pow(10f,voice.VolumeDb/20f);
            for(int j=0;j<mix.Length;j++)
            {
                float pos=j*voice.PitchScale;
                int at=(int)pos;
                if(at>=samples)break;
                float a=BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(at*2,2))/32768f;
                float b=at+1<samples?BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan((at+1)*2,2))/32768f:0;
                mix[j]+=Mathf.Lerp(a,b,pos-at)*gain;
            }
        }
        return mix.Max(v=>Mathf.Abs(v));
    }

    async void Run()
    {
        ProceduralAnimeAudio? audio=null;
        int exitCode=0;
        try
        {
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            using var file=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"),false);
            Need(InkSoundBank.TryReadCinematic(file,out var bank)&&bank.Count==290,"Actual V3 bank unavailable");
            audio=new ProceduralAnimeAudio();
            AddChild(audio);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Pool capacity changed");
            bool Owns(AudioStreamPlayer p,Voice v,bool peak=false,bool release=false)=>
                p.Stream is AudioStreamWav s&&s.Data.AsSpan().SequenceEqual(bank[new(v,peak,release,false,0)]);
            void Live(AudioStreamPlayer p,Voice v,bool peak=false,bool release=false)
            {Need(p.Playing&&Owns(p,v,peak,release),"Actual native playback/PCM absent: "+v);}

            // Same 1.217s hostile cue and .94s peak release used by the
            // actual combat routes. Four basic pairs can fit before charge
            // completion; stress same-frame dispatch without faking Playing.
            audio.Play(AnimeSfxKind.CeroCharge,.60f,-7.5f);
            audio.PlaySchoolSignature("Night Arc",true,true,false);
            Live(pool[0],Voice.Charge);Live(pool[1],Voice.Getsuga,true,true);
            ulong charge=pool[0].Stream!.GetInstanceId(),release=pool[1].Stream!.GetInstanceId();
            float chargeGain=pool[0].VolumeDb,releaseGain=pool[1].VolumeDb;
            void Protected()
            {
                Live(pool[0],Voice.Charge);Live(pool[1],Voice.Getsuga,true,true);
                Need(pool[0].Stream!.GetInstanceId()==charge&&pool[1].Stream!.GetInstanceId()==release&&
                    Mathf.IsEqualApprox(pool[0].VolumeDb,chargeGain)&&Mathf.IsEqualApprox(pool[1].VolumeDb,releaseGain)&&
                    Mathf.IsEqualApprox(pool[0].PitchScale,.60f)&&Mathf.IsEqualApprox(pool[1].PitchScale,1f),
                    "Protected cue stream, pitch or gain changed");
            }
            for(int step=1;step<=3;step++)
            {
                audio.PlayBasicWindup(4,step);audio.PlayBasicContact(4,step);
            }
            Need(pool.All(p=>p.Playing),"Dummy driver must actually report queued/playing voices");
            Protected();
            float fresh=DryPeak(pool);
            Need(fresh<.98f,"Representative dry eight-voice PCM estimate clipped");
            audio.Play(AnimeSfxKind.ShunpoZip);
            if(baseline)
            {
                Live(pool[0],Voice.FlashStep);
                audio.Play(AnimeSfxKind.KidoChime,1,-10);
                Live(pool[1],Voice.Chime);
                GD.Print("AUDIO PRIORITY BASELINE both committed cues overwritten at cursor wrap");
                return; // The common finally drains native audio before exit.
            }

            // Ninth dispatch at true saturation replaces the oldest
            // ordinary voice, not either committed cue.
            Live(pool[2],Voice.FlashStep);Protected();
            audio.Play(AnimeSfxKind.KidoChime,1,-10);
            Live(pool[3],Voice.Chime);Protected();
            for(int i=0;i<4;i++)
            {
                audio.PlayBasicWindup(4,1);Protected();
                audio.PlayBasicContact(4,1);Protected();
            }
            float saturated=DryPeak(pool);
            Need(saturated<.98f,"Representative dry burst with recycled transients clipped");
            // A stopped slot still owns its old Stream resource. It must
            // be reused ahead of an occupied voice and clear old metadata.
            pool[5].Stop();
            Need(!pool[5].Playing&&pool[5].Stream!=null,"Idle stale-stream branch absent");
            audio.Play(AnimeSfxKind.KidoChime,1,-10);
            Live(pool[5],Voice.Chime);Protected();
            pool[0].Stop();
            audio.PlayBasicWindup(4,1);
            Live(pool[0],Voice.BasicFist);
            Live(pool[1],Voice.Getsuga,true,true);
            Need(pool.Length==8&&audio.GetChildCount()==8,"Voice cap grew");
            GD.Print($"AUDIO PRIORITY PASS actual protected=2 repeated burst, idle reuse, dry representative peaks={fresh:F4}/{saturated:F4}, voices=8");

            // Explicit pathological all-protected rule. This is a policy
            // stress, not a representative acoustic mix assertion.
            foreach(var p in pool){p.Stop();p.Stream=null;}
            for(int i=0;i<pool.Length;i++)audio.Play(AnimeSfxKind.BankaiBurst);
            Need(pool.All(p=>p.Playing&&Owns(p,Voice.Release)),"All-protected ceiling not exercised");
            audio.PlayBasicWindup(4,1);
            Need(pool.All(p=>p.Playing&&Owns(p,Voice.Release)),"Ordinary cue cut a fully protected ceiling");
            audio.Play(AnimeSfxKind.CeroCharge,.60f,-7.5f);
            Need(pool.Count(p=>p.Playing&&Owns(p,Voice.Charge))==1&&
                pool.Count(p=>p.Playing&&Owns(p,Voice.Release))==7,"New committed cue exceeded/repeated ceiling");
            GD.Print("AUDIO PRIORITY NATIVE COMPLETE protected burst + idle reuse + bounded overflow policy");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(audio!=null&&GodotObject.IsInstanceValid(audio))
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                // Godot #76745: Stop queues a server-side fade/deletion;
                // same-frame process exit may retain native playback refs.
                // All assertions above stay synchronous and unchanged.
                // Drain real process frames and wall time AFTER the stress.
                ulong began=Time.GetTicksMsec();
                int frames=0;
                do
                {
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    frames++;
                }while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio))
                {GD.PushError("Owned audio pool not freed after native drain.");exitCode=1;}
                else GD.Print("AUDIO PRIORITY owned pool freed after native playback drain");
            }
            GetTree().Quit(exitCode);
        }
    }
}

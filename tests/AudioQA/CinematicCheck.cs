using System.Numerics;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

internal static class CinematicCheck
{
    readonly record struct Measure(float Seconds,float Peak,float Rms,int MaxDelta,float OnsetMs,float PeakMs,
        double Early30,double Quarter1,double TailHalf,double Centroid,double Low);
    static void Need(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static float Db(float x)=>20*MathF.Log10(MathF.Max(x,1e-9f));
    static short Sample(byte[] pcm,int i)=>(short)(pcm[i*2]|pcm[i*2+1]<<8);
    static Measure Analyze(byte[] pcm,bool spectra=false)
    {
        int n=pcm.Length/2;int max=0,previous=0,delta=0,peakAt=0,onset=-1;
        double sum=0,early=0,q1=0,tail=0;
        Need(n>0&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Cinematic endpoints");
        for(int i=0;i<n;i++)
        {
            int s=Sample(pcm,i),abs=Math.Abs(s);delta=Math.Max(delta,Math.Abs(s-previous));previous=s;
            if(abs>max){max=abs;peakAt=i;}
            if(abs>=2458&&onset<0)onset=i;
            double e=(double)s*s;sum+=e;
            if(i<1323)early+=e;if(i<n/4)q1+=e;if(i>=n/2)tail+=e;
        }
        Need(sum>0,"Cinematic clip silent");
        double centroid=0,low=0;
        if(spectra)
        {
            int fft=1;while(fft<n)fft<<=1;
            var bins=new Complex[fft];for(int i=0;i<n;i++)bins[i]=Sample(pcm,i);
            for(int i=1,j=0;i<fft;i++){
                int bit=fft>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;
                if(i<j)(bins[i],bins[j])=(bins[j],bins[i]);
            }
            for(int len=2;len<=fft;len*=2)
            {
                Complex wLen=Complex.FromPolarCoordinates(1,-2*Math.PI/len);
                for(int start=0;start<fft;start+=len)
                {
                    Complex w=Complex.One;
                    for(int j=0;j<len/2;j++)
                    {
                        Complex u=bins[start+j],v=bins[start+j+len/2]*w;
                        bins[start+j]=u+v;bins[start+j+len/2]=u-v;w*=wLen;
                    }
                }
            }
            double total=0;
            for(int i=0;i<=fft/2;i++){
                double hz=i*44100d/fft,power=bins[i].Magnitude*bins[i].Magnitude;
                total+=power;centroid+=power*hz;if(hz<400)low+=power;
            }
            centroid/=total;low/=total;
        }
        return new(n/44100f,max/32768f,(float)Math.Sqrt(sum/n)/32768f,delta,onset/44.1f,peakAt/44.1f,
            early/sum,q1/sum,tail/sum,centroid,low);
    }

    static byte[] Wav(byte[] pcm)
    {
        using var m=new MemoryStream();using var w=new BinaryWriter(m);
        w.Write("RIFF"u8);w.Write(36+pcm.Length);w.Write("WAVEfmt "u8);w.Write(16);
        w.Write((short)1);w.Write((short)1);w.Write(44100);w.Write(88200);w.Write((short)2);w.Write((short)16);
        w.Write("data"u8);w.Write(pcm.Length);w.Write(pcm);return m.ToArray();
    }

    static void Audition(string output,Dictionary<InkSoundBank.Key,byte[]> bank)
    {
        Directory.CreateDirectory(output);
        using var reel=new MemoryStream();
        var tracks=new List<string>{"A/B reel: each pair OLD then NEW; same neutral playback gain; silence .28 seconds."};
        InkSoundBank.Key[] targets=[
            new(Voice.Slash,false,false,false,0),new(Voice.Clash,false,false,false,0),
            new(Voice.Impact,false,false,false,0),new(Voice.Parry,false,false,false,0),
            new(Voice.FlashStep,false,false,false,0),new(Voice.StepSonido,false,false,false,0),
            new(Voice.StepReishi,false,false,false,0),new(Voice.StepBringer,false,false,false,0),
            new(Voice.BasicBow,false,false,false,0),new(Voice.BasicClaw,false,false,false,0),
            new(Voice.BasicFistImpact,false,false,false,0),
            new(Voice.Getsuga,true,true,false,0),new(Voice.IceDragon,true,true,false,0),
            new(Voice.Petals,true,true,false,0),new(Voice.Flame,true,true,false,0),
            new(Voice.Bone,true,true,false,0),new(Voice.HollowMaw,true,true,false,5),
            new(Voice.QuincyFate,true,true,false,0),new(Voice.FullbringFist,true,true,false,0),
            new(Voice.ArrancarBeam,true,true,false,0),new(Voice.ArrancarLance,true,false,true,0)
        ];
        foreach(var k in targets)
        {
            var oldVoice=InkSoundSynth.IsCinematicBasic(k.Voice)?k.Voice switch
            {
                Voice.BasicBow=>Voice.Chime,Voice.BasicArrowImpact or Voice.BasicClawImpact or Voice.BasicFistImpact=>Voice.Impact,
                _=>Voice.Slash
            }:k.Voice;
            byte[] a=InkSoundSynth.Render(oldVoice,k.Peak,k.Release,k.Finisher,k.HollowBand).Pcm;
            byte[] b=bank[k];string label=$"{k.Voice}-{(k.Peak?"peak":"base")}-{(k.Release?"release":k.Finisher?"finale":"cue")}";
            tracks.Add($"{reel.Length/88200d:F2}s OLD {label}");
            reel.Write(a);reel.Write(new byte[24696]);
            tracks.Add($"{reel.Length/88200d:F2}s NEW {label}");
            reel.Write(b);reel.Write(new byte[24696]);
            File.WriteAllBytes(Path.Combine(output,label+"-old.wav"),Wav(a));
            File.WriteAllBytes(Path.Combine(output,label+"-new.wav"),Wav(b));
        }
        File.WriteAllBytes(Path.Combine(output,"bleach-combat-audio-ab.wav"),Wav(reel.ToArray()));
        File.WriteAllLines(Path.Combine(output,"tracklist.txt"),tracks);
    }

    internal static int Run(string path,bool bake)
    {
        string temp=path+".building";
        try
        {
            if(bake){Directory.CreateDirectory(Path.GetDirectoryName(path)!);using(var file=File.Create(temp))InkSoundBank.WriteCinematic(file);}
            string actual=bake?temp:path;
            byte[] raw=File.ReadAllBytes(actual);
            using var input=new MemoryStream(raw,false);
            Need(InkSoundBank.TryReadCinematic(input,out var bank)&&bank.Count==290&&InkSoundBank.CinematicVersion==3&&
                InkSoundBank.ExpectedKeys().Count==280,"Cinematic bank version/key count");
            Need(InkSoundSynth.ForFaction(2,"Polar Shift")==Voice.QuincyFate&&
                 InkSoundSynth.ForFaction(2,"Forked Future")==Voice.QuincyFate&&
                 InkSoundSynth.ForFaction(2,null)==Voice.QuincyArrow,
                "Antithesis and Almighty use fate material; ordinary Quincy keeps arrow");
            // Direct mapping regression and lookup coverage against the real
            // baked bank, not a fresh synth or an inferred school label.
            (int form,string name,Voice voice)[] routed=[
                (2,"Silver Kite",Voice.QuincyArrow),(2,"Wind Pistol",Voice.QuincyGun),
                (2,"Great Voice",Voice.ArrancarSonic),(2,"Cinder Finger",Voice.Flame),
                (2,"Stolen Face",Voice.QuincyFate),(2,"Stolen Memory",Voice.QuincyFate),
                (2,"Absent Star",Voice.QuincyFate),
                (3,"Screech Nest",Voice.HollowMaw),(4,"Loose Laces",Voice.FullbringBoot),
                (5,"Rain Shark",Voice.ArrancarWater),(5,"Leaping Whale",Voice.ArrancarWater),
                (5,"Steel Skin",Voice.ArrancarArmor),(5,"Tusk Wall",Voice.ArrancarArmor),
                (5,"Echo Step",Voice.ArrancarSonic),(5,"Pulse Hunter",Voice.ArrancarSonic),
                (5,"Cricket Wings",Voice.ArrancarSonic),(5,"Wolf Arsenal",Voice.ArrancarSonic),
                (5,"Cannon Arm",Voice.ArrancarBeam),(5,"Pink Marionette",Voice.Stitch),
                (5,"Lava Horn",Voice.Flame),(5,"Fire Eater",Voice.Flame)
            ];
            void KeyExists(Voice voice,bool peak,bool release,bool finale,int band)
                =>Need(bank.ContainsKey(new(voice,peak,release,finale&&!release,band)),
                    "Named route missing actual baked material "+voice);
            foreach(var (form,name,expected) in routed)
            foreach(bool peak in new[]{false,true})
            foreach(var (release,finale) in new[]{(true,false),(false,false),(false,true)})
            foreach(int band in form==3?new[]{0,3,5}:new[]{0})
            {
                var voice=InkSoundSynth.ForFactionCue(form,name,peak,release,finale);
                Need(voice==expected,"Incorrect named material "+name);
                KeyExists(voice,peak,release,finale,band);
            }
            foreach(string name in new[]{"Paired Suns","Twin Flare","Black Antlers"})
            foreach(bool peak in new[]{false,true})
            foreach(var (release,finale) in new[]{(true,false),(false,false),(false,true)})
            {
                var expected=name=="Black Antlers"?
                    peak&&finale?Voice.ArrancarLance:Voice.ArrancarBeam:
                    finale?Voice.ArrancarBeam:Voice.ArrancarSonic;
                var voice=InkSoundSynth.ForFactionCue(5,name,peak,release,finale);
                Need(voice==expected,"Incorrect stage material "+name);
                KeyExists(voice,peak,release,finale,0);
            }
            (string name,string motif,Voice baseVoice,Voice peakVoice)[] swords=[
                ("Gold Miasma","Thorn",Voice.Needle,Voice.HollowAcid),
                ("Gilt Strings","Bell",Voice.Stitch,Voice.QuincyChoir),
                ("Mute Bell","Bell",Voice.QuincyChoir,Voice.Mirror),
                ("Fate Shuttle","Chain",Voice.Stitch,Voice.Stitch),
                ("Static Palm","Storm",Voice.QuincyStorm,Voice.QuincyStorm),
                ("Thunder Veil","Storm",Voice.QuincyStorm,Voice.QuincyStorm),
                ("Storm Catcher","Storm",Voice.QuincyStorm,Voice.QuincyStorm),
                ("Storm Cat","Storm",Voice.QuincyStorm,Voice.QuincyStorm),
                ("Blast Cuffs","Storm",Voice.QuincyBlast,Voice.QuincyBlast),
                ("Twin Rivers","Tide",Voice.ArrancarWater,Voice.ArrancarWater)
            ];
            foreach(var (name,motif,baseVoice,peakVoice) in swords)
            foreach(bool peak in new[]{false,true})
            foreach(var (release,finale) in new[]{(true,false),(false,false),(false,true)})
            {
                var voice=InkSoundSynth.ForSwordSecondary(name,motif,peak);
                Need(voice==(peak?peakVoice:baseVoice),"Incorrect secondary blade material "+name);
                KeyExists(voice,peak,release,finale,0);
            }
            Need(InkSoundSynth.ForFaction(3,null)==Voice.HollowClaw&&
                InkSoundSynth.ForFaction(4,null)==Voice.FullbringFist&&
                InkSoundSynth.ForFaction(5,null)==Voice.ArrancarClaw&&
                InkSoundSynth.ForFaction(5,"Blue Prowler")==Voice.ArrancarClaw&&
                InkSoundSynth.ForSchool("Night Arc")==Voice.Getsuga,
                "Original generic and dedicated routes changed");
            var hashes=new HashSet<string>();
            var rows=new List<string>{"Voice,Peak,Release,Finisher,Band,Seconds,Peak_dBFS,RMS_dBFS,MaxDelta,Onset_ms,Peak_ms,Early30,FirstQuarter,TailHalf"};
            int changed=0;var metrics=new Dictionary<InkSoundBank.Key,Measure>();
            foreach(var (key,pcm) in bank)
            {
                var expected=InkCinematicSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand).Pcm;
                Need(pcm.AsSpan().SequenceEqual(expected),"Exact cinematic PCM mismatch "+key);
                Need(hashes.Add(Convert.ToHexString(SHA256.HashData(pcm))),"Duplicate cinematic cue "+key);
                var m=Analyze(pcm);metrics[key]=m;
                Need(m.Peak<=.80f&&m.Rms>=.012f&&m.MaxDelta<=24000&&m.Seconds<=1.5f&&m.OnsetMs>=0,
                    $"Cinematic peak/RMS/slew/duration/onset {key}: {m}");
                if(!InkSoundSynth.IsCinematicBasic(key.Voice))
                {
                    bool same=pcm.AsSpan().SequenceEqual(InkSoundSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand).Pcm);
                    if(key.Voice==Voice.Chime)Need(same,"Noncombat UI chime was changed");
                    else{Need(!same,"Former combat waveform unchanged: "+key);changed++;}
                }
                rows.Add($"{key.Voice},{key.Peak},{key.Release},{key.Finisher},{key.HollowBand},{m.Seconds:F3},{Db(m.Peak):F2},{Db(m.Rms):F2},{m.MaxDelta},{m.OnsetMs:F2},{m.PeakMs:F2},{m.Early30:F4},{m.Quarter1:F4},{m.TailHalf:F4}");
            }
            Need(changed==283,"Expected all old combat/movement PCM cues replaced, preserving UI chime");
            static bool Parse(byte[] b){using var m=new MemoryStream(b,false);return InkSoundBank.TryReadCinematic(m,out _);}
            var corrupt=(byte[])raw.Clone();corrupt[4]=2;
            Need(!Parse(corrupt)&&!Parse(raw[..^1]),"Cinematic corrupt/version/truncated accepted");
            var duplicate=(byte[])raw.Clone();int next=26+BitConverter.ToInt32(raw,22);
            Array.Copy(duplicate,16,duplicate,next,6);Need(!Parse(duplicate),"Cinematic duplicate accepted");
            using(var oldReader=new MemoryStream(raw,false))Need(!InkSoundBank.TryRead(oldReader,out _),"V2 parser accepted V3");
            Measure Generic(Voice v,bool spectrum=false)=>spectrum?Analyze(bank[new(v,false,false,false,0)],true):metrics[new(v,false,false,false,0)];
            foreach(var v in new[]{Voice.Clash,Voice.Parry,Voice.Impact,Voice.BasicArrowImpact,Voice.BasicClawImpact,Voice.BasicFistImpact})
                Need(Generic(v).OnsetMs<22f,"Confirmed hit/deflect audio arrives late "+v);
            var lance=metrics[new(Voice.ArrancarLance,true,false,true,0)];
            var beam=metrics[new(Voice.ArrancarBeam,true,false,true,0)];
            Console.WriteLine($"CINEMATIC LANZA early30={lance.Early30:F4} peak={lance.PeakMs:F2} duration={lance.Seconds:F3}; BEAM early30={beam.Early30:F4} peak={beam.PeakMs:F2} duration={beam.Seconds:F3}");
            Need(lance.Early30>.30&&lance.PeakMs<22&&Math.Abs(lance.Seconds-.68f)<.002,
                "Lanza instant strike transient lost");
            Need(beam.Early30<.01&&beam.PeakMs>30&&Math.Abs(beam.Seconds-.97f)<.002,
                "Cero Oscuras sustained pressure onset lost");
            var flash=Generic(Voice.FlashStep,true);var sonido=Generic(Voice.StepSonido,true);
            var reishi=Generic(Voice.StepReishi,true);var bringer=Generic(Voice.StepBringer,true);
            Console.WriteLine($"CINEMATIC TIMBRE flash centroid={flash.Centroid:F0} low={flash.Low:F3} late={flash.TailHalf:F3}; sonido={sonido.Centroid:F0}/{sonido.Low:F3}; reishi={reishi.Centroid:F0}/{reishi.Low:F3}/{reishi.TailHalf:F3}; bringer early={bringer.Quarter1:F3}");
            Need(sonido.Centroid<flash.Centroid*.85&&sonido.Low>=.40,"Sonido not distinctly pressure-heavy");
            Need(reishi.TailHalf>flash.TailHalf*1.6&&reishi.Low<.30,"Hirenkyaku crystal trail contrast");
            Need(bringer.Quarter1>=.65&&bringer.Seconds<flash.Seconds,"Bringer weight did not arrive promptly");
            foreach(var v in new[]{Voice.FlashStep,Voice.StepReishi,Voice.StepSonido,Voice.StepBringer,Voice.StepDodge})
                Need(Generic(v).Seconds<=.21f&&Generic(v).OnsetMs<38f,"Movement input feedback delayed");
            Console.WriteLine($"CINEMATIC TIMBRE flash centroid={flash.Centroid:F0} low={flash.Low:F3} late={flash.TailHalf:F3}; sonido={sonido.Centroid:F0}/{sonido.Low:F3}; reishi={reishi.Centroid:F0}/{reishi.Low:F3}/{reishi.TailHalf:F3}; bringer early={bringer.Quarter1:F3}");
            // A representative busy action phrase with existing authored cue
            // volumes, first contact .133s. No clipping/saturation needed.
            var phrase=new double[88200];
            void Add(Voice v,float at,float volume,float pitch,bool peak=false,bool release=false)
            {
                var p=bank[new(v,peak,release,false,0)];int index=(int)(at*44100);double gain=Math.Pow(10,volume/20);
                for(int i=0;i<(p.Length/2-1)/pitch&&index+i<phrase.Length;i++)
                {
                    float src=i*pitch;int k=(int)src;
                    phrase[index+i]+=(Sample(p,k)+(Sample(p,k+1)-Sample(p,k))*(src-k))/32768.0*gain;
                }
            }
            Add(Voice.Getsuga,0,-6,1,true,true);Add(Voice.Slash,.12f,-7,1.1f);
            Add(Voice.Impact,.253f,-11,1.1f);Add(Voice.FlashStep,.34f,-9,1);
            Add(Voice.Slash,.52f,-9,1.1f);Add(Voice.Impact,.653f,-11,.78f);
            double mix=phrase.Max(Math.Abs);Need(mix<.98,"Representative dense mix peak exceeds headroom: "+mix);
            string reports=Path.Combine(Path.GetDirectoryName(path)!,"cinematic-audio-qa");
            Directory.CreateDirectory(reports);
            File.WriteAllLines(Path.Combine(reports,"metrics.csv"),rows);
            Audition(reports,bank);
            Console.WriteLine($"CINEMATIC BANK PASS {bank.Count} exact unique PCM, {raw.Length} bytes SHA256 {Convert.ToHexString(SHA256.HashData(raw))} peak {Db(metrics.Values.Max(m=>m.Peak)):F2} dBFS, min RMS {Db(metrics.Values.Min(m=>m.Rms)):F2}, worst slew {metrics.Values.Max(m=>m.MaxDelta)}, phrase {20*Math.Log10(mix):F2} dBFS.");
            if(bake)File.Move(temp,path,true);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(bake&&File.Exists(temp))File.Delete(temp);}
    }
}

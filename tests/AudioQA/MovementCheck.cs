using System.Numerics;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

internal static class MovementCheck
{
    // Read only. The SHA pins the exact v2 bank this proposal was designed
    // around. Render comparison catches accidentally changed original recipes.
    const string BankHash="525c641715437810ce2778f6be3317776896585ccc0a3b3d67cc5a4738d9565b";
    record Metrics(double Centroid,double Low,double[] Spectrum,double[] Quarters,float Peak,float Rms,float Seconds);

    static void Require(bool ok,string reason)
    {
        if(!ok)throw new InvalidDataException(reason);
    }

    static Metrics Analyze(InkSoundSynth.Clip c)
    {
        int n=c.Pcm.Length/2,fft=1;
        while(fft<n)fft*=2;
        var bins=new Complex[fft];
        var quarters=new double[4];
        int previous=0;
        for(int i=0;i<n;i++)
        {
            int s=(short)(c.Pcm[i*2]|c.Pcm[i*2+1]<<8);
            Require(Math.Abs(s)<32760 && (i==0 || Math.Abs(s-previous)<=24000),"movement clipping/slew");
            if(i==0 || i==n-1)Require(s==0,"movement endpoint");
            previous=s;
            double x=s/32768d;
            bins[i]=x;
            quarters[Math.Min(3,i*4/n)]+=x*x;
        }
        // Radix-2 FFT, zero padding only. The same normalization and bands
        // apply to every sample. Do not conflate this with subjective quality.
        for(int i=1,j=0;i<fft;i++)
        {
            int bit=fft>>1;
            for(; (j&bit)!=0;bit>>=1)j^=bit;
            j^=bit;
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
                    bins[start+j]=u+v;
                    bins[start+j+len/2]=u-v;
                    w*=wLen;
                }
            }
        }
        double total=0,weighted=0,low=0;
        var spectrum=new double[5];
        for(int i=0;i<=fft/2;i++)
        {
            double hz=i*(double)InkSoundSynth.SampleRate/fft;
            double power=bins[i].Magnitude*bins[i].Magnitude;
            total+=power;weighted+=power*hz;
            if(hz<400)low+=power;
            spectrum[hz<250?0:hz<600?1:hz<1500?2:hz<4500?3:4]+=power;
        }
        double timeTotal=quarters.Sum();
        Require(total>0 && timeTotal>0,"movement silence");
        return new(weighted/total,low/total,spectrum.Select(v=>v/total).ToArray(),
            quarters.Select(v=>v/timeTotal).ToArray(),c.Peak,c.Rms,c.Duration);
    }
    static double L1(double[] a,double[] b)=>a.Zip(b).Sum(p=>Math.Abs(p.First-p.Second));

    internal static int Run(string path)
    {
        try
        {
            Require(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).Equals(BankHash,StringComparison.OrdinalIgnoreCase),"v2 bank SHA changed");
            using var file=File.OpenRead(path);
            Require(InkSoundBank.TryRead(file,out var bank) && bank.Count==280,"v2 bank schema/count");
            Require((int)Voice.FlashStep==3 && (int)Voice.Portal==9 && (int)Voice.FullbringChance==44
                && (int)Voice.StepReishi==45 && (int)Voice.StepDodge==48,"stable voice indices");
            foreach(var (key,pcm) in bank)
            {
                Require(!InkSoundSynth.IsStepVariant(key.Voice),"v2 contains movement variant");
                var actual=InkSoundSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand);
                Require(actual.Pcm.AsSpan().SequenceEqual(pcm),"old bank waveform changed: "+key);
            }
            Console.WriteLine("MOVEMENT BANK PASS all 280 exact PCM clips, original SHA unchanged.");
            var flash=Analyze(InkSoundSynth.Render(Voice.FlashStep));
            var metrics=new Dictionary<Voice,Metrics>();
            var hashes=new HashSet<string>();
            foreach(Voice v in Enum.GetValues<Voice>().Where(InkSoundSynth.IsStepVariant))
            {
                var c=InkSoundSynth.Render(v);
                Require(c.Peak<=.80f && c.Rms>=.012f && c.Duration >= .14f && c.Duration<=.21f,"movement level/duration "+v);
                Require(hashes.Add(Convert.ToHexString(SHA256.HashData(c.Pcm))),"duplicate movement PCM");
                var m=Analyze(c);metrics[v]=m;
                Require(L1(m.Spectrum,flash.Spectrum)>=.12 || L1(m.Quarters,flash.Quarters)>=.12,"insufficient contrast from Shunpo "+v);
                Console.WriteLine($"{v}: centroid={m.Centroid:F1}Hz low={m.Low:F4} quarters={string.Join(',',m.Quarters.Select(x=>x.ToString("F4")))} peak={m.Peak:F3} rms={m.Rms:F3} seconds={m.Seconds:F3}");
            }
            Require(metrics.Count==4,"movement variant count");
            var reishi=metrics[Voice.StepReishi];
            var sonido=metrics[Voice.StepSonido];
            var bringer=metrics[Voice.StepBringer];
            var dodge=metrics[Voice.StepDodge];
            Require(sonido.Centroid<=flash.Centroid*.75 && sonido.Low>=.45,"Sonido needs lower pressure-heavy identity");
            Require(reishi.Quarters[2]+reishi.Quarters[3]>2*(flash.Quarters[2]+flash.Quarters[3]) && reishi.Low<.25,"Hirenkyaku needs brighter trailing energy");
            Require(bringer.Low>=.45 && bringer.Quarters[0]>=.70 && bringer.Seconds<flash.Seconds,"Bringer needs short weighted material kick");
            Require(dodge.Peak<=.56 && dodge.Seconds<.16,"human dodge needs subdued short cue");
            // Novel timbres must differ from one another too, not just Shunpo.
            foreach(var a in metrics)
                foreach(var b in metrics.Where(x=>(int)x.Key>(int)a.Key))
                    Require(L1(a.Value.Spectrum,b.Value.Spectrum)>=.12 || L1(a.Value.Quarters,b.Value.Quarters)>=.12,$"variants too similar: {a.Key}, {b.Key}");
            Console.WriteLine("MOVEMENT SPECTRAL PASS four distinct one-shots.");
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
